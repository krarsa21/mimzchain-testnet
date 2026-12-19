using System.Globalization;
using System.Numerics;

namespace MimzChainWeb.Bridge;

/// <summary>
/// Scans the configured EVM chain for ERC-20 Transfer logs sent to watched deposit addresses.
/// It only looks at blocks that already have the required confirmations, so a transfer that a reorg
/// removes from the chain is never recorded in the first place.
/// Runs in the background. A failure here is logged and retried; it never stops the web app.
/// </summary>
public sealed class DepositWatcher(
    BridgeOptions options,
    EvmRpc rpc,
    IDepositStore store,
    ILogger<DepositWatcher> log) : BackgroundService
{
    public const int ChunkBlocks = 500;
    public const int MaxTopicsPerQuery = 100;
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(15);

    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        try
        {
            await store.EnsureSchemaAsync(ct);

            long actualChainId = await rpc.GetChainIdAsync(ct);
            if (actualChainId != options.ChainId)
            {
                log.LogError("bridge watcher disabled: RPC chain id {Actual} does not match configured {Expected}.",
                    actualChainId, options.ChainId);
                return;
            }
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            return;
        }
        catch (Exception ex)
        {
            log.LogError(ex, "bridge watcher disabled: startup check failed.");
            return;
        }

        log.LogInformation("bridge watcher started for {Chain} from block {Start}.", BridgeOptions.ChainKey, options.StartBlock);

        while (!ct.IsCancellationRequested)
        {
            try
            {
                await ScanOnceAsync(ct);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex)
            {
                log.LogError(ex, "bridge scan failed; retrying in {Seconds}s.", Interval.TotalSeconds);
            }

            try
            {
                await Task.Delay(Interval, ct);
            }
            catch (OperationCanceledException)
            {
                return;
            }
        }
    }

    /// <summary>One pass: scan the newly confirmed block range in chunks and record the deposits found.</summary>
    public async Task ScanOnceAsync(CancellationToken ct)
    {
        long head = await rpc.GetBlockNumberAsync(ct);
        // Only blocks with `Confirmations` blocks on top of them are considered final enough to credit.
        long safeHead = head - options.Confirmations;
        long cursor = await store.GetCursorAsync(BridgeOptions.ChainKey, ct) ?? options.StartBlock - 1;

        List<string> watched = await store.GetWatchedAddressesAsync(BridgeOptions.ChainKey, ct);
        var watchedSet = new HashSet<string>(watched, StringComparer.Ordinal);
        if (watched.Count == 0)
        {
            if (safeHead > cursor) await store.SetCursorAsync(BridgeOptions.ChainKey, safeHead, ct);
            return;
        }
        List<string[]> topicBatches = watched.Select(PadAddressTopic).Chunk(MaxTopicsPerQuery).ToList();

        int recorded = 0;
        long from = cursor + 1;
        while (from <= safeHead)
        {
            long to = Math.Min(from + ChunkBlocks - 1, safeHead);

            foreach (string[] topics in topicBatches)
            {
                List<RawLog> logs = await rpc.GetTransferLogsAsync(from, to, topics, ct);
                foreach (RawLog entry in logs)
                {
                    if (await RecordAsync(entry, watchedSet, ct))
                        recorded++;
                }
            }

            // Cursor moves only after the chunk's deposits are stored. A crash in between re-scans
            // this chunk, and UNIQUE(chain, tx_hash, log_index) makes that harmless.
            await store.SetCursorAsync(BridgeOptions.ChainKey, to, ct);
            from = to + 1;
        }

        if (recorded > 0)
            log.LogInformation("bridge: {Recorded} new confirmed deposit(s) recorded.", recorded);
    }

    private async Task<bool> RecordAsync(RawLog entry, HashSet<string> watchedSet, CancellationToken ct)
    {
        if (entry.Removed)
            return false;

        // A malformed log throws on purpose. The cursor is not advanced, so the error stays visible in logs.
        if (entry.Topics.Length < 3 || entry.Data.Length != 66 || !entry.Data.StartsWith("0x", StringComparison.Ordinal))
            throw new FormatException($"Unexpected Transfer log shape in tx {entry.TransactionHash}.");

        string to = "0x" + entry.Topics[2][^40..].ToLowerInvariant();
        if (!watchedSet.Contains(to))
            return false;

        string amount = BigInteger.Parse("0" + entry.Data[2..], NumberStyles.HexNumber, CultureInfo.InvariantCulture)
            .ToString(CultureInfo.InvariantCulture);

        if (entry.BlockHash.Length != 66 || !entry.BlockHash.StartsWith("0x", StringComparison.Ordinal))
            throw new FormatException($"Transfer log without a block hash in tx {entry.TransactionHash}.");

        return await store.InsertConfirmedAsync(
            BridgeOptions.ChainKey,
            entry.TransactionHash.ToLowerInvariant(),
            (int)EvmRpc.ParseHex(entry.LogIndex),
            EvmRpc.ParseHex(entry.BlockNumber),
            entry.BlockHash.ToLowerInvariant(),
            options.TokenContract,
            to,
            amount,
            ct);
    }

    /// <summary>32-byte topic form of a 20-byte address: 12 zero bytes then the address.</summary>
    private static string PadAddressTopic(string address) => "0x" + new string('0', 24) + address[2..];
}

public static class BridgeServiceExtensions
{
    /// <summary>Registers the watcher and the minter only when MIMZ_BRIDGE_ENABLED=1.</summary>
    public static IServiceCollection AddBridgeWatcher(this IServiceCollection services, IBridgeLedger ledger)
    {
        BridgeOptions? options = BridgeOptions.FromEnvironment();
        if (options is null)
            return services;

        services.AddSingleton(options);
        services.AddSingleton(ledger);
        services.AddHttpClient<EvmRpc>(client => client.Timeout = TimeSpan.FromSeconds(20));
        services.AddSingleton<IDepositStore, DepositStore>();
        services.AddHostedService<DepositWatcher>();
        services.AddHostedService<DepositMinter>();
        return services;
    }
}
