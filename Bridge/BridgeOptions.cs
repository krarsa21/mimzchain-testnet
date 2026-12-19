using System.Globalization;

namespace MimzChainWeb.Bridge;

/// <summary>
/// Settings for the BNB testnet bridge (deposit watcher and minting).
/// Read from environment. Disabled unless MIMZ_BRIDGE_ENABLED=1.
/// When enabled, every value is required and invalid values stop startup (fail closed).
/// </summary>
public sealed class BridgeOptions
{
    public const string ChainKey = "bnb-testnet";

    /// <summary>The mimzChain asset that represents USDT held by the bridge (18 decimals, like the source token).</summary>
    public const string MintedAsset = "MUSDT";

    public required string RpcUrl { get; init; }
    public required string TokenContract { get; init; }
    public required long ChainId { get; init; }
    public required int Confirmations { get; init; }
    public required long StartBlock { get; init; }
    public required string ConnectionString { get; init; }

    /// <summary>Decimals of the source token (BSC testnet USDT has 18). Verified against the contract at startup.</summary>
    public int TokenDecimals { get; init; } = 18;

    // Minting limits, in whole MUSDT. Deposits above a limit are not lost: they are held for manual review.
    public decimal MaxPerDeposit { get; init; } = 1_000m;
    public decimal MaxPerOwnerPerDay { get; init; } = 5_000m;
    public decimal MaxOutstanding { get; init; } = 100_000m;
    public decimal MaxPerWithdrawal { get; init; } = 500m;
    public decimal MaxWithdrawPerOwnerPerDay { get; init; } = 2_000m;

    /// <summary>Deposit address generator (one secret seed). Null only in tests that do not create addresses.</summary>
    public EvmHd? Hd { get; init; }

    public static BridgeOptions? FromEnvironment()
    {
        if (Environment.GetEnvironmentVariable("MIMZ_BRIDGE_ENABLED") != "1")
            return null;

        string token = Required("MIMZ_BRIDGE_BNB_TOKEN").ToLowerInvariant();
        if (!IsHexAddress(token))
            throw new InvalidOperationException("MIMZ_BRIDGE_BNB_TOKEN must be a 0x address with 40 hex digits.");

        long chainId = RequiredNumber("MIMZ_BRIDGE_BNB_CHAIN_ID", 1, long.MaxValue);
        int confirmations = (int)RequiredNumber("MIMZ_BRIDGE_BNB_CONFIRMATIONS", 1, 10_000);
        long startBlock = RequiredNumber("MIMZ_BRIDGE_BNB_START_BLOCK", 0, long.MaxValue);
        int decimals = (int)OptionalNumber("MIMZ_BRIDGE_TOKEN_DECIMALS", 18, 0, 18);

        return new BridgeOptions
        {
            RpcUrl = Required("MIMZ_BRIDGE_BNB_RPC"),
            TokenContract = token,
            ChainId = chainId,
            Confirmations = confirmations,
            StartBlock = startBlock,
            ConnectionString = Required("MIMZ_PG_CONNECTION"),
            TokenDecimals = decimals,
            MaxPerDeposit = OptionalAmount("MIMZ_BRIDGE_MAX_PER_DEPOSIT", 1_000m),
            MaxPerOwnerPerDay = OptionalAmount("MIMZ_BRIDGE_MAX_PER_OWNER_PER_DAY", 5_000m),
            MaxOutstanding = OptionalAmount("MIMZ_BRIDGE_MAX_OUTSTANDING", 100_000m),
            MaxPerWithdrawal = OptionalAmount("MIMZ_BRIDGE_MAX_PER_WITHDRAWAL", 500m),
            MaxWithdrawPerOwnerPerDay = OptionalAmount("MIMZ_BRIDGE_MAX_WITHDRAW_PER_OWNER_PER_DAY", 2_000m),
            Hd = LoadSeed(),
        };
    }

    /// <summary>
    /// The one secret every deposit address derives from. Give exactly one of MIMZ_BRIDGE_MNEMONIC (12 or 24 words,
    /// recoverable in any standard wallet) or MIMZ_BRIDGE_SEED_HEX (32 to 64 random bytes as hex).
    /// LOSING IT MEANS LOSING ACCESS TO THE FUNDS SITTING IN THE DEPOSIT ADDRESSES: back it up offline.
    /// </summary>
    private static EvmHd LoadSeed()
    {
        string? mnemonic = Environment.GetEnvironmentVariable("MIMZ_BRIDGE_MNEMONIC");
        string? hex = Environment.GetEnvironmentVariable("MIMZ_BRIDGE_SEED_HEX");
        bool hasMnemonic = !string.IsNullOrWhiteSpace(mnemonic), hasHex = !string.IsNullOrWhiteSpace(hex);
        if (hasMnemonic == hasHex)
            throw new InvalidOperationException("Set exactly one of MIMZ_BRIDGE_MNEMONIC or MIMZ_BRIDGE_SEED_HEX when MIMZ_BRIDGE_ENABLED=1.");
        try
        {
            return hasMnemonic ? EvmHd.FromMnemonic(mnemonic!) : new EvmHd(Convert.FromHexString(hex!.Trim()));
        }
        catch (Exception ex) when (ex is ArgumentException or FormatException)
        {
            throw new InvalidOperationException("The bridge seed is invalid: " + ex.Message);
        }
    }

    private static long OptionalNumber(string name, long fallback, long min, long max)
    {
        string? raw = Environment.GetEnvironmentVariable(name);
        if (string.IsNullOrWhiteSpace(raw)) return fallback;
        if (!long.TryParse(raw.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out long value) || value < min || value > max)
            throw new InvalidOperationException($"{name} must be an integer between {min} and {max}.");
        return value;
    }

    private static decimal OptionalAmount(string name, decimal fallback)
    {
        string? raw = Environment.GetEnvironmentVariable(name);
        if (string.IsNullOrWhiteSpace(raw)) return fallback;
        if (!decimal.TryParse(raw.Trim(), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out decimal value) || value <= 0 || value > 1_000_000_000m)
            throw new InvalidOperationException($"{name} must be a positive number up to 1,000,000,000.");
        return value;
    }

    public static bool IsHexAddress(string value) =>
        value.Length == 42 && value.StartsWith("0x", StringComparison.Ordinal) && value.Skip(2).All(Uri.IsHexDigit);

    private static string Required(string name)
    {
        string? value = Environment.GetEnvironmentVariable(name);
        if (string.IsNullOrWhiteSpace(value))
            throw new InvalidOperationException($"{name} is required when MIMZ_BRIDGE_ENABLED=1.");
        return value.Trim();
    }

    private static long RequiredNumber(string name, long min, long max)
    {
        string raw = Required(name);
        if (!long.TryParse(raw, NumberStyles.None, CultureInfo.InvariantCulture, out long value) || value < min || value > max)
            throw new InvalidOperationException($"{name} must be an integer between {min} and {max}.");
        return value;
    }
}
