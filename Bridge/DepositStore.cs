using System.Globalization;
using System.Numerics;
using Npgsql;

namespace MimzChainWeb.Bridge;

/// <summary>One bridge deposit as the minter and the API see it.</summary>
public sealed record WithdrawalRow(
    long Id, string Chain, string Owner, string EvmRecipient, string Asset, decimal Amount,
    string BurnTxId, string Status, string? PayoutTxHash, string? Reason, DateTimeOffset CreatedAt);

public sealed record DepositRow(
    long Id, string Chain, string TxHash, int LogIndex, long BlockNumber, string BlockHash,
    string Token, string ToAddress, BigInteger AmountRaw, string? Owner, string Status, string? Reason, string? MintTxId)
{
    /// <summary>Stable identity of the on-chain transfer; the ledger derives its transaction id from it.</summary>
    public string Key => $"{Chain}:{TxHash}:{LogIndex}";
}

/// <summary>What the watcher, the minter and the API need from storage. Lets the logic be tested without a database.</summary>
public interface IDepositStore
{
    Task EnsureSchemaAsync(CancellationToken ct);
    Task<List<string>> GetWatchedAddressesAsync(string chain, CancellationToken ct);
    Task<long?> GetCursorAsync(string chain, CancellationToken ct);
    Task SetCursorAsync(string chain, long lastBlock, CancellationToken ct);
    Task<bool> InsertConfirmedAsync(
        string chain, string txHash, int logIndex, long blockNumber, string blockHash, string token, string toAddress, string amount, CancellationToken ct);

    /// <summary>The deposit address of a MIMZ owner, creating it (from the next derivation index) the first time.</summary>
    Task<(string Address, int Index)> GetOrCreateDepositAddressAsync(string chain, string owner, Func<int, string> deriveAddress, CancellationToken ct);

    /// <summary>Deposits still to be minted: status confirmed or minting (a crash between mint and bookkeeping leaves 'minting').</summary>
    Task<List<DepositRow>> GetMintableAsync(string chain, int limit, CancellationToken ct);
    /// <summary>confirmed to minting. False when the row is no longer 'confirmed' (already minting, held, minted ...).</summary>
    Task<bool> BeginMintAsync(long id, CancellationToken ct);
    Task MarkMintedAsync(long id, string mintTxId, CancellationToken ct);
    Task MarkHeldAsync(long id, string reason, CancellationToken ct);
    Task MarkFailedAsync(long id, string reason, CancellationToken ct);
    /// <summary>Raw token units already minted, or being minted, for this owner in the last 24 hours (excluding one row).</summary>
    Task<BigInteger> GetMintedLastDayAsync(string chain, string owner, long excludeId, CancellationToken ct);
    Task<List<DepositRow>> ListForOwnerAsync(string chain, string owner, int limit, CancellationToken ct);
    Task<long> InsertWithdrawalAsync(string chain, string owner, string evmRecipient, string asset, decimal amount, string burnTxId, CancellationToken ct);
    Task<List<WithdrawalRow>> ListWithdrawalsForOwnerAsync(string chain, string owner, int limit, CancellationToken ct);
    Task<decimal> GetWithdrawnLastDayAsync(string chain, string owner, CancellationToken ct);
    Task<decimal> GetNetBridgedBalanceAsync(string chain, string owner, int tokenDecimals, CancellationToken ct);
}

/// <summary>
/// Postgres storage for the bridge. A deposit is stored only once it already has the required confirmations, so a row
/// starts as 'confirmed' and then moves to minting, minted, held (needs a human) or failed (will never mint).
/// UNIQUE(chain, tx_hash, log_index) makes re-scanning a block range harmless.
/// </summary>
public sealed class DepositStore(BridgeOptions options) : IDepositStore, IAsyncDisposable
{
    private const string SchemaSql = """
        CREATE TABLE IF NOT EXISTS bridge_cursor (
            chain       TEXT PRIMARY KEY,
            last_block  BIGINT NOT NULL
        );
        CREATE TABLE IF NOT EXISTS bridge_watch_addresses (
            chain    TEXT NOT NULL,
            address  TEXT NOT NULL,
            owner    TEXT NOT NULL,
            PRIMARY KEY (chain, address)
        );
        ALTER TABLE bridge_watch_addresses ADD COLUMN IF NOT EXISTS derivation_index INT;
        CREATE UNIQUE INDEX IF NOT EXISTS bridge_watch_owner_uq ON bridge_watch_addresses (chain, owner);
        CREATE UNIQUE INDEX IF NOT EXISTS bridge_watch_index_uq ON bridge_watch_addresses (chain, derivation_index) WHERE derivation_index IS NOT NULL;
        CREATE SEQUENCE IF NOT EXISTS bridge_address_index_seq MINVALUE 0 START 0;
        CREATE TABLE IF NOT EXISTS bridge_deposits (
            id           BIGSERIAL PRIMARY KEY,
            chain        TEXT NOT NULL,
            tx_hash      TEXT NOT NULL,
            log_index    INT NOT NULL,
            block_number BIGINT NOT NULL,
            block_hash   TEXT,
            token        TEXT NOT NULL,
            to_address   TEXT NOT NULL,
            amount       NUMERIC(78,0) NOT NULL,
            status       TEXT NOT NULL,
            created_at   TIMESTAMPTZ NOT NULL DEFAULT now(),
            updated_at   TIMESTAMPTZ NOT NULL DEFAULT now(),
            UNIQUE (chain, tx_hash, log_index)
        );
        ALTER TABLE bridge_deposits ADD COLUMN IF NOT EXISTS block_hash TEXT;
        ALTER TABLE bridge_deposits ADD COLUMN IF NOT EXISTS reason TEXT;
        ALTER TABLE bridge_deposits ADD COLUMN IF NOT EXISTS mint_tx_id TEXT;
        ALTER TABLE bridge_deposits DROP CONSTRAINT IF EXISTS bridge_deposits_status_check;
        ALTER TABLE bridge_deposits ADD CONSTRAINT bridge_deposits_status_check
            CHECK (status IN ('pending', 'confirmed', 'minting', 'minted', 'held', 'failed'));
        CREATE TABLE IF NOT EXISTS bridge_withdrawals (
            id            BIGSERIAL PRIMARY KEY,
            chain         TEXT NOT NULL,
            owner         TEXT NOT NULL,
            evm_recipient TEXT NOT NULL,
            asset         TEXT NOT NULL,
            amount        NUMERIC(36,18) NOT NULL,
            burn_tx_id    TEXT NOT NULL UNIQUE,
            status        TEXT NOT NULL DEFAULT 'pending_review'
                          CHECK (status IN ('pending_review', 'approved', 'sent', 'rejected')),
            payout_tx_hash TEXT,
            reason        TEXT,
            created_at    TIMESTAMPTZ NOT NULL DEFAULT now(),
            updated_at    TIMESTAMPTZ NOT NULL DEFAULT now()
        );
        """;

    private const string DepositColumns = """
        d.id, d.chain, d.tx_hash, d.log_index, d.block_number, COALESCE(d.block_hash, ''), d.token, d.to_address,
        CAST(d.amount AS TEXT), w.owner, d.status, d.reason, d.mint_tx_id
        """;

    private readonly NpgsqlDataSource _data = NpgsqlDataSource.Create(options.ConnectionString);

    public async Task EnsureSchemaAsync(CancellationToken ct)
    {
        await using NpgsqlConnection conn = await _data.OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand(SchemaSql, conn);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    /// <summary>Lowercase 0x addresses that may receive deposits on this chain.</summary>
    public async Task<List<string>> GetWatchedAddressesAsync(string chain, CancellationToken ct)
    {
        await using NpgsqlConnection conn = await _data.OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand("SELECT address FROM bridge_watch_addresses WHERE chain = @chain", conn);
        cmd.Parameters.AddWithValue("chain", chain);

        var addresses = new List<string>();
        await using NpgsqlDataReader reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
            addresses.Add(reader.GetString(0));
        return addresses;
    }

    /// <summary>Last block fully scanned for this chain, or null if never scanned.</summary>
    public async Task<long?> GetCursorAsync(string chain, CancellationToken ct)
    {
        await using NpgsqlConnection conn = await _data.OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand("SELECT last_block FROM bridge_cursor WHERE chain = @chain", conn);
        cmd.Parameters.AddWithValue("chain", chain);

        object? value = await cmd.ExecuteScalarAsync(ct);
        return value is null or DBNull ? null : (long)value;
    }

    public async Task SetCursorAsync(string chain, long lastBlock, CancellationToken ct)
    {
        await using NpgsqlConnection conn = await _data.OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand("""
            INSERT INTO bridge_cursor (chain, last_block) VALUES (@chain, @block)
            ON CONFLICT (chain) DO UPDATE SET last_block = GREATEST(bridge_cursor.last_block, EXCLUDED.last_block)
            """, conn);
        cmd.Parameters.AddWithValue("chain", chain);
        cmd.Parameters.AddWithValue("block", lastBlock);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    /// <returns>true if a new row was inserted; false if this deposit was already recorded.</returns>
    public async Task<bool> InsertConfirmedAsync(
        string chain, string txHash, int logIndex, long blockNumber, string blockHash, string token, string toAddress, string amount, CancellationToken ct)
    {
        await using NpgsqlConnection conn = await _data.OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand("""
            INSERT INTO bridge_deposits (chain, tx_hash, log_index, block_number, block_hash, token, to_address, amount, status)
            VALUES (@chain, @tx, @idx, @block, @hash, @token, @to, CAST(@amount AS NUMERIC(78,0)), 'confirmed')
            ON CONFLICT (chain, tx_hash, log_index) DO NOTHING
            """, conn);
        cmd.Parameters.AddWithValue("chain", chain);
        cmd.Parameters.AddWithValue("tx", txHash);
        cmd.Parameters.AddWithValue("idx", logIndex);
        cmd.Parameters.AddWithValue("block", blockNumber);
        cmd.Parameters.AddWithValue("hash", blockHash);
        cmd.Parameters.AddWithValue("token", token);
        cmd.Parameters.AddWithValue("to", toAddress);
        cmd.Parameters.AddWithValue("amount", amount);
        return await cmd.ExecuteNonQueryAsync(ct) == 1;
    }

    public async Task<(string Address, int Index)> GetOrCreateDepositAddressAsync(
        string chain, string owner, Func<int, string> deriveAddress, CancellationToken ct)
    {
        await using NpgsqlConnection conn = await _data.OpenConnectionAsync(ct);

        async Task<(string, int)?> ReadExisting()
        {
            await using var q = new NpgsqlCommand(
                "SELECT address, COALESCE(derivation_index, -1) FROM bridge_watch_addresses WHERE chain = @chain AND owner = @owner LIMIT 1", conn);
            q.Parameters.AddWithValue("chain", chain);
            q.Parameters.AddWithValue("owner", owner);
            await using NpgsqlDataReader r = await q.ExecuteReaderAsync(ct);
            return await r.ReadAsync(ct) ? (r.GetString(0), r.GetInt32(1)) : null;
        }

        if (await ReadExisting() is { } found) return found;

        // A new index is consumed even if another request for the same owner wins the race; gaps are harmless.
        await using var seq = new NpgsqlCommand("SELECT nextval('bridge_address_index_seq')", conn);
        int index = checked((int)(long)(await seq.ExecuteScalarAsync(ct))!);
        string address = deriveAddress(index);

        await using (var ins = new NpgsqlCommand("""
            INSERT INTO bridge_watch_addresses (chain, address, owner, derivation_index) VALUES (@chain, @address, @owner, @idx)
            ON CONFLICT DO NOTHING
            """, conn))
        {
            ins.Parameters.AddWithValue("chain", chain);
            ins.Parameters.AddWithValue("address", address);
            ins.Parameters.AddWithValue("owner", owner);
            ins.Parameters.AddWithValue("idx", index);
            await ins.ExecuteNonQueryAsync(ct);
        }
        return await ReadExisting() ?? throw new InvalidOperationException("Could not create a deposit address.");
    }

    public async Task<List<DepositRow>> GetMintableAsync(string chain, int limit, CancellationToken ct)
    {
        await using NpgsqlConnection conn = await _data.OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand($"""
            SELECT {DepositColumns}
            FROM bridge_deposits d
            LEFT JOIN bridge_watch_addresses w ON w.chain = d.chain AND w.address = d.to_address
            WHERE d.chain = @chain AND d.status IN ('confirmed', 'minting')
            ORDER BY d.id LIMIT @limit
            """, conn);
        cmd.Parameters.AddWithValue("chain", chain);
        cmd.Parameters.AddWithValue("limit", limit);
        return await ReadRows(cmd, ct);
    }

    public async Task<bool> BeginMintAsync(long id, CancellationToken ct) =>
        await Update("UPDATE bridge_deposits SET status = 'minting', updated_at = now() WHERE id = @id AND status = 'confirmed'", id, null, null, ct) == 1;

    public async Task MarkMintedAsync(long id, string mintTxId, CancellationToken ct) =>
        await Update("UPDATE bridge_deposits SET status = 'minted', mint_tx_id = @tx, reason = NULL WHERE id = @id", id, null, mintTxId, ct);

    public async Task MarkHeldAsync(long id, string reason, CancellationToken ct) =>
        await Update("UPDATE bridge_deposits SET status = 'held', reason = @reason, updated_at = now() WHERE id = @id AND status IN ('confirmed', 'minting')", id, reason, null, ct);

    public async Task MarkFailedAsync(long id, string reason, CancellationToken ct) =>
        await Update("UPDATE bridge_deposits SET status = 'failed', reason = @reason, updated_at = now() WHERE id = @id AND status IN ('confirmed', 'minting')", id, reason, null, ct);

    private async Task<int> Update(string sql, long id, string? reason, string? mintTxId, CancellationToken ct)
    {
        await using NpgsqlConnection conn = await _data.OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("id", id);
        if (sql.Contains("@reason")) cmd.Parameters.AddWithValue("reason", reason ?? "");
        if (sql.Contains("@tx")) cmd.Parameters.AddWithValue("tx", mintTxId ?? "");
        return await cmd.ExecuteNonQueryAsync(ct);
    }

    public async Task<BigInteger> GetMintedLastDayAsync(string chain, string owner, long excludeId, CancellationToken ct)
    {
        await using NpgsqlConnection conn = await _data.OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand("""
            SELECT CAST(COALESCE(SUM(d.amount), 0) AS TEXT)
            FROM bridge_deposits d
            JOIN bridge_watch_addresses w ON w.chain = d.chain AND w.address = d.to_address
            WHERE d.chain = @chain AND w.owner = @owner AND d.id <> @id
              AND d.status IN ('minting', 'minted') AND d.updated_at > now() - interval '1 day'
            """, conn);
        cmd.Parameters.AddWithValue("chain", chain);
        cmd.Parameters.AddWithValue("owner", owner);
        cmd.Parameters.AddWithValue("id", excludeId);
        return BigInteger.Parse((string)(await cmd.ExecuteScalarAsync(ct))!, CultureInfo.InvariantCulture);
    }

    public async Task<List<DepositRow>> ListForOwnerAsync(string chain, string owner, int limit, CancellationToken ct)
    {
        await using NpgsqlConnection conn = await _data.OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand($"""
            SELECT {DepositColumns}
            FROM bridge_deposits d
            JOIN bridge_watch_addresses w ON w.chain = d.chain AND w.address = d.to_address
            WHERE d.chain = @chain AND w.owner = @owner
            ORDER BY d.id DESC LIMIT @limit
            """, conn);
        cmd.Parameters.AddWithValue("chain", chain);
        cmd.Parameters.AddWithValue("owner", owner);
        cmd.Parameters.AddWithValue("limit", limit);
        return await ReadRows(cmd, ct);
    }

    private static async Task<List<DepositRow>> ReadRows(NpgsqlCommand cmd, CancellationToken ct)
    {
        var rows = new List<DepositRow>();
        await using NpgsqlDataReader r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct))
        {
            rows.Add(new DepositRow(
                r.GetInt64(0), r.GetString(1), r.GetString(2), r.GetInt32(3), r.GetInt64(4), r.GetString(5),
                r.GetString(6), r.GetString(7), BigInteger.Parse(r.GetString(8), CultureInfo.InvariantCulture),
                r.IsDBNull(9) ? null : r.GetString(9), r.GetString(10),
                r.IsDBNull(11) ? null : r.GetString(11), r.IsDBNull(12) ? null : r.GetString(12)));
        }
        return rows;
    }

    public async Task<long> InsertWithdrawalAsync(string chain, string owner, string evmRecipient, string asset, decimal amount, string burnTxId, CancellationToken ct)
    {
        await using NpgsqlConnection conn = await _data.OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand("""
            INSERT INTO bridge_withdrawals (chain, owner, evm_recipient, asset, amount, burn_tx_id, status)
            VALUES (@chain, @owner, @to, @asset, @amount, @tx, 'pending_review')
            ON CONFLICT (burn_tx_id) DO UPDATE SET updated_at = bridge_withdrawals.updated_at
            RETURNING id
            """, conn);
        cmd.Parameters.AddWithValue("chain", chain);
        cmd.Parameters.AddWithValue("owner", owner);
        cmd.Parameters.AddWithValue("to", evmRecipient);
        cmd.Parameters.AddWithValue("asset", asset);
        cmd.Parameters.AddWithValue("amount", amount);
        cmd.Parameters.AddWithValue("tx", burnTxId);
        return (long)(await cmd.ExecuteScalarAsync(ct))!;
    }

    public async Task<List<WithdrawalRow>> ListWithdrawalsForOwnerAsync(string chain, string owner, int limit, CancellationToken ct)
    {
        await using NpgsqlConnection conn = await _data.OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand("""
            SELECT id, chain, owner, evm_recipient, asset, amount, burn_tx_id, status, payout_tx_hash, reason, created_at
            FROM bridge_withdrawals
            WHERE chain = @chain AND owner = @owner
            ORDER BY id DESC LIMIT @limit
            """, conn);
        cmd.Parameters.AddWithValue("chain", chain);
        cmd.Parameters.AddWithValue("owner", owner);
        cmd.Parameters.AddWithValue("limit", limit);
        var list = new List<WithdrawalRow>();
        await using NpgsqlDataReader r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct))
        {
            list.Add(new WithdrawalRow(
                r.GetInt64(0), r.GetString(1), r.GetString(2), r.GetString(3), r.GetString(4), r.GetDecimal(5),
                r.GetString(6), r.GetString(7), r.IsDBNull(8) ? null : r.GetString(8),
                r.IsDBNull(9) ? null : r.GetString(9), r.GetFieldValue<DateTimeOffset>(10)));
        }
        return list;
    }

    public async Task<decimal> GetWithdrawnLastDayAsync(string chain, string owner, CancellationToken ct)
    {
        await using NpgsqlConnection conn = await _data.OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand("""
            SELECT COALESCE(SUM(amount), 0)
            FROM bridge_withdrawals
            WHERE chain = @chain AND owner = @owner
              AND status IN ('pending_review', 'approved', 'sent')
              AND created_at > now() - interval '1 day'
            """, conn);
        cmd.Parameters.AddWithValue("chain", chain);
        cmd.Parameters.AddWithValue("owner", owner);
        object? v = await cmd.ExecuteScalarAsync(ct);
        return v is null or DBNull ? 0m : Convert.ToDecimal(v, CultureInfo.InvariantCulture);
    }

    public async Task<decimal> GetNetBridgedBalanceAsync(string chain, string owner, int tokenDecimals, CancellationToken ct)
    {
        await using NpgsqlConnection conn = await _data.OpenConnectionAsync(ct);
        await using var depCmd = new NpgsqlCommand("""
            SELECT CAST(COALESCE(SUM(d.amount), 0) AS TEXT)
            FROM bridge_deposits d
            JOIN bridge_watch_addresses w ON w.chain = d.chain AND w.address = d.to_address
            WHERE d.chain = @chain AND w.owner = @owner AND d.status = 'minted'
            """, conn);
        depCmd.Parameters.AddWithValue("chain", chain);
        depCmd.Parameters.AddWithValue("owner", owner);
        BigInteger depRaw = BigInteger.Parse((string)(await depCmd.ExecuteScalarAsync(ct))!, CultureInfo.InvariantCulture);

        decimal depDec = 0m;
        if (depRaw > 0)
        {
            string digits = depRaw.ToString(CultureInfo.InvariantCulture).PadLeft(tokenDecimals + 1, '0');
            string whole = digits[..^tokenDecimals];
            string frac = tokenDecimals == 0 ? "" : digits[^tokenDecimals..].TrimEnd('0');
            if (frac.Length > 6) frac = frac[..6];
            depDec = decimal.Parse(frac.Length == 0 ? whole : whole + "." + frac, CultureInfo.InvariantCulture);
        }

        await using var wdCmd = new NpgsqlCommand("""
            SELECT COALESCE(SUM(amount), 0)
            FROM bridge_withdrawals
            WHERE chain = @chain AND owner = @owner
              AND status IN ('pending_review', 'approved', 'sent')
            """, conn);
        wdCmd.Parameters.AddWithValue("chain", chain);
        wdCmd.Parameters.AddWithValue("owner", owner);
        object? wv = await wdCmd.ExecuteScalarAsync(ct);
        decimal wdDec = wv is null or DBNull ? 0m : Convert.ToDecimal(wv, CultureInfo.InvariantCulture);
        return Math.Max(0m, depDec - wdDec);
    }

    public ValueTask DisposeAsync() => _data.DisposeAsync();
}
