using System.Globalization;
using System.Numerics;

namespace MimzChainWeb.Bridge;

/// <summary>Result of asking the ledger to mint for one deposit.</summary>
public sealed record BridgeMintResult(bool Ok, bool AlreadyMinted, bool CapExceeded, string Error, string TxId);

/// <summary>The mimzChain side of the bridge. Implemented over the real chain in Program.cs.</summary>
public interface IBridgeLedger
{
    /// <summary>
    /// Credits <paramref name="amount"/> MUSDT to <paramref name="owner"/>. IDEMPOTENT: the same <paramref name="depositKey"/>
    /// always maps to the same ledger transaction id, so calling it again after a crash never mints twice.
    /// Refuses (CapExceeded) when the total MUSDT in circulation would pass <paramref name="maxOutstanding"/>.
    /// </summary>
    BridgeMintResult Mint(string depositKey, string owner, decimal amount, string note, decimal maxOutstanding);
}

/// <summary>
/// Turns confirmed deposits into MUSDT. For each deposit it (1) asks the node again whether the transfer is really in the
/// canonical chain, (2) applies the limits, (3) mints idempotently, (4) records the result. A deposit that needs a human
/// is parked as 'held' and never lost. Runs in the background and survives errors.
/// </summary>
public sealed class DepositMinter(
    BridgeOptions options,
    EvmRpc rpc,
    IDepositStore store,
    IBridgeLedger ledger,
    ILogger<DepositMinter> log) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(10);
    private const int BatchSize = 50;

    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        try
        {
            await store.EnsureSchemaAsync(ct);
            int actual = await rpc.GetTokenDecimalsAsync(ct);
            if (actual != options.TokenDecimals)
            {
                log.LogError("bridge minter disabled: the token reports {Actual} decimals but MIMZ_BRIDGE_TOKEN_DECIMALS is {Configured}.", actual, options.TokenDecimals);
                return;
            }
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { return; }
        catch (Exception ex)
        {
            log.LogError(ex, "bridge minter disabled: startup check failed.");
            return;
        }

        log.LogInformation("bridge minter started: asset {Asset}, limits per deposit {A}, per owner/day {B}, outstanding {C}.",
            BridgeOptions.MintedAsset, options.MaxPerDeposit, options.MaxPerOwnerPerDay, options.MaxOutstanding);

        using var timer = new PeriodicTimer(Interval);
        do
        {
            try { await MintOnceAsync(ct); }
            catch (OperationCanceledException) when (ct.IsCancellationRequested) { return; }
            catch (Exception ex) { log.LogError(ex, "bridge minting pass failed; retrying."); }
        }
        while (await WaitAsync(timer, ct));
    }

    private static async Task<bool> WaitAsync(PeriodicTimer timer, CancellationToken ct)
    {
        try { return await timer.WaitForNextTickAsync(ct); }
        catch (OperationCanceledException) { return false; }
    }

    /// <summary>One pass over the deposits that are waiting. Public so tests can drive it.</summary>
    public async Task MintOnceAsync(CancellationToken ct)
    {
        List<DepositRow> rows = await store.GetMintableAsync(BridgeOptions.ChainKey, BatchSize, ct);
        foreach (DepositRow row in rows)
        {
            try { await ProcessAsync(row, ct); }
            catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
            catch (Exception ex)
            {
                // Anything unexpected (RPC down, database error) leaves the row where it is, to be retried.
                log.LogError(ex, "bridge deposit {Key} not processed yet; will retry.", row.Key);
            }
        }
    }

    private async Task ProcessAsync(DepositRow row, CancellationToken ct)
    {
        if (row.Owner is null)
        {
            await Hold(row, "the deposit address has no owner", ct);
            return;
        }

        // 1. Ask the node again. Anything that disagrees with what the watcher saw is never minted.
        string? problem = await VerifyOnChainAsync(row, ct);
        if (problem == "pending-retry") return;               // node cannot answer yet: try again later
        if (problem is not null)
        {
            await store.MarkFailedAsync(row.Id, problem, ct);
            log.LogWarning("bridge deposit {Key} rejected: {Problem}", row.Key, problem);
            return;
        }

        if (!TryToAmount(row.AmountRaw, out decimal amount))
        {
            await Hold(row, "amount cannot be represented on mimzChain", ct);
            return;
        }

        // 2. Limits. Rows already 'minting' passed them earlier; the ledger call below is idempotent and cap-checked again.
        if (row.Status == "confirmed")
        {
            if (amount > options.MaxPerDeposit)
            {
                await Hold(row, $"above the per-deposit limit of {options.MaxPerDeposit}", ct);
                return;
            }
            BigInteger last24h = await store.GetMintedLastDayAsync(BridgeOptions.ChainKey, row.Owner, row.Id, ct);
            if (TryToAmount(last24h, out decimal minted24h) && minted24h + amount > options.MaxPerOwnerPerDay)
            {
                await Hold(row, $"above the daily limit of {options.MaxPerOwnerPerDay} per owner", ct);
                return;
            }
            if (!await store.BeginMintAsync(row.Id, ct)) return;   // someone else moved it
        }

        // 3. Mint (idempotent), then 4. record.
        BridgeMintResult result = ledger.Mint(row.Key, row.Owner, amount,
            $"Bridge deposit {row.TxHash[..12]}.. on {row.Chain}", options.MaxOutstanding);

        if (result.Ok)
        {
            await store.MarkMintedAsync(row.Id, result.TxId, ct);
            log.LogInformation("bridge minted {Amount} {Asset} to {Owner} for {Key}{Again}.", amount, BridgeOptions.MintedAsset, row.Owner, row.Key,
                result.AlreadyMinted ? " (already on the ledger)" : "");
        }
        else if (result.CapExceeded)
        {
            await Hold(row, $"total MUSDT in circulation would pass the limit of {options.MaxOutstanding}", ct);
        }
        else
        {
            log.LogError("bridge deposit {Key}: ledger refused the mint: {Error}. Will retry.", row.Key, result.Error);
        }
    }

    /// <returns>null when the deposit is confirmed by the node, "pending-retry" when the node cannot say, otherwise why it is not valid.</returns>
    private async Task<string?> VerifyOnChainAsync(DepositRow row, CancellationToken ct)
    {
        RawReceipt? receipt = await rpc.GetTransactionReceiptAsync(row.TxHash, ct);
        if (receipt is null)
        {
            log.LogWarning("bridge deposit {Key}: the node does not know this transaction (lagging node or deep reorg). Not minting; will retry.", row.Key);
            return "pending-retry";
        }
        if (receipt.Status != "0x1") return "transaction did not succeed";
        // Rows written by the first version of the watcher have no stored hash; for those only, the receipt, the
        // confirmations and the exact log below still have to match.
        if (row.BlockHash.Length > 0 && !string.Equals(receipt.BlockHash, row.BlockHash, StringComparison.OrdinalIgnoreCase))
            return "block hash changed since the deposit was seen (chain reorganised)";

        long head = await rpc.GetBlockNumberAsync(ct);
        long block = EvmRpc.ParseHex(receipt.BlockNumber);
        if (head - block < options.Confirmations) return "pending-retry";

        RawLog? match = receipt.Logs.FirstOrDefault(l =>
            EvmRpc.ParseHex(l.LogIndex) == row.LogIndex
            && !l.Removed
            && l.Topics.Length == 3
            && l.Topics[0].Equals(EvmRpc.TransferTopic, StringComparison.OrdinalIgnoreCase)
            && l.Topics[2].EndsWith(row.ToAddress[2..], StringComparison.OrdinalIgnoreCase)
            && l.Data.Length == 66
            && BigInteger.Parse("0" + l.Data[2..], NumberStyles.HexNumber, CultureInfo.InvariantCulture) == row.AmountRaw);
        return match is null ? "the transfer is not in the transaction receipt" : null;
    }

    private Task Hold(DepositRow row, string reason, CancellationToken ct)
    {
        log.LogWarning("bridge deposit {Key} held for review: {Reason}", row.Key, reason);
        return store.MarkHeldAsync(row.Id, reason, ct);
    }

    /// <summary>Raw token units to a ledger amount, exactly. False if it does not fit a decimal losslessly.</summary>
    private bool TryToAmount(BigInteger raw, out decimal amount)
    {
        amount = 0;
        if (raw.Sign < 0 || raw > new BigInteger(decimal.MaxValue)) return false;
        decimal value = (decimal)raw / Pow10(options.TokenDecimals);
        if (value * Pow10(options.TokenDecimals) != (decimal)raw) return false;   // would have lost digits
        amount = value;
        return true;
    }

    private static decimal Pow10(int n) { decimal r = 1m; for (int i = 0; i < n; i++) r *= 10m; return r; }
}
