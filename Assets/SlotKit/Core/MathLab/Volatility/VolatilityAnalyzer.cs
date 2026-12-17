using System;
using System.Collections.Generic;

namespace SlotMathLab
{
    // Works out a game's volatility from its payout distribution: how often it pays, how much, and how widely the pay
    // spreads around the RTP. Exact for an exact distribution; a Monte Carlo distribution gives Simulated figures.
    public static class VolatilityAnalyzer
    {
        private const string ExactPrecision = "Exact fraction of the distribution's probabilities; no rounding.";

        // Pay thresholds, in total bets, for the large-payout table
        public static readonly IReadOnlyList<Rational> DefaultLargeThresholds = ReadOnly.Copy(new Rational[] { 10, 25, 50, 100, 500, 1000 });

        // From full enumeration or Monte Carlo statistics, whose pays are in line bets
        public static VolatilityProfile FromStatistics(MachineModel machine, BaseGameStatistics statistics, PayoutTierSet tiers = null, VolatilityScale scale = null)
        {
            if (statistics == null || statistics.PayDistribution == null)
            {
                throw new MathInputException("Volatility needs the statistics' payout distribution.");
            }

            var toTotalBets = new Rational(1, machine.PaylineCount);
            DiscreteDistribution payouts = statistics.PayDistribution.Scale(toTotalBets, $"{machine.Name} spin pay in total bets (line bets / {machine.PaylineCount})");
            return Analyze(machine.Name, payouts, statistics.Method, statistics.Spins, tiers, scale, null);
        }

        // payouts must be in total bets and never negative; spins is the sample size for Monte Carlo, else 0
        public static VolatilityProfile Analyze(string name, DiscreteDistribution payouts, CalculationMethod method, long spins, PayoutTierSet tiers, VolatilityScale scale, IReadOnlyList<Rational> largeThresholds)
        {
            Require(payouts);
            tiers = tiers ?? PayoutTierSet.Default();
            scale = scale ?? VolatilityScale.Default();
            largeThresholds = largeThresholds ?? DefaultLargeThresholds;
            MathResult<Rational> expected = DistributionStatistics.Mean(payouts);
            MathResult<Rational> hit = DistributionStatistics.Probability(payouts, pay => pay.Sign > 0, "pay > 0");
            MathResult<double> deviation = DistributionStatistics.StandardDeviation(payouts);
            return new VolatilityProfile(
                name,
                method,
                spins,
                payouts,
                hit,
                expected,
                AverageWin(payouts, expected, hit),
                DistributionStatistics.Variance(payouts),
                deviation,
                Variation(expected, deviation),
                payouts.MaximumValue,
                TierResults(payouts, tiers, expected.Value),
                Large(payouts, largeThresholds),
                scale);
        }

        private static void Require(DiscreteDistribution payouts)
        {
            if (payouts == null)
            {
                throw new MathInputException("Volatility needs a payout distribution.");
            }

            if (payouts.MinimumValue.Sign < 0)
            {
                throw new MathInputException($"A spin cannot pay {payouts.MinimumValue}; payouts must be zero or more.");
            }
        }

        // E[pay | pay > 0] = E[pay] / P(pay > 0), because a losing spin pays 0
        private static MathResult<Rational> AverageWin(DiscreteDistribution payouts, MathResult<Rational> expected, MathResult<Rational> hit)
        {
            if (hit.Value.IsZero)
            {
                return null;
            }

            Provenance provenance = Provenance.Combine("E[pay | pay > 0] = E[pay] / P(pay > 0)", $"{expected.Value} / {hit.Value}", ExactPrecision, ResultKind.Exact, new[] { payouts.Origin });
            return new MathResult<Rational>(expected.Value / hit.Value, provenance);
        }

        // CV = SD / mean: spread per unit of return, comparable across games with different RTPs
        private static MathResult<double> Variation(MathResult<Rational> expected, MathResult<double> deviation)
        {
            if (expected.Value.IsZero)
            {
                return null;
            }

            Provenance provenance = Provenance.Combine("CV = SD / E[pay]", $"{deviation.Value} / {expected.Value}", "Double precision.", ResultKind.Analytical, new[] { deviation.Provenance, expected.Provenance });
            return new MathResult<double>(deviation.Value / expected.Value.ToDouble(), provenance);
        }

        private static List<TierResult> TierResults(DiscreteDistribution payouts, PayoutTierSet tiers, Rational rtp)
        {
            var results = new List<TierResult>(tiers.Tiers.Count);
            foreach (PayoutTier tier in tiers.Tiers)
            {
                Rational probability = Rational.Zero;
                Rational contribution = Rational.Zero;
                foreach (Outcome outcome in payouts.Outcomes)
                {
                    if (tier.Contains(outcome.Value))
                    {
                        probability += outcome.Probability;
                        contribution += outcome.Probability * outcome.Value;
                    }
                }

                Rational share = rtp.IsZero ? Rational.Zero : contribution / rtp;
                results.Add(new TierResult(tier, Derived(probability, "P(pay in tier)", tier.ToString(), payouts), Derived(contribution, "E[pay x 1{pay in tier}]", tier.ToString(), payouts), share));
            }

            return results;
        }

        private static List<LargePayoutOdds> Large(DiscreteDistribution payouts, IReadOnlyList<Rational> thresholds)
        {
            var results = new List<LargePayoutOdds>(thresholds.Count);
            foreach (Rational threshold in thresholds)
            {
                Rational probability = payouts.ProbabilityWhere(pay => pay >= threshold);
                results.Add(new LargePayoutOdds(threshold, Derived(probability, "P(pay >= threshold)", $"threshold {threshold} total bets", payouts)));
            }

            return results;
        }

        private static MathResult<Rational> Derived(Rational value, string formula, string inputs, DiscreteDistribution payouts)
        {
            Provenance provenance = Provenance.Combine(formula, inputs, ExactPrecision, ResultKind.Exact, new[] { payouts.Origin });
            return new MathResult<Rational>(value, provenance);
        }
    }
}
