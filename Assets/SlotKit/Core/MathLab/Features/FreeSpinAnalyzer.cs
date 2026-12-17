using System.Collections.Generic;

namespace SlotMathLab
{
    // One relic symbol: how often each reel shows it, how many reels it covers and what it pays per free spin
    public sealed class RelicAnalysis
    {
        public readonly int Symbol;
        public readonly MathResult<Rational> SelectionProbability;
        // P(reel's window shows the relic), per reel
        public readonly IReadOnlyList<MathResult<Rational>> ReelProbabilities;
        // Reels showing the relic on one free spin
        public readonly DiscreteDistribution ReelsShowing;
        public readonly MathResult<Rational> PayProbability;
        // Expected relic pay per free spin, in line bets, before the free spin multiplier
        public readonly MathResult<Rational> ExpectedPay;
        // The same if wilds also counted as the relic; the game does not count them, so the gap is what that rule costs
        public readonly MathResult<Rational> ExpectedPayIfWildsCounted;

        public RelicAnalysis(int symbol, MathResult<Rational> selectionProbability, IReadOnlyList<MathResult<Rational>> reelProbabilities, DiscreteDistribution reelsShowing, MathResult<Rational> payProbability, MathResult<Rational> expectedPay, MathResult<Rational> expectedPayIfWildsCounted)
        {
            Symbol = symbol;
            SelectionProbability = selectionProbability;
            ReelProbabilities = ReadOnly.Copy(reelProbabilities);
            ReelsShowing = reelsShowing;
            PayProbability = payProbability;
            ExpectedPay = expectedPay;
            ExpectedPayIfWildsCounted = expectedPayIfWildsCounted;
        }
    }

    // A free spin round started by one scatter award
    public sealed class FreeSpinAwardAnalysis
    {
        public readonly ScatterAwardModel Award;
        public readonly MathResult<Rational> Probability;
        public readonly MathResult<Rational> ExpectedSpins;
        public readonly MathResult<Rational> RetriggerProbability;
        // Expected pay of the whole round, in total bets, jackpots excluded
        public readonly MathResult<Rational> ExpectedPayout;

        public FreeSpinAwardAnalysis(ScatterAwardModel award, MathResult<Rational> probability, MathResult<Rational> expectedSpins, MathResult<Rational> retriggerProbability, MathResult<Rational> expectedPayout)
        {
            Award = award;
            Probability = probability;
            ExpectedSpins = expectedSpins;
            RetriggerProbability = retriggerProbability;
            ExpectedPayout = expectedPayout;
        }
    }

    public sealed class FreeSpinAnalysis
    {
        public readonly FreeSpinRules Rules;
        public readonly MathResult<Rational> TriggerProbability;
        public readonly IReadOnlyList<FreeSpinAwardAnalysis> Awards;
        // Expected free spins awarded by one spin (base or free): the retrigger mean
        public readonly MathResult<Rational> SpinsAwardedPerSpin;
        public readonly MathResult<Rational> ExpectedSpinsPerRound;
        public readonly MathResult<Rational> RetriggerProbability;
        // Expected free spins played per paid spin: the jackpot analysis uses it
        public readonly MathResult<Rational> FreeSpinsPerPaidSpin;
        // Per free spin, in line bets, after the multiplier and averaged over the relic
        public readonly MathResult<Rational> LinePayPerSpin;
        public readonly MathResult<Rational> ScatterPayPerSpin;
        public readonly MathResult<Rational> RelicPayPerSpin;
        public readonly MathResult<Rational> PayPerSpin;
        public readonly IReadOnlyList<RelicAnalysis> Relics;
        public readonly MathResult<Rational> ExpectedRoundPayout;
        // Share of every paid bet returned by free spins, jackpots excluded
        public readonly MathResult<Rational> Rtp;
        public readonly IReadOnlyList<string> Rule;

        public FreeSpinAnalysis(FreeSpinRules rules, MathResult<Rational> triggerProbability, IReadOnlyList<FreeSpinAwardAnalysis> awards, MathResult<Rational> spinsAwardedPerSpin, MathResult<Rational> expectedSpinsPerRound, MathResult<Rational> retriggerProbability, MathResult<Rational> freeSpinsPerPaidSpin, MathResult<Rational> linePayPerSpin, MathResult<Rational> scatterPayPerSpin, MathResult<Rational> relicPayPerSpin, MathResult<Rational> payPerSpin, IReadOnlyList<RelicAnalysis> relics, MathResult<Rational> expectedRoundPayout, MathResult<Rational> rtp, IReadOnlyList<string> rule)
        {
            Rules = rules;
            TriggerProbability = triggerProbability;
            Awards = ReadOnly.Copy(awards);
            SpinsAwardedPerSpin = spinsAwardedPerSpin;
            ExpectedSpinsPerRound = expectedSpinsPerRound;
            RetriggerProbability = retriggerProbability;
            FreeSpinsPerPaidSpin = freeSpinsPerPaidSpin;
            LinePayPerSpin = linePayPerSpin;
            ScatterPayPerSpin = scatterPayPerSpin;
            RelicPayPerSpin = relicPayPerSpin;
            PayPerSpin = payPerSpin;
            Relics = ReadOnly.Copy(relics);
            ExpectedRoundPayout = expectedRoundPayout;
            Rtp = rtp;
            Rule = ReadOnly.Copy(rule);
        }
    }

    // Free spins use the same reels as the base game, so every free spin is an independent copy of a base spin with
    // no random wilds and no Treasury. If one spin awards mu free spins on average (mu < 1), a round started with N
    // spins plays N / (1 - mu) on average (each spin adds mu more), and by Wald's identity its expected pay is that
    // count times the expected pay of one free spin. The relic is fixed for the round and independent of the scatters.
    public static class FreeSpinAnalyzer
    {
        private const string ExactPrecision = "Exact fraction; no rounding.";

        // Null when the machine awards no free spins
        public static FreeSpinAnalysis Analyze(MachineModel machine, FeatureRules features, BaseGameRtpResult baseGame)
        {
            ScatterAnalysis scatter = baseGame.Scatter;
            if (scatter == null || scatter.ExpectedFreeSpins.Value.IsZero)
            {
                return null;
            }

            FreeSpinRules rules = features.FreeSpins;
            MathResult<Rational> mu = scatter.ExpectedFreeSpins;
            if (mu.Value >= Rational.One)
            {
                throw new MathInputException($"One spin awards {mu.Value} free spins on average; a round would never end on average, so its value is unbounded.");
            }

            Rational paylines = machine.PaylineCount;
            Rational multiplier = rules.Multiplier;
            MathResult<Rational> lines = Scaled(baseGame.Lines.ExpectedPay, multiplier, "E[line pay per free spin] = multiplier x E[line pay of a spin]");
            MathResult<Rational> scatterPay = Scaled(scatter.ExpectedPay, multiplier * paylines, "E[scatter pay per free spin] = multiplier x E[scatter pay] x paylines, in line bets");
            List<RelicAnalysis> relics = Relics(machine, rules);
            MathResult<Rational> relic = RelicMean(relics, multiplier);
            MathResult<Rational> perSpin = ExpectedValues.Sum("expected pay of one free spin in line bets", lines, scatterPay, relic);
            Rational roundScale = Rational.One / (Rational.One - mu.Value);
            var awards = Awards(scatter, perSpin, roundScale, paylines);
            MathResult<Rational> trigger = Trigger(scatter);
            MathResult<Rational> roundSpins = Derived(mu.Value / trigger.Value * roundScale, "E[spins per round] = (E[spins awarded per spin] / P(trigger)) / (1 - mu)", new[] { mu.Provenance, trigger.Provenance });
            MathResult<Rational> perPaid = Derived(mu.Value * roundScale, "E[free spins per paid spin] = mu / (1 - mu)", new[] { mu.Provenance });
            MathResult<Rational> roundPay = Derived(roundSpins.Value * perSpin.Value / paylines, "E[round pay | triggered] = E[spins per round] x E[pay per free spin] / paylines, in total bets", new[] { roundSpins.Provenance, perSpin.Provenance });
            MathResult<Rational> rtp = Derived(perPaid.Value * perSpin.Value / paylines, "free spin RTP = E[free spins per paid spin] x E[pay per free spin] / paylines", new[] { perPaid.Provenance, perSpin.Provenance });
            return new FreeSpinAnalysis(rules, trigger, awards, mu, roundSpins, RetriggerOverall(awards, trigger), perPaid, lines, scatterPay, relic, perSpin, relics, roundPay, rtp, RuleText(rules));
        }

        private static List<FreeSpinAwardAnalysis> Awards(ScatterAnalysis scatter, MathResult<Rational> perSpin, Rational roundScale, Rational paylines)
        {
            Rational retrigger = Trigger(scatter).Value;
            var awards = new List<FreeSpinAwardAnalysis>();
            foreach (ScatterAwardOdds odds in scatter.Awards)
            {
                if (odds.Award.FreeSpins <= 0)
                {
                    continue;
                }

                Rational spins = odds.Award.FreeSpins * roundScale;
                Rational noRetrigger = (Rational.One - retrigger).Pow(odds.Award.FreeSpins);
                var sources = new[] { odds.Probability.Provenance, scatter.ExpectedFreeSpins.Provenance };
                awards.Add(new FreeSpinAwardAnalysis(
                    odds.Award,
                    odds.Probability,
                    Derived(spins, $"E[spins] = {odds.Award.FreeSpins} / (1 - mu)", sources),
                    Derived(Rational.One - noRetrigger, $"P(at least one retrigger) = 1 - (1 - P(trigger))^{odds.Award.FreeSpins}: no retrigger means none in the first {odds.Award.FreeSpins} spins", sources),
                    Derived(spins * perSpin.Value / paylines, "E[round pay] = E[spins] x E[pay per free spin] / paylines (Wald's identity)", new[] { odds.Probability.Provenance, perSpin.Provenance })));
            }

            return awards;
        }

        // Only awards that give free spins start a round
        private static MathResult<Rational> Trigger(ScatterAnalysis scatter)
        {
            Rational trigger = Rational.Zero;
            var sources = new List<Provenance>();
            foreach (ScatterAwardOdds odds in scatter.Awards)
            {
                if (odds.Award.FreeSpins > 0)
                {
                    trigger += odds.Probability.Value;
                    sources.Add(odds.Probability.Provenance);
                }
            }

            return Derived(trigger, "P(free spins) = sum of P(award) over awards that give free spins; awards exclude each other", sources);
        }

        private static MathResult<Rational> RetriggerOverall(List<FreeSpinAwardAnalysis> awards, MathResult<Rational> trigger)
        {
            Rational weighted = Rational.Zero;
            var sources = new List<Provenance>();
            foreach (FreeSpinAwardAnalysis award in awards)
            {
                weighted += award.Probability.Value * award.RetriggerProbability.Value;
                sources.Add(award.RetriggerProbability.Provenance);
            }

            return Derived(weighted / trigger.Value, "P(a round retriggers) = sum of P(award) x P(retrigger | award) / P(trigger)", sources);
        }

        private static List<RelicAnalysis> Relics(MachineModel machine, FreeSpinRules rules)
        {
            var relics = new List<RelicAnalysis>();
            if (!rules.ExpandingRelic)
            {
                return relics;
            }

            int wild = FindWild(machine);
            var selection = new Rational(1, rules.RelicPool.Count);
            for (int poolIndex = 0; poolIndex < rules.RelicPool.Count; poolIndex++)
            {
                relics.Add(Relic(machine, rules, poolIndex, wild, selection));
            }

            return relics;
        }

        private static RelicAnalysis Relic(MachineModel machine, FreeSpinRules rules, int poolIndex, int wild, Rational selection)
        {
            int symbol = rules.RelicPool[poolIndex];
            SymbolSet relicSet = SymbolSet.Single(machine, symbol);
            var reels = new List<MathResult<Rational>>();
            for (int reel = 0; reel < machine.Reels; reel++)
            {
                reels.Add(MultiReelAnalyzer.Anywhere(machine, relicSet, reel));
            }

            DiscreteDistribution showing = ReelsShowing(machine, reels, relicSet.Name);
            Rational paylines = machine.PaylineCount;
            Rational pays = Rational.Zero;
            Rational expected = Rational.Zero;
            foreach (Outcome outcome in showing.Outcomes)
            {
                int pay = rules.RelicPay(poolIndex, (int)outcome.Value.Numerator);
                if (pay > 0)
                {
                    pays += outcome.Probability;
                    expected += outcome.Probability * pay * paylines;
                }
            }

            var sources = new[] { showing.Origin };
            var origin = new Provenance("P(relic drawn) = 1 / pool size", $"{rules.RelicPool.Count} pool symbols", "the relic draw at the start of a round", ExactPrecision, ResultKind.Exact);
            return new RelicAnalysis(
                symbol,
                new MathResult<Rational>(selection, origin),
                reels,
                showing,
                Derived(pays, "P(relic pays) = sum of P(k reels) over k with a pay", sources),
                Derived(expected, "E[relic pay] = sum of P(k reels) x pay(k) x paylines, in line bets", sources),
                IfWildsCounted(machine, rules, poolIndex, wild));
        }

        // The counterfactual where wilds also count as the relic: shows the size of the game's "relic only" rule
        private static MathResult<Rational> IfWildsCounted(MachineModel machine, FreeSpinRules rules, int poolIndex, int wild)
        {
            int symbol = rules.RelicPool[poolIndex];
            if (wild < 0)
            {
                return null;
            }

            SymbolSet both = SymbolSet.Of(machine, machine.Symbols[symbol].Id, machine.Symbols[wild].Id);
            var reels = new List<MathResult<Rational>>();
            for (int reel = 0; reel < machine.Reels; reel++)
            {
                reels.Add(MultiReelAnalyzer.Anywhere(machine, both, reel));
            }

            DiscreteDistribution showing = ReelsShowing(machine, reels, both.Name);
            Rational expected = Rational.Zero;
            foreach (Outcome outcome in showing.Outcomes)
            {
                expected += outcome.Probability * rules.RelicPay(poolIndex, (int)outcome.Value.Numerator) * machine.PaylineCount;
            }

            return Derived(expected, "Counterfactual E[relic pay] if a reel showing a wild also counted (the game does not count it)", new[] { showing.Origin });
        }

        // Reels are independent, so the number showing the set is a sum of independent Bernoulli variables
        private static DiscreteDistribution ReelsShowing(MachineModel machine, List<MathResult<Rational>> reels, string name)
        {
            var probabilities = new Rational[machine.Reels + 1];
            probabilities[0] = Rational.One;
            for (int reel = 0; reel < reels.Count; reel++)
            {
                Rational shows = reels[reel].Value;
                for (int count = reel + 1; count >= 0; count--)
                {
                    Rational stays = probabilities[count] * (Rational.One - shows);
                    Rational grows = count > 0 ? probabilities[count - 1] * shows : Rational.Zero;
                    probabilities[count] = stays + grows;
                }
            }

            var outcomes = new List<Outcome>();
            for (int count = 0; count < probabilities.Length; count++)
            {
                if (!probabilities[count].IsZero)
                {
                    outcomes.Add(new Outcome(count, probabilities[count]));
                }
            }

            var sources = new List<Provenance>();
            foreach (MathResult<Rational> reel in reels)
            {
                sources.Add(reel.Provenance);
            }

            Provenance origin = Provenance.Combine("P(k reels show it): convolution of independent per-reel Bernoulli(P(reel shows it))", name, ExactPrecision, ResultKind.Exact, sources);
            return DiscreteDistribution.Create(outcomes, origin);
        }

        private static MathResult<Rational> RelicMean(List<RelicAnalysis> relics, Rational multiplier)
        {
            if (relics.Count == 0)
            {
                return new MathResult<Rational>(Rational.Zero, new Provenance("no relic", "free spin rules", "one free spin", ExactPrecision, ResultKind.Exact));
            }

            Rational mean = Rational.Zero;
            var sources = new List<Provenance>();
            foreach (RelicAnalysis relic in relics)
            {
                mean += relic.SelectionProbability.Value * relic.ExpectedPay.Value;
                sources.Add(relic.ExpectedPay.Provenance);
            }

            return Derived(mean * multiplier, "E[relic pay per free spin] = multiplier x sum of P(relic r) x E[pay of r]", sources);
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

        private static MathResult<Rational> Scaled(MathResult<Rational> value, Rational factor, string formula)
        {
            return Derived(value.Value * factor, formula, new[] { value.Provenance });
        }

        private static MathResult<Rational> Derived(Rational value, string formula, IEnumerable<Provenance> sources)
        {
            return new MathResult<Rational>(value, Provenance.Combine(formula, "free spin rules and base-game reels", ExactPrecision, ResultKind.Exact, sources));
        }

        private static List<string> RuleText(FreeSpinRules rules)
        {
            var rule = new List<string>
            {
                "A scatter award on any spin adds its free spins; free spins play on the base-game reels at no cost.",
                $"Line, scatter and relic wins on a free spin are multiplied by {rules.Multiplier}; jackpots are not.",
                "No random wilds and no Treasury during free spins.",
            };
            if (rules.ExpandingRelic)
            {
                rule.Add($"A relic is drawn uniformly from {rules.RelicPool.Count} symbols when the round starts and kept until it ends.");
                rule.Add("On each free spin the relic covers every reel that shows it (anywhere, not only adjacent reels) and pays its line pay for that many reels on every payline, on top of the normal line wins. Wilds do not count as the relic.");
            }

            return rule;
        }
    }
}
