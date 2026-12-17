using System.Collections.Generic;
using System.Numerics;

namespace SlotMathLab
{
    // One jackpot tier at one line bet, for a player who keeps that bet
    public sealed class JackpotBetAnalysis
    {
        public readonly int LineBet;
        public readonly long TotalBet;
        // Credits added to the pool by each paid spin, after the game's rounding to pool units
        public readonly Rational GrowthPerPaidSpin;
        public readonly Rational EffectiveRate;
        // Long-run RTP lies in [RtpLower, RtpUpper]: the gap is the part credit the game drops when a pool is paid
        public readonly MathResult<Rational> RtpUpper;
        public readonly MathResult<Rational> RtpLower;
        // Long-run average award, in credits (upper end, before the dropped part credit)
        public readonly MathResult<Rational> AverageAward;
        // Expected pool above its seed at a random moment of steady play: the operator's outstanding liability
        public readonly MathResult<Rational> LiabilityLower;
        public readonly MathResult<Rational> LiabilityUpper;

        public JackpotBetAnalysis(int lineBet, long totalBet, Rational growthPerPaidSpin, Rational effectiveRate, MathResult<Rational> rtpUpper, MathResult<Rational> rtpLower, MathResult<Rational> averageAward, MathResult<Rational> liabilityLower, MathResult<Rational> liabilityUpper)
        {
            LineBet = lineBet;
            TotalBet = totalBet;
            GrowthPerPaidSpin = growthPerPaidSpin;
            EffectiveRate = effectiveRate;
            RtpUpper = rtpUpper;
            RtpLower = rtpLower;
            AverageAward = averageAward;
            LiabilityLower = liabilityLower;
            LiabilityUpper = liabilityUpper;
        }
    }

    public sealed class JackpotTierAnalysis
    {
        public readonly JackpotTierRules Rules;
        // P(this tier is the highest reached on one spin)
        public readonly MathResult<Rational> HitProbability;
        // Expected wins of this tier per paid spin, counting the free spins it leads to
        public readonly MathResult<Rational> HitsPerPaidSpin;
        public readonly IReadOnlyList<JackpotBetAnalysis> ByLineBet;
        // Why a figure could not be given, or null
        public readonly string NotAnalysed;

        public JackpotTierAnalysis(JackpotTierRules rules, MathResult<Rational> hitProbability, MathResult<Rational> hitsPerPaidSpin, IReadOnlyList<JackpotBetAnalysis> byLineBet, string notAnalysed)
        {
            Rules = rules;
            HitProbability = hitProbability;
            HitsPerPaidSpin = hitsPerPaidSpin;
            ByLineBet = ReadOnly.Copy(byLineBet);
            NotAnalysed = notAnalysed;
        }
    }

    public sealed class JackpotAnalysis
    {
        public readonly int Symbol;
        public readonly DiscreteDistribution SymbolCount;
        public readonly IReadOnlyList<JackpotTierAnalysis> Tiers;
        public readonly IReadOnlyList<string> Rule;

        public JackpotAnalysis(int symbol, DiscreteDistribution symbolCount, IReadOnlyList<JackpotTierAnalysis> tiers, IReadOnlyList<string> rule)
        {
            Symbol = symbol;
            SymbolCount = symbolCount;
            Tiers = ReadOnly.Copy(tiers);
            Rule = ReadOnly.Copy(rule);
        }

        // Sum over tiers of the long-run RTP at the line bet at this index; upper or lower end
        public Rational TotalRtp(int lineBetIndex, bool upper)
        {
            Rational total = Rational.Zero;
            foreach (JackpotTierAnalysis tier in Tiers)
            {
                if (tier.ByLineBet.Count == 0)
                {
                    continue;
                }

                JackpotBetAnalysis bet = tier.ByLineBet[lineBetIndex];
                total += upper ? bet.RtpUpper.Value : bet.RtpLower.Value;
            }

            return total;
        }
    }

    // Jackpot odds come from the jackpot symbol count, exactly. A progressive pool's long-run return is
    // rate + hits x seed / bet: every contributed credit is eventually paid out and the operator funds each reset to the
    // seed. That is a long-run average, so it is labelled Analytical, and the game's rounding gives it a range.
    public static class JackpotAnalyzer
    {
        private const string ExactPrecision = "Exact fraction; no rounding.";
        private const string LongRunPrecision = "Exact fraction of a long-run formula.";

        // Null when the machine has no jackpot tiers
        public static JackpotAnalysis Analyze(MachineModel machine, FeatureRules features, FreeSpinAnalysis freeSpins)
        {
            if (features.Jackpots.Count == 0)
            {
                return null;
            }

            int symbol = features.JackpotSymbol;
            DiscreteDistribution count = MultiReelAnalyzer.CountAnywhere(machine, SymbolSet.Single(machine, symbol));
            MathResult<Rational> perPaid = FreeSpinsPerPaidSpin(freeSpins);
            var tiers = new List<JackpotTierAnalysis>();
            for (int tier = 0; tier < features.Jackpots.Count; tier++)
            {
                tiers.Add(Tier(machine, features, tier, count, perPaid));
            }

            return new JackpotAnalysis(symbol, count, tiers, RuleText(features));
        }

        private static MathResult<Rational> FreeSpinsPerPaidSpin(FreeSpinAnalysis freeSpins)
        {
            if (freeSpins == null)
            {
                return new MathResult<Rational>(Rational.Zero, new Provenance("no free spins", "machine rules", "one paid spin", ExactPrecision, ResultKind.Exact));
            }

            return freeSpins.FreeSpinsPerPaidSpin;
        }

        private static JackpotTierAnalysis Tier(MachineModel machine, FeatureRules features, int tier, DiscreteDistribution count, MathResult<Rational> perPaid)
        {
            JackpotTierRules rules = features.Jackpots[tier];
            Rational probability = Rational.Zero;
            foreach (Outcome outcome in count.Outcomes)
            {
                if (HighestTier(features, (int)outcome.Value.Numerator) == tier)
                {
                    probability += outcome.Probability;
                }
            }

            var hit = new MathResult<Rational>(probability, Provenance.Combine($"P({rules.Name}) = sum of P(k jackpot symbols) over k for which {rules.Name} is the highest tier reached", rules.Name, ExactPrecision, ResultKind.Exact, new[] { count.Origin }));
            var hits = new MathResult<Rational>(
                probability * (Rational.One + perPaid.Value),
                Provenance.Combine(
                    "hits per paid spin = P(tier) x (1 + E[free spins per paid spin])",
                    rules.Name,
                    ExactPrecision,
                    ResultKind.Exact,
                    new[] { hit.Provenance, perPaid.Provenance },
                    new[] { "Random wilds never replace jackpot symbols, and free spins use the base-game reels, so every spin has the same jackpot odds." }));
            if (rules.Kind == JackpotKind.Shared)
            {
                string reason = "A shared pool is fed and won by every player on the network; its value at a win depends on the network's bets and size, which the machine definition does not hold, so its RTP cannot be derived exactly.";
                return new JackpotTierAnalysis(rules, hit, hits, new List<JackpotBetAnalysis>(), reason);
            }

            var byBet = new List<JackpotBetAnalysis>();
            foreach (int lineBet in features.LineBets)
            {
                byBet.Add(AtBet(machine, features, rules, lineBet, hit, hits));
            }

            return new JackpotTierAnalysis(rules, hit, hits, byBet, null);
        }

        // The game pays the highest tier whose symbol count is reached
        private static int HighestTier(FeatureRules features, int symbols)
        {
            for (int tier = features.Jackpots.Count - 1; tier >= 0; tier--)
            {
                if (symbols >= features.Jackpots[tier].SymbolCount)
                {
                    return tier;
                }
            }

            return -1;
        }

        private static JackpotBetAnalysis AtBet(MachineModel machine, FeatureRules features, JackpotTierRules rules, int lineBet, MathResult<Rational> hit, MathResult<Rational> hits)
        {
            long totalBet = CreditMath.Multiply(lineBet, machine.PaylineCount);
            Rational bet = totalBet;
            Rational seed = rules.Seed;
            Rational units = features.PoolUnitsPerCredit;
            BigInteger unitsPerSpin = RoundHalfToEven(rules.Contribution * bet * units);
            Rational growth = new Rational(unitsPerSpin, 1) / units;
            Rational rate = growth / bet;
            Rational h = hits.Value;
            string inputs = $"{rules.Name} at line bet {lineBet} (total bet {totalBet}): seed {rules.Seed}, {unitsPerSpin} pool units of 1/{features.PoolUnitsPerCredit} credit per paid spin";
            var sources = new[] { hits.Provenance };
            if (rules.Kind == JackpotKind.Fixed)
            {
                MathResult<Rational> fixedRtp = Make(h * seed / bet, "fixed jackpot RTP = hits per paid spin x prize / total bet", inputs, ResultKind.Exact, ExactPrecision, sources, null);
                MathResult<Rational> award = Make(seed, "fixed prize", inputs, ResultKind.Exact, ExactPrecision, sources, null);
                MathResult<Rational> none = Make(Rational.Zero, "a fixed jackpot holds no pool", inputs, ResultKind.Exact, ExactPrecision, sources, null);
                return new JackpotBetAnalysis(lineBet, totalBet, Rational.Zero, Rational.Zero, fixedRtp, fixedRtp, award, none, none);
            }

            if (h.IsZero)
            {
                MathResult<Rational> rateOnly = Make(rate, "RTP = rounded rate; the tier can never be won, so its pool only grows", inputs, ResultKind.Analytical, LongRunPrecision, sources, null);
                return new JackpotBetAnalysis(lineBet, totalBet, growth, rate, rateOnly, Make(Rational.Zero, "nothing is ever paid", inputs, ResultKind.Exact, ExactPrecision, sources, null), null, null, null);
            }

            Rational upper = rate + h * seed / bet;
            Rational dropped = DroppedPerWin(unitsPerSpin, features.PoolUnitsPerCredit);
            var longRun = new[]
            {
                "Long run at one constant line bet: every contributed credit is eventually paid out by a win of the tier.",
                "The pool is local: only this player's paid spins feed it.",
            };
            return new JackpotBetAnalysis(
                lineBet,
                totalBet,
                growth,
                rate,
                Make(upper, "RTP = rounded rate + hits per paid spin x seed / total bet", inputs, ResultKind.Analytical, LongRunPrecision, sources, longRun),
                Make(upper - h * dropped / bet, "RTP lower bound = upper - hits x (largest part credit dropped at a win) / total bet", inputs, ResultKind.Analytical, LongRunPrecision, sources, longRun),
                Make(seed + growth / h, "average award = seed + growth per paid spin / hits per paid spin", inputs, ResultKind.Analytical, LongRunPrecision, sources, longRun),
                Liability(growth, h, inputs, sources, longRun),
                Liability(growth, hit.Value, inputs, sources, longRun));
        }

        // With p = P(a paid spin and its free spins win the tier at least once), the pool above seed after a paid spin
        // is growth x G with G geometric: E = growth x (1 - p) / p. P(tier) <= p <= hits per paid spin, which bounds it
        private static MathResult<Rational> Liability(Rational growth, Rational p, string inputs, IEnumerable<Provenance> sources, string[] longRun)
        {
            Rational value = growth * (Rational.One - p) / p;
            var assumptions = new List<string>(longRun)
            {
                "Steady state of independent paid spins; the part credit kept in the pool is ignored (under one credit).",
            };
            return Make(value, "E[pool above seed] = growth x (1 - p) / p, with p bounded by P(tier on one spin) <= p <= hits per paid spin", inputs, ResultKind.Analytical, LongRunPrecision, sources, assumptions);
        }

        // Largest part credit a win can drop: the pool holds seed plus k x units; a win pays whole credits
        private static Rational DroppedPerWin(BigInteger unitsPerSpin, int unitsPerCredit)
        {
            if (unitsPerSpin % unitsPerCredit == 0)
            {
                return Rational.Zero;
            }

            return new Rational(unitsPerCredit - 1, unitsPerCredit);
        }

        // Math.Round's default (banker's rounding), which SlotKit's JackpotPool uses
        public static BigInteger RoundHalfToEven(Rational value)
        {
            BigInteger whole = BigInteger.Divide(value.Numerator, value.Denominator);
            Rational remainder = value - new Rational(whole, 1);
            if (remainder.Sign < 0)
            {
                whole -= 1;
                remainder += Rational.One;
            }

            var half = new Rational(1, 2);
            if (remainder > half || (remainder == half && !whole.IsEven))
            {
                return whole + 1;
            }

            return whole;
        }

        private static MathResult<Rational> Make(Rational value, string formula, string inputs, ResultKind kind, string precision, IEnumerable<Provenance> sources, IEnumerable<string> assumptions)
        {
            return new MathResult<Rational>(value, Provenance.Combine(formula, inputs, precision, kind, sources, assumptions));
        }

        private static List<string> RuleText(FeatureRules features)
        {
            var rule = new List<string>
            {
                "The highest tier whose symbol count is reached by jackpot symbols anywhere in the window wins; base and free spins alike.",
                "A jackpot is paid on top of the spin's win and is never multiplied.",
                "Every paid spin adds its tier's share of the total bet to each pool; free spins add nothing.",
                $"Pools are kept in 1/{features.PoolUnitsPerCredit} credit; a win pays the whole credits and the pool resets to its seed.",
            };
            foreach (JackpotTierRules tier in features.Jackpots)
            {
                rule.Add($"{tier.Name}: {tier.SymbolCount}+ symbols, seed {tier.Seed} credits, {tier.Contribution} of each paid bet ({KindText(tier.Kind)}).");
            }

            return rule;
        }

        public static string KindText(JackpotKind kind)
        {
            switch (kind)
            {
                case JackpotKind.Local:
                    return "local progressive: this player's own pool";
                case JackpotKind.Shared:
                    return "shared progressive: one pool for many players";
                default:
                    return "fixed: a set prize with no pool";
            }
        }
    }
}
