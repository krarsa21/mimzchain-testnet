using System.Globalization;
using System.Numerics;

namespace MimzChainWeb.Bridge;

public sealed record BridgeAddressReq(string Address, string SenderPublicKey, long CreatedAt, string Signature);
public sealed record BridgeWithdrawalResult(bool Ok, string Error, int BlockIndex, string BurnTxId, decimal Amount, string Owner, string EvmRecipient);

/// <summary>HTTP API of the bridge. Registered only when the bridge is enabled.</summary>
public static class BridgeEndpoints
{
    /// <summary>The message a wallet signs to prove it owns <paramref name="address"/> when asking for its deposit address.</summary>
    public static string AddressPayload(string address, long createdAt) => $"BRIDGE_ADDRESS|{address}|{createdAt}";

    public static void MapBridgeEndpoints(this WebApplication app)
    {
        BridgeOptions? options = app.Services.GetService<BridgeOptions>();
        if (options is null) return;                                   // bridge disabled: the routes do not exist
        IDepositStore store = app.Services.GetRequiredService<IDepositStore>();

        object Info() => new
        {
            enabled = true,
            chain = BridgeOptions.ChainKey,
            chainId = options.ChainId,
            token = options.TokenContract,
            asset = "USDT",
            legacyAsset = BridgeOptions.MintedAsset,
            decimals = options.TokenDecimals,
            confirmations = options.Confirmations,
            limits = new { perDeposit = options.MaxPerDeposit, perOwnerPerDay = options.MaxPerOwnerPerDay, outstanding = options.MaxOutstanding, perWithdrawal = options.MaxPerWithdrawal, withdrawPerOwnerPerDay = options.MaxWithdrawPerOwnerPerDay },
        };

        app.MapGet("/api/bridge/info", () => Results.Json(Info()));

        // The caller proves it owns the MIMZ address by signing a short-lived message, exactly like the grant claim.
        // Asking twice is harmless: the same owner always gets the same deposit address.
        app.MapPost("/api/bridge/deposit-address", async (BridgeAddressReq req, CancellationToken ct) =>
        {
            if (req is null || !Validation.IsAddress(req.Address ?? ""))
                return Results.BadRequest(new { error = "Invalid MIMZ address." });
            if (Math.Abs(DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() - req.CreatedAt) > 5 * 60 * 1000)
                return Results.BadRequest(new { error = "The signed request has expired. Try again." });
            if (!MimzWallet.VerifyPayload(req.Address!, req.SenderPublicKey ?? "", AddressPayload(req.Address!, req.CreatedAt), req.Signature ?? ""))
                return Results.BadRequest(new { error = "Invalid signature." });

            (string address, int _) = await store.GetOrCreateDepositAddressAsync(
                BridgeOptions.ChainKey, req.Address!, i => options.Hd!.AddressOf((uint)i), ct);
            return Results.Json(new
            {
                depositAddress = EvmHd.ToChecksumAddress(address),
                note = $"Send only the token {options.TokenContract} on chain {options.ChainId} to this address. Anything else cannot be credited.",
                info = Info(),
            });
        });

        app.MapGet("/api/bridge/deposits", async (string? address, CancellationToken ct) =>
        {
            if (!Validation.IsAddress(address ?? ""))
                return Results.BadRequest(new { error = "Invalid MIMZ address." });
            List<DepositRow> rows = await store.ListForOwnerAsync(BridgeOptions.ChainKey, address!, 50, ct);
            return Results.Json(rows.Select(r => new
            {
                txHash = r.TxHash,
                blockNumber = r.BlockNumber,
                amount = Format(r.AmountRaw, options.TokenDecimals),
                asset = "USDT",
            legacyAsset = BridgeOptions.MintedAsset,
                status = r.Status,
                reason = r.Reason,
                mintTxId = r.MintTxId,
            }));
        });


        app.MapGet("/api/bridge/allowance", async (string? address, CancellationToken ct) =>
        {
            if (!Validation.IsAddress(address ?? ""))
                return Results.BadRequest(new { error = "Invalid MIMZ address." });
            decimal net = await store.GetNetBridgedBalanceAsync(BridgeOptions.ChainKey, address!, options.TokenDecimals, ct);
            return Results.Json(new { address, withdrawableUsdt = net, asset = "USDT" });
        });
        app.MapGet("/api/bridge/withdrawals", async (string? address, CancellationToken ct) =>
        {
            if (!Validation.IsAddress(address ?? ""))
                return Results.BadRequest(new { error = "Invalid MIMZ address." });
            List<WithdrawalRow> rows = await store.ListWithdrawalsForOwnerAsync(BridgeOptions.ChainKey, address!, 50, ct);
            return Results.Json(rows.Select(r => new
            {
                id = r.Id,
                evmRecipient = r.EvmRecipient,
                asset = r.Asset,
                amount = r.Amount,
                burnTxId = r.BurnTxId,
                status = r.Status,
                payoutTxHash = r.PayoutTxHash,
                reason = r.Reason,
                createdAt = r.CreatedAt,
            }));
        });


        app.MapPost("/api/bridge/convert-musdt-to-usdt", (SignedTransferReq req, MimzChain chain) =>
        {
            var (ok, err, idx, creditTxId) = chain.ConvertMusdtToUsdtSigned(req);
            if (!ok) return Results.BadRequest(new { error = err });
            return Results.Json(new { ok = true, blockIndex = idx, creditTxId, amount = req.Tx.Amount, fromAsset = BridgeOptions.MintedAsset, toAsset = "USDT", rate = "1:1" });
        });
        app.MapPost("/api/bridge/withdraw-signed", async (SignedBridgeWithdrawReq req, MimzChain chain, CancellationToken ct) =>
        {
            if (req?.Tx == null || req.Fees == null)
                return Results.BadRequest(new { error = "Signed burn and fee transactions are required." });
            if (req.Tx.Asset != "USDT" && req.Tx.Asset != BridgeOptions.MintedAsset)
                return Results.BadRequest(new { error = $"Only USDT or {BridgeOptions.MintedAsset} withdrawals are enabled on {BridgeOptions.ChainKey}." });
            if (req.Tx.Amount <= 0 || req.Tx.Amount > options.MaxPerWithdrawal)
                return Results.BadRequest(new { error = $"Withdrawal amount must be between 0 and {options.MaxPerWithdrawal} USDT." });

            // Enforce exact net bridged balance (cannot withdraw old internal USDT never deposited via the bridge!)
            decimal withdrawable = await store.GetNetBridgedBalanceAsync(BridgeOptions.ChainKey, req.Tx.From ?? "", options.TokenDecimals, ct);
            if (req.Tx.Amount > withdrawable)
                return Results.BadRequest(new { error = $"Only {withdrawable} USDT is backed by your bridge deposits and available to withdraw." });

            decimal today = await store.GetWithdrawnLastDayAsync(BridgeOptions.ChainKey, req.Tx.From ?? "", ct);
            if (today + req.Tx.Amount > options.MaxWithdrawPerOwnerPerDay)
                return Results.BadRequest(new { error = $"Daily withdrawal limit exceeded ({options.MaxWithdrawPerOwnerPerDay} USDT/24h)." });

            var (ok, err, idx, burnTxId) = chain.CreateBridgeWithdrawalSigned(req);
            if (!ok) return Results.BadRequest(new { error = err });

            string evmRec = (req.EvmRecipient ?? "").Trim().ToLowerInvariant();
            long wid = await store.InsertWithdrawalAsync(BridgeOptions.ChainKey, req.Tx.From!, evmRec, req.Tx.Asset, req.Tx.Amount, burnTxId, ct);
            return Results.Json(new { ok = true, withdrawalId = wid, blockIndex = idx, burnTxId, status = "pending_review" });
        });
    }

    /// <summary>Exact decimal text of a raw token amount, e.g. 1500000000000000000 with 18 decimals is "1.5".</summary>
    internal static string Format(BigInteger raw, int decimals)
    {
        string digits = raw.ToString(CultureInfo.InvariantCulture).PadLeft(decimals + 1, '0');
        string whole = digits[..^decimals], frac = decimals == 0 ? "" : digits[^decimals..].TrimEnd('0');
        return frac.Length == 0 ? whole : whole + "." + frac;
    }
}
