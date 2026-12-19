using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Numerics;
using System.Security.Cryptography;
using System.Text;

namespace MimzChainWeb
{
    public class MimzWallet
    {
        public string Address { get; }
        public string PublicKeyHex { get; }
        public string PrivateKeyHex { get; }
        public int AccountIndex { get; }

        private MimzWallet(string address, string publicKeyHex, string privateKeyHex, int accountIndex = 0)
        {
            Address = address;
            PublicKeyHex = publicKeyHex;
            PrivateKeyHex = privateKeyHex;
            AccountIndex = accountIndex;
        }

        public static MimzWallet CreateNew()
        {
            using ECDsa ecdsa = ECDsa.Create(ECCurve.NamedCurves.nistP256);
            string privHex = Convert.ToHexString(ecdsa.ExportECPrivateKey()).ToLowerInvariant();
            string pubHex = Convert.ToHexString(ecdsa.ExportSubjectPublicKeyInfo()).ToLowerInvariant();
            return new MimzWallet(DeriveAddress(pubHex), pubHex, privHex, 0);
        }

        public static MimzWallet FromPrivateKey(string privateKeyHex, int accountIndex = 0)
        {
            using ECDsa ecdsa = ECDsa.Create();
            ecdsa.ImportECPrivateKey(Convert.FromHexString(privateKeyHex.Trim()), out _);
            string pubHex = Convert.ToHexString(ecdsa.ExportSubjectPublicKeyInfo()).ToLowerInvariant();
            return new MimzWallet(DeriveAddress(pubHex), pubHex, privateKeyHex.Trim().ToLowerInvariant(), accountIndex);
        }

        public static string DeriveAddress(string publicKeyHex)
        {
            byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(publicKeyHex.Trim().ToLowerInvariant()));
            return "MIMZ" + Convert.ToHexString(hash)[..36].ToLowerInvariant();
        }

        public string SignPayload(string payload)
        {
            using ECDsa ecdsa = ECDsa.Create();
            ecdsa.ImportECPrivateKey(Convert.FromHexString(PrivateKeyHex), out _);
            byte[] sig = ecdsa.SignData(Encoding.UTF8.GetBytes(payload), HashAlgorithmName.SHA256);
            return Convert.ToHexString(sig).ToLowerInvariant();
        }

        public static bool VerifyPayload(string senderAddress, string publicKeyHex, string payload, string signatureHex)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(publicKeyHex) || string.IsNullOrWhiteSpace(signatureHex))
                    return false;
                if (!string.Equals(senderAddress, DeriveAddress(publicKeyHex), StringComparison.OrdinalIgnoreCase))
                    return false;

                using ECDsa ecdsa = ECDsa.Create();
                ecdsa.ImportSubjectPublicKeyInfo(Convert.FromHexString(publicKeyHex), out _);
                return ecdsa.VerifyData(Encoding.UTF8.GetBytes(payload), Convert.FromHexString(signatureHex), HashAlgorithmName.SHA256);
            }
            catch { return false; }
        }

        // =========================================================================
        // Hierarchical Deterministic (HD) Mnemonic Seed + Sub-Wallet Derivation
        // =========================================================================
        private static readonly string[] Words = (
            "able acid aged also area army atom aunt auto away axis baby back bail bake ball band bank bark base bath beam bean bear beat " +
            "beef bell belt bend best bike bill bind bird bite blue blur boat body bold bolt bomb bond bone book boom boot born boss both " +
            "bowl box boy brave bread brick bridge bright bring broad broke brown brush build bulb bulk bull burn burst busy buy buzz byte " +
            "cage cake call calm camp canal candy cane cape card care cargo cart case cash cast cave cell chain chair chalk charm chart chase " +
            "chat cheap check cheek cheer cheese chef cherry chest chief child chill chin chip choice choose chord chorus chosen chrome chunk " +
            "circle cite city civic claim clan clap clash clasp class clean clear clerk click cliff climb cling clip clock clone close cloth " +
            "cloud club clue cluster coach coast coat code coil coin cold collar collect color column combat combine come comfort comic common " +
            "comply confirm connect consider control convert cook cool copper copy coral core corn corner correct cost cotton couch count " +
            "country couple course court cover cow crack cradle craft cram crane crash crate crawl craze crazy cream credit creek creep crest " +
            "crew crib cricket crime crisp critic crop cross crowd crown crude cruel cruise crumble crunch crush crust crystal cube cuff " +
            "culture cup curb cure curl current curtain curve custom cute cycle dad daily dairy damage damp dance danger dare dark dash data"
        ).Split(' ', StringSplitOptions.RemoveEmptyEntries);

        // Only words from the generator list are accepted, so a mistyped or invented phrase is rejected
        // instead of silently deriving a different, empty wallet.
        private static readonly HashSet<string> WordSet = new(Words, StringComparer.Ordinal);

        public static string GenerateMnemonic12()
        {
            var chosen = new string[12];
            for (int i = 0; i < 12; i++)
                chosen[i] = Words[RandomNumberGenerator.GetInt32(Words.Length)];
            return string.Join(" ", chosen);
        }

        public static string NormalizeMnemonic(string mnemonic)
        {
            var parts = (mnemonic ?? "").Trim().ToLowerInvariant()
                .Split(new[] { ' ', '\t', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length < 12)
                throw new ArgumentException("Recovery phrase must contain at least 12 words.");
            foreach (var w in parts)
            {
                if (!WordSet.Contains(w))
                    throw new ArgumentException("Recovery phrase contains a word that is not in the wordlist.");
            }
            return string.Join(" ", parts);
        }

        public static MimzWallet DeriveSubWallet(string mnemonic, int accountIndex)
        {
            if (accountIndex < 0 || accountIndex > 1000)
                throw new ArgumentOutOfRangeException(nameof(accountIndex));

            string clean = NormalizeMnemonic(mnemonic);
            byte[] masterSeed = Rfc2898DeriveBytes.Pbkdf2(
                Encoding.UTF8.GetBytes(clean),
                Encoding.UTF8.GetBytes("mimzchain-hd-seed-v1"),
                2048,
                HashAlgorithmName.SHA512,
                64
            );

            using var hmac = new HMACSHA512(masterSeed);
            byte[] childBytes = hmac.ComputeHash(Encoding.UTF8.GetBytes($"m/44'/9440'/{accountIndex}'/0/0"));
            BigInteger dInt = (new BigInteger(childBytes[..32], isUnsigned: true, isBigEndian: true) % (P256N - 1)) + 1;
            var point = PublicPointFromScalar(dInt);

            var ecParams = new ECParameters
            {
                Curve = ECCurve.NamedCurves.nistP256,
                D = To32Bytes(dInt),
                Q = new ECPoint { X = To32Bytes(point.x), Y = To32Bytes(point.y) }
            };

            using ECDsa ecdsa = ECDsa.Create(ecParams);
            string privHex = Convert.ToHexString(ecdsa.ExportECPrivateKey()).ToLowerInvariant();
            string pubHex = Convert.ToHexString(ecdsa.ExportSubjectPublicKeyInfo()).ToLowerInvariant();
            return new MimzWallet(DeriveAddress(pubHex), pubHex, privHex, accountIndex);
        }

        private static readonly BigInteger P256P = BigInteger.Parse("0FFFFFFFF00000001000000000000000000000000FFFFFFFFFFFFFFFFFFFFFFFF", NumberStyles.HexNumber);
        private static readonly BigInteger P256A = P256P - 3;
        private static readonly BigInteger P256N = BigInteger.Parse("0FFFFFFFF00000000FFFFFFFFFFFFFFFFBCE6FAADA7179E84F3B9CAC2FC632551", NumberStyles.HexNumber);
        private static readonly BigInteger P256Gx = BigInteger.Parse("06B17D1F2E12C4247F8BCE6E563A440F277037D812DEB33A0F4A13945D898C296", NumberStyles.HexNumber);
        private static readonly BigInteger P256Gy = BigInteger.Parse("04FE342E2FE1A7F9B8EE7EB4A7C0F9E162BCE33576B315ECECBB6406837BF51F5", NumberStyles.HexNumber);

        private static BigInteger Mod(BigInteger v) { BigInteger r = v % P256P; return r < 0 ? r + P256P : r; }
        private static BigInteger ModInv(BigInteger v) => BigInteger.ModPow(Mod(v), P256P - 2, P256P);

        private static (BigInteger x, BigInteger y) PointDouble((BigInteger x, BigInteger y) p)
        {
            BigInteger s = Mod((3 * p.x * p.x + P256A) * ModInv(2 * p.y));
            BigInteger nx = Mod(s * s - 2 * p.x);
            BigInteger ny = Mod(s * (p.x - nx) - p.y);
            return (nx, ny);
        }

        private static (BigInteger x, BigInteger y)? PointAdd((BigInteger x, BigInteger y)? p1, (BigInteger x, BigInteger y)? p2)
        {
            if (p1 == null) return p2;
            if (p2 == null) return p1;
            var a = p1.Value; var b = p2.Value;
            if (a.x == b.x) return a.y == b.y ? PointDouble(a) : null;
            BigInteger s = Mod((b.y - a.y) * ModInv(b.x - a.x));
            BigInteger nx = Mod(s * s - a.x - b.x);
            BigInteger ny = Mod(s * (a.x - nx) - a.y);
            return (nx, ny);
        }

        // Computes d*G with the platform P-256 implementation (OpenSSL / CNG) instead of
        // the managed BigInteger loop, which is not constant-time.
        private static (BigInteger x, BigInteger y) PublicPointFromScalar(BigInteger d)
        {
            using ECDsa ecdsa = ECDsa.Create(new ECParameters
            {
                Curve = ECCurve.NamedCurves.nistP256,
                D = To32Bytes(d)
            });
            ECParameters p = ecdsa.ExportParameters(includePrivateParameters: false);
            return (new BigInteger(p.Q.X, isUnsigned: true, isBigEndian: true),
                    new BigInteger(p.Q.Y, isUnsigned: true, isBigEndian: true));
        }

        private static (BigInteger x, BigInteger y) MultiplyG(BigInteger k)
        {
            (BigInteger x, BigInteger y)? res = null;
            (BigInteger x, BigInteger y) addend = (P256Gx, P256Gy);
            while (k > 0)
            {
                if (!k.IsEven) res = PointAdd(res, addend);
                addend = PointDouble(addend);
                k >>= 1;
            }
            return res!.Value;
        }

        private static byte[] To32Bytes(BigInteger val)
        {
            byte[] raw = val.ToByteArray(isUnsigned: true, isBigEndian: true);
            if (raw.Length == 32) return raw;
            if (raw.Length > 32) return raw[^32..];
            byte[] padded = new byte[32];
            Array.Copy(raw, 0, padded, 32 - raw.Length, raw.Length);
            return padded;
        }
    }

    public class DemoWalletsDto
    {
        public string TreasuryPriv { get; set; } = "";
        public string AliceMnemonic { get; set; } = "";
        public string BobPriv { get; set; } = "";
        public string ValidatorPriv { get; set; } = "";
    }
}