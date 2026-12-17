using System.Collections.Generic;
using System.Numerics;

namespace SlotMathLab
{
    public sealed class RandomWildAnalysis
    {
        public readonly RandomWildRules Rules;
        public readonly CalculationMethod Method;
        // P(a base-game spin is eligible: it pays nothing and awards no free spins)
        public readonly MathResult<Rational> Eligible;
        public readonly MathResult<Rational> TriggerProbability;
        // Wilds actually placed when triggered (fewer than drawn if the grid has too few regular cells)
        public readonly DiscreteDistribution WildsPlaced;
        // Expected wilds placed on each reel when triggered
        public readonly IReadOnlyList<MathResult<Rational>> WildsPerReel;
        // P(a triggered spin then pays)
        public readonly MathResult<Rational> WinWhenTriggered;
        // Expected added line pay, in line bets
        public readonly MathResult<Rational> ExtraPayWhenTriggered;
        public readonly MathResult<Rational> ExtraPayPerPaidSpin;
        public readonly MathResult<Rational> Rtp;
        // P(per paid spin) that the wilds burn every key on a key reel and so cancel a Treasury the reels had opened
        public readonly MathResult<Rational> TreasuryCancelled;
        // Net change to RTP: added line pays minus the value of the Treasury rounds the wilds cancel
        public readonly MathResult<Rational> NetRtp;
        // Sampling intervals; null when exact
        public readonly ConfidenceInterval NetRtpInterval;
        public readonly ConfidenceInterval RtpInterval;
        public readonly ConfidenceInterval TreasuryCancelledInterval;
        public readonly BigInteger Evaluations;
        public readonly IReadOnlyList<string> Rule;

        public RandomWildAnalysis(RandomWildRules rules, CalculationMethod method, MathResult<Rational> eligible, MathResult<Rational> triggerProbability, DiscreteDistribution wildsPlaced, IReadOnlyList<MathResult<Rational>> wildsPerReel, MathResult<Rational> winWhenTriggered, MathResult<Rational> extraPayWhenTriggered, MathResult<Rational> extraPayPerPaidSpin, MathResult<Rational> rtp, MathResult<Rational> treasuryCancelled, MathResult<Rational> netRtp, ConfidenceInterval netRtpInterval, ConfidenceInterval rtpInterval, ConfidenceInterval treasuryCancelledInterval, BigInteger evaluations, IReadOnlyList<string> rule)
        {
            Rules = rules;
            Method = method;
            Eligible = eligible;
            TriggerProbability = triggerProbability;
            WildsPlaced = wildsPlaced;
            WildsPerReel = ReadOnly.Copy(wildsPerReel);
            WinWhenTriggered = winWhenTriggered;
            ExtraPayWhenTriggered = extraPayWhenTriggered;
            ExtraPayPerPaidSpin = extraPayPerPaidSpin;
            Rtp = rtp;
            TreasuryCancelled = treasuryCancelled;
            NetRtp = netRtp;
            NetRtpInterval = netRtpInterval;
            RtpInterval = rtpInterval;
            TreasuryCancelledInterval = treasuryCancelledInterval;
            Evaluations = evaluations;
            Rule = ReadOnly.Copy(rule);
        }
    }

    // Random wilds change the grid after the stop, so their value depends on the whole grid, not on one line at a time.
    // Small machines are enumerated exactly (every stop combination, wild count and placement); larger ones are sampled
    // with a conditional estimator: each eligible sampled spin is given one random placement and weighted by the
    // trigger chance, which is exact, instead of waiting for the chance to come up.
    public static class RandomWildAnalyzer
    {
        // treasuryPayout: the exact expected Treasury round pay in total bets (0 when the machine has no Treasury)
        public static RandomWildAnalysis Analyze(MachineModel machine, FeatureRules features, Rational treasuryPayout, long evaluationLimit, long samples, ulong seed)
        {
            RandomWildRules rules = features.RandomWilds;
            if (rules == null)
            {
                return null;
            }

            int wild = WildSymbol(machine);
            BigInteger cost = StopEnumerator.CombinationCount(machine, FullOutcomeEnumerator.AllReels(machine)) * PlacementsPerGrid(machine, rules);
            var tally = new WildTally(machine, features, wild, treasuryPayout);
            if (cost <= evaluationLimit)
            {
                StopEnumerator.ForEach(machine, FullOutcomeEnumerator.AllReels(machine), long.MaxValue, tally.Enumerate);
                return tally.ExactResult(cost);
            }

            var random = new SeededRandomSource(seed);
            var stops = new int[machine.Reels];
            for (long sample = 0; sample < samples; sample++)
            {
                for (int reel = 0; reel < machine.Reels; reel++)
                {
                    stops[reel] = random.Next(machine.StripLength(reel));
                }

                tally.Sample(stops, random);
            }

            return tally.SampledResult(samples, seed);
        }

        private static int WildSymbol(MachineModel machine)
        {
            for (int symbol = 0; symbol < machine.Symbols.Count; symbol++)
            {
                if (machine.Symbols[symbol].Role == SymbolRole.Wild)
                {
                    return symbol;
                }
            }

            throw new MathInputException($"{machine.Name} has random wilds but no wild symbol.");
        }

        // Upper bound on placements to try per grid: every subset of each allowed size of the whole window
        private static BigInteger PlacementsPerGrid(MachineModel machine, RandomWildRules rules)
        {
            int cells = machine.Reels * machine.Rows;
            BigInteger placements = BigInteger.Zero;
            for (int wilds = rules.MinWilds; wilds <= rules.MaxWilds; wilds++)
            {
                placements += Combinatorics.Choose(cells, System.Math.Min(wilds, cells));
            }

            return placements;
        }

        // Accumulates one grid at a time; exact sums are rationals, sampled sums are moments
        private sealed class WildTally
        {
            private readonly MachineModel machine;
            private readonly FeatureRules features;
            private readonly RandomWildRules rules;
            private readonly int wild;
            private readonly FeatureGrid grid;
            private readonly List<int> candidates = new List<int>();
            private readonly int[] chosen;
            private readonly Rational countWeight;

            private long grids;
            private long eligibleGrids;
            private Rational extraPay = Rational.Zero;
            private Rational wins = Rational.Zero;
            private Rational cancelled = Rational.Zero;
            private readonly Dictionary<int, Rational> placed = new Dictionary<int, Rational>();
            private readonly Rational[] perReel;
            private readonly SampleMoments extraMoments;
            private readonly SampleMoments cancelMoments;
            private readonly SampleMoments netMoments;
            private readonly Rational treasuryPayout;

            public WildTally(MachineModel machine, FeatureRules features, int wild, Rational treasuryPayout)
            {
                this.treasuryPayout = treasuryPayout;
                this.machine = machine;
                this.features = features;
                rules = features.RandomWilds;
                this.wild = wild;
                grid = new FeatureGrid(machine);
                chosen = new int[System.Math.Max(rules.MaxWilds, 1)];
                countWeight = new Rational(1, rules.MaxWilds - rules.MinWilds + 1);
                perReel = new Rational[machine.Reels];
                for (int reel = 0; reel < perReel.Length; reel++)
                {
                    perReel[reel] = Rational.Zero;
                }

                extraMoments = new SampleMoments("random wild extra line pay x eligible", ResultKind.Simulated);
                cancelMoments = new SampleMoments("Treasury cancelled by random wilds", ResultKind.Simulated);
                netMoments = new SampleMoments("random wild net change in line bets x Treasury pay denominator", ResultKind.Simulated);
            }

            public void Enumerate(int[] stops)
            {
                grids++;
                grid.Fill(stops);
                if (!Eligible())
                {
                    return;
                }

                eligibleGrids++;
                bool treasuryBefore = TreasuryOpens();
                grid.RegularCells(candidates);
                for (int drawn = rules.MinWilds; drawn <= rules.MaxWilds; drawn++)
                {
                    int count = System.Math.Min(drawn, candidates.Count);
                    Rational weight = countWeight / new Rational(Combinatorics.Choose(candidates.Count, count), 1);
                    EnumerateSubsets(0, 0, count, weight, treasuryBefore);
                }
            }

            private void EnumerateSubsets(int start, int depth, int count, Rational weight, bool treasuryBefore)
            {
                if (depth == count)
                {
                    Record(count, weight, treasuryBefore);
                    return;
                }

                for (int index = start; index <= candidates.Count - (count - depth); index++)
                {
                    chosen[depth] = candidates[index];
                    EnumerateSubsets(index + 1, depth + 1, count, weight, treasuryBefore);
                }
            }

            private void Record(int count, Rational weight, bool treasuryBefore)
            {
                var saved = new int[count];
                for (int place = 0; place < count; place++)
                {
                    saved[place] = grid.GetCell(chosen[place]);
                    grid.SetCell(chosen[place], wild);
                    perReel[chosen[place] / machine.Rows] += weight;
                }

                long pay = grid.LinePay();
                extraPay += weight * pay;
                if (pay > 0)
                {
                    wins += weight;
                }

                if (treasuryBefore && !TreasuryOpens())
                {
                    cancelled += weight;
                }

                placed.TryGetValue(count, out Rational seen);
                placed[count] = seen + weight;
                for (int place = 0; place < count; place++)
                {
                    grid.SetCell(chosen[place], saved[place]);
                }
            }

            public void Sample(int[] stops, SeededRandomSource random)
            {
                grids++;
                grid.Fill(stops);
                if (!Eligible())
                {
                    extraMoments.Add(0);
                    cancelMoments.Add(0);
                    netMoments.Add(0);
                    return;
                }

                eligibleGrids++;
                bool treasuryBefore = TreasuryOpens();
                grid.RegularCells(candidates);
                int drawn = rules.MinWilds + random.Next(rules.MaxWilds - rules.MinWilds + 1);
                int count = System.Math.Min(drawn, candidates.Count);
                for (int place = 0; place < count; place++)
                {
                    int pick = place + random.Next(candidates.Count - place);
                    (candidates[place], candidates[pick]) = (candidates[pick], candidates[place]);
                    chosen[place] = candidates[place];
                }

                Rational before = extraPay;
                Rational cancelledBefore = cancelled;
                Record(count, Rational.One, treasuryBefore);
                long pay = (long)(extraPay - before).Numerator;
                int lost = cancelled > cancelledBefore ? 1 : 0;
                extraMoments.Add(pay);
                cancelMoments.Add(lost);
                netMoments.Add(NetScaled(pay, lost));
            }

            // pay - lost x Treasury pay x paylines, in line bets, times the Treasury pay's denominator so it stays whole
            private long NetScaled(long pay, int lost)
            {
                BigInteger denominator = treasuryPayout.Denominator;
                BigInteger lostValue = treasuryPayout.Numerator * machine.PaylineCount * lost;
                return checked((long)(pay * denominator - lostValue));
            }

            private bool Eligible()
            {
                if (grid.LinePay() > 0)
                {
                    return false;
                }

                int scatter = machine.Pays.ScatterSymbol;
                if (scatter < 0)
                {
                    return true;
                }

                ScatterAwardModel award = machine.Pays.AwardFor(grid.Count(scatter));
                return award == null || (award.TotalBetMultiplier == 0 && award.FreeSpins == 0);
            }

            private bool TreasuryOpens()
            {
                TreasuryRules treasury = features.Treasury;
                return treasury != null && grid.OnEveryReel(treasury.KeySymbol, treasury.KeyReels);
            }

            public RandomWildAnalysis ExactResult(BigInteger cost)
            {
                var space = new Provenance(
                    "Every stop combination, then every allowed wild count (equally likely) and every placement of that many wilds on the regular cells (equally likely)",
                    $"{machine.Name}: {grids} stop combinations, {eligibleGrids} eligible",
                    $"{grids} equally likely stop combinations x wild count x placement",
                    "Exact fraction; no rounding.",
                    ResultKind.Exact);
                Rational eligible = new Rational(eligibleGrids, grids);
                Rational chance = new Rational(rules.ChancePerMille, 1000);
                Rational eligibleWeight = new Rational(eligibleGrids, 1);
                MathResult<Rational> eligibleResult = Make(eligible, "P(eligible) = eligible stop combinations / all", space);
                MathResult<Rational> perTrigger = eligibleGrids == 0 ? Make(Rational.Zero, "no eligible grid", space) : Make(extraPay / eligibleWeight, "E[added line pay | triggered] = sum over eligible grids and placements of weight x pay / eligible grids", space);
                MathResult<Rational> perPaid = Make(extraPay / new Rational(grids, 1) * chance, "E[added pay per paid spin] = chance x sum of weight x pay / all grids", space);
                return new RandomWildAnalysis(
                    rules,
                    CalculationMethod.ExactEnumerated,
                    eligibleResult,
                    Make(eligible * chance, "P(trigger) = chance x P(eligible)", space),
                    PlacedDistribution(space, eligibleWeight),
                    PerReel(space, eligibleWeight),
                    eligibleGrids == 0 ? Make(Rational.Zero, "no eligible grid", space) : Make(wins / eligibleWeight, "P(pays | triggered)", space),
                    perTrigger,
                    perPaid,
                    Make(perPaid.Value / machine.PaylineCount, "random wild RTP = E[added pay per paid spin] / paylines", space),
                    Make(cancelled / new Rational(grids, 1) * chance, "P(Treasury cancelled per paid spin) = chance x weighted share of grids whose wilds burn a key reel's only keys", space),
                    Make(perPaid.Value / machine.PaylineCount - cancelled / new Rational(grids, 1) * chance * treasuryPayout, "net RTP change = added pay / paylines - P(Treasury cancelled) x E[Treasury pay]", space),
                    null,
                    null,
                    null,
                    cost,
                    RuleText());
            }

            public RandomWildAnalysis SampledResult(long samples, ulong seed)
            {
                string sample = $"{samples} seeded random base-game spins of {machine.Name} (SplitMix64 seed {seed}), one random placement per eligible spin";
                var space = new Provenance("Conditional Monte Carlo: chance x mean of (eligible x pay of one random placement)", sample, sample, "Sampled; see the confidence interval.", ResultKind.Simulated);
                Rational chance = new Rational(rules.ChancePerMille, 1000);
                Rational eligibleWeight = new Rational(System.Math.Max(eligibleGrids, 1), 1);
                MathResult<Rational> extraMean = extraMoments.Mean();
                MathResult<Rational> perPaid = Make(extraMean.Value * chance, "E[added pay per paid spin] = chance x sample mean of eligible x pay", space);
                Rational paylines = machine.PaylineCount;
                double scale = chance.ToDouble() / paylines.ToDouble();
                ConfidenceInterval rtpInterval = ConfidenceInterval.NormalMean(perPaid.Value.ToDouble() / paylines.ToDouble(), extraMoments.StandardErrorOfMean().Value * scale, samples, null);
                MathResult<Rational> cancelMean = cancelMoments.Mean();
                ConfidenceInterval cancelInterval = ConfidenceInterval.WilsonProportion((long)(cancelMean.Value * samples).Numerator, samples).Scaled(chance.ToDouble(), "scaled by the exact trigger chance");
                return new RandomWildAnalysis(
                    rules,
                    CalculationMethod.MonteCarloEstimate,
                    Make(new Rational(eligibleGrids, samples), "P(eligible) = eligible sampled spins / samples", space),
                    Make(new Rational(eligibleGrids, samples) * chance, "P(trigger) = chance x sampled P(eligible)", space),
                    PlacedDistribution(space, eligibleWeight),
                    PerReel(space, eligibleWeight),
                    Make(wins / eligibleWeight, "share of sampled placements that pay", space),
                    Make(extraPay / eligibleWeight, "mean added line pay over sampled placements", space),
                    perPaid,
                    Make(perPaid.Value / paylines, "random wild RTP = E[added pay per paid spin] / paylines", space),
                    Make(cancelMean.Value * chance, "P(Treasury cancelled per paid spin) = chance x sampled share", space),
                    Make(netMoments.Mean().Value * chance / new Rational(treasuryPayout.Denominator, 1) / paylines, "net RTP change = chance x mean of (pay - cancelled x E[Treasury pay] x paylines) / paylines", space),
                    NetInterval(samples, chance, paylines),
                    rtpInterval,
                    cancelInterval,
                    new BigInteger(samples),
                    RuleText());
            }

            private ConfidenceInterval NetInterval(long samples, Rational chance, Rational paylines)
            {
                double scale = chance.ToDouble() / (double)treasuryPayout.Denominator / paylines.ToDouble();
                double mean = netMoments.Mean().Value.ToDouble() * scale;
                return ConfidenceInterval.NormalMean(mean, netMoments.StandardErrorOfMean().Value * scale, samples, null);
            }

            private DiscreteDistribution PlacedDistribution(Provenance space, Rational eligibleWeight)
            {
                var outcomes = new List<Outcome>();
                foreach (KeyValuePair<int, Rational> count in placed)
                {
                    outcomes.Add(new Outcome(count.Key, count.Value / eligibleWeight));
                }

                if (outcomes.Count == 0)
                {
                    return DiscreteDistribution.Certain(Rational.Zero, space);
                }

                return DiscreteDistribution.Create(outcomes, space);
            }

            private List<MathResult<Rational>> PerReel(Provenance space, Rational eligibleWeight)
            {
                var reels = new List<MathResult<Rational>>();
                foreach (Rational wilds in perReel)
                {
                    reels.Add(Make(wilds / eligibleWeight, "E[wilds placed on the reel | triggered]", space));
                }

                return reels;
            }

            private static MathResult<Rational> Make(Rational value, string formula, Provenance space)
            {
                return new MathResult<Rational>(value, Provenance.Combine(formula, space.Inputs, space.Precision, space.Kind, new[] { space }));
            }

            private List<string> RuleText()
            {
                return new List<string>
                {
                    "Eligible: a base-game spin whose line and scatter wins are 0 and that awards no free spins (a jackpot alone still counts as losing: it is judged before jackpots are paid).",
                    $"Chance {rules.ChancePerMille} in 1000 per eligible spin; then {rules.MinWilds} to {rules.MaxWilds} wilds, each count equally likely.",
                    "Wilds go on distinct regular cells chosen uniformly; wilds, scatters and jackpot symbols are never replaced, so scatter and jackpot results do not change.",
                    "The lines are evaluated again; the Treasury is judged on the changed grid, so burning every key on a key reel cancels it.",
                    "Never on free spins.",
                };
            }
        }
    }
}
