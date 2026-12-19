using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using MimzChainWeb.Bridge;
using Npgsql;

namespace MimzChainWeb
{
    public static class GaloisField
    {
        public static readonly byte[] GPows = Enumerable.Range(0, 8).Select(i => Pow(2, i)).ToArray();

        public static byte Mul(byte a, byte b)
        {
            byte res = 0;
            for (int i = 0; i < 8; i++)
            {
                if ((b & 1) != 0) res ^= a;
                bool hi = (a & 0x80) != 0;
                a = (byte)(a << 1);
                if (hi) a ^= 0x1D;
                b >>= 1;
            }
            return res;
        }

        public static byte Pow(byte a, int exp)
        {
            byte res = 1;
            while (exp > 0) { if ((exp & 1) != 0) res = Mul(res, a); a = Mul(a, a); exp >>= 1; }
            return res;
        }

        public static byte Inv(byte a) => a == 0 ? throw new DivideByZeroException() : Pow(a, 254);
    }

    public static class CryptoHelper
    {
        public static string Sha256Hex(string input)
            => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(input))).ToLowerInvariant();

        public static string HmacSha256Hex(string key, string message)
        {
            using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(key));
            return Convert.ToHexString(hmac.ComputeHash(Encoding.UTF8.GetBytes(message))).ToLowerInvariant();
        }

        public static bool ConstantTimeEquals(string a, string b)
        {
            byte[] ba = Encoding.UTF8.GetBytes(a), bb = Encoding.UTF8.GetBytes(b);
            return ba.Length == bb.Length && CryptographicOperations.FixedTimeEquals(ba, bb);
        }
    }

    public class MimzTransaction
    {
        public string TxId { get; set; } = "";
        public string From { get; set; } = "";
        public string To { get; set; } = "";
        public string Asset { get; set; } = "MIMZ";
        public decimal Amount { get; set; }
        public string Action { get; set; } = "Transfer";
        public string Note { get; set; } = "";
        public long CreatedAt { get; set; }
        public string SenderPublicKey { get; set; } = "";
        public string Signature { get; set; } = "";

        public string CanonicalPayload() =>
            $"{TxId}|{From}|{To}|{Asset}|{Amount.ToString("F6", System.Globalization.CultureInfo.InvariantCulture)}|{Action}|{Note}|{CreatedAt}";

        public static MimzTransaction CreateSystemWithId(string txId, string sourceTag, string toAddress, decimal amount, string asset, string action, string note)
        {
            long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            return new MimzTransaction { TxId = txId, From = sourceTag, To = toAddress, Asset = asset, Amount = amount, Action = action, Note = note, CreatedAt = now };
        }

        public static MimzTransaction CreateSystem(string sourceTag, string toAddress, decimal amount, string asset, string action, string note)
        {
            long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            string id = CryptoHelper.Sha256Hex($"{sourceTag}->{toAddress}:{asset}:{amount}:{note}:{now}:{Guid.NewGuid()}")[..32];
            return new MimzTransaction { TxId = id, From = sourceTag, To = toAddress, Asset = asset, Amount = amount, Action = action, Note = note, CreatedAt = now };
        }

        public static MimzTransaction CreateSigned(MimzWallet sender, string toAddress, decimal amount, string asset, string action, string note)
        {
            long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            string id = CryptoHelper.Sha256Hex($"{sender.Address}->{toAddress}:{asset}:{amount}:{note}:{now}:{Guid.NewGuid()}")[..32];
            var tx = new MimzTransaction
            {
                TxId = id, From = sender.Address, To = toAddress, Asset = asset, Amount = amount,
                Action = action, Note = note, CreatedAt = now, SenderPublicKey = sender.PublicKeyHex
            };
            tx.Signature = sender.SignPayload(tx.CanonicalPayload());
            return tx;
        }
    }

    public class SlotDto
    {
        public int SlotId { get; set; }
        public string Data { get; set; } = "";
        public int HealCount { get; set; }
        public long Timestamp { get; set; }
        public string? ReplacedHash { get; set; }
        public string ChainProof { get; set; } = "GENESIS";
        public string Hash { get; set; } = "";
        public string NodeSig { get; set; } = "";
        public List<string> BftVotes { get; set; } = new();
    }

    public class SuperBlockDto
    {
        public int Index { get; set; }
        public long Timestamp { get; set; }
        public string Miner { get; set; } = "SYSTEM";
        public long Nonce { get; set; }
        public string PrevDataRoot { get; set; } = "";
        public string DataRoot { get; set; } = "";
        public string ParitySig { get; set; } = "";
        public string PHex { get; set; } = "";
        public string QHex { get; set; } = "";
        public int MaxLen { get; set; }
        public int[] SlotLengths { get; set; } = Array.Empty<int>();
        public string[] LastValidHashes { get; set; } = Array.Empty<string>();
        public List<SlotDto> Slots { get; set; } = new();
    }

    public class PoolsStateDto
    {
        public int SchemaVersion { get; set; } = 5;
        public string VaultPriv { get; set; } = "";
        public string EscrowPriv { get; set; } = "";
        public Dictionary<string, LiquidityPool> Pools { get; set; } = new();
        public Dictionary<string, TokenInfo> Tokens { get; set; } = new();
        public List<LimitOrder> LimitOrders { get; set; } = new();
    }

    public class NodeSlot
    {
        private string _data;
        private readonly bool _initialized;
        private bool _isHealing;
        private readonly string _nodeKey;
        private readonly Action<int>? _onBreak;

        public int SlotId { get; private set; }
        public int HealCount { get; private set; }
        public long Timestamp { get; private set; }
        public string? ReplacedHash { get; private set; }
        public string ChainProof { get; private set; }
        public string Hash { get; private set; }
        public string NodeSig { get; private set; }
        public List<string> BftVotes { get; set; } = new();

        public NodeSlot(int slotId, string data, string nodeKey, int healCount = 0,
                        string? replacedHash = null, string chainProof = "GENESIS", Action<int>? onBreak = null)
        {
            SlotId = slotId; _data = data; _nodeKey = nodeKey; HealCount = healCount;
            Timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            ReplacedHash = replacedHash; ChainProof = chainProof; _onBreak = onBreak;
            Hash = CalculateHash();
            NodeSig = CryptoHelper.HmacSha256Hex(nodeKey, Hash);
            _initialized = true;
        }

        private NodeSlot(SlotDto dto, string nodeKey, Action<int>? onBreak)
        {
            SlotId = dto.SlotId; _data = dto.Data; _nodeKey = nodeKey; HealCount = dto.HealCount;
            Timestamp = dto.Timestamp; ReplacedHash = dto.ReplacedHash; ChainProof = dto.ChainProof;
            Hash = dto.Hash; NodeSig = dto.NodeSig; BftVotes = dto.BftVotes ?? new();
            _onBreak = onBreak; _initialized = true;
        }

        public static NodeSlot FromDto(SlotDto dto, string nodeKey, Action<int>? onBreak) => new(dto, nodeKey, onBreak);

        public string Data
        {
            get => _data;
            set
            {
                if (!_initialized || _isHealing) { _data = value; return; }
                string prev = _data;
                _data = value;
                if (!IsValid(_nodeKey))
                {
                    _isHealing = true;
                    try { _onBreak?.Invoke(SlotId); }
                    catch { _data = prev; throw; }
                    finally { _isHealing = false; }
                }
            }
        }

        public string CalculateHash() => CryptoHelper.Sha256Hex(JsonSerializer.Serialize(new
        {
            SlotId, Data = _data, HealCount, Timestamp, ReplacedHash, ChainProof
        }));

        public bool IsValid(string nodeKey) =>
            Hash == CalculateHash() && CryptoHelper.ConstantTimeEquals(NodeSig, CryptoHelper.HmacSha256Hex(nodeKey, Hash));

        public SlotDto ToDto() => new()
        {
            SlotId = SlotId, Data = _data, HealCount = HealCount, Timestamp = Timestamp,
            ReplacedHash = ReplacedHash, ChainProof = ChainProof, Hash = Hash, NodeSig = NodeSig, BftVotes = BftVotes
        };
    }

    public class MimzSuperBlock
    {
        private readonly object _lock = new();
        private readonly string[] _nodeKeys;
        private readonly string _clusterKey;
        private readonly Action? _onHealedCallback;
        private readonly string[] _lastValidHashes = new string[8];
        private readonly int[] _slotLengths = new int[8];
        private readonly int _maxLen;
        private readonly byte[] _pBytes, _qBytes;

        public int Index { get; }
        public long Timestamp { get; }
        public string Miner { get; }
        public long Nonce { get; }
        public string PrevDataRoot { get; }
        public string DataRoot { get; }
        public string ParitySig { get; }
        public NodeSlot[] Slots { get; } = new NodeSlot[8];

        public MimzSuperBlock(int index, string prevDataRoot, MimzTransaction[] txs, string miner, long nonce,
                              string[] nodeKeys, string clusterKey, Action? onHealedCallback = null)
        {
            Index = index; Timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            Miner = miner; Nonce = nonce; PrevDataRoot = prevDataRoot;
            _nodeKeys = nodeKeys; _clusterKey = clusterKey; _onHealedCallback = onHealedCallback;

            string[] dataList = txs.Select(t => JsonSerializer.Serialize(t)).ToArray();
            for (int i = 0; i < 8; i++)
            {
                Slots[i] = new NodeSlot(i + 1, dataList[i], nodeKeys[i], onBreak: _ => Heal());
                _lastValidHashes[i] = Slots[i].Hash;
            }

            byte[][] byteArrays = dataList.Select(d => Encoding.UTF8.GetBytes(d)).ToArray();
            for (int i = 0; i < 8; i++) _slotLengths[i] = byteArrays[i].Length;
            _maxLen = _slotLengths.Max();

            (_pBytes, _qBytes) = ComputePQ(byteArrays);
            DataRoot = ComputeDataRoot();
            ParitySig = CryptoHelper.HmacSha256Hex(_clusterKey, DataRoot);
        }

        private MimzSuperBlock(SuperBlockDto dto, string[] nodeKeys, string clusterKey, Action? onHealedCallback)
        {
            Index = dto.Index; Timestamp = dto.Timestamp; Miner = dto.Miner; Nonce = dto.Nonce;
            PrevDataRoot = dto.PrevDataRoot; DataRoot = dto.DataRoot; ParitySig = dto.ParitySig;
            _pBytes = Convert.FromHexString(dto.PHex); _qBytes = Convert.FromHexString(dto.QHex);
            _maxLen = dto.MaxLen; _slotLengths = dto.SlotLengths; _lastValidHashes = dto.LastValidHashes;
            _nodeKeys = nodeKeys; _clusterKey = clusterKey; _onHealedCallback = onHealedCallback;
            for (int i = 0; i < 8; i++) Slots[i] = NodeSlot.FromDto(dto.Slots[i], nodeKeys[i], _ => Heal());
        }

        public static MimzSuperBlock FromDto(SuperBlockDto dto, string[] nodeKeys, string clusterKey, Action? onHealedCallback)
            => new(dto, nodeKeys, clusterKey, onHealedCallback);

        private (byte[], byte[]) ComputePQ(byte[][] byteArrays)
        {
            byte[][] padded = byteArrays.Select(b => { byte[] r = new byte[_maxLen]; Array.Copy(b, r, b.Length); return r; }).ToArray();
            byte[] p = new byte[_maxLen], q = new byte[_maxLen];
            for (int j = 0; j < _maxLen; j++)
            {
                byte pj = 0, qj = 0;
                for (int i = 0; i < 8; i++) { byte v = padded[i][j]; pj ^= v; qj ^= GaloisField.Mul(GaloisField.GPows[i], v); }
                p[j] = pj; q[j] = qj;
            }
            return (p, q);
        }

        public string ComputeDataRoot() => CryptoHelper.Sha256Hex(JsonSerializer.Serialize(new
        {
            Index, PrevDataRoot, Lengths = _slotLengths, P = Convert.ToHexString(_pBytes), Q = Convert.ToHexString(_qBytes)
        }));

        public bool IsSlotValid(int idx) => Slots[idx].IsValid(_nodeKeys[idx]);
        public int CountBrokenSlots() => Enumerable.Range(0, 8).Count(i => !Slots[i].IsValid(_nodeKeys[i]));

        public int Heal()
        {
            int healedCount = 0;
            lock (_lock)
            {
                if (!CryptoHelper.ConstantTimeEquals(ParitySig, CryptoHelper.HmacSha256Hex(_clusterKey, DataRoot)))
                    throw new UnauthorizedAccessException("Parity signature tampered.");
                if (DataRoot != ComputeDataRoot())
                    throw new UnauthorizedAccessException("DataRoot integrity compromised.");

                List<int> broken = new();
                for (int i = 0; i < 8; i++) if (!Slots[i].IsValid(_nodeKeys[i])) broken.Add(i);
                if (broken.Count == 0) return 0;
                if (broken.Count > 2) throw new InvalidOperationException($"Cannot recover {broken.Count} simultaneous faults (max 2).");

                List<int> healthy = Enumerable.Range(0, 8).Where(i => !broken.Contains(i)).ToList();
                if (healthy.Count < 5) throw new UnauthorizedAccessException("BFT Quorum failed (< 5 healthy nodes).");

                var paddedHealthy = healthy.ToDictionary(i => i, i =>
                {
                    byte[] raw = Encoding.UTF8.GetBytes(Slots[i].Data);
                    byte[] pad = new byte[_maxLen];
                    Array.Copy(raw, pad, Math.Min(raw.Length, _maxLen));
                    return pad;
                });

                var recovered = new Dictionary<int, string>();
                if (broken.Count == 1)
                {
                    int x = broken[0]; byte[] rec = new byte[_maxLen];
                    for (int j = 0; j < _maxLen; j++)
                    {
                        byte val = _pBytes[j];
                        foreach (int h in healthy) val ^= paddedHealthy[h][j];
                        rec[j] = val;
                    }
                    recovered[x] = Encoding.UTF8.GetString(rec, 0, _slotLengths[x]);
                }
                else
                {
                    int x = broken[0], y = broken[1];
                    byte gx = GaloisField.GPows[x], gy = GaloisField.GPows[y];
                    byte invDenom = GaloisField.Inv((byte)(gy ^ gx));
                    byte[] recX = new byte[_maxLen], recY = new byte[_maxLen];
                    for (int j = 0; j < _maxLen; j++)
                    {
                        byte pxy = _pBytes[j], qxy = _qBytes[j];
                        foreach (int h in healthy) { byte v = paddedHealthy[h][j]; pxy ^= v; qxy ^= GaloisField.Mul(GaloisField.GPows[h], v); }
                        byte dx = GaloisField.Mul(invDenom, (byte)(GaloisField.Mul(gy, pxy) ^ qxy));
                        recX[j] = dx; recY[j] = (byte)(pxy ^ dx);
                    }
                    recovered[x] = Encoding.UTF8.GetString(recX, 0, _slotLengths[x]);
                    recovered[y] = Encoding.UTF8.GetString(recY, 0, _slotLengths[y]);
                }

                foreach (int idx in broken)
                {
                    NodeSlot oldSlot = Slots[idx];
                    string lastHash = _lastValidHashes[idx];
                    string newChainProof = CryptoHelper.Sha256Hex(oldSlot.ChainProof + lastHash);
                    NodeSlot newSlot = new(idx + 1, recovered[idx], _nodeKeys[idx], oldSlot.HealCount + 1, lastHash, newChainProof, _ => Heal());
                    newSlot.BftVotes = healthy.Select(h => $"Node{h + 1}:{CryptoHelper.HmacSha256Hex(_nodeKeys[h], newSlot.Hash)[..10]}").ToList();
                    Slots[idx] = newSlot;
                    _lastValidHashes[idx] = newSlot.Hash;
                }
                healedCount = broken.Count;
            }
            if (healedCount > 0) _onHealedCallback?.Invoke();
            return healedCount;
        }

        public SuperBlockDto ToDto() => new()
        {
            Index = Index, Timestamp = Timestamp, Miner = Miner, Nonce = Nonce,
            PrevDataRoot = PrevDataRoot, DataRoot = DataRoot, ParitySig = ParitySig,
            PHex = Convert.ToHexString(_pBytes), QHex = Convert.ToHexString(_qBytes),
            MaxLen = _maxLen, SlotLengths = _slotLengths, LastValidHashes = _lastValidHashes,
            Slots = Slots.Select(s => s.ToDto()).ToList()
        };
    }

    public class MimzChain : IBridgeLedger
    {
        private readonly object _chainLock = new();
        private readonly string _ledgerPath, _poolsPath, _secretsPath, _passphrase, _clusterKey;
        private readonly string[] _nodeKeys;
        private MimzWallet _masterFounder = null!, _ammVault = null!, _limitEscrow = null!, _validator = null!;
        private SwapEngine _swapEngine = SwapEngine.CreateDefault();
        private readonly Dictionary<string, string> _knownLabels = new();
        private readonly HashSet<string> _usedTxIds = new(StringComparer.OrdinalIgnoreCase);
        public List<MimzSuperBlock> Chain { get; } = new();
        private PgStore? _pg;
        private bool _poolsDirty, _healedDirty, _loading;
        private int _persistedCount = -1;

        // Optional PostgreSQL backend. When set, it replaces the JSON ledger and pools files.
        public void UsePostgres(PgStore store) => _pg = store;

        public MimzChain(string ledgerPath, string poolsPath, string secretsPath, string passphrase, string[] nodeKeys, string clusterKey)
        {
            _ledgerPath = ledgerPath; _poolsPath = poolsPath; _secretsPath = secretsPath;
            _passphrase = passphrase; _nodeKeys = nodeKeys; _clusterKey = clusterKey;
        }

        public void LoadOrInitialize()
        {
            lock (_chainLock)
            {
                if (_pg != null)
                {
                    _pg.EnsureSchema();
                    if (_pg.BlockCount() == 0 && File.Exists(_ledgerPath) && File.Exists(_poolsPath))
                        ImportJsonIntoPostgresInternal();
                }
                bool hasLedger = _pg != null ? _pg.BlockCount() > 0 : File.Exists(_ledgerPath);
                bool hasPools = _pg != null ? _pg.HasPools() : File.Exists(_poolsPath);
                bool hasSecrets = File.Exists(_secretsPath);

                if (!hasLedger && !hasPools && !hasSecrets)
                {
                    SeedGenesisEconomyInternal();
                    return;
                }

                // Fail closed: a partial state is never silently replaced by a new economy.
                if (!(hasLedger && hasPools && hasSecrets))
                    throw new InvalidOperationException("Incomplete chain state. Restore the missing file(s); the server will not reseed over existing data.");

                var secrets = SecretStore.Load(_secretsPath, _passphrase);
                var pDto = JsonSerializer.Deserialize<PoolsStateDto>(_pg != null ? _pg.LoadPoolsJson() : File.ReadAllText(_poolsPath))
                           ?? throw new InvalidDataException("Pools file is empty.");
                if (pDto.SchemaVersion != 5)
                    throw new InvalidDataException("Unsupported pools schema version.");

                _masterFounder = MimzWallet.DeriveSubWallet(secrets.FounderSeed, 0);
                _validator = MimzWallet.FromPrivateKey(secrets.ValidatorPriv);
                _ammVault = MimzWallet.FromPrivateKey(secrets.VaultPriv);
                _limitEscrow = MimzWallet.FromPrivateKey(secrets.EscrowPriv);
                _swapEngine = new SwapEngine { Pools = pDto.Pools, Tokens = pDto.Tokens, LimitOrders = pDto.LimitOrders };
                RegisterLabels();
                LoadFromDiskInternal();
                BackfillTokenContracts();
                VerifyAndHealChainInternal();
                FlushPoolsIfDirty();
            }
        }

        private void SeedGenesisEconomyInternal()
        {
            if (File.Exists(_ledgerPath) || File.Exists(_poolsPath) || File.Exists(_secretsPath))
                throw new InvalidOperationException("Refusing to create genesis over existing chain state.");

            string founderSeed = MimzWallet.GenerateMnemonic12();
            _masterFounder = MimzWallet.DeriveSubWallet(founderSeed, 0);
            _validator = MimzWallet.CreateNew();
            _ammVault = MimzWallet.CreateNew();
            _limitEscrow = MimzWallet.CreateNew();
            _swapEngine = SwapEngine.CreateDefault();
            RegisterLabels();

            // Secrets go only into the encrypted file. Nothing is printed or written in clear text.
            SecretStore.Save(_secretsPath, _passphrase, new SecretsDto
            {
                FounderSeed = founderSeed,
                ValidatorPriv = _validator.PrivateKeyHex,
                VaultPriv = _ammVault.PrivateKeyHex,
                EscrowPriv = _limitEscrow.PrivateKeyHex
            });
            Console.WriteLine($"Genesis created. Master founder address: {_masterFounder.Address}");
            Console.WriteLine("Founder seed stored only in the encrypted secrets file. Run with --print-founder-seed once and back it up offline.");

            SavePoolsInternal();

            var txs = new MimzTransaction[8];
            txs[0] = MimzTransaction.CreateSystem("GENESIS", _masterFounder.Address, 1000000m, "MIMZ", "Genesis", "Master Founder Initial Allocation (1,000,000 MIMZ)");
            for (int i = 1; i < 8; i++)
                txs[i] = MimzTransaction.CreateSystem("SYSTEM", _validator.Address, 0m, "MIMZ", "Checkpoint", $"Genesis Slot {i + 1}");

            AddBlockInternal(txs, _masterFounder.Address, 0);
        }

        // Tokens created before contract addresses existed get the same deterministic MCT address that
        // creation would produce (symbol | creator | createdAt), so they can be looked up by contract.
        private void BackfillTokenContracts()
        {
            bool changed = false;
            foreach (var t in _swapEngine.Tokens.Values)
            {
                if (!string.IsNullOrEmpty(t.ContractAddress) || t.CreatedAt <= 0 || string.IsNullOrEmpty(t.CreatorAddress)) continue;
                t.ContractAddress = "MCT" + CryptoHelper.Sha256Hex($"{t.Symbol}|{t.CreatorAddress}|{t.CreatedAt}")[..36];
                changed = true;
            }
            if (changed) SavePoolsInternal();
        }

        private void RegisterLabels()
        {
            _knownLabels.Clear();
            _knownLabels[_masterFounder.Address] = "MasterFounder";
            _knownLabels[_validator.Address] = "ValidatorPool";
            _knownLabels[_ammVault.Address] = "AmmLiquidityVault";
            _knownLabels[_limitEscrow.Address] = "LimitOrderEscrow";
        }

        // Pools file holds public pool state only; private keys live in the encrypted secrets file.
        private void SavePoolsInternal()
        {
            // PostgreSQL mode: pools are stored in the same transaction as the block that follows them.
            if (_pg != null) { _poolsDirty = true; return; }
            FileIO.AtomicWrite(_poolsPath, BuildPoolsJson());
        }

        private string BuildPoolsJson() => JsonSerializer.Serialize(new PoolsStateDto
        {
            SchemaVersion = 5, VaultPriv = "", EscrowPriv = "",
            Pools = _swapEngine.Pools, Tokens = _swapEngine.Tokens, LimitOrders = _swapEngine.LimitOrders
        }, new JsonSerializerOptions { WriteIndented = true });

        private void FlushPoolsIfDirty()
        {
            if (_pg == null || !_poolsDirty) return;
            _pg.SavePools(BuildPoolsJson());
            _poolsDirty = false;
        }

        private MimzTransaction[] PadWithCheckpoints(params MimzTransaction[] realTxs)
        {
            var arr = new MimzTransaction[8];
            for (int i = 0; i < 8; i++)
                arr[i] = i < realTxs.Length ? realTxs[i] : MimzTransaction.CreateSystem("SYSTEM", _validator.Address, 0m, "MIMZ", "Checkpoint", $"Slot {i + 1}");
            return arr;
        }

        private Dictionary<string, Dictionary<string, decimal>> ComputeAllBalancesInternal()
        {
            var map = new Dictionary<string, Dictionary<string, decimal>>();
            foreach (var b in Chain)
            {
                for (int i = 0; i < 8; i++)
                {
                    if (!b.IsSlotValid(i)) continue;
                    var tx = JsonSerializer.Deserialize<MimzTransaction>(b.Slots[i].Data);
                    if (tx == null || tx.Amount <= 0) continue;
                    string asset = string.IsNullOrEmpty(tx.Asset) ? "MIMZ" : tx.Asset;
                    if (tx.From != "GENESIS" && tx.From != "TOKEN_MINT" && tx.From != "USDT_MINT" && tx.From != "POW_MINER" && tx.From != "MIMZ_ISSUE" && tx.From != "SYSTEM" && tx.From != "BRIDGE_MINT")
                    {
                        if (!map.ContainsKey(tx.From)) map[tx.From] = new();
                        map[tx.From].TryAdd(asset, 0m);
                        map[tx.From][asset] -= tx.Amount;
                    }
                    if (!map.ContainsKey(tx.To)) map[tx.To] = new();
                    map[tx.To].TryAdd(asset, 0m);
                    map[tx.To][asset] += tx.Amount;
                }
            }
            return map;
        }

        // Network fee: 0.0001 MIMZ on every operation, split 50/50 between the validator and the treasury.
        // The treasury is the Master Founder address (assumption, confirm before production).
        private const decimal NetworkFee = 0.0001m;
        private static readonly string BurnAddress = "MIMZ" + new string('0', 36);

        // Public addresses only (no keys) that a client needs to build its own network-fee transactions.
        public object GetFeeAddresses() => new { validator = _validator.Address, treasury = _masterFounder.Address, ammVault = _ammVault.Address, limitEscrow = _limitEscrow.Address, networkFee = NetworkFee };

        // Client-supplied transaction ids are stored on the ledger and rendered by the explorer, so their shape
        // is enforced: the wallet and the server both generate 16 lowercase hex characters, nothing else is accepted.
        private static readonly System.Text.RegularExpressions.Regex TxIdPattern =
            new("^(?:[0-9a-f]{16}|[0-9a-f]{32})$", System.Text.RegularExpressions.RegexOptions.CultureInvariant);

        private static void RequireWellFormed(SignedTxDto d)
        {
            if (!TxIdPattern.IsMatch(d.TxId ?? "")) throw new ArgumentException("Invalid transaction id.");
            if (d.Amount < 0 || d.Amount > 1_000_000_000_000m || decimal.Round(d.Amount, 6) != d.Amount)
                throw new ArgumentException("Amount must be between 0 and 1,000,000,000,000 with at most 6 decimal places.");
            if ((d.Action ?? "").Length > 40) throw new ArgumentException("Action is too long.");
            if ((d.Note ?? "").Length > 256) throw new ArgumentException("Note is too long.");
        }

        private static MimzTransaction SignedToTx(SignedTxDto d)
        {
            if (d == null) throw new ArgumentException("Missing transaction.");
            RequireWellFormed(d);
            return new MimzTransaction
            {
                TxId = d.TxId ?? "", From = d.From ?? "", To = d.To ?? "", Asset = d.Asset ?? "MIMZ",
                Amount = d.Amount, Action = d.Action ?? "", Note = d.Note ?? "", CreatedAt = d.CreatedAt,
                SenderPublicKey = d.SenderPublicKey ?? "", Signature = d.Signature ?? ""
            };
        }

        // Market swap signed in the browser: the user signs the payment to the AMM vault and the two fee transactions.
        // The server checks them, then pays the user from the vault, which only the server can sign for.
        public (bool ok, string error, int index, decimal amountOut) ExecuteClientSignedSwap(SignedTransferReq req, string fromAsset, string toAsset, decimal minAmountOut)
        {
            lock (_chainLock)
            {
                if (req?.Tx == null || req.Fees == null || req.Fees.Count != 2)
                    return (false, "A signed swap and its two fee transactions are required.", -1, 0m);

                MimzTransaction tx, f1, f2;
                try { tx = SignedToTx(req.Tx); f1 = SignedToTx(req.Fees[0]); f2 = SignedToTx(req.Fees[1]); }
                catch (ArgumentException ex) { return (false, ex.Message, -1, 0m); }

                if (fromAsset == toAsset) return (false, "Choose two different tokens.", -1, 0m);
                if (!_swapEngine.Tokens.ContainsKey(fromAsset)) return (false, $"Unknown token {fromAsset}.", -1, 0m);
                if (!_swapEngine.Tokens.ContainsKey(toAsset)) return (false, $"Unknown token {toAsset}.", -1, 0m);
                if (tx.Action != "Swap") return (false, "Invalid swap action.", -1, 0m);
                if (tx.To != _ammVault.Address) return (false, "Swap must pay the AMM vault.", -1, 0m);
                if (tx.Asset != fromAsset) return (false, "Swap asset does not match.", -1, 0m);
                if (minAmountOut < 0 || decimal.Round(minAmountOut, 6) != minAmountOut)
                    return (false, "Invalid minAmountOut precision.", -1, 0m);
                string expectedNote = $"{fromAsset}->{toAsset}|{minAmountOut.ToString("F6", System.Globalization.CultureInfo.InvariantCulture)}";
                if (tx.Note != expectedNote) return (false, "Swap route or slippage protection does not match signed note.", -1, 0m);
                if (tx.Amount <= 0) return (false, "Amount must be > 0.", -1, 0m);

                var (freshOk, freshErr) = ValidateFreshUniqueTxs(tx, f1, f2);
                if (!freshOk) return (false, freshErr, -1, 0m);

                foreach (var t in new[] { tx, f1, f2 })
                {
                    if (!MimzWallet.VerifyPayload(t.From, t.SenderPublicKey, t.CanonicalPayload(), t.Signature))
                        return (false, "Invalid signature.", -1, 0m);
                    if (!string.Equals(t.From, tx.From, StringComparison.Ordinal))
                        return (false, "All transactions must come from the same sender.", -1, 0m);
                }

                decimal half = NetworkFee / 2m;
                bool feesOk =
                    f1.Action == "Network Fee" && f2.Action == "Network Fee" &&
                    f1.To == _validator.Address && f2.To == _masterFounder.Address &&
                    f1.Asset == "MIMZ" && f2.Asset == "MIMZ" &&
                    f1.Amount == half && f2.Amount == half;
                if (!feesOk) return (false, "Network fee transactions are not valid.", -1, 0m);

                VerifyAndHealChainInternal();
                var map = ComputeAllBalancesInternal();
                decimal bal = map.TryGetValue(tx.From, out var assets) && assets.TryGetValue(fromAsset, out var v) ? v : 0m;
                if (bal < tx.Amount) return (false, $"Insufficient {fromAsset} ({bal:N4} available).", -1, 0m);
                decimal mimzBal = map.TryGetValue(tx.From, out var ma) && ma.TryGetValue("MIMZ", out var mv) ? mv : 0m;
                decimal mimzNeeded = NetworkFee + (fromAsset == "MIMZ" ? tx.Amount : 0m);
                if (mimzBal < mimzNeeded) return (false, $"Need {NetworkFee} MIMZ network fee (have {mimzBal:N4}).", -1, 0m);

                var q = _swapEngine.ExecuteSwap(fromAsset, toAsset, tx.Amount, minAmountOut);
                if (!q.Ok) return (false, q.Error, -1, 0m);

                var txOut = MimzTransaction.CreateSigned(_ammVault, tx.From, q.AmountOut, toAsset, "Swap", $"{fromAsset}->{toAsset}");
                var extraTxs = new List<MimzTransaction> { tx, txOut, f1, f2 };
                MatchLimitOrdersInternal(extraTxs);
                SavePoolsInternal();

                var block = AddBlockInternal(PadWithCheckpoints(extraTxs.Take(8).ToArray()), tx.From, 0);
                return (true, "", block.Index, q.AmountOut);
            }
        }

        private MimzTransaction[] NetworkFeeTxs(MimzWallet payer)
        {
            decimal half = NetworkFee / 2m;
            return new[]
            {
                MimzTransaction.CreateSigned(payer, _validator.Address, half, "MIMZ", "Network Fee", "Validator share (0.00005 MIMZ)"),
                MimzTransaction.CreateSigned(payer, _masterFounder.Address, half, "MIMZ", "Network Fee", "Treasury share (0.00005 MIMZ)")
            };
        }

        // Accepts a transfer signed in the browser. The server never sees the private key:
        // it checks each signature against the sender's public key, checks the fee transactions, then records the block.
        public (bool ok, string error, int index) CreateClientSignedTransfer(SignedTransferReq req)
        {
            lock (_chainLock)
            {
                if (req?.Tx == null || req.Fees == null || req.Fees.Count != 2)
                    return (false, "A signed transfer and its two fee transactions are required.", -1);

                MimzTransaction ToTx(SignedTxDto d)
                {
                    if (d == null) throw new ArgumentException("Missing transaction.");
                    RequireWellFormed(d);
                    return new MimzTransaction
                    {
                        TxId = d.TxId ?? "", From = d.From ?? "", To = d.To ?? "", Asset = d.Asset ?? "MIMZ",
                        Amount = d.Amount, Action = d.Action ?? "", Note = d.Note ?? "", CreatedAt = d.CreatedAt,
                        SenderPublicKey = d.SenderPublicKey ?? "", Signature = d.Signature ?? ""
                    };
                }

                MimzTransaction tx, f1, f2;
                try { tx = ToTx(req.Tx); f1 = ToTx(req.Fees[0]); f2 = ToTx(req.Fees[1]); }
                catch (ArgumentException ex) { return (false, ex.Message, -1); }

                if (tx.Action != "Transfer") return (false, "Invalid transfer action.", -1);
                if (!_swapEngine.Tokens.ContainsKey(tx.Asset)) return (false, $"Unknown token {tx.Asset}.", -1);
                if (tx.Amount <= 0) return (false, "Amount must be > 0.", -1);
                if (!Validation.IsAddress(tx.To)) return (false, "Invalid recipient MIMZ address.", -1);

                var (freshOk, freshErr) = ValidateFreshUniqueTxs(tx, f1, f2);
                if (!freshOk) return (false, freshErr, -1);

                foreach (var t in new[] { tx, f1, f2 })
                {
                    if (!MimzWallet.VerifyPayload(t.From, t.SenderPublicKey, t.CanonicalPayload(), t.Signature))
                        return (false, "Invalid signature.", -1);
                    if (!string.Equals(t.From, tx.From, StringComparison.Ordinal))
                        return (false, "All transactions must come from the same sender.", -1);
                }

                decimal half = NetworkFee / 2m;
                bool feesOk =
                    f1.Action == "Network Fee" && f2.Action == "Network Fee" &&
                    f1.To == _validator.Address && f2.To == _masterFounder.Address &&
                    f1.Asset == "MIMZ" && f2.Asset == "MIMZ" &&
                    f1.Amount == half && f2.Amount == half;
                if (!feesOk) return (false, "Network fee transactions are not valid.", -1);

                VerifyAndHealChainInternal();
                var map = ComputeAllBalancesInternal();
                decimal bal = map.TryGetValue(tx.From, out var assets) && assets.TryGetValue(tx.Asset, out var v) ? v : 0m;
                if (bal < tx.Amount) return (false, $"Insufficient {tx.Asset} balance ({bal:N4} available).", -1);
                decimal mimzBal = map.TryGetValue(tx.From, out var ma) && ma.TryGetValue("MIMZ", out var mv) ? mv : 0m;
                decimal mimzNeeded = NetworkFee + (tx.Asset == "MIMZ" ? tx.Amount : 0m);
                if (mimzBal < mimzNeeded) return (false, $"Need {NetworkFee} MIMZ network fee (have {mimzBal:N4}).", -1);

                var block = AddBlockInternal(PadWithCheckpoints(new[] { tx, f1, f2 }), tx.From, 0);
                return (true, "", block.Index);
            }
        }

        // Public grant: each wallet claims GrantAmount MIMZ once, for the first GrantMaxRecipients wallets.
        // Funded from the Master Founder wallet. Mining has been retired in favour of this grant.
        private const decimal GrantAmount = 0.5m;
        private const int GrantMaxRecipients = 50_000;

        // One pass over the ledger: how many grants were paid, and whether this address already received one.
        private (int count, bool claimed) ScanGrantsInternal(string claimantAddress)
        {
            int count = 0;
            bool claimed = false;
            string master = _masterFounder.Address;
            foreach (var b in Chain)
            {
                for (int i = 0; i < 8; i++)
                {
                    if (!b.IsSlotValid(i)) continue;
                    var tx = JsonSerializer.Deserialize<MimzTransaction>(b.Slots[i].Data);
                    if (tx == null || tx.Action != "Grant" || tx.From != master) continue;
                    count++;
                    if (tx.To == claimantAddress) claimed = true;
                }
            }
            return (count, claimed);
        }

        public object GrantStatus()
        {
            lock (_chainLock)
            {
                int granted = ScanGrantsInternal("").count;
                return new
                {
                    granted,
                    limit = GrantMaxRecipients,
                    amount = GrantAmount,
                    remaining = Math.Max(0, GrantMaxRecipients - granted)
                };
            }
        }

        // Grant claim signed in the browser: the wallet proves ownership of its address by signing a short-lived message.
        // The account index is part of the signed text. The grant belongs to the primary wallet (account 0) only;
        // the server cannot derive an address's index itself, so this is the signing wallet's own declaration.
        public static string GrantClaimPayload(string address, long createdAt, int accountIndex = 0) => $"GRANT|{address}|{createdAt}|{accountIndex}";

        public (bool ok, string error, int index) ClaimGrantSigned(string address, string publicKeyHex, long createdAt, string signature, int accountIndex)
        {
            lock (_chainLock)
            {
                if (accountIndex != 0) return (false, "The grant is only for the primary wallet, not for sub-wallets.", -1);
                if (!Validation.IsAddress(address)) return (false, "Invalid MIMZ address.", -1);
                if (Math.Abs(DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() - createdAt) > 5 * 60 * 1000)
                    return (false, "The signed claim has expired. Try again.", -1);
                if (!MimzWallet.VerifyPayload(address, publicKeyHex ?? "", GrantClaimPayload(address, createdAt, accountIndex), signature ?? ""))
                    return (false, "Invalid signature.", -1);

                VerifyAndHealChainInternal();
                string master = _masterFounder.Address;
                if (address == master) return (false, "The Master Founder wallet cannot claim the grant.", -1);

                var (count, claimed) = ScanGrantsInternal(address);
                if (claimed) return (false, "This wallet has already claimed the grant.", -1);
                if (count >= GrantMaxRecipients) return (false, $"The grant has ended ({GrantMaxRecipients:N0} wallets).", -1);

                var map = ComputeAllBalancesInternal();
                decimal treasury = map.TryGetValue(master, out var ma) && ma.TryGetValue("MIMZ", out var mv) ? mv : 0m;
                if (treasury < GrantAmount + NetworkFee) return (false, "The grant treasury does not have enough MIMZ.", -1);

                var tx = MimzTransaction.CreateSigned(_masterFounder, address, GrantAmount, "MIMZ", "Grant", "Public grant 0.5 MIMZ");
                var txs = new List<MimzTransaction> { tx };
                txs.AddRange(NetworkFeeTxs(_masterFounder));
                var block = AddBlockInternal(PadWithCheckpoints(txs.ToArray()), master, 0);
                return (true, "", block.Index);
            }
        }

        // Logo: optional data URL (PNG, JPEG or WebP), decoded size at most 64 KB.
        private const int MaxLogoBytes = 64 * 1024;

        private static (bool ok, string error) ValidateLogo(string? logoDataUrl)
        {
            if (string.IsNullOrEmpty(logoDataUrl)) return (true, "");
            var m = System.Text.RegularExpressions.Regex.Match(logoDataUrl, "^data:image/(png|jpeg|webp);base64,([A-Za-z0-9+/]+={0,2})$");
            if (!m.Success) return (false, "Logo must be a PNG, JPG or WebP image.");
            int decodedLength = m.Groups[2].Value.Length / 4 * 3 - (m.Groups[2].Value.EndsWith("==") ? 2 : m.Groups[2].Value.EndsWith("=") ? 1 : 0);
            if (decodedLength > MaxLogoBytes) return (false, "Logo is larger than 64 KB.");
            byte[] raw;
            try { raw = Convert.FromBase64String(m.Groups[2].Value); }
            catch { return (false, "Logo base64 data is invalid."); }
            if (raw.Length < 12) return (false, "Logo file is too small or corrupt.");
            string fmt = m.Groups[1].Value;
            bool magicOk = fmt switch
            {
                "png" => raw[0] == 0x89 && raw[1] == 0x50 && raw[2] == 0x4E && raw[3] == 0x47,
                "jpeg" => raw[0] == 0xFF && raw[1] == 0xD8 && raw[2] == 0xFF,
                "webp" => raw[0] == 0x52 && raw[1] == 0x49 && raw[2] == 0x46 && raw[3] == 0x46 &&
                          raw[8] == 0x57 && raw[9] == 0x45 && raw[10] == 0x42 && raw[11] == 0x50,
                _ => false
            };
            if (!magicOk) return (false, "Logo file header does not match its declared image type.");
            return (true, "");
        }

        // Looks up a sub-token by its contract address (MCT...). Read-only.
        public (bool ok, string error, object? token) GetTokenByContract(string contract)
        {
            lock (_chainLock)
            {
                contract = (contract ?? "").Trim();
                if (!System.Text.RegularExpressions.Regex.IsMatch(contract, "^MCT[0-9a-f]{36}$"))
                    return (false, "Invalid contract address (expected MCT followed by 36 hex characters).", null);
                var t = _swapEngine.Tokens.Values.FirstOrDefault(x => x.ContractAddress == contract);
                if (t == null) return (false, "No token with this contract address.", null);
                return (true, "", new { symbol = t.Symbol, name = t.Name, contract = t.ContractAddress, totalSupply = t.TotalSupply, usdPrice = _swapEngine.GetUsdPrice(t.Symbol) });
            }
        }

        // Only the issuer of a sub-token can mint more of it.
        // Only the issuer can burn its own sub-token. Burned tokens are sent to the burn address and removed from supply.

        // ---- Browser-signed trading: cancel, remove liquidity, limit orders, add liquidity ----
        public static string CancelPayload(string orderId, long createdAt) => $"CANCEL|{orderId}|{createdAt}";

        private static bool IsFreshSignature(long createdAt) => Math.Abs(DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() - createdAt) <= 5 * 60 * 1000;

        private static bool VerifySignedTx(MimzTransaction t) =>
            MimzWallet.VerifyPayload(t.From, t.SenderPublicKey, t.CanonicalPayload(), t.Signature);

        private (bool ok, string error) ValidateFreshUniqueTxs(params MimzTransaction[] txs)
        {
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var t in txs)
            {
                if (!IsFreshSignature(t.CreatedAt))
                    return (false, "Signed transaction has expired. Please try again.");
                if (!seen.Add(t.TxId) || _usedTxIds.Contains(t.TxId))
                    return (false, "Duplicate or replayed transaction id.");
            }
            return (true, "");
        }

        // Checks a pair of signed network-fee transactions and returns them.
        private (bool ok, string error, MimzTransaction f1, MimzTransaction f2) VerifyFeePair(SignedTxDto d1, SignedTxDto d2)
        {
            MimzTransaction f1, f2;
            try { f1 = SignedToTx(d1); f2 = SignedToTx(d2); }
            catch (ArgumentException ex) { return (false, ex.Message, null!, null!); }
            decimal half = NetworkFee / 2m;
            bool shape =
                f1.Action == "Network Fee" && f2.Action == "Network Fee" &&
                f1.To == _validator.Address && f2.To == _masterFounder.Address &&
                f1.Asset == "MIMZ" && f2.Asset == "MIMZ" &&
                f1.Amount == half && f2.Amount == half &&
                f1.From == f2.From;
            if (!shape) return (false, "Network fee transactions are not valid.", null!, null!);
            var (freshOk, freshErr) = ValidateFreshUniqueTxs(f1, f2);
            if (!freshOk) return (false, freshErr, null!, null!);
            if (!VerifySignedTx(f1) || !VerifySignedTx(f2)) return (false, "Invalid signature.", null!, null!);
            return (true, "", f1, f2);
        }

        public (bool ok, string error, int index) CancelLimitSigned(SignedCancelReq req)
        {
            lock (_chainLock)
            {
                if (req == null || string.IsNullOrEmpty(req.OrderId)) return (false, "Missing order id.", -1);
                if (!IsFreshSignature(req.CreatedAt)) return (false, "The signed request has expired. Try again.", -1);
                if (!MimzWallet.VerifyPayload(req.Address ?? "", req.SenderPublicKey ?? "", CancelPayload(req.OrderId, req.CreatedAt), req.Signature ?? ""))
                    return (false, "Invalid signature.", -1);

                var order = _swapEngine.LimitOrders.FirstOrDefault(o => o.OrderId == req.OrderId && o.OwnerAddress == req.Address && o.Status == "OPEN");
                if (order == null) return (false, "Open limit order not found.", -1);

                VerifyAndHealChainInternal();
                order.Status = "CANCELLED";
                SavePoolsInternal();

                var refTx = MimzTransaction.CreateSigned(_limitEscrow, order.OwnerAddress, order.AmountIn, order.FromAsset, "Cancel Limit", $"Refund {order.OrderId}");
                var block = AddBlockInternal(PadWithCheckpoints(refTx), order.OwnerAddress, 0);
                return (true, "", block.Index);
            }
        }

        public (bool ok, string error, int index) RemoveLiquiditySigned(SignedFeeRemoveReq req)
        {
            lock (_chainLock)
            {
                if (req == null || req.Fee1 == null || req.Fee2 == null) return (false, "Signed fee transactions are required.", -1);
                var fees = VerifyFeePair(req.Fee1, req.Fee2);
                if (!fees.ok) return (false, fees.error, -1);
                string user = fees.f1.From;

                if (!_swapEngine.Pools.TryGetValue(req.PairKey ?? "", out var pool)) return (false, "Pool not found.", -1);

                VerifyAndHealChainInternal();
                var map = ComputeAllBalancesInternal();
                decimal mimzBal = map.TryGetValue(user, out var um) && um.TryGetValue("MIMZ", out var mv) ? mv : 0m;
                if (mimzBal < NetworkFee) return (false, $"Need {NetworkFee} MIMZ network fee to withdraw (have {mimzBal:N4}).", -1);

                decimal outA, outB;
                try { (outA, outB) = pool.RemoveLiquidity(user, req.Pct); }
                catch (ArgumentException) { return (false, "Withdraw percentage must be between 0 and 100.", -1); }
                catch (InvalidOperationException) { return (false, "Cannot withdraw from this pool right now.", -1); }
                SavePoolsInternal();

                var tx1 = MimzTransaction.CreateSigned(_ammVault, user, outA, pool.AssetA, "Remove Liquidity", $"Withdraw {req.PairKey}");
                var tx2 = MimzTransaction.CreateSigned(_ammVault, user, outB, pool.AssetB, "Remove Liquidity", $"Withdraw {req.PairKey}");
                var txs = new[] { tx1, tx2, fees.f1, fees.f2 };
                var block = AddBlockInternal(PadWithCheckpoints(txs.ToArray()), user, 0);
                return (true, "", block.Index);
            }
        }

        public (bool ok, string error, int index) PlaceLimitSigned(SignedLimitReq req)
        {
            lock (_chainLock)
            {
                if (req?.Tx == null) return (false, "A signed escrow transaction is required.", -1);
                if (string.IsNullOrEmpty(req.OrderId) || req.OrderId.Length != 12 || !req.OrderId.All(c => Uri.IsHexDigit(c) && !char.IsUpper(c)))
                    return (false, "Invalid order id.", -1);
                if (req.TargetRate <= 0) return (false, "Invalid limit order parameters.", -1);
                if (req.ExpiresInHours < 1 || req.ExpiresInHours > 720) return (false, "Expiry must be between 1 and 720 hours.", -1);

                MimzTransaction tx;
                try { tx = SignedToTx(req.Tx); }
                catch (ArgumentException ex) { return (false, ex.Message, -1); }

                string fromAsset = tx.Asset, toAsset = req.ToAsset ?? "";
                if (fromAsset == toAsset) return (false, "Invalid limit order parameters.", -1);
                if (!_swapEngine.Tokens.ContainsKey(fromAsset) || !_swapEngine.Tokens.ContainsKey(toAsset)) return (false, "Unknown token.", -1);
                if (tx.Action != "Limit Order") return (false, "Invalid limit order action.", -1);
                if (tx.To != _limitEscrow.Address) return (false, "Limit orders must escrow to the limit account.", -1);
                if (tx.Amount < 0.001m) return (false, "Minimum limit order amount is 0.001.", -1);
                if (tx.Note != $"Escrow {req.OrderId}") return (false, "Escrow note does not match the order.", -1);
                var (freshOk, freshErr) = ValidateFreshUniqueTxs(tx);
                if (!freshOk) return (false, freshErr, -1);
                if (!VerifySignedTx(tx)) return (false, "Invalid signature.", -1);
                if (_swapEngine.LimitOrders.Any(o => o.OrderId == req.OrderId)) return (false, "Order id already used.", -1);
                if (_swapEngine.LimitOrders.Count(o => o.OwnerAddress == tx.From && o.Status == "OPEN") >= 25)
                    return (false, "Maximum of 25 open limit orders per address reached.", -1);
                var (feesOk, feesErr, feeTxs) = ReadSignedFeePair(tx.From, req.Fees);
                if (!feesOk) return (false, feesErr, -1);
                if (feeTxs.Any(f => f.TxId == tx.TxId)) return (false, "Duplicate transaction id.", -1);

                VerifyAndHealChainInternal();
                var map = ComputeAllBalancesInternal();
                decimal bal = map.TryGetValue(tx.From, out var ua) && ua.TryGetValue(fromAsset, out var v) ? v : 0m;
                if (bal < tx.Amount) return (false, $"Insufficient {fromAsset} ({bal:N4} available).", -1);
                decimal mimzBal = map.TryGetValue(tx.From, out var um) && um.TryGetValue("MIMZ", out var mv) ? mv : 0m;
                decimal mimzNeeded = NetworkFee + (fromAsset == "MIMZ" ? tx.Amount : 0m);
                if (mimzBal < mimzNeeded) return (false, $"Need {NetworkFee} MIMZ network fee (have {mimzBal:N4}).", -1);

                var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                decimal minOut = Math.Floor(tx.Amount * req.TargetRate * 100_000_000m) / 100_000_000m;
                var order = new LimitOrder
                {
                    OrderId = req.OrderId, OwnerAddress = tx.From, FromAsset = fromAsset, ToAsset = toAsset,
                    AmountIn = tx.Amount, TargetRate = req.TargetRate, Status = "OPEN", CreatedAt = now,
                    MinAmountOut = minOut, ExpiresAt = now + req.ExpiresInHours * 3_600_000L
                };
                _swapEngine.LimitOrders.Add(order);

                var txs = new List<MimzTransaction> { tx };
                txs.AddRange(feeTxs);
                MatchLimitOrdersInternal(txs);
                SavePoolsInternal();

                var block = AddBlockInternal(PadWithCheckpoints(txs.Take(8).ToArray()), tx.From, 0);
                return (true, "", block.Index);
            }
        }

        // The pool-side amount for a deposit, using the same rule for quotes and signed deposits.
        public (bool ok, string error, decimal amountB, bool existing) QuoteLiquidity(string assetA, string assetB, decimal amountA, decimal? amountBProvided)
        {
            lock (_chainLock)
            {
                if (assetA == assetB) return (false, "Select two different assets.", 0m, false);
                if (!_swapEngine.Tokens.ContainsKey(assetA) || !_swapEngine.Tokens.ContainsKey(assetB)) return (false, "Unknown token.", 0m, false);
                if (amountA <= 0) return (false, "Amount must be > 0.", 0m, false);

                string pairKey = SwapEngine.MakePairKey(assetA, assetB);
                if (_swapEngine.Pools.TryGetValue(pairKey, out var pool) && pool.ReserveA > 0 && pool.ReserveB > 0)
                {
                    bool aIsPoolA = pool.AssetA == assetA;
                    decimal rA = aIsPoolA ? pool.ReserveA : pool.ReserveB;
                    decimal rB = aIsPoolA ? pool.ReserveB : pool.ReserveA;
                    return (true, "", Math.Round(amountA * rB / rA, 6), true);
                }
                if (!amountBProvided.HasValue || amountBProvided.Value <= 0) return (false, "Enter both amounts for a new pool.", 0m, false);
                return (true, "", amountBProvided.Value, false);
            }
        }

        public (bool ok, string error, int index) AddLiquiditySigned(SignedLiqAddReq req)
        {
            lock (_chainLock)
            {
                if (req == null || req.Tx1 == null || req.Tx2 == null || req.Fee1 == null || req.Fee2 == null)
                    return (false, "Signed deposit and fee transactions are required.", -1);

                MimzTransaction t1, t2;
                try { t1 = SignedToTx(req.Tx1); t2 = SignedToTx(req.Tx2); }
                catch (ArgumentException ex) { return (false, ex.Message, -1); }

                var fees = VerifyFeePair(req.Fee1, req.Fee2);
                if (!fees.ok) return (false, fees.error, -1);
                string user = fees.f1.From;

                if (req.AssetA == req.AssetB) return (false, "Select two different assets.", -1);
                if (!_swapEngine.Tokens.ContainsKey(req.AssetA) || !_swapEngine.Tokens.ContainsKey(req.AssetB)) return (false, "Unknown token.", -1);
                if (req.AmountA <= 0 || req.AmountB <= 0) return (false, "Both amounts must be > 0.", -1);
                if (t1.Action != "Add Liquidity" || t2.Action != "Add Liquidity") return (false, "Invalid liquidity action.", -1);
                if (t1.To != _ammVault.Address || t2.To != _ammVault.Address) return (false, "Deposits must go to the AMM vault.", -1);
                if (t1.From != user || t2.From != user) return (false, "All transactions must come from the same sender.", -1);
                var (freshLiqOk, freshLiqErr) = ValidateFreshUniqueTxs(t1, t2);
                if (!freshLiqOk) return (false, freshLiqErr, -1);
                if (new[] { t1.TxId, t2.TxId, fees.f1.TxId, fees.f2.TxId }.Distinct(StringComparer.OrdinalIgnoreCase).Count() != 4)
                    return (false, "Duplicate transaction ids in request.", -1);
                if (!VerifySignedTx(t1) || !VerifySignedTx(t2)) return (false, "Invalid signature.", -1);
                if (t1.Asset != req.AssetA || t1.Amount != req.AmountA) return (false, "Deposit does not match the request.", -1);

                var quote = QuoteLiquidity(req.AssetA, req.AssetB, req.AmountA, req.AmountB);
                if (!quote.ok) return (false, quote.error, -1);
                if (t2.Asset != req.AssetB || t2.Amount != quote.amountB)
                    return (false, "The pool ratio changed. Refresh the amounts and try again.", -1);

                bool aFirst = string.CompareOrdinal(req.AssetA, req.AssetB) < 0;
                string tok1 = aFirst ? req.AssetA : req.AssetB;
                string tok2 = aFirst ? req.AssetB : req.AssetA;
                decimal amt1 = aFirst ? req.AmountA : quote.amountB;
                decimal amt2 = aFirst ? quote.amountB : req.AmountA;

                VerifyAndHealChainInternal();
                var map = ComputeAllBalancesInternal();
                decimal bal1 = map.TryGetValue(user, out var u1) && u1.TryGetValue(tok1, out var v1) ? v1 : 0m;
                decimal bal2 = map.TryGetValue(user, out var u2) && u2.TryGetValue(tok2, out var v2) ? v2 : 0m;
                if (bal1 < amt1) return (false, $"Insufficient {tok1} in your wallet ({bal1:N4} available).", -1);
                if (bal2 < amt2) return (false, $"Insufficient {tok2} in your wallet ({bal2:N4} available).", -1);
                decimal mimzBal = map.TryGetValue(user, out var um) && um.TryGetValue("MIMZ", out var mv) ? mv : 0m;
                decimal mimzNeeded = NetworkFee + (tok1 == "MIMZ" ? amt1 : 0m) + (tok2 == "MIMZ" ? amt2 : 0m);
                if (mimzBal < mimzNeeded) return (false, $"Need {NetworkFee} MIMZ network fee on top of the deposit (have {mimzBal:N4}).", -1);

                string pairKey = SwapEngine.MakePairKey(req.AssetA, req.AssetB);
                if (!_swapEngine.Pools.TryGetValue(pairKey, out var pool))
                {
                    pool = new LiquidityPool { Pair = pairKey, AssetA = tok1, AssetB = tok2 };
                    _swapEngine.Pools[pairKey] = pool;
                }
                pool.AddLiquidity(user, amt1, amt2);
                SavePoolsInternal();

                var block = AddBlockInternal(PadWithCheckpoints(new[] { t1, t2, fees.f1, fees.f2 }), user, 0);
                return (true, "", block.Index);
            }
        }

        public SwapQuote GetSwapQuote(string fromAsset, string toAsset, decimal amountIn)
        {
            lock (_chainLock) return _swapEngine.GetQuote(fromAsset, toAsset, amountIn);
        }

        private void MatchLimitOrdersInternal(List<MimzTransaction> blockTxs)
        {
            var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            foreach (var ord in _swapEngine.LimitOrders.Where(o => o.Status == "OPEN").ToList())
            {
                if (blockTxs.Count > 6) break;

                // Expired orders are closed and their escrowed input returned to the owner.
                if (ord.ExpiresAt > 0 && now >= ord.ExpiresAt)
                {
                    ord.Status = "EXPIRED";
                    blockTxs.Add(MimzTransaction.CreateSigned(_limitEscrow, ord.OwnerAddress, ord.AmountIn, ord.FromAsset, "Limit Expired", $"Refund {ord.OrderId}"));
                    continue;
                }

                var q = _swapEngine.GetQuote(ord.FromAsset, ord.ToAsset, ord.AmountIn);
                if (q.Ok && q.EffectiveRate >= ord.TargetRate)
                {
                    // Passing MinAmountOut makes the swap itself refuse any output below the target rate.
                    var exec = _swapEngine.ExecuteSwap(ord.FromAsset, ord.ToAsset, ord.AmountIn, ord.MinAmountOut);
                    if (exec.Ok)
                    {
                        ord.Status = "FILLED";
                        blockTxs.Add(MimzTransaction.CreateSigned(_limitEscrow, _ammVault.Address, ord.AmountIn, ord.FromAsset, "Limit Fill", $"Order {ord.OrderId}"));
                        blockTxs.Add(MimzTransaction.CreateSigned(_ammVault, ord.OwnerAddress, exec.AmountOut, ord.ToAsset, "Limit Fill", $"Filled {ord.OrderId}"));
                    }
                }
            }
        }

        // Master Founder issuance of MIMZ, capped at MimzTotalSupplyCap in total.
        // Authorization: the request is signed in the browser by the Master Founder wallet (the private key
        // never leaves the page). The server checks that the address is the master address and that the
        // signature verifies for it (see VerifyAdminSignature). No key is sent or stored.
        private const decimal MimzTotalSupplyCap = 100_000_000_000m;

        // ---- Browser-signed Master Founder actions: USDT mint, MIMZ issue (no private key sent) ----
        public static string AdminPayload(string action, string address, decimal amount, long createdAt) => $"ADMIN|{action}|{address}|{amount:F6}|{createdAt}";

        // SHA-256 (lowercase hex) of the trimmed note. It is part of the signed action name for ISSUE_MIMZ,
        // so the memo written to the ledger cannot be changed after the wallet signed the request.
        public static string NoteDigest(string? note) =>
            Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes((note ?? "").Trim()))).ToLowerInvariant();

        // Replay protection is keyed on the signed payload, not on the signature text: an ECDSA signature can be
        // re-encoded into another valid one for the same payload, so the payload is what must be single-use.
        // Requests signed before this process started are refused, so a restart cannot reopen the 5-minute window.
        private readonly Dictionary<string, long> _usedAdminPayloads = new();
        private static readonly long _adminSigNotBefore = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

        private bool VerifyAdminSignature(string action, string address, decimal amount, long createdAt, string publicKeyHex, string signature)
        {
            if (!IsFreshSignature(createdAt)) return false;
            if (createdAt < _adminSigNotBefore) return false;
            string payload = AdminPayload(action, address, amount, createdAt);
            if (!MimzWallet.VerifyPayload(address, publicKeyHex ?? "", payload, signature ?? "")) return false;

            long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            foreach (var old in _usedAdminPayloads.Where(kv => now - kv.Value > 10 * 60 * 1000).Select(kv => kv.Key).ToList())
                _usedAdminPayloads.Remove(old);
            return _usedAdminPayloads.TryAdd(payload, createdAt);
        }

        public (bool ok, string error, int index) MintUsdtSigned(string address, string publicKeyHex, long createdAt, string signature, decimal amount)
        {
            lock (_chainLock)
            {
                if (amount <= 0) return (false, "Amount must be > 0.", -1);
                if (address != _masterFounder.Address)
                    return (false, "Unauthorized: ONLY the Master Founder Wallet can mint USDT!", -1);
                if (!VerifyAdminSignature("MINT_USDT", address, amount, createdAt, publicKeyHex, signature))
                    return (false, "Invalid or expired signature.", -1);

                VerifyAndHealChainInternal();
                _swapEngine.Tokens["USDT"].TotalSupply += amount;
                SavePoolsInternal();

                var tx = MimzTransaction.CreateSystem("USDT_MINT", _masterFounder.Address, amount, "USDT", "Mint USDT", "Master Founder Pegged Issuance ($1.00/USDT)");
                var block = AddBlockInternal(PadWithCheckpoints(tx), _masterFounder.Address, 0);
                return (true, "", block.Index);
            }
        }

        // ───────────── bridge: MUSDT (USDT held by the bridge on BNB testnet) ─────────────
        public void EnableBridgeAsset()
        {
            lock (_chainLock)
            {
                if (_swapEngine.Tokens.TryGetValue(BridgeOptions.MintedAsset, out var existing))
                {
                    if (existing.CreatorAddress != "BRIDGE")
                        throw new InvalidOperationException($"The symbol {BridgeOptions.MintedAsset} is already used by a user token and cannot be the bridge asset.");
                    return;
                }
                _swapEngine.Tokens[BridgeOptions.MintedAsset] = new TokenInfo
                {
                    Symbol = BridgeOptions.MintedAsset,
                    Name = "Bridged USDT (BNB testnet)",
                    TotalSupply = 0m,
                    CreatorAddress = "BRIDGE",
                    CreatedAt = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
                };
                SavePoolsInternal();
                FlushPoolsIfDirty();
            }
        }

        public static string BridgeMintTxId(string depositKey) => CryptoHelper.Sha256Hex("bridge-mint|" + depositKey)[..16];

        private bool TxIdExistsInternal(string txId)
        {
            if (_usedTxIds.Contains(txId)) return true;
            foreach (var b in Chain)
                for (int i = 0; i < 8; i++)
                {
                    if (!b.IsSlotValid(i)) continue;
                    var tx = JsonSerializer.Deserialize<MimzTransaction>(b.Slots[i].Data);
                    if (tx != null && tx.TxId == txId) return true;
                }
            return false;
        }

        BridgeMintResult IBridgeLedger.Mint(string depositKey, string owner, decimal amount, string note, decimal maxOutstanding) =>
            MintBridgeDeposit(depositKey, owner, amount, note, maxOutstanding);

        public BridgeMintResult MintBridgeDeposit(string depositKey, string owner, decimal amount, string note, decimal maxOutstanding)
        {
            lock (_chainLock)
            {
                if (string.IsNullOrWhiteSpace(depositKey) || depositKey.Length > 200) return new(false, false, false, "Invalid deposit key.", "");
                if (!Validation.IsAddress(owner)) return new(false, false, false, "Invalid owner address.", "");
                if (amount <= 0) return new(false, false, false, "Amount must be > 0.", "");
                if (!_swapEngine.Tokens.TryGetValue(BridgeOptions.MintedAsset, out var token) || token.CreatorAddress != "BRIDGE")
                    return new(false, false, false, "The bridge asset is not enabled.", "");

                string id = BridgeMintTxId(depositKey);
                if (TxIdExistsInternal(id)) return new(true, true, false, "", id);

                if (token.TotalSupply + amount > maxOutstanding)
                    return new(false, false, true, "Outstanding supply limit reached.", "");

                token.TotalSupply += amount;
                try
                {
                    var tx = MimzTransaction.CreateSystemWithId(id, "BRIDGE_MINT", owner, amount, "USDT",
                        "Bridge Deposit", (note ?? "").Length > 200 ? note![..200] : note ?? "");
                    SavePoolsInternal();
                    AddBlockInternal(PadWithCheckpoints(tx), _validator.Address, 0);
                }
                catch
                {
                    token.TotalSupply -= amount;
                    SavePoolsInternal();
                    throw;
                }
                return new(true, false, false, "", id);
            }
        }

        public (bool ok, string error, int index) IssueMimzSignedByMaster(string address, string publicKeyHex, long createdAt, string signature, decimal amount, string note)
        {
            lock (_chainLock)
            {
                if (amount <= 0) return (false, "Amount must be > 0.", -1);
                if (address != _masterFounder.Address)
                    return (false, "Only the Master Founder wallet can issue MIMZ.", -1);
                if (!VerifyAdminSignature($"ISSUE_MIMZ:{NoteDigest(note)}", address, amount, createdAt, publicKeyHex, signature))
                    return (false, "Invalid or expired signature.", -1);

                VerifyAndHealChainInternal();
                var mimz = _swapEngine.Tokens["MIMZ"];
                if (mimz.TotalSupply + amount > MimzTotalSupplyCap)
                    return (false, $"Issuance would exceed the total supply cap of {MimzTotalSupplyCap:N0} MIMZ.", -1);

                mimz.TotalSupply += amount;
                SavePoolsInternal();

                string memo = string.IsNullOrWhiteSpace(note) ? "Master Founder issuance" : note.Trim();
                var issueTx = MimzTransaction.CreateSystem("MIMZ_ISSUE", _masterFounder.Address, amount, "MIMZ", "Issue", memo);
                var block = AddBlockInternal(PadWithCheckpoints(issueTx), _masterFounder.Address, 0);
                return (true, "", block.Index);
            }
        }

        // ---- Browser-signed sub-token actions: create, mint, burn. Fee transactions are signed in the browser and checked here. ----
        private (bool ok, string error, List<MimzTransaction> txs) ReadSignedFeePair(string address, List<SignedTxDto>? fees)
        {
            if (fees == null || fees.Count != 2) return (false, "Two signed network fee transactions are required.", new List<MimzTransaction>());
            var txs = new List<MimzTransaction>();
            try { foreach (var d in fees) txs.Add(SignedToTx(d)); }
            catch (ArgumentException ex) { return (false, ex.Message, new List<MimzTransaction>()); }
            var (freshOk, freshErr) = ValidateFreshUniqueTxs(txs.ToArray());
            if (!freshOk) return (false, freshErr, new List<MimzTransaction>());
            if (!txs.All(t => t.From == address && VerifySignedTx(t)))
                return (false, "Invalid fee signature.", new List<MimzTransaction>());

            decimal half = NetworkFee / 2m;
            bool feesOk =
                txs[0].Action == "Network Fee" && txs[1].Action == "Network Fee" &&
                txs[0].To == _validator.Address && txs[1].To == _masterFounder.Address &&
                txs[0].Asset == "MIMZ" && txs[1].Asset == "MIMZ" &&
                txs[0].Amount == half && txs[1].Amount == half;
            return feesOk ? (true, "", txs) : (false, "Network fee transactions are not valid.", new List<MimzTransaction>());
        }

        public (bool ok, string error, int index, string symbol) CreateTokenSigned(SignedTokenReq req)
        {
            var (logoOk, logoErr) = ValidateLogo(req.LogoDataUrl);
            if (!logoOk) return (false, logoErr, -1, "");

            lock (_chainLock)
            {
                string address = req.Address ?? "";
                string symbol = (req.Symbol ?? "").Trim().ToUpperInvariant();
                string name = string.IsNullOrWhiteSpace(req.Name) ? $"{symbol} Token" : req.Name.Trim();
                if (symbol.Length < 2 || symbol.Length > 8 || !symbol.All(c => (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9')))
                    return (false, "Symbol must be 2-8 ASCII letters/digits.", -1, "");
                if (name.Length > 32 || !name.All(c => char.IsAsciiLetterOrDigit(c) || c == ' ' || c == '-' || c == '.'))
                    return (false, "Token name: up to 32 ASCII letters, digits, spaces, '-' or '.'.", -1, "");
                if (symbol == "MIMZ" || symbol == "USDT" || symbol == "USD")
                    return (false, $"{symbol} is a reserved network token!", -1, "");
                if (_swapEngine.Tokens.ContainsKey(symbol))
                    return (false, $"Token {symbol} already exists.", -1, "");
                if (req.Amount <= 0) return (false, "Supply must be > 0.", -1, "");
                if (!Validation.IsAddress(address)) return (false, "Invalid MIMZ address.", -1, "");
                if (!VerifyAdminSignature($"CREATE_TOKEN:{symbol}", address, req.Amount, req.CreatedAt, req.SenderPublicKey ?? "", req.Signature ?? ""))
                    return (false, "Invalid or expired signature.", -1, "");

                VerifyAndHealChainInternal();
                var map = ComputeAllBalancesInternal();
                decimal usdtBal = map.TryGetValue(address, out var ca) && ca.TryGetValue("USDT", out var u) ? u : 0m;
                if (usdtBal < 10m) return (false, $"Need 10 USDT creation fee (have {usdtBal:N2}). Mint or buy USDT first!", -1, "");
                decimal mimzBal = map.TryGetValue(address, out var cm) && cm.TryGetValue("MIMZ", out var m) ? m : 0m;
                if (mimzBal < NetworkFee) return (false, $"Need {NetworkFee} MIMZ network fee (have {mimzBal:N4}).", -1, "");

                if (req.Tx == null) return (false, "The signed creation fee transaction is required.", -1, "");
                MimzTransaction feeTx;
                try { feeTx = SignedToTx(req.Tx); }
                catch (ArgumentException ex) { return (false, ex.Message, -1, ""); }
                var (freshFeeOk, freshFeeErr) = ValidateFreshUniqueTxs(feeTx);
                if (!freshFeeOk) return (false, freshFeeErr, -1, "");
                if (feeTx.From != address || !VerifySignedTx(feeTx) || feeTx.Action != "Creation Fee" ||
                    feeTx.To != _masterFounder.Address || feeTx.Asset != "USDT" || feeTx.Amount != 10m)
                    return (false, "Creation fee transaction is not valid.", -1, "");
                var (feesOk, feesErr, feeTxs) = ReadSignedFeePair(address, req.Fees);
                if (!feesOk) return (false, feesErr, -1, "");

                long createdAt = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                string contract = "MCT" + CryptoHelper.Sha256Hex($"{symbol}|{address}|{createdAt}")[..36];
                _swapEngine.Tokens[symbol] = new TokenInfo
                {
                    Symbol = symbol, Name = name, TotalSupply = req.Amount,
                    CreatorAddress = address, CreatedAt = createdAt, ContractAddress = contract,
                    LogoDataUrl = req.LogoDataUrl ?? ""
                };
                SavePoolsInternal();

                var mintTx = MimzTransaction.CreateSystem("TOKEN_MINT", address, req.Amount, symbol, "Create Token", $"Issued {req.Amount:N0} {symbol} ($0.00 until liquidity added)");
                var txs = new List<MimzTransaction> { feeTx, mintTx };
                txs.AddRange(feeTxs);
                var block = AddBlockInternal(PadWithCheckpoints(txs.ToArray()), address, 0);
                return (true, "", block.Index, symbol);
            }
        }

        public (bool ok, string error, int index) MintSubTokenSigned(SignedTokenReq req)
        {
            lock (_chainLock)
            {
                if (req.Amount <= 0) return (false, "Amount must be > 0.", -1);
                string symbol = (req.Symbol ?? "").Trim().ToUpperInvariant();
                if (!_swapEngine.Tokens.TryGetValue(symbol, out var token) || symbol is "MIMZ" or "USDT")
                    return (false, "Unknown sub-token.", -1);
                string address = req.Address ?? "";
                if (address != token.CreatorAddress)
                    return (false, $"Only the issuer of {symbol} can mint it.", -1);
                if (!VerifyAdminSignature($"MINT_TOKEN:{symbol}", address, req.Amount, req.CreatedAt, req.SenderPublicKey ?? "", req.Signature ?? ""))
                    return (false, "Invalid or expired signature.", -1);

                VerifyAndHealChainInternal();
                var map = ComputeAllBalancesInternal();
                decimal mimzBal = map.TryGetValue(address, out var ia) && ia.TryGetValue("MIMZ", out var m) ? m : 0m;
                if (mimzBal < NetworkFee) return (false, $"Need {NetworkFee} MIMZ network fee.", -1);
                var (feesOk, feesErr, feeTxs) = ReadSignedFeePair(address, req.Fees);
                if (!feesOk) return (false, feesErr, -1);

                token.TotalSupply += req.Amount;
                SavePoolsInternal();
                var mintTx = MimzTransaction.CreateSystem("TOKEN_MINT", address, req.Amount, symbol, "Mint", $"Issuer minted {req.Amount:N4} {symbol}");
                var txs = new List<MimzTransaction> { mintTx };
                txs.AddRange(feeTxs);
                var block = AddBlockInternal(PadWithCheckpoints(txs.ToArray()), address, 0);
                return (true, "", block.Index);
            }
        }

        public (bool ok, string error, int index) BurnSubTokenSigned(SignedTokenReq req)
        {
            lock (_chainLock)
            {
                if (req.Amount <= 0) return (false, "Amount must be > 0.", -1);
                string symbol = (req.Symbol ?? "").Trim().ToUpperInvariant();
                if (!_swapEngine.Tokens.TryGetValue(symbol, out var token) || symbol is "MIMZ" or "USDT")
                    return (false, "Unknown sub-token.", -1);
                string address = req.Address ?? "";
                if (address != token.CreatorAddress)
                    return (false, $"Only the issuer of {symbol} can burn it.", -1);
                if (!VerifyAdminSignature($"BURN_TOKEN:{symbol}", address, req.Amount, req.CreatedAt, req.SenderPublicKey ?? "", req.Signature ?? ""))
                    return (false, "Invalid or expired signature.", -1);

                if (req.Tx == null) return (false, "The signed burn transaction is required.", -1);
                MimzTransaction burnTx;
                try { burnTx = SignedToTx(req.Tx); }
                catch (ArgumentException ex) { return (false, ex.Message, -1); }
                var (freshBurnOk, freshBurnErr) = ValidateFreshUniqueTxs(burnTx);
                if (!freshBurnOk) return (false, freshBurnErr, -1);
                if (burnTx.From != address || !VerifySignedTx(burnTx) || burnTx.Action != "Burn" ||
                    burnTx.To != BurnAddress || burnTx.Asset != symbol || burnTx.Amount != req.Amount)
                    return (false, "Burn transaction is not valid.", -1);

                VerifyAndHealChainInternal();
                var map = ComputeAllBalancesInternal();
                decimal bal = map.TryGetValue(address, out var ia) && ia.TryGetValue(symbol, out var v) ? v : 0m;
                if (bal < req.Amount) return (false, $"Insufficient {symbol} balance ({bal:N4} available).", -1);
                decimal mimzBal = map.TryGetValue(address, out var ib) && ib.TryGetValue("MIMZ", out var m) ? m : 0m;
                if (mimzBal < NetworkFee) return (false, $"Need {NetworkFee} MIMZ network fee.", -1);
                var (feesOk, feesErr, feeTxs) = ReadSignedFeePair(address, req.Fees);
                if (!feesOk) return (false, feesErr, -1);

                token.TotalSupply = Math.Max(0m, token.TotalSupply - req.Amount);
                SavePoolsInternal();
                var txs = new List<MimzTransaction> { burnTx };
                txs.AddRange(feeTxs);
                var block = AddBlockInternal(PadWithCheckpoints(txs.ToArray()), address, 0);
                return (true, "", block.Index);
            }
        }


        // ---- Multi-chain Bridge: Mint wrapped asset from EVM deposit & Burn for withdrawal ----
        public (bool ok, string error, int index) BridgeMintAsset(string mimzAddress, string symbol, string name, decimal amount, string chainKey, string evmTxHash)
        {
            lock (_chainLock)
            {
                if (!Validation.IsAddress(mimzAddress)) return (false, "Invalid MIMZ address.", -1);
                if (amount <= 0) return (false, "Amount must be > 0.", -1);
                symbol = (symbol ?? "").Trim().ToUpperInvariant();
                if (string.IsNullOrEmpty(symbol) || symbol == "MIMZ") return (false, "Invalid bridge symbol.", -1);

                VerifyAndHealChainInternal();
                if (!_swapEngine.Tokens.TryGetValue(symbol, out var tok))
                {
                    long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                    string contract = "MCT" + CryptoHelper.Sha256Hex($"{symbol}|BRIDGE_MINT|{now}")[..36];
                    tok = new TokenInfo
                    {
                        Symbol = symbol, Name = string.IsNullOrWhiteSpace(name) ? symbol : name,
                        TotalSupply = amount, CreatorAddress = "BRIDGE_MINT", CreatedAt = now,
                        ContractAddress = contract, IsStable = symbol == "USDT" || symbol == "MUSDT"
                    };
                    _swapEngine.Tokens[symbol] = tok;
                }
                else
                {
                    tok.TotalSupply += amount;
                }
                SavePoolsInternal();

                string shortHash = evmTxHash.Length > 14 ? evmTxHash[..14] : evmTxHash;
                var mintTx = MimzTransaction.CreateSystem("BRIDGE_MINT", mimzAddress, amount, symbol, "Bridge In", $"{chainKey}:{shortHash}");
                var block = AddBlockInternal(PadWithCheckpoints(mintTx), mimzAddress, 0);
                return (true, "", block.Index);
            }
        }

        public (bool ok, string error, int index, string creditTxId) ConvertMusdtToUsdtSigned(SignedTransferReq req)
        {
            lock (_chainLock)
            {
                if (req?.Tx == null || req.Fees == null) return (false, "Signed convert and fee transactions are required.", -1, "");
                MimzTransaction burnTx;
                try { burnTx = SignedToTx(req.Tx); }
                catch (ArgumentException ex) { return (false, ex.Message, -1, ""); }

                if (burnTx.Action != "Bridge Convert" || burnTx.To != BurnAddress || burnTx.Asset != BridgeOptions.MintedAsset || burnTx.Amount <= 0 || burnTx.Note != "1:1|USDT")
                    return (false, "Invalid 1:1 MUSDT to USDT conversion transaction.", -1, "");

                var (freshOk, freshErr) = ValidateFreshUniqueTxs(burnTx);
                if (!freshOk) return (false, freshErr, -1, "");
                if (!VerifySignedTx(burnTx)) return (false, "Invalid signature.", -1, "");

                var (feesOk, feesErr, feeTxs) = ReadSignedFeePair(burnTx.From, req.Fees);
                if (!feesOk) return (false, feesErr, -1, "");
                if (feeTxs.Any(f => f.TxId == burnTx.TxId)) return (false, "Duplicate transaction id.", -1, "");

                VerifyAndHealChainInternal();
                var map = ComputeAllBalancesInternal();
                decimal bal = map.TryGetValue(burnTx.From, out var ua) && ua.TryGetValue(burnTx.Asset, out var v) ? v : 0m;
                if (bal < burnTx.Amount) return (false, $"Insufficient {burnTx.Asset} balance.", -1, "");
                decimal mimzBal = map.TryGetValue(burnTx.From, out var um) && um.TryGetValue("MIMZ", out var mv) ? mv : 0m;
                if (mimzBal < NetworkFee) return (false, $"Need {NetworkFee} MIMZ network fee.", -1, "");

                string creditId = CryptoHelper.Sha256Hex("bridge-convert|" + burnTx.TxId)[..16];
                if (TxIdExistsInternal(creditId)) return (false, "Conversion already processed.", -1, "");

                if (_swapEngine.Tokens.TryGetValue(BridgeOptions.MintedAsset, out var tok))
                {
                    tok.TotalSupply = Math.Max(0m, tok.TotalSupply - burnTx.Amount);
                    SavePoolsInternal();
                }

                try
                {
                    var creditTx = MimzTransaction.CreateSystemWithId(
                        creditId, "BRIDGE_CONVERT", burnTx.From, burnTx.Amount, "USDT",
                        "Convert 1:1", $"From {burnTx.TxId}");
                    var txs = new List<MimzTransaction> { burnTx, creditTx };
                    txs.AddRange(feeTxs);
                    var block = AddBlockInternal(PadWithCheckpoints(txs.ToArray()), _validator.Address, 0);
                    return (true, "", block.Index, creditId);
                }
                catch
                {
                    if (_swapEngine.Tokens.TryGetValue(BridgeOptions.MintedAsset, out var tokR))
                    {
                        tokR.TotalSupply += burnTx.Amount;
                        SavePoolsInternal();
                    }
                    throw;
                }
            }
        }

        public (bool ok, string error, int index, string withdrawId) CreateBridgeWithdrawalSigned(SignedBridgeWithdrawReq req)
        {
            lock (_chainLock)
            {
                if (req?.Tx == null || req.Fees == null) return (false, "Signed burn and fee transactions are required.", -1, "");
                MimzTransaction burnTx;
                try { burnTx = SignedToTx(req.Tx); }
                catch (ArgumentException ex) { return (false, ex.Message, -1, ""); }

                if (burnTx.Action != "Bridge Out" || burnTx.To != BurnAddress || burnTx.Amount <= 0)
                    return (false, "Invalid bridge withdrawal transaction.", -1, "");
                string evmRec = (req.EvmRecipient ?? "").Trim().ToLowerInvariant();
                if (evmRec.Length != 42 || !evmRec.StartsWith("0x", StringComparison.Ordinal) || !evmRec[2..].All(Uri.IsHexDigit))
                    return (false, "Invalid 0x EVM recipient address.", -1, "");
                if (burnTx.Note != $"{req.ChainKey}|{evmRec}" && burnTx.Note != $"{BridgeOptions.ChainKey}|{evmRec}")
                    return (false, "Bridge withdrawal note mismatch.", -1, "");

                var (freshOk, freshErr) = ValidateFreshUniqueTxs(burnTx);
                if (!freshOk) return (false, freshErr, -1, "");
                if (!VerifySignedTx(burnTx)) return (false, "Invalid signature.", -1, "");

                var (feesOk, feesErr, feeTxs) = ReadSignedFeePair(burnTx.From, req.Fees);
                if (!feesOk) return (false, feesErr, -1, "");
                if (feeTxs.Any(f => f.TxId == burnTx.TxId)) return (false, "Duplicate transaction id.", -1, "");

                VerifyAndHealChainInternal();
                var map = ComputeAllBalancesInternal();
                decimal bal = map.TryGetValue(burnTx.From, out var ua) && ua.TryGetValue(burnTx.Asset, out var v) ? v : 0m;
                if (bal < burnTx.Amount) return (false, $"Insufficient {burnTx.Asset} balance.", -1, "");
                decimal mimzBal = map.TryGetValue(burnTx.From, out var um) && um.TryGetValue("MIMZ", out var mv) ? mv : 0m;
                if (mimzBal < NetworkFee) return (false, $"Need {NetworkFee} MIMZ network fee.", -1, "");

                if (_swapEngine.Tokens.TryGetValue(burnTx.Asset, out var tok) && burnTx.Asset != "MIMZ")
                {
                    tok.TotalSupply = Math.Max(0m, tok.TotalSupply - burnTx.Amount);
                    SavePoolsInternal();
                }

                var txs = new List<MimzTransaction> { burnTx };
                txs.AddRange(feeTxs);
                var block = AddBlockInternal(PadWithCheckpoints(txs.ToArray()), burnTx.From, 0);
                string withdrawId = "0x" + CryptoHelper.Sha256Hex($"{burnTx.TxId}|{req.ChainKey}|{evmRec}|{block.Index}");
                return (true, "", block.Index, withdrawId);
            }
        }

        public object GetWalletInfo(string address)
        {
            lock (_chainLock)
            {
                var w = new { Address = address };
                VerifyAndHealChainInternal();
                var map = ComputeAllBalancesInternal();
                var userAssets = map.TryGetValue(w.Address, out var ua) ? ua : new Dictionary<string, decimal>();
                decimal estUsd = _swapEngine.EstimateUsd(userAssets);

                var tokensView = _swapEngine.Tokens.Values.Select(t => new
                {
                    symbol = t.Symbol, name = t.Name, totalSupply = t.TotalSupply, usdPrice = _swapEngine.GetUsdPrice(t.Symbol),
                    isIssuer = t.CreatorAddress == w.Address, contract = t.ContractAddress, logo = t.LogoDataUrl ?? ""
                }).ToList();

                var history = new List<object>();
                for (int bIdx = Chain.Count - 1; bIdx >= 0; bIdx--)
                {
                    var b = Chain[bIdx];
                    for (int sIdx = 0; sIdx < 8; sIdx++)
                    {
                        if (!b.IsSlotValid(sIdx)) continue;
                        var tx = JsonSerializer.Deserialize<MimzTransaction>(b.Slots[sIdx].Data);
                        if (tx == null || tx.Amount <= 0) continue;
                        if (tx.From == w.Address || tx.To == w.Address)
                            history.Add(new { kind = tx.Action, blockIndex = b.Index, summary = $"{tx.Amount:N4} {tx.Asset} ({tx.Note})" });
                    }
                }

                var latestBlocks = Chain.AsEnumerable().Reverse().Take(5).Select(b => new { index = b.Index, ageText = FormatAge(b.Timestamp) }).ToList();
                var openOrders = _swapEngine.LimitOrders.Where(o => o.OwnerAddress == w.Address && o.Status == "OPEN").ToList();

                return new
                {
                    address = w.Address,
                    isMasterFounder = w.Address == _masterFounder.Address,
                    estimatedUsd = estUsd,
                    balances = userAssets,
                    tokens = tokensView,
                    pools = _swapEngine.GetPoolsView(w.Address),
                    limitOrders = openOrders,
                    history,
                    latestBlocks
                };
            }
        }

        private string FormatAddr(string addr) => _knownLabels.TryGetValue(addr, out var lbl) ? $"{lbl}" : (addr.Length > 12 ? $"{addr[..12]}.." : addr);

        private static string FormatAge(long tsMs)
        {
            var diff = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() - tsMs;
            if (diff < 60_000) return $"{Math.Max(1, diff / 1000)} secs ago";
            if (diff < 3_600_000) return $"{diff / 60_000} mins ago";
            if (diff < 86_400_000) return $"{diff / 3_600_000} hrs ago";
            return $"{diff / 86_400_000} days ago";
        }

        public object GetExplorerHome()
        {
            lock (_chainLock)
            {
                decimal mimzPrice = _swapEngine.GetUsdPrice("MIMZ");
                decimal supply = _swapEngine.Tokens["MIMZ"].TotalSupply;
                int totalTxs = 0, brokenNow = 0, totalHeals = 0;
                bool allLinks = true;
                var latestTxs = new List<object>();
                var activitySeries = new List<int>();

                for (int i = 0; i < Chain.Count; i++)
                {
                    var b = Chain[i];
                    string expPrev = i == 0 ? new string('0', 64) : Chain[i - 1].DataRoot;
                    if (b.PrevDataRoot != expPrev || b.DataRoot != b.ComputeDataRoot()) allLinks = false;

                    int blockRealTxs = 0;
                    for (int s = 0; s < 8; s++)
                    {
                        if (!b.IsSlotValid(s)) { brokenNow++; continue; }
                        totalHeals += b.Slots[s].HealCount;
                        var tx = JsonSerializer.Deserialize<MimzTransaction>(b.Slots[s].Data);
                        if (tx != null && tx.Amount > 0) { totalTxs++; blockRealTxs++; }
                    }
                    activitySeries.Add(blockRealTxs);
                }

                for (int bIdx = Chain.Count - 1; bIdx >= 0 && latestTxs.Count < 10; bIdx--)
                {
                    var b = Chain[bIdx];
                    for (int s = 0; s < 8 && latestTxs.Count < 10; s++)
                    {
                        if (!b.IsSlotValid(s)) continue;
                        var tx = JsonSerializer.Deserialize<MimzTransaction>(b.Slots[s].Data);
                        if (tx == null || tx.Amount <= 0) continue;
                        latestTxs.Add(new
                        {
                            txId = tx.TxId, blockIndex = b.Index, ageText = FormatAge(tx.CreatedAt),
                            from = tx.From, fromLabel = FormatAddr(tx.From), to = tx.To, toLabel = FormatAddr(tx.To),
                            amount = tx.Amount, asset = tx.Asset, action = tx.Action
                        });
                    }
                }

                var latestBlocks = Chain.AsEnumerable().Reverse().Take(8).Select(b => new
                {
                    index = b.Index, ageText = FormatAge(b.Timestamp), minerOrLabel = FormatAddr(b.Miner),
                    rewardText = b.Nonce > 0 ? "PoW Reward" : "0 Fee", dataRoot = b.DataRoot
                }).ToList();

                return new
                {
                    mimzPriceUsd = mimzPrice, marketCapUsd = Math.Round(supply * mimzPrice, 2), mimzSupply = supply,
                    totalBlocks = Chain.Count, totalTxs, brokenSlotsCount = brokenNow, totalHeals,
                    allLinksValid = allLinks, latestBlockIndex = Chain[^1].Index, activitySeries, latestBlocks, latestTxs
                };
            }
        }

        public object SearchExplorer(string q)
        {
            lock (_chainLock)
            {
                q = (q ?? "").Trim();
                if (q.StartsWith("#")) q = q[1..].Trim();
                if (string.IsNullOrEmpty(q) || q.Length > 100) return new { kind = "not_found" };

                MimzSuperBlock? blk = int.TryParse(q, out int bIdx) && bIdx >= 0 && bIdx < Chain.Count
                    ? Chain[bIdx]
                    : Chain.FirstOrDefault(b => b.DataRoot.StartsWith(q, StringComparison.OrdinalIgnoreCase));

                if (blk != null) return new { kind = "block", block = BuildBlockView(blk) };

                foreach (var b in Chain)
                {
                    for (int s = 0; s < 8; s++)
                    {
                        if (!b.IsSlotValid(s)) continue;
                        var tx = JsonSerializer.Deserialize<MimzTransaction>(b.Slots[s].Data);
                        if (tx != null && tx.TxId.StartsWith(q, StringComparison.OrdinalIgnoreCase))
                        {
                            bool sigOk = string.IsNullOrEmpty(tx.Signature) || MimzWallet.VerifyPayload(tx.From, tx.SenderPublicKey, tx.CanonicalPayload(), tx.Signature);
                            return new
                            {
                                kind = "tx",
                                tx = new
                                {
                                    txId = tx.TxId, blockIndex = b.Index, ageText = FormatAge(tx.CreatedAt),
                                    from = tx.From, to = tx.To, amount = tx.Amount, asset = tx.Asset,
                                    action = tx.Action, note = tx.Note, sigVerified = sigOk, signature = tx.Signature
                                }
                            };
                        }
                    }
                }

                // Sub-token contract page: MCT + 36 hex characters.
                var tokenByContract = _swapEngine.Tokens.Values.FirstOrDefault(t => !string.IsNullOrEmpty(t.ContractAddress) &&
                    t.ContractAddress.Equals(q, StringComparison.OrdinalIgnoreCase));
                if (tokenByContract != null)
                {
                    var symbol = tokenByContract.Symbol;
                    var tokenTxs = new List<object>();
                    int transferCount = 0;
                    for (int i = Chain.Count - 1; i >= 0; i--)
                    {
                        var b = Chain[i];
                        for (int s = 0; s < 8; s++)
                        {
                            if (!b.IsSlotValid(s)) continue;
                            var tx = JsonSerializer.Deserialize<MimzTransaction>(b.Slots[s].Data);
                            if (tx == null || tx.Asset != symbol) continue;
                            transferCount++;
                            if (tokenTxs.Count < 100)
                                tokenTxs.Add(new { txId = tx.TxId, blockIndex = b.Index, ageText = FormatAge(tx.CreatedAt), from = tx.From, to = tx.To, amount = tx.Amount, action = tx.Action });
                        }
                    }

                    var allBalsForToken = ComputeAllBalancesInternal();
                    decimal supply = tokenByContract.TotalSupply;
                    var holderList = allBalsForToken
                        .Where(kv => kv.Value.TryGetValue(symbol, out var hb) && hb > 0)
                        .Select(kv => new { address = kv.Key, label = _knownLabels.TryGetValue(kv.Key, out var hl) ? hl : "", balance = kv.Value[symbol], percent = supply > 0 ? Math.Round(kv.Value[symbol] / supply * 100m, 4) : 0m })
                        .OrderByDescending(h => h.balance)
                        .Take(100)
                        .ToList();

                    return new
                    {
                        kind = "token",
                        token = new
                        {
                            symbol, name = tokenByContract.Name, contract = tokenByContract.ContractAddress,
                            totalSupply = supply, usdPrice = _swapEngine.GetUsdPrice(symbol),
                            issuer = tokenByContract.CreatorAddress, createdAt = tokenByContract.CreatedAt,
                            logo = tokenByContract.LogoDataUrl ?? "",
                            holders = holderList.Count, holderList,
                            transferCount, transfers = tokenTxs,
                            rules = new
                            {
                                mintedBy = tokenByContract.CreatorAddress,
                                issuerCanMint = true,
                                issuerCanBurn = true,
                                creationFeeUsdt = 10m,
                                networkFeeMimz = NetworkFee
                            }
                        }
                    };
                }

                if (q.StartsWith("MIMZ", StringComparison.OrdinalIgnoreCase) || q is "GENESIS" or "TOKEN_MINT" or "USDT_MINT" or "POW_MINER" or "MIMZ_ISSUE" or "BRIDGE_MINT")
                {
                    var allBals = ComputeAllBalancesInternal();
                    var addrBals = allBals.TryGetValue(q, out var ab) ? ab : new Dictionary<string, decimal>();
                    decimal mimzBal = addrBals.TryGetValue("MIMZ", out var mb) ? mb : 0m;
                    decimal mimzPrice = _swapEngine.GetUsdPrice("MIMZ");

                    var holdings = addrBals.Where(x => x.Value > 0).Select(x =>
                    {
                        decimal pr = _swapEngine.GetUsdPrice(x.Key);
                        var ti = _swapEngine.Tokens.GetValueOrDefault(x.Key);
                        string tName = ti?.Name ?? x.Key;
                        return new { symbol = x.Key, name = tName, balance = x.Value, usdPrice = pr, usdValue = Math.Round(x.Value * pr, 2), contract = ti?.ContractAddress ?? "", logo = ti?.LogoDataUrl ?? "" };
                    }).ToList();

                    var txs = new List<object>();
                    string fundedBy = "None", fundedAge = "-", latestSent = "Never", firstSent = "Never";
                    long latestSentTs = 0, firstSentTs = long.MaxValue;

                    for (int i = Chain.Count - 1; i >= 0; i--)
                    {
                        var b = Chain[i];
                        for (int s = 0; s < 8; s++)
                        {
                            if (!b.IsSlotValid(s)) continue;
                            var tx = JsonSerializer.Deserialize<MimzTransaction>(b.Slots[s].Data);
                            if (tx == null || tx.Amount <= 0) continue;
                            if (tx.From == q || tx.To == q)
                            {
                                string dir = tx.From == q ? "OUT" : "IN";
                                if (dir == "OUT")
                                {
                                    if (tx.CreatedAt > latestSentTs) { latestSentTs = tx.CreatedAt; latestSent = FormatAge(tx.CreatedAt); }
                                    if (tx.CreatedAt < firstSentTs) { firstSentTs = tx.CreatedAt; firstSent = FormatAge(tx.CreatedAt); }
                                }
                                else { fundedBy = tx.From; fundedAge = FormatAge(tx.CreatedAt); }

                                txs.Add(new
                                {
                                    txId = tx.TxId, blockIndex = b.Index, action = tx.Action, ageText = FormatAge(tx.CreatedAt),
                                    from = tx.From, fromLabel = FormatAddr(tx.From), direction = dir,
                                    to = tx.To, toLabel = FormatAddr(tx.To), amount = tx.Amount, asset = tx.Asset,
                                    fee = tx.Action == "Create Token" ? "10 MIMZ" : "0 MIMZ"
                                });
                            }
                        }
                    }

                    return new
                    {
                        kind = "address", address = q, label = _knownLabels.TryGetValue(q, out var lbl) ? lbl : "User Wallet",
                        mimzBalance = mimzBal, mimzValueUsd = Math.Round(mimzBal * mimzPrice, 2),
                        totalTokenUsd = holdings.Sum(h => h.usdValue), tokenCount = holdings.Count, holdings,
                        txCount = txs.Count, latestSentAge = latestSent, firstSentAge = firstSent,
                        fundedBy, fundedByAge = fundedAge, txs
                    };
                }

                return new { kind = "not_found" };
            }
        }

        private object BuildBlockView(MimzSuperBlock b)
        {
            string expPrev = b.Index == 0 ? new string('0', 64) : Chain[b.Index - 1].DataRoot;
            bool linkValid = b.PrevDataRoot == expPrev && b.DataRoot == b.ComputeDataRoot();
            var slots = new List<object>();
            for (int i = 0; i < 8; i++)
            {
                var slot = b.Slots[i];
                bool valid = b.IsSlotValid(i);
                string summary = slot.Data;
                bool sigOk = false;
                if (valid)
                {
                    try
                    {
                        var tx = JsonSerializer.Deserialize<MimzTransaction>(slot.Data);
                        if (tx != null)
                        {
                            sigOk = string.IsNullOrEmpty(tx.Signature) || MimzWallet.VerifyPayload(tx.From, tx.SenderPublicKey, tx.CanonicalPayload(), tx.Signature);
                            summary = tx.Amount > 0 ? $"{FormatAddr(tx.From)} -> {FormatAddr(tx.To)} : {tx.Amount:N4} {tx.Asset} ({tx.Note})" : tx.Note;
                        }
                    }
                    catch { }
                }
                slots.Add(new { slotId = slot.SlotId, isValid = valid, sigVerified = sigOk, healCount = slot.HealCount, hash = slot.Hash, chainProof = slot.ChainProof, bftVotesCount = slot.BftVotes.Count, summary });
            }
            return new { index = b.Index, dataRoot = b.DataRoot, prevDataRoot = b.PrevDataRoot, linkValid, ageText = FormatAge(b.Timestamp), miner = FormatAddr(b.Miner), nonce = b.Nonce, slots };
        }

        private MimzSuperBlock AddBlockInternal(MimzTransaction[] txs, string miner, long nonce)
        {
            string prevRoot = Chain.Count == 0 ? new string('0', 64) : Chain[^1].DataRoot;
            var block = new MimzSuperBlock(Chain.Count, prevRoot, txs, miner, nonce, _nodeKeys, _clusterKey, OnBlockHealed);
            Chain.Add(block);
            IndexBlockTxIds(block);
            SaveToDiskInternal();
            return block;
        }

        private int VerifyAndHealChainInternal()
        {
            int totalHealed = 0;
            for (int i = 0; i < Chain.Count; i++)
            {
                totalHealed += Chain[i].Heal();
                string expectedPrev = i == 0 ? new string('0', 64) : Chain[i - 1].DataRoot;
                if (Chain[i].PrevDataRoot != expectedPrev) throw new InvalidOperationException($"Broken DataRoot link at Block #{i}!");
            }
            if (totalHealed > 0) { _healedDirty = true; SaveToDiskInternal(); }
            return totalHealed;
        }


        private void SaveToDiskInternal()
        {
            if (_loading) { _healedDirty = true; return; }
            var dtos = Chain.Select(b => b.ToDto()).ToList();
            if (_pg != null)
            {
                // Full rewrite after a heal or when the stored count is unknown; otherwise only new blocks.
                int from = _healedDirty || _persistedCount < 0 ? 0 : Math.Min(_persistedCount, dtos.Count);
                _pg.SaveChain(dtos, from, _poolsDirty ? BuildPoolsJson() : null);
                _poolsDirty = false;
                _healedDirty = false;
                _persistedCount = dtos.Count;
                return;
            }
            FileIO.AtomicWrite(_ledgerPath, JsonSerializer.Serialize(dtos, new JsonSerializerOptions { WriteIndented = true }));
        }

        // Block-level heal callback: a healed block can be anywhere in the chain, so the next save rewrites it all.
        private void OnBlockHealed()
        {
            _healedDirty = true;
            SaveToDiskInternal();
        }

        // One-time import of the JSON files. The database copy is read back and compared before use.
        private void ImportJsonIntoPostgresInternal()
        {
            var source = JsonSerializer.Deserialize<List<SuperBlockDto>>(File.ReadAllText(_ledgerPath, Encoding.UTF8)) ?? new();
            string poolsJson = File.ReadAllText(_poolsPath);
            _pg!.SaveChain(source, 0, poolsJson);
            var back = _pg.LoadBlocks();
            if (back.Count != source.Count)
                throw new InvalidDataException($"Import mismatch: {back.Count} rows for {source.Count} blocks.");
            for (int i = 0; i < source.Count; i++)
                if (back[i].DataRoot != source[i].DataRoot || back[i].PrevDataRoot != source[i].PrevDataRoot)
                    throw new InvalidDataException($"Import mismatch at block #{i}.");
            Console.WriteLine($"PostgreSQL import verified: {source.Count} blocks.");
        }

        private void IndexBlockTxIds(MimzSuperBlock block)
        {
            for (int i = 0; i < 8; i++)
            {
                if (!block.IsSlotValid(i)) continue;
                try
                {
                    var tx = JsonSerializer.Deserialize<MimzTransaction>(block.Slots[i].Data);
                    if (tx != null && !string.IsNullOrEmpty(tx.TxId)) _usedTxIds.Add(tx.TxId);
                }
                catch { }
            }
        }

        private void LoadFromDiskInternal()
        {
            Chain.Clear();
            _usedTxIds.Clear();
            var dtos = _pg != null ? _pg.LoadBlocks() : (JsonSerializer.Deserialize<List<SuperBlockDto>>(File.ReadAllText(_ledgerPath, Encoding.UTF8)) ?? new());
            _loading = true;
            try
            {
                foreach (var dto in dtos)
                {
                    var blk = MimzSuperBlock.FromDto(dto, _nodeKeys, _clusterKey, OnBlockHealed);
                    Chain.Add(blk);
                    IndexBlockTxIds(blk);
                }
            }
            finally { _loading = false; }
            _persistedCount = Chain.Count;
        }
    }

    // PostgreSQL persistence for blocks and pool state. Every write runs in a single transaction.
    public sealed class PgStore
    {
        private readonly string _connStr;
        public PgStore(string connStr) { _connStr = connStr; }

        private NpgsqlConnection Open()
        {
            var c = new NpgsqlConnection(_connStr);
            c.Open();
            return c;
        }

        public void EnsureSchema()
        {
            using var c = Open();
            using var cmd = new NpgsqlCommand(@"
                CREATE TABLE IF NOT EXISTS blocks (
                    idx            integer PRIMARY KEY,
                    data_root      text NOT NULL,
                    prev_data_root text NOT NULL,
                    body           jsonb NOT NULL);
                CREATE TABLE IF NOT EXISTS app_state (
                    id    integer PRIMARY KEY CHECK (id = 1),
                    pools jsonb NOT NULL);", c);
            cmd.ExecuteNonQuery();
        }

        public int BlockCount()
        {
            using var c = Open();
            using var cmd = new NpgsqlCommand("SELECT COUNT(*) FROM blocks", c);
            return Convert.ToInt32(cmd.ExecuteScalar());
        }

        public bool HasPools()
        {
            using var c = Open();
            using var cmd = new NpgsqlCommand("SELECT COUNT(*) FROM app_state WHERE id = 1", c);
            return Convert.ToInt32(cmd.ExecuteScalar()) == 1;
        }

        public List<SuperBlockDto> LoadBlocks()
        {
            var list = new List<SuperBlockDto>();
            using var c = Open();
            using var cmd = new NpgsqlCommand("SELECT body::text FROM blocks ORDER BY idx", c);
            using var r = cmd.ExecuteReader();
            while (r.Read())
                list.Add(JsonSerializer.Deserialize<SuperBlockDto>(r.GetString(0))
                         ?? throw new InvalidDataException("Empty block row."));
            return list;
        }

        public string LoadPoolsJson()
        {
            using var c = Open();
            using var cmd = new NpgsqlCommand("SELECT pools::text FROM app_state WHERE id = 1", c);
            return cmd.ExecuteScalar() as string ?? throw new InvalidDataException("Pools state is missing.");
        }

        // One transaction: upserts blocks from fromIndex onward, removes rows past the end,
        // and stores the pools state when given.
        public void SaveChain(IReadOnlyList<SuperBlockDto> blocks, int fromIndex, string? poolsJson)
        {
            using var c = Open();
            using var tx = c.BeginTransaction();
            using (var up = new NpgsqlCommand(@"
                INSERT INTO blocks (idx, data_root, prev_data_root, body)
                VALUES (@i, @d, @p, @b::jsonb)
                ON CONFLICT (idx) DO UPDATE SET
                    data_root = EXCLUDED.data_root,
                    prev_data_root = EXCLUDED.prev_data_root,
                    body = EXCLUDED.body", c, tx))
            {
                up.Parameters.AddWithValue("i", 0);
                up.Parameters.AddWithValue("d", "");
                up.Parameters.AddWithValue("p", "");
                up.Parameters.AddWithValue("b", "");
                for (int i = Math.Max(0, fromIndex); i < blocks.Count; i++)
                {
                    var b = blocks[i];
                    up.Parameters["i"].Value = b.Index;
                    up.Parameters["d"].Value = b.DataRoot;
                    up.Parameters["p"].Value = b.PrevDataRoot;
                    up.Parameters["b"].Value = JsonSerializer.Serialize(b);
                    up.ExecuteNonQuery();
                }
            }
            using (var del = new NpgsqlCommand("DELETE FROM blocks WHERE idx >= @n", c, tx))
            {
                del.Parameters.AddWithValue("n", blocks.Count);
                del.ExecuteNonQuery();
            }
            if (poolsJson != null)
            {
                using var pc = new NpgsqlCommand(@"
                    INSERT INTO app_state (id, pools) VALUES (1, @p::jsonb)
                    ON CONFLICT (id) DO UPDATE SET pools = EXCLUDED.pools", c, tx);
                pc.Parameters.AddWithValue("p", poolsJson);
                pc.ExecuteNonQuery();
            }
            tx.Commit();
        }

        public void SavePools(string poolsJson)
        {
            using var c = Open();
            using var cmd = new NpgsqlCommand(@"
                INSERT INTO app_state (id, pools) VALUES (1, @p::jsonb)
                ON CONFLICT (id) DO UPDATE SET pools = EXCLUDED.pools", c);
            cmd.Parameters.AddWithValue("p", poolsJson);
            cmd.ExecuteNonQuery();
        }
    }

    public record WalletInfoReq(string Address);
    public record SignedTxDto(string TxId, string From, string To, string Asset, decimal Amount, string Action, string Note, long CreatedAt, string SenderPublicKey, string Signature);
    public record SignedTransferReq(SignedTxDto Tx, List<SignedTxDto> Fees);
    public record SignedSwapReq(SignedTxDto Tx, List<SignedTxDto> Fees, string FromAsset, string ToAsset, decimal MinAmountOut = 0m);
    public record SignedFeeRemoveReq(SignedTxDto Fee1, SignedTxDto Fee2, string PairKey, decimal Pct);
    public record SignedLimitReq(SignedTxDto Tx, List<SignedTxDto>? Fees, string OrderId, string ToAsset, decimal TargetRate, int ExpiresInHours = 168);
    public record SignedLiqAddReq(SignedTxDto Tx1, SignedTxDto Tx2, SignedTxDto Fee1, SignedTxDto Fee2, string AssetA, string AssetB, decimal AmountA, decimal AmountB);
    public record SignedCancelReq(string OrderId, string Address, string SenderPublicKey, long CreatedAt, string Signature);
    public record SignedGrantReq(string Address, string SenderPublicKey, long CreatedAt, string Signature, int AccountIndex = 0);

    public record SignedAdminAmountReq(string Address, string SenderPublicKey, long CreatedAt, string Signature, decimal Amount, string? Note = null);

    public record SignedBridgeWithdrawReq(SignedTxDto Tx, List<SignedTxDto> Fees, string ChainKey, string EvmRecipient);
    public record SignedTokenReq(string Address, string SenderPublicKey, long CreatedAt, string Signature, string Symbol, decimal Amount, string? Name, string? LogoDataUrl, SignedTxDto? Tx, List<SignedTxDto>? Fees);

    public class Program
    {
        // Loads KEY=VALUE lines from a .env file in the working directory into the
        // process environment. Variables already set in the environment win.
        // Values are never printed.
        private static void LoadDotEnv()
        {
            string path = Path.Combine(Directory.GetCurrentDirectory(), ".env");
            if (!File.Exists(path)) return;

            foreach (string rawLine in File.ReadAllLines(path))
            {
                string line = rawLine.Trim();
                if (line.Length == 0 || line.StartsWith('#')) continue;

                int eq = line.IndexOf('=');
                if (eq <= 0) continue;

                string name = line[..eq].Trim();
                string value = line[(eq + 1)..].Trim();
                if (value.Length >= 2 && (value[0] == '"' || value[0] == '\'') && value[^1] == value[0])
                    value = value[1..^1];

                if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable(name)))
                    Environment.SetEnvironmentVariable(name, value);
            }
        }

        // Policy for every response. Scripts run only from this origin, from cdnjs, or from a <script> tag
        // carrying the per-response nonce; there is no 'unsafe-inline' for scripts, so a stray inline handler
        // or injected <script> does not run. Styles still allow inline because the pages use style="" attributes.
        private const string CspBase =
            "default-src 'self'; style-src 'self' 'unsafe-inline'; " +
            "img-src 'self' data:; connect-src 'self'; frame-ancestors 'none'; base-uri 'none'; form-action 'self'";

        private static readonly System.Text.RegularExpressions.Regex ScriptOpenTag =
            new(@"<script(?=[\s>])", System.Text.RegularExpressions.RegexOptions.Compiled);

        // Serves one of the built-in pages: a fresh nonce goes into the CSP header and onto every <script> tag.
        private static IResult HtmlPage(HttpContext ctx, string html)
        {
            string nonce = Convert.ToBase64String(System.Security.Cryptography.RandomNumberGenerator.GetBytes(18));
            ctx.Response.Headers["Content-Security-Policy"] = $"{CspBase}; script-src 'self' 'nonce-{nonce}'";
            ctx.Response.Headers["Cache-Control"] = "no-store";
            return Results.Content(ScriptOpenTag.Replace(html, $"<script nonce=\"{nonce}\""), "text/html; charset=utf-8");
        }

        public static void Main(string[] args)
        {
            // Keys come from the deployment environment, never from source code.
            LoadDotEnv();
            string[] nodeKeys = (Environment.GetEnvironmentVariable("MIMZ_NODE_KEYS") ?? "")
                .Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
            if (nodeKeys.Length != 8 || nodeKeys.Any(k => k.Length < 32))
                throw new InvalidOperationException("MIMZ_NODE_KEYS must hold 8 comma-separated keys of at least 32 characters each.");
            string clusterKey = Validation.RequireEnv("MIMZ_CLUSTER_KEY", 32);
            string passphrase = Validation.RequireEnv("MIMZ_SECRETS_PASSPHRASE", 16);

            var mimzChain = new MimzChain("mimzchain_ledger.json", "mimzchain_pools.json", "mimzchain_secrets.enc", passphrase, nodeKeys, clusterKey);


            string? pgConn = Environment.GetEnvironmentVariable("MIMZ_PG_CONNECTION");
            if (!string.IsNullOrWhiteSpace(pgConn))
                mimzChain.UsePostgres(new PgStore(pgConn.Trim()));

            mimzChain.LoadOrInitialize();

            var builder = WebApplication.CreateBuilder(args);
            builder.WebHost.ConfigureKestrel(k => k.AddServerHeader = false);
            builder.Services.AddSingleton(mimzChain);
            if (Environment.GetEnvironmentVariable("MIMZ_BRIDGE_ENABLED") == "1")
                mimzChain.EnableBridgeAsset();

            // Bridge deposit watcher & minter (BNB testnet). Registered only when MIMZ_BRIDGE_ENABLED=1.
            builder.Services.AddBridgeWatcher(mimzChain);

            // Per-IP fixed-window limit for all API routes (uses X-Forwarded-For only from loopback).
            builder.Services.AddRateLimiter(options =>
            {
                options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
                options.GlobalLimiter = System.Threading.RateLimiting.PartitionedRateLimiter.Create<HttpContext, string>(ctx =>
                {
                    string ip = ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown";
                    // Behind the local reverse proxy (loopback connection), use the client address
                    // the proxy appended to X-Forwarded-For. The last entry is the one the proxy added,
                    // so a client-supplied leading value cannot choose its own bucket.
                    if (ctx.Connection.RemoteIpAddress is { } remote && System.Net.IPAddress.IsLoopback(remote))
                    {
                        string? fwd = ctx.Request.Headers["X-Forwarded-For"].ToString();
                        if (!string.IsNullOrWhiteSpace(fwd))
                        {
                            string last = fwd.Split(',')[^1].Trim();
                            if (System.Net.IPAddress.TryParse(last, out _)) ip = last;
                        }
                    }
                    // The public grant is the one endpoint that hands out coins, so it gets a much tighter
                    // budget per client address than ordinary API calls.
                    if (ctx.Request.Path.Equals("/api/grant/claim-signed", StringComparison.OrdinalIgnoreCase))
                        return System.Threading.RateLimiting.RateLimitPartition.GetFixedWindowLimiter("grant:" + ip, _ =>
                            new System.Threading.RateLimiting.FixedWindowRateLimiterOptions
                            {
                                PermitLimit = 2,
                                Window = TimeSpan.FromHours(1),
                                QueueLimit = 0
                            });
                    if (ctx.Request.Method.Equals("POST", StringComparison.OrdinalIgnoreCase)
                        && ctx.Request.Path.StartsWithSegments("/api/bridge", StringComparison.OrdinalIgnoreCase))
                        return System.Threading.RateLimiting.RateLimitPartition.GetFixedWindowLimiter("bridge:" + ip, _ =>
                            new System.Threading.RateLimiting.FixedWindowRateLimiterOptions
                            {
                                PermitLimit = 10,
                                Window = TimeSpan.FromMinutes(1),
                                QueueLimit = 0
                            });
                    return System.Threading.RateLimiting.RateLimitPartition.GetFixedWindowLimiter("api:" + ip, _ =>
                        new System.Threading.RateLimiting.FixedWindowRateLimiterOptions
                        {
                            PermitLimit = 240,
                            Window = TimeSpan.FromMinutes(1),
                            QueueLimit = 0
                        });
                });
            });

            var app = builder.Build();
            app.UseStaticFiles();
            app.UseRateLimiter();

            app.Use(async (ctx, next) =>
            {
                // Default for API responses and assets; the two HTML pages replace it with a nonce version (HtmlPage).
                ctx.Response.Headers["Content-Security-Policy"] = CspBase + "; script-src 'self'";
                ctx.Response.Headers["X-Frame-Options"] = "DENY";
                ctx.Response.Headers["X-Content-Type-Options"] = "nosniff";
                ctx.Response.Headers["Referrer-Policy"] = "no-referrer";
                ctx.Response.Headers["Strict-Transport-Security"] = "max-age=15552000";
                ctx.Response.Headers.Remove("Server");
                await next();
            });

            app.MapGet("/", (HttpContext ctx) => HtmlPage(ctx, ExplorerUi.Html));
            app.MapGet("/wallet", (HttpContext ctx) => HtmlPage(ctx, WalletUi.Html));
            app.MapGet("/assets/mimz.png", () => Results.Bytes(Convert.FromBase64String(Logos.MimzPngBase64), "image/png"));
            app.MapGet("/assets/usdt.png", () => Results.Bytes(Convert.FromBase64String(Logos.UsdtPngBase64), "image/png"));
            app.MapGet("/api/network/fee-addresses", () => Results.Json(mimzChain.GetFeeAddresses()));
            app.MapGet("/api/explorer/home", () => Results.Json(mimzChain.GetExplorerHome()));
            app.MapGet("/api/explorer/search", (string q) => Results.Json(mimzChain.SearchExplorer(q)));

            app.MapPost("/api/wallet/info", (WalletInfoReq req) =>
            {
                if (string.IsNullOrEmpty(req.Address) || !req.Address.StartsWith("MIMZ") || req.Address.Length != 40)
                    return Results.BadRequest(new { error = "Invalid address." });
                try { return Results.Json(mimzChain.GetWalletInfo(req.Address)); }
                catch { return Results.BadRequest(new { error = "Invalid address." }); }
            });

            app.MapPost("/api/wallet/transfer-signed", (SignedTransferReq req) =>
            {
                var (ok, err, idx) = mimzChain.CreateClientSignedTransfer(req);
                return ok ? Results.Json(new { index = idx }) : Results.BadRequest(new { error = err });
            });

            app.MapPost("/api/admin/usdt/mint-signed", (SignedAdminAmountReq req) =>
            {
                var (ok, err, idx) = mimzChain.MintUsdtSigned(req.Address ?? "", req.SenderPublicKey ?? "", req.CreatedAt, req.Signature ?? "", req.Amount);
                return ok ? Results.Json(new { index = idx }) : Results.BadRequest(new { error = err });
            });

            app.MapPost("/api/admin/mimz/issue-signed", (SignedAdminAmountReq req) =>
            {
                var (ok, err, idx) = mimzChain.IssueMimzSignedByMaster(req.Address ?? "", req.SenderPublicKey ?? "", req.CreatedAt, req.Signature ?? "", req.Amount, req.Note ?? "");
                return ok ? Results.Json(new { index = idx }) : Results.BadRequest(new { error = err });
            });

            app.MapPost("/api/admin/tokens/create-signed", (SignedTokenReq req) =>
            {
                var (ok, err, idx, sym) = mimzChain.CreateTokenSigned(req);
                return ok ? Results.Json(new { index = idx, symbol = sym }) : Results.BadRequest(new { error = err });
            });

            app.MapPost("/api/admin/tokens/mint-signed", (SignedTokenReq req) =>
            {
                var (ok, err, idx) = mimzChain.MintSubTokenSigned(req);
                return ok ? Results.Json(new { index = idx }) : Results.BadRequest(new { error = err });
            });

            app.MapPost("/api/admin/tokens/burn-signed", (SignedTokenReq req) =>
            {
                var (ok, err, idx) = mimzChain.BurnSubTokenSigned(req);
                return ok ? Results.Json(new { index = idx }) : Results.BadRequest(new { error = err });
            });

            app.MapGet("/api/tokens/by-contract", (string address) =>
            {
                var (ok, err, token) = mimzChain.GetTokenByContract(address);
                return ok ? Results.Json(token) : Results.BadRequest(new { error = err });
            });

            app.MapGet("/api/swap/quote", (string from, string to, decimal amount) => Results.Json(mimzChain.GetSwapQuote(from, to, amount)));

            app.MapGet("/api/liquidity/quote", (string assetA, string assetB, decimal amountA, decimal? amountB) =>
            {
                var (ok, err, amtB, existing) = mimzChain.QuoteLiquidity(assetA, assetB, amountA, amountB);
                return ok ? Results.Json(new { amountB = amtB, existing }) : Results.BadRequest(new { error = err });
            });

            app.MapPost("/api/liquidity/add-signed", (SignedLiqAddReq req) =>
            {
                var (ok, err, idx) = mimzChain.AddLiquiditySigned(req);
                return ok ? Results.Json(new { index = idx }) : Results.BadRequest(new { error = err });
            });

            app.MapPost("/api/liquidity/remove-signed", (SignedFeeRemoveReq req) =>
            {
                var (ok, err, idx) = mimzChain.RemoveLiquiditySigned(req);
                return ok ? Results.Json(new { index = idx }) : Results.BadRequest(new { error = err });
            });

            app.MapPost("/api/swap/limit-signed", (SignedLimitReq req) =>
            {
                var (ok, err, idx) = mimzChain.PlaceLimitSigned(req);
                return ok ? Results.Json(new { index = idx }) : Results.BadRequest(new { error = err });
            });

            app.MapPost("/api/swap/limit/cancel-signed", (SignedCancelReq req) =>
            {
                var (ok, err, idx) = mimzChain.CancelLimitSigned(req);
                return ok ? Results.Json(new { index = idx }) : Results.BadRequest(new { error = err });
            });

            app.MapPost("/api/swap/execute-signed", (SignedSwapReq req) =>
            {
                var (ok, err, idx, amtOut) = mimzChain.ExecuteClientSignedSwap(new SignedTransferReq(req.Tx, req.Fees), req.FromAsset, req.ToAsset, req.MinAmountOut);
                return ok ? Results.Json(new { index = idx, amountOut = amtOut }) : Results.BadRequest(new { error = err });
            });

            app.MapGet("/api/grant/status", () => Results.Json(mimzChain.GrantStatus()));

            app.MapPost("/api/grant/claim-signed", (SignedGrantReq req) =>
            {
                var (ok, err, idx) = mimzChain.ClaimGrantSigned(req.Address, req.SenderPublicKey, req.CreatedAt, req.Signature, req.AccountIndex);
                return ok ? Results.Json(new { index = idx }) : Results.BadRequest(new { error = err });
            });



            app.MapBridgeEndpoints();   // no-op unless MIMZ_BRIDGE_ENABLED=1

            string? envPort = Environment.GetEnvironmentVariable("SERVER_PORT");
            string port = string.IsNullOrWhiteSpace(envPort) ? "9440" : envPort.Trim();
            // Default is loopback-only: the public entry point is the local TLS reverse proxy.
            // Set MIMZ_HOST=0.0.0.0 only if the app must be reached directly.
            string host = string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("MIMZ_HOST"))
                ? "127.0.0.1" : Environment.GetEnvironmentVariable("MIMZ_HOST")!.Trim();
            string url = $"http://{host}:{port}";
            Console.WriteLine($"MimzScan & Super Blockchain HD Wallet LIVE on {url}");
            app.Run(url);
        }
    }
}