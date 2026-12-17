using System;
using System.Collections.Generic;

namespace SlotMathLab
{
    // One bar of a payout histogram: a single pay value or a tier, its probability and its part of the return
    public sealed class HistogramBar
    {
        public readonly string Label;
        public readonly Rational Probability;
        // In total bets per spin
        public readonly Rational ReturnContribution;

        public HistogramBar(string label, Rational probability, Rational returnContribution)
        {
            Label = label;
            Probability = probability;
            ReturnContribution = returnContribution;
        }
    }

    // A point of the win-frequency (exceedance) curve: how often a spin pays at least Payout
    public sealed class WinFrequencyPoint
    {
        public readonly Rational Payout;
        public readonly Rational ProbabilityAtLeast;

        public WinFrequencyPoint(Rational payout, Rational probabilityAtLeast)
        {
            Payout = payout;
            ProbabilityAtLeast = probabilityAtLeast;
        }

        // "1 in N spins"; infinity when it never happens
        public double OneIn
        {
            get
            {
                if (ProbabilityAtLeast.IsZero)
                {
                    return double.PositiveInfinity;
                }

                return 1.0 / ProbabilityAtLeast.ToDouble();
            }
        }
    }

    // One row comparing an exact figure with its Monte Carlo estimate
    public sealed class ComparisonRow
    {
        public readonly string Metric;
        // Null when no exact figure exists
        public readonly double? Exact;
        public readonly double Simulated;
        // Null when the estimate has no interval
        public readonly double? IntervalLower;
        public readonly double? IntervalUpper;

        public ComparisonRow(string metric, double? exact, double simulated, double? intervalLower, double? intervalUpper)
        {
            Metric = metric;
            Exact = exact;
            Simulated = simulated;
            IntervalLower = intervalLower;
            IntervalUpper = intervalUpper;
        }

        // Null when there is no exact figure or no interval to test it against
        public bool? ExactWithinInterval
        {
            get
            {
                if (!Exact.HasValue || !IntervalLower.HasValue || !IntervalUpper.HasValue)
                {
                    return null;
                }

                return Exact.Value >= IntervalLower.Value && Exact.Value <= IntervalUpper.Value;
            }
        }
    }

    // Chart-ready data built from verified profiles; it renders nothing itself
    public static class ChartData
    {
        // One bar per distinct pay value
        public static IReadOnlyList<HistogramBar> PayoutHistogram(VolatilityProfile profile)
        {
            var bars = new List<HistogramBar>(profile.Payouts.Outcomes.Count);
            foreach (Outcome outcome in profile.Payouts.Outcomes)
            {
                bars.Add(new HistogramBar(outcome.Value + "x", outcome.Probability, outcome.Probability * outcome.Value));
            }

            return ReadOnly.Copy(bars);
        }

        // One bar per payout tier
        public static IReadOnlyList<HistogramBar> TierDistribution(VolatilityProfile profile)
        {
            var bars = new List<HistogramBar>(profile.Tiers.Count);
            foreach (TierResult tier in profile.Tiers)
            {
                bars.Add(new HistogramBar(tier.Tier.Name, tier.Probability.Value, tier.ReturnContribution.Value));
            }

            return ReadOnly.Copy(bars);
        }

        // P(pay >= x) for every positive pay value x, smallest first; never increases
        public static IReadOnlyList<WinFrequencyPoint> WinFrequency(VolatilityProfile profile)
        {
            var points = new List<WinFrequencyPoint>();
            Rational atLeast = Rational.One;
            foreach (Outcome outcome in profile.Payouts.Outcomes)
            {
                if (outcome.Value.Sign > 0)
                {
                    points.Add(new WinFrequencyPoint(outcome.Value, atLeast));
                }

                atLeast -= outcome.Probability;
            }

            return ReadOnly.Copy(points);
        }

        // Exact figures against a Monte Carlo run of the same game. exact may be null when only the RTP is known exactly
        public static IReadOnlyList<ComparisonRow> SimulationComparison(Rational exactRtp, VolatilityProfile exact, BaseGameStatistics sampled, VolatilityProfile sampledProfile)
        {
            if (sampled == null || sampledProfile == null || sampled.RtpInterval == null)
            {
                throw new MathInputException("A simulation comparison needs a Monte Carlo run and its profile.");
            }

            var rows = new List<ComparisonRow>
            {
                new ComparisonRow("RTP", exactRtp.ToDouble(), sampled.TotalRtp.Value.ToDouble(), sampled.RtpInterval.Lower, sampled.RtpInterval.Upper),
                new ComparisonRow("Hit frequency", Exact(exact, profile => profile.HitFrequency.Value.ToDouble()), sampled.HitRate.Value.ToDouble(), sampled.HitRateInterval.Lower, sampled.HitRateInterval.Upper),
                new ComparisonRow("Standard deviation (total bets)", Exact(exact, profile => profile.StandardDeviation.Value), sampledProfile.StandardDeviation.Value, null, null),
                new ComparisonRow("Maximum payout (total bets)", Exact(exact, profile => profile.MaximumPayout.ToDouble()), sampledProfile.MaximumPayout.ToDouble(), null, null),
            };
            return ReadOnly.Copy(rows);
        }

        private static double? Exact(VolatilityProfile exact, Func<VolatilityProfile, double> figure)
        {
            if (exact == null)
            {
                return null;
            }

            return figure(exact);
        }
    }
}
