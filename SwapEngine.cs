using System;
using System.Collections.Generic;
using System.Linq;

namespace MimzChainWeb
{
    public class TokenInfo
    {
        public string Symbol { get; set; } = "";
        public string Name { get; set; } = "";
        public decimal TotalSupply { get; set; }
        public string CreatorAddress { get; set; } = "";
        public long CreatedAt { get; set; }
        public bool IsStable { get; set; }
        // Unique contract address for sub-tokens: "MCT" + 36 hex chars. Empty for MIMZ and USDT.
        public string ContractAddress { get; set; } = "";
        // Optional token logo as a data URL (PNG/JPG/WebP, max 64 KB). Empty when none was uploaded.
        public string LogoDataUrl { get; set; } = "";
    }

    public class PricePoint
    {
        public long Ts { get; set; }
        public decimal Price { get; set; }
    }

    public class LimitOrder
    {
        public string OrderId { get; set; } = "";
        public string OwnerAddress { get; set; } = "";
        public string FromAsset { get; set; } = "";
        public string ToAsset { get; set; } = "";
        public decimal AmountIn { get; set; }
        public decimal TargetRate { get; set; }
        public string Status { get; set; } = "OPEN";
        public long CreatedAt { get; set; }
        // Slippage guard: the fill must return at least AmountIn * TargetRate.
        public decimal MinAmountOut { get; set; }
        // Unix ms after which the order is expired and its escrow refunded. 0 = no expiry (legacy orders).
        public long ExpiresAt { get; set; }
    }

    public class SwapQuote
    {
        public bool Ok { get; set; }
        public string Error { get; set; } = "";
        public string PoolKey { get; set; } = "";
        public string FromAsset { get; set; } = "";
        public string ToAsset { get; set; } = "";
        public decimal AmountIn { get; set; }
        public decimal AmountOut { get; set; }
        public decimal FeeAmount { get; set; }
        public decimal EffectiveRate { get; set; }
        public decimal SpotRate { get; set; }
        public decimal PriceImpactPct { get; set; }
        public List<string> Path { get; set; } = new();
    }

    public class LiquidityPool
    {
        private const decimal MaxPoolAmount = 1_000_000_000_000m;
        private const decimal MinInitialShares = 0.001m;
        public string Pair { get; set; } = "";
        public string AssetA { get; set; } = "";
        public string AssetB { get; set; } = "";
        public decimal ReserveA { get; set; }
        public decimal ReserveB { get; set; }
        public decimal TotalLpShares { get; set; }
        public decimal FeeRate { get; set; } = 0.0025m;
        public Dictionary<string, decimal> LpHolders { get; set; } = new();
        public List<PricePoint> History { get; set; } = new();

        public decimal AddLiquidity(string provider, decimal amountA, decimal amountB)
        {
            if (amountA <= 0 || amountB <= 0) throw new ArgumentException("Liquidity amounts must be > 0.");
            if (amountA > MaxPoolAmount || amountB > MaxPoolAmount) throw new ArgumentException("Liquidity amount exceeds limit.");
            decimal mintedShares;
            if (ReserveA == 0 || ReserveB == 0 || TotalLpShares == 0)
            {
                mintedShares = (decimal)Math.Sqrt((double)amountA * (double)amountB);
                if (mintedShares < MinInitialShares) throw new ArgumentException("Initial liquidity is too small.");
            }
            else
            {
                decimal ratioA = amountA / ReserveA;
                decimal ratioB = amountB / ReserveB;
                mintedShares = TotalLpShares * Math.Min(ratioA, ratioB);
            }
            ReserveA += amountA;
            ReserveB += amountB;
            TotalLpShares += mintedShares;
            LpHolders.TryAdd(provider, 0m);
            LpHolders[provider] += mintedShares;
            RecordPrice();
            return Math.Floor(mintedShares * 1_000_000m) / 1_000_000m;
        }

        public (decimal outA, decimal outB) RemoveLiquidity(string provider, decimal pct)
        {
            if (pct <= 0 || pct > 100) throw new ArgumentException("Percentage must be between 1 and 100.");
            if (!LpHolders.TryGetValue(provider, out var userLp) || userLp <= 0 || TotalLpShares <= 0)
                throw new InvalidOperationException("No LP position found for this wallet.");

            decimal burn = userLp * (pct / 100m);
            decimal outA = Math.Floor(ReserveA * (burn / TotalLpShares) * 1_000_000m) / 1_000_000m;
            decimal outB = Math.Floor(ReserveB * (burn / TotalLpShares) * 1_000_000m) / 1_000_000m;
            if (outA <= 0 && outB <= 0) throw new ArgumentException("Withdrawal amount is too small.");

            ReserveA -= outA;
            ReserveB -= outB;
            TotalLpShares -= burn;
            LpHolders[provider] -= burn;
            if (LpHolders[provider] <= 0.000001m) LpHolders.Remove(provider);
            RecordPrice();
            return (outA, outB);
        }

        public void RecordPrice()
        {
            if (ReserveA <= 0 || ReserveB <= 0) return;
            History.Add(new PricePoint { Ts = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(), Price = Math.Round(ReserveB / ReserveA, 6) });
            if (History.Count > 1000) History.RemoveAt(0);   // chart keeps up to 1000 price points
        }

        public SwapQuote Quote(string fromAsset, decimal amountIn)
        {
            if (amountIn <= 0) return new SwapQuote { Ok = false, Error = "Amount must be > 0." };
            if (amountIn > MaxPoolAmount) return new SwapQuote { Ok = false, Error = "Amount exceeds pool limit." };
            if (ReserveA <= 0 || ReserveB <= 0) return new SwapQuote { Ok = false, Error = $"Pool {Pair} has no liquidity yet." };

            bool aToB = fromAsset == AssetA;
            if (!aToB && fromAsset != AssetB) return new SwapQuote { Ok = false, Error = "Asset not in pool." };

            decimal rIn = aToB ? ReserveA : ReserveB;
            decimal rOut = aToB ? ReserveB : ReserveA;
            string toAsset = aToB ? AssetB : AssetA;

            decimal fee = Math.Ceiling(amountIn * FeeRate * 1_000_000m) / 1_000_000m;
            decimal inNet = amountIn - fee;
            if (inNet <= 0) return new SwapQuote { Ok = false, Error = "Amount is too small for swap fee." };
            decimal outAmt = Math.Floor(((rOut * inNet) / (rIn + inNet)) * 1_000_000m) / 1_000_000m;
            if (outAmt <= 0 || outAmt >= rOut) return new SwapQuote { Ok = false, Error = "Insufficient pool liquidity." };

            decimal spot = rOut / rIn;
            decimal eff = outAmt / amountIn;
            decimal impact = spot > 0 ? Math.Abs((spot - eff) / spot) * 100m : 0m;

            return new SwapQuote
            {
                Ok = true, PoolKey = Pair, FromAsset = fromAsset, ToAsset = toAsset,
                AmountIn = amountIn, AmountOut = outAmt, FeeAmount = fee,
                SpotRate = Math.Round(spot, 6), EffectiveRate = Math.Round(eff, 6), PriceImpactPct = Math.Round(impact, 3)
            };
        }

        public SwapQuote Execute(string fromAsset, decimal amountIn)
        {
            var q = Quote(fromAsset, amountIn);
            if (!q.Ok) return q;
            if (fromAsset == AssetA) { ReserveA += amountIn; ReserveB -= q.AmountOut; }
            else { ReserveB += amountIn; ReserveA -= q.AmountOut; }
            RecordPrice();
            return q;
        }
    }

    public class SwapEngine
    {
        public Dictionary<string, TokenInfo> Tokens { get; set; } = new();
        public Dictionary<string, LiquidityPool> Pools { get; set; } = new();
        public List<LimitOrder> LimitOrders { get; set; } = new();

        public static string MakePairKey(string a, string b)
        {
            if (a == b) throw new ArgumentException("Assets must be distinct.");
            return string.CompareOrdinal(a, b) < 0 ? $"{a}/{b}" : $"{b}/{a}";
        }

        public static SwapEngine CreateDefault() => new()
        {
            Tokens = new Dictionary<string, TokenInfo>
            {
                ["MIMZ"] = new TokenInfo { Symbol = "MIMZ", Name = "Mimz Native Coin", TotalSupply = 1000000m, CreatorAddress = "GENESIS", CreatedAt = 0 },
                ["USDT"] = new TokenInfo { Symbol = "USDT", Name = "Tether USD (Mimz-20)", TotalSupply = 0m, CreatorAddress = "MASTER_ONLY", CreatedAt = 0, IsStable = true }
            },
            Pools = new Dictionary<string, LiquidityPool>(),
            LimitOrders = new List<LimitOrder>()
        };

        public decimal GetUsdPrice(string symbol)
        {
            if (symbol == "USDT" || symbol == "MUSDT") return 1.00m;
            if (symbol == "MIMZ")
            {
                string key = MakePairKey("MIMZ", "USDT");
                if (Pools.TryGetValue(key, out var p) && p.ReserveA > 0 && p.ReserveB > 0)
                    return p.AssetA == "MIMZ" ? p.ReserveB / p.ReserveA : p.ReserveA / p.ReserveB;
                return 0m;
            }
            string usdtKey = MakePairKey(symbol, "USDT");
            if (Pools.TryGetValue(usdtKey, out var pu) && pu.ReserveA > 0 && pu.ReserveB > 0)
                return pu.AssetA == symbol ? pu.ReserveB / pu.ReserveA : pu.ReserveA / pu.ReserveB;

            string mimzKey = MakePairKey(symbol, "MIMZ");
            if (Pools.TryGetValue(mimzKey, out var pm) && pm.ReserveA > 0 && pm.ReserveB > 0)
            {
                decimal inMimz = pm.AssetA == symbol ? pm.ReserveB / pm.ReserveA : pm.ReserveA / pm.ReserveB;
                return inMimz * GetUsdPrice("MIMZ");
            }
            return 0m;
        }

        public decimal EstimateUsd(Dictionary<string, decimal> balances)
        {
            decimal total = 0m;
            foreach (var kv in balances) total += kv.Value * GetUsdPrice(kv.Key);
            return Math.Round(total, 2);
        }

        // Routes: the direct pool, or one hop through a hub asset. The route with the best output wins.
        public static readonly string[] Hubs = { "MIMZ", "USDT" };

        // Minimum acceptable output for a slippage tolerance in percent (PancakeSwap-style, e.g. 0.5).
        public static decimal MinimumReceived(decimal amountOut, decimal slippagePct) =>
            Math.Round(amountOut * (1m - slippagePct / 100m), 6);

        private IEnumerable<List<string>> CandidatePaths(string from, string to)
        {
            yield return new List<string> { from, to };
            foreach (var hub in Hubs)
                if (hub != from && hub != to) yield return new List<string> { from, hub, to };
        }

        // Pure simulation: changes no reserves.
        private SwapQuote SimulateRoute(List<string> path, decimal amountIn)
        {
            decimal amt = amountIn, spot = 1m, impact = 0m, firstFee = 0m;
            for (int i = 0; i < path.Count - 1; i++)
            {
                if (!Pools.TryGetValue(MakePairKey(path[i], path[i + 1]), out var pool))
                    return new SwapQuote { Ok = false, Error = $"No pool for {path[i]}/{path[i + 1]}." };
                var q = pool.Quote(path[i], amt);
                if (!q.Ok) return q;
                if (i == 0) firstFee = q.FeeAmount;
                spot *= q.SpotRate;
                impact += q.PriceImpactPct;
                amt = q.AmountOut;
            }
            return new SwapQuote
            {
                Ok = true,
                PoolKey = string.Join(" > ", path.Zip(path.Skip(1), (a, b) => MakePairKey(a, b))),
                FromAsset = path[0], ToAsset = path[^1],
                AmountIn = amountIn, AmountOut = amt, FeeAmount = firstFee,
                SpotRate = Math.Round(spot, 6),
                EffectiveRate = Math.Round(amt / amountIn, 6),
                PriceImpactPct = Math.Round(impact, 3),
                Path = path
            };
        }

        public SwapQuote GetQuote(string fromAsset, string toAsset, decimal amountIn)
        {
            if (fromAsset == toAsset) return new SwapQuote { Ok = false, Error = "Select two different assets." };
            if (amountIn <= 0) return new SwapQuote { Ok = false, Error = "Amount must be > 0." };

            SwapQuote? best = null;
            foreach (var path in CandidatePaths(fromAsset, toAsset))
            {
                var q = SimulateRoute(path, amountIn);
                if (q.Ok && (best == null || q.AmountOut > best.AmountOut)) best = q;
            }
            return best ?? new SwapQuote { Ok = false, Error = $"No liquidity route for {fromAsset}/{toAsset}. Add liquidity first!" };
        }

        // minAmountOut enforces the user's slippage limit: if the price moved, nothing executes.
        public SwapQuote ExecuteSwap(string fromAsset, string toAsset, decimal amountIn, decimal minAmountOut = 0m)
        {
            var route = GetQuote(fromAsset, toAsset, amountIn);
            if (!route.Ok) return route;
            if (route.AmountOut < minAmountOut)
                return new SwapQuote { Ok = false, Error = $"Output {route.AmountOut} is below the minimum {minAmountOut}. Refresh the quote." };

            // Every hop was simulated above against reserves that no earlier hop changes (hop pools are distinct),
            // so executing them applies exactly the simulated amounts.
            decimal amt = amountIn;
            for (int i = 0; i < route.Path.Count - 1; i++)
            {
                var pool = Pools[MakePairKey(route.Path[i], route.Path[i + 1])];
                var r = pool.Execute(route.Path[i], amt);
                if (!r.Ok) throw new InvalidOperationException("Route changed during execution.");
                amt = r.AmountOut;
            }
            route.AmountOut = amt;
            route.EffectiveRate = Math.Round(amt / amountIn, 6);
            return route;
        }

        public List<object> GetPoolsView(string? walletAddr = null) => Pools.Values.Select(p =>
        {
            decimal userLp = (!string.IsNullOrEmpty(walletAddr) && p.LpHolders.TryGetValue(walletAddr, out var lp)) ? lp : 0m;
            decimal sharePct = p.TotalLpShares > 0 ? Math.Round((userLp / p.TotalLpShares) * 100m, 2) : 0m;
            decimal priceAtoB = p.ReserveA > 0 ? Math.Round(p.ReserveB / p.ReserveA, 6) : 0m;
            decimal changePct = 0m;
            if (p.History.Count >= 2 && p.History[0].Price > 0)
                changePct = Math.Round(((p.History[^1].Price - p.History[0].Price) / p.History[0].Price) * 100m, 2);

            return (object)new
            {
                pair = p.Pair,
                assetA = p.AssetA,
                assetB = p.AssetB,
                reserveA = Math.Round(p.ReserveA, 4),
                reserveB = Math.Round(p.ReserveB, 4),
                rateAtoB = priceAtoB,
                changePct,
                userSharePct = sharePct,
                history = p.History.Select(h => h.Price).ToList()
            };
        }).ToList();
    }
}