using System.Collections.Generic;

namespace SlotMathLab
{
    // What a seeded run of the feature state model paid, by feature, in credits at one line bet
    public sealed class FeatureSimulation
    {
        public readonly long PaidSpins;
        public readonly long LineBet;
        public readonly long Wagered;
        public readonly long BasePay;
        public readonly long RandomWildPay;
        public readonly long TreasuryPay;
        public readonly long FreeSpinPay;
        public readonly long JackpotPay;
        public readonly long RandomWildTriggers;
        public readonly long TreasuryRounds;
        public readonly long TreasuriesCancelled;
        public readonly long FreeSpinRounds;
        public readonly long FreeSpinsPlayed;
        public readonly long RetriggeredRounds;
        public readonly IReadOnlyList<long> JackpotHits;
        // RTP without jackpots, from the per-paid-spin returns, with its interval
        public readonly MathResult<Rational> RtpWithoutJackpots;
        public readonly ConfidenceInterval RtpWithoutJackpotsInterval;
        public readonly string Sample;

        public FeatureSimulation(long paidSpins, long lineBet, long wagered, long basePay, long randomWildPay, long treasuryPay, long freeSpinPay, long jackpotPay, long randomWildTriggers, long treasuryRounds, long treasuriesCancelled, long freeSpinRounds, long freeSpinsPlayed, long retriggeredRounds, IReadOnlyList<long> jackpotHits, MathResult<Rational> rtpWithoutJackpots, ConfidenceInterval rtpWithoutJackpotsInterval, string sample)
        {
            PaidSpins = paidSpins;
            LineBet = lineBet;
            Wagered = wagered;
            BasePay = basePay;
            RandomWildPay = randomWildPay;
            TreasuryPay = treasuryPay;
            FreeSpinPay = freeSpinPay;
            JackpotPay = jackpotPay;
            RandomWildTriggers = randomWildTriggers;
            TreasuryRounds = treasuryRounds;
            TreasuriesCancelled = treasuriesCancelled;
            FreeSpinRounds = freeSpinRounds;
            FreeSpinsPlayed = freeSpinsPlayed;
            RetriggeredRounds = retriggeredRounds;
            JackpotHits = ReadOnly.Copy(jackpotHits);
            RtpWithoutJackpots = rtpWithoutJackpots;
            RtpWithoutJackpotsInterval = rtpWithoutJackpotsInterval;
            Sample = sample;
        }

        public double Share(long credits)
        {
            return Wagered == 0 ? 0 : (double)credits / Wagered;
        }
    }

    // Plays the feature state model spin by spin with its own seeded random source. It follows the rules as written
    // (including the Treasury's literal fill, shuffle and swap), not the analysers' formulas, so it checks them.
    public sealed class FeatureGameSimulator
    {
        private readonly MachineModel machine;
        private readonly FeatureRules features;
        private readonly SeededRandomSource random;
        private readonly FeatureGrid grid;
        private readonly List<int> candidates = new List<int>();
        private readonly int[] stops;
        private readonly long lineBet;
        private readonly long totalBet;
        private readonly long[] pools;
        private readonly long[] poolGrowth;
        private readonly int wild;
        private Tally tally;

        private FeatureGameSimulator(MachineModel machine, FeatureRules features, int lineBetIndex, ulong seed)
        {
            this.machine = machine;
            this.features = features;
            random = new SeededRandomSource(seed);
            grid = new FeatureGrid(machine);
            stops = new int[machine.Reels];
            lineBet = features.LineBets[lineBetIndex];
            totalBet = CreditMath.Multiply(lineBet, machine.PaylineCount);
            pools = new long[features.Jackpots.Count];
            poolGrowth = new long[features.Jackpots.Count];
            for (int tier = 0; tier < pools.Length; tier++)
            {
                pools[tier] = features.Jackpots[tier].Seed * features.PoolUnitsPerCredit;
                Rational units = features.Jackpots[tier].Contribution * totalBet * features.PoolUnitsPerCredit;
                poolGrowth[tier] = (long)JackpotAnalyzer.RoundHalfToEven(units);
            }

            wild = FindWild(machine);
            tally = new Tally(pools.Length);
        }

        // control (optional) receives progress and can cancel the run from another thread
        public static FeatureSimulation Run(MachineModel machine, FeatureRules features, int lineBetIndex, long paidSpins, ulong seed, SimulationControl control = null)
        {
            if (paidSpins < 2)
            {
                throw new MathInputException("Simulation needs at least two paid spins.");
            }

            var simulator = new FeatureGameSimulator(machine, features, lineBetIndex, seed);
            var returns = new SampleMoments($"{paidSpins} paid spins", ResultKind.Simulated);
            for (long spin = 0; spin < paidSpins; spin++)
            {
                returns.Add(simulator.PaidSpin());
                SimulationControl.Tick(control, spin + 1, paidSpins);
            }

            return simulator.Result(paidSpins, seed, returns);
        }

        // One paid spin and everything it leads to; returns the credits paid without jackpots
        private long PaidSpin()
        {
            tally.Wagered += totalBet;
            for (int tier = 0; tier < pools.Length; tier++)
            {
                if (features.Jackpots[tier].Kind != JackpotKind.Fixed)
                {
                    pools[tier] += poolGrowth[tier];
                }
            }

            DrawStops();
            grid.Fill(stops);
            long lines = grid.LinePay();
            ScatterAwardModel award = Award();
            long basePay = CreditMath.Multiply(lines + ScatterLineBets(award), lineBet);
            long wildPay = RandomWilds(lines, award);
            long treasuryPay = Treasury();
            PayJackpot();
            long freePay = FreeSpinRound(award);
            tally.Base += basePay;
            tally.Wilds += wildPay;
            tally.Treasury += treasuryPay;
            tally.FreeSpins += freePay;
            return basePay + wildPay + treasuryPay + freePay;
        }

        private void DrawStops()
        {
            for (int reel = 0; reel < machine.Reels; reel++)
            {
                stops[reel] = random.Next(machine.StripLength(reel));
            }
        }

        private ScatterAwardModel Award()
        {
            int scatter = machine.Pays.ScatterSymbol;
            return scatter < 0 ? null : machine.Pays.AwardFor(grid.Count(scatter));
        }

        private long ScatterLineBets(ScatterAwardModel award)
        {
            return award == null ? 0 : CreditMath.Multiply(award.TotalBetMultiplier, machine.PaylineCount);
        }

        private long RandomWilds(long lines, ScatterAwardModel award)
        {
            RandomWildRules rules = features.RandomWilds;
            bool awardPays = award != null && (award.TotalBetMultiplier > 0 || award.FreeSpins > 0);
            if (rules == null || lines > 0 || awardPays || random.Next(1000) >= rules.ChancePerMille)
            {
                return 0;
            }

            tally.WildTriggers++;
            bool treasuryBefore = TreasuryOpens();
            grid.RegularCells(candidates);
            int count = rules.MinWilds + random.Next(rules.MaxWilds - rules.MinWilds + 1);
            for (int placed = 0; placed < count && candidates.Count > 0; placed++)
            {
                int pick = random.Next(candidates.Count);
                grid.SetCell(candidates[pick], wild);
                candidates.RemoveAt(pick);
            }

            if (treasuryBefore && !TreasuryOpens())
            {
                tally.TreasuriesCancelled++;
            }

            return CreditMath.Multiply(grid.LinePay(), lineBet);
        }

        private bool TreasuryOpens()
        {
            TreasuryRules rules = features.Treasury;
            return rules != null && grid.OnEveryReel(rules.KeySymbol, rules.KeyReels);
        }

        private long Treasury()
        {
            if (!TreasuryOpens())
            {
                return 0;
            }

            tally.TreasuryRounds++;
            return CreditMath.Multiply(TreasuryRoundTotalBets(features.Treasury), totalBet);
        }

        // The game's procedure as written: fill, shuffle, swap a credit urn to the front, then open until an eye gets through
        private long TreasuryRoundTotalBets(TreasuryRules rules)
        {
            var kinds = new int[rules.Urns];
            var values = new int[rules.Urns];
            int next = Fill(kinds, 0, rules.Eyes, 1);
            next = Fill(kinds, next, rules.Shields, 2);
            next = Fill(kinds, next, rules.Multipliers, 3);
            for (int urn = next; urn < rules.Urns; urn++)
            {
                values[urn] = WeightedCredit(rules);
            }

            Shuffle(kinds, values);
            if (kinds[0] != 0)
            {
                SwapFirstWithCredit(kinds, values);
            }

            return Open(kinds, values);
        }

        private static int Fill(int[] kinds, int start, int count, int kind)
        {
            for (int urn = start; urn < start + count; urn++)
            {
                kinds[urn] = kind;
            }

            return start + count;
        }

        private int WeightedCredit(TreasuryRules rules)
        {
            int total = 0;
            foreach (int weight in rules.CreditWeights)
            {
                total += weight;
            }

            int roll = random.Next(total);
            for (int index = 0; index < rules.CreditValues.Count; index++)
            {
                roll -= rules.CreditWeights[index];
                if (roll < 0)
                {
                    return rules.CreditValues[index];
                }
            }

            return rules.CreditValues[rules.CreditValues.Count - 1];
        }

        private void Shuffle(int[] kinds, int[] values)
        {
            for (int urn = kinds.Length - 1; urn > 0; urn--)
            {
                int swap = random.Next(urn + 1);
                (kinds[urn], kinds[swap]) = (kinds[swap], kinds[urn]);
                (values[urn], values[swap]) = (values[swap], values[urn]);
            }
        }

        private void SwapFirstWithCredit(int[] kinds, int[] values)
        {
            int credits = 0;
            foreach (int kind in kinds)
            {
                if (kind == 0)
                {
                    credits++;
                }
            }

            int pick = random.Next(credits);
            for (int urn = 1; urn < kinds.Length; urn++)
            {
                if (kinds[urn] != 0)
                {
                    continue;
                }

                if (pick == 0)
                {
                    (kinds[0], kinds[urn]) = (kinds[urn], kinds[0]);
                    (values[0], values[urn]) = (values[urn], values[0]);
                    return;
                }

                pick--;
            }
        }

        private static long Open(int[] kinds, int[] values)
        {
            long credits = 0;
            long multiplier = 1;
            int shields = 0;
            for (int urn = 0; urn < kinds.Length; urn++)
            {
                if (kinds[urn] == 0)
                {
                    credits += values[urn];
                }
                else if (kinds[urn] == 2)
                {
                    shields++;
                }
                else if (kinds[urn] == 3)
                {
                    multiplier++;
                }
                else if (shields > 0)
                {
                    shields--;
                }
                else
                {
                    break;
                }
            }

            return credits * multiplier;
        }

        private void PayJackpot()
        {
            int tier = JackpotTier();
            if (tier < 0)
            {
                return;
            }

            tally.JackpotHits[tier]++;
            JackpotTierRules rules = features.Jackpots[tier];
            if (rules.Kind == JackpotKind.Fixed)
            {
                tally.Jackpots += rules.Seed;
                return;
            }

            tally.Jackpots += pools[tier] / features.PoolUnitsPerCredit;
            pools[tier] = rules.Seed * features.PoolUnitsPerCredit;
        }

        private int JackpotTier()
        {
            if (features.Jackpots.Count == 0)
            {
                return -1;
            }

            int symbols = grid.Count(features.JackpotSymbol);
            for (int tier = features.Jackpots.Count - 1; tier >= 0; tier--)
            {
                if (symbols >= features.Jackpots[tier].SymbolCount)
                {
                    return tier;
                }
            }

            return -1;
        }

        private long FreeSpinRound(ScatterAwardModel award)
        {
            if (award == null || award.FreeSpins <= 0)
            {
                return 0;
            }

            tally.FreeSpinRounds++;
            FreeSpinRules rules = features.FreeSpins;
            int relic = rules.ExpandingRelic ? random.Next(rules.RelicPool.Count) : -1;
            long remaining = award.FreeSpins;
            long paid = 0;
            bool retriggered = false;
            while (remaining > 0)
            {
                remaining--;
                tally.FreeSpinsPlayed++;
                DrawStops();
                grid.Fill(stops);
                ScatterAwardModel again = Award();
                long lineBets = grid.LinePay() + ScatterLineBets(again) + RelicLineBets(rules, relic);
                paid += CreditMath.Multiply(CreditMath.Multiply(lineBets, rules.Multiplier), lineBet);
                PayJackpot();
                if (again != null && again.FreeSpins > 0)
                {
                    remaining += again.FreeSpins;
                    retriggered = true;
                }
            }

            if (retriggered)
            {
                tally.Retriggered++;
            }

            return paid;
        }

        private long RelicLineBets(FreeSpinRules rules, int poolIndex)
        {
            if (poolIndex < 0)
            {
                return 0;
            }

            int symbol = rules.RelicPool[poolIndex];
            int reels = 0;
            for (int reel = 0; reel < machine.Reels; reel++)
            {
                if (grid.CountOnReel(symbol, reel) > 0)
                {
                    reels++;
                }
            }

            return CreditMath.Multiply(rules.RelicPay(poolIndex, reels), machine.PaylineCount);
        }

        private static int FindWild(MachineModel machine)
        {
            for (int symbol = 0; symbol < machine.Symbols.Count; symbol++)
            {
                if (machine.Symbols[symbol].Role == SymbolRole.Wild)
                {
                    return symbol;
                }
            }

            return -1;
        }

        private FeatureSimulation Result(long paidSpins, ulong seed, SampleMoments returns)
        {
            string sample = $"{paidSpins} seeded paid spins of {machine.Name} at line bet {lineBet} (SplitMix64 seed {seed}), with every feature they lead to";
            Rational bet = totalBet;
            Rational rtp = returns.Mean().Value / bet;
            double standardError = returns.StandardErrorOfMean().Value / totalBet;
            var provenance = new Provenance("RTP = mean credits returned per paid spin (jackpots excluded) / total bet", sample, sample, "Sampled; see the confidence interval.", ResultKind.Simulated);
            ConfidenceInterval interval = ConfidenceInterval.NormalMean(rtp.ToDouble(), standardError, paidSpins, null);
            return new FeatureSimulation(paidSpins, lineBet, tally.Wagered, tally.Base, tally.Wilds, tally.Treasury, tally.FreeSpins, tally.Jackpots, tally.WildTriggers, tally.TreasuryRounds, tally.TreasuriesCancelled, tally.FreeSpinRounds, tally.FreeSpinsPlayed, tally.Retriggered, tally.JackpotHits, new MathResult<Rational>(rtp, provenance), interval, sample);
        }

        private sealed class Tally
        {
            public long Wagered;
            public long Base;
            public long Wilds;
            public long Treasury;
            public long FreeSpins;
            public long Jackpots;
            public long WildTriggers;
            public long TreasuryRounds;
            public long TreasuriesCancelled;
            public long FreeSpinRounds;
            public long FreeSpinsPlayed;
            public long Retriggered;
            public readonly long[] JackpotHits;

            public Tally(int tiers)
            {
                JackpotHits = new long[tiers];
            }
        }
    }
}
