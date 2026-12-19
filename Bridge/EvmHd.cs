using System.Numerics;
using System.Security.Cryptography;
using System.Text;

namespace MimzChainWeb.Bridge;

/// <summary>One derived EVM account. The private key never leaves this process.</summary>
public sealed class EvmKey(byte[] privateKey, string address)
{
    public byte[] PrivateKey { get; } = privateKey;
    /// <summary>Lowercase 0x address (40 hex digits).</summary>
    public string Address { get; } = address;
}

/// <summary>
/// Deterministic EVM accounts from ONE secret seed: BIP32 at m/44'/60'/0'/0/{index}, the same path MetaMask and
/// most wallets use, so the whole set can be recovered from the seed (or its BIP39 mnemonic) alone.
/// Only address derivation lives here. Verified against the Hardhat test vector and an independent Python
/// implementation (see Bridge.Tests). Not constant-time: do not expose it to untrusted callers.
/// </summary>
public sealed class EvmHd
{
    private readonly byte[] _masterKey;
    private readonly byte[] _masterChain;

    public EvmHd(byte[] seed)
    {
        if (seed is null || seed.Length < 16 || seed.Length > 64)
            throw new ArgumentException("Seed must be 16 to 64 bytes.");
        byte[] i = HMACSHA512.HashData(Encoding.ASCII.GetBytes("Bitcoin seed"), seed);
        _masterKey = i[..32];
        _masterChain = i[32..];
        if (!Secp256k1.IsValidScalar(new BigInteger(_masterKey, isUnsigned: true, isBigEndian: true)))
            throw new ArgumentException("Seed produces an invalid master key. Use a different seed.");
    }

    /// <summary>BIP39: mnemonic words to the 64-byte seed (PBKDF2-HMAC-SHA512, 2048 rounds). No wordlist check.</summary>
    public static EvmHd FromMnemonic(string mnemonic, string passphrase = "")
    {
        string phrase = string.Join(' ', mnemonic.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)).Normalize(NormalizationForm.FormKD);
        if (phrase.Split(' ').Length is not (12 or 15 or 18 or 21 or 24))
            throw new ArgumentException("A mnemonic has 12, 15, 18, 21 or 24 words.");
        byte[] seed = Rfc2898DeriveBytes.Pbkdf2(Encoding.UTF8.GetBytes(phrase),
            Encoding.UTF8.GetBytes(("mnemonic" + passphrase).Normalize(NormalizationForm.FormKD)), 2048, HashAlgorithmName.SHA512, 64);
        return new EvmHd(seed);
    }

    /// <summary>Account at m/44'/60'/0'/0/index.</summary>
    public EvmKey Derive(uint index)
    {
        if (index >= 0x80000000u) throw new ArgumentOutOfRangeException(nameof(index));
        byte[] k = _masterKey, c = _masterChain;
        foreach (uint step in new[] { 44u | 0x80000000u, 60u | 0x80000000u, 0u | 0x80000000u, 0u, index })
            (k, c) = ChildKey(k, c, step);

        byte[] pub = Secp256k1.PublicKeyUncompressed(new BigInteger(k, isUnsigned: true, isBigEndian: true));
        byte[] hash = Keccak.Hash256(pub.AsSpan(1).ToArray());           // drop the 0x04 prefix
        return new EvmKey(k, "0x" + Convert.ToHexString(hash.AsSpan(12)).ToLowerInvariant());
    }

    public string AddressOf(uint index) => Derive(index).Address;

    private static (byte[] key, byte[] chain) ChildKey(byte[] parentKey, byte[] parentChain, uint index)
    {
        var data = new byte[37];
        if ((index & 0x80000000u) != 0)
        {
            data[0] = 0;
            parentKey.CopyTo(data, 1);
        }
        else
        {
            Secp256k1.PublicKeyCompressed(new BigInteger(parentKey, isUnsigned: true, isBigEndian: true)).CopyTo(data, 0);
        }
        data[33] = (byte)(index >> 24); data[34] = (byte)(index >> 16); data[35] = (byte)(index >> 8); data[36] = (byte)index;

        byte[] i = HMACSHA512.HashData(parentChain, data);
        var il = new BigInteger(i.AsSpan(0, 32), isUnsigned: true, isBigEndian: true);
        var child = (il + new BigInteger(parentKey, isUnsigned: true, isBigEndian: true)) % Secp256k1.N;
        if (il >= Secp256k1.N || child.IsZero)
            throw new CryptographicException("BIP32: invalid child key for this index (astronomically rare); use the next index.");
        byte[] keyBytes = child.ToByteArray(isUnsigned: true, isBigEndian: true);
        var padded = new byte[32];
        keyBytes.CopyTo(padded, 32 - keyBytes.Length);
        return (padded, i[32..]);
    }

    /// <summary>EIP-55 mixed-case form, for showing an address to a human.</summary>
    public static string ToChecksumAddress(string address)
    {
        string a = address.StartsWith("0x", StringComparison.OrdinalIgnoreCase) ? address[2..].ToLowerInvariant() : address.ToLowerInvariant();
        string hash = Convert.ToHexString(Keccak.Hash256(Encoding.ASCII.GetBytes(a))).ToLowerInvariant();
        var sb = new StringBuilder("0x");
        for (int i = 0; i < a.Length; i++)
            sb.Append(char.IsLetter(a[i]) && hash[i] >= '8' ? char.ToUpperInvariant(a[i]) : a[i]);
        return sb.ToString();
    }
}

/// <summary>secp256k1 point arithmetic, just enough to turn a private scalar into a public key.</summary>
internal static class Secp256k1
{
    // p = 2^256 - 2^32 - 977, written as a formula so a typo in a long hex literal is impossible.
    public static readonly BigInteger P = BigInteger.Pow(2, 256) - BigInteger.Pow(2, 32) - 977;
    public static readonly BigInteger N = BigInteger.Parse("0FFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFEBAAEDCE6AF48A03BBFD25E8CD0364141", System.Globalization.NumberStyles.HexNumber);
    private static readonly BigInteger Gx = BigInteger.Parse("079BE667EF9DCBBAC55A06295CE870B07029BFCDB2DCE28D959F2815B16F81798", System.Globalization.NumberStyles.HexNumber);
    private static readonly BigInteger Gy = BigInteger.Parse("0483ADA7726A3C4655DA4FBFC0E1108A8FD17B448A68554199C47D08FFB10D4B8", System.Globalization.NumberStyles.HexNumber);

    public static bool IsValidScalar(BigInteger k) => k > 0 && k < N;

    private static BigInteger Mod(BigInteger a) { var r = a % P; return r < 0 ? r + P : r; }
    private static BigInteger Inv(BigInteger a) => BigInteger.ModPow(Mod(a), P - 2, P);

    // Points are affine (x, y); null is the point at infinity.
    private static (BigInteger x, BigInteger y)? Add((BigInteger x, BigInteger y)? a, (BigInteger x, BigInteger y)? b)
    {
        if (a is null) return b;
        if (b is null) return a;
        var (x1, y1) = a.Value; var (x2, y2) = b.Value;
        BigInteger lambda;
        if (x1 == x2)
        {
            if (Mod(y1 + y2) == 0) return null;
            lambda = Mod(3 * x1 * x1) * Inv(2 * y1) % P;
        }
        else
        {
            lambda = Mod(y2 - y1) * Inv(x2 - x1) % P;
        }
        var x3 = Mod(lambda * lambda - x1 - x2);
        return (x3, Mod(lambda * (x1 - x3) - y1));
    }

    private static (BigInteger x, BigInteger y) Multiply(BigInteger k)
    {
        if (!IsValidScalar(k)) throw new ArgumentOutOfRangeException(nameof(k));
        (BigInteger x, BigInteger y)? result = null, addend = (Gx, Gy);
        for (; k > 0; k >>= 1)
        {
            if (!k.IsEven) result = Add(result, addend);
            addend = Add(addend, addend);
        }
        return result!.Value;
    }

    private static byte[] Be32(BigInteger v)
    {
        byte[] b = v.ToByteArray(isUnsigned: true, isBigEndian: true);
        var padded = new byte[32];
        b.CopyTo(padded, 32 - b.Length);
        return padded;
    }

    public static byte[] PublicKeyUncompressed(BigInteger k)
    {
        var (x, y) = Multiply(k);
        var o = new byte[65]; o[0] = 4;
        Be32(x).CopyTo(o, 1); Be32(y).CopyTo(o, 33);
        return o;
    }

    public static byte[] PublicKeyCompressed(BigInteger k)
    {
        var (x, y) = Multiply(k);
        var o = new byte[33]; o[0] = (byte)(y.IsEven ? 2 : 3);
        Be32(x).CopyTo(o, 1);
        return o;
    }
}

/// <summary>Keccak-256 (the original Keccak padding that Ethereum uses, NOT NIST SHA3-256).</summary>
public static class Keccak
{
    private static readonly ulong[] RoundConstants =
    {
        0x0000000000000001, 0x0000000000008082, 0x800000000000808A, 0x8000000080008000, 0x000000000000808B, 0x0000000080000001,
        0x8000000080008081, 0x8000000000008009, 0x000000000000008A, 0x0000000000000088, 0x0000000080008009, 0x000000008000000A,
        0x000000008000808B, 0x800000000000008B, 0x8000000000008089, 0x8000000000008003, 0x8000000000008002, 0x8000000000000080,
        0x000000000000800A, 0x800000008000000A, 0x8000000080008081, 0x8000000000008080, 0x0000000080000001, 0x8000000080008008
    };
    private static readonly int[] Rotations = { 1, 3, 6, 10, 15, 21, 28, 36, 45, 55, 2, 14, 27, 41, 56, 8, 25, 43, 62, 18, 39, 61, 20, 44 };
    private static readonly int[] PiLane = { 10, 7, 11, 17, 18, 3, 5, 16, 8, 21, 24, 4, 15, 23, 19, 13, 12, 2, 20, 14, 22, 9, 6, 1 };

    public static byte[] Hash256(byte[] input)
    {
        const int rate = 136;
        var state = new ulong[25];
        int offset = 0;
        while (input.Length - offset >= rate)
        {
            Absorb(state, input.AsSpan(offset, rate));
            offset += rate;
        }
        var last = new byte[rate];
        input.AsSpan(offset).CopyTo(last);
        last[input.Length - offset] ^= 0x01;
        last[rate - 1] ^= 0x80;
        Absorb(state, last);

        var output = new byte[32];
        for (int i = 0; i < 32; i++) output[i] = (byte)(state[i / 8] >> (8 * (i % 8)));
        return output;
    }

    private static void Absorb(ulong[] state, ReadOnlySpan<byte> block)
    {
        for (int i = 0; i < block.Length / 8; i++)
            state[i] ^= BitConverter.ToUInt64(block.Slice(i * 8, 8));   // little-endian lanes on every .NET target we use
        Permute(state);
    }

    private static void Permute(ulong[] a)
    {
        var bc = new ulong[5];
        for (int round = 0; round < 24; round++)
        {
            for (int x = 0; x < 5; x++) bc[x] = a[x] ^ a[x + 5] ^ a[x + 10] ^ a[x + 15] ^ a[x + 20];
            for (int x = 0; x < 5; x++)
            {
                ulong t = bc[(x + 4) % 5] ^ ulong.RotateLeft(bc[(x + 1) % 5], 1);
                for (int y = 0; y < 25; y += 5) a[y + x] ^= t;
            }
            ulong cur = a[1];
            for (int i = 0; i < 24; i++)
            {
                int j = PiLane[i];
                ulong tmp = a[j];
                a[j] = ulong.RotateLeft(cur, Rotations[i]);
                cur = tmp;
            }
            for (int y = 0; y < 25; y += 5)
            {
                for (int x = 0; x < 5; x++) bc[x] = a[y + x];
                for (int x = 0; x < 5; x++) a[y + x] = bc[x] ^ (~bc[(x + 1) % 5] & bc[(x + 2) % 5]);
            }
            a[0] ^= RoundConstants[round];
        }
    }
}
