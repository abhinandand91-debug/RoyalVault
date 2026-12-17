using System;
using System.Collections.Generic;

namespace SlotMathLab
{
    // Volatility bands on the per-spin standard deviation in total bets. The default bands are this tool's own
    // convention for comparing games; there is no regulatory standard, so the report always prints the thresholds.
    public sealed class VolatilityScale
    {
        public readonly IReadOnlyList<double> Thresholds;
        public readonly IReadOnlyList<string> Labels;

        public VolatilityScale(IReadOnlyList<double> thresholds, IReadOnlyList<string> labels)
        {
            var problems = new List<string>();
            if (thresholds == null || labels == null || labels.Count != thresholds.Count + 1)
            {
                problems.Add("A volatility scale needs one more label than thresholds.");
            }
            else
            {
                for (int index = 0; index < thresholds.Count; index++)
                {
                    if (thresholds[index] <= 0 || (index > 0 && thresholds[index] <= thresholds[index - 1]))
                    {
                        problems.Add($"Volatility threshold {thresholds[index]} must be above zero and above the one before it.");
                    }
                }
            }

            MathInputException.ThrowIfAny(problems);
            Thresholds = ReadOnly.Copy(thresholds);
            Labels = ReadOnly.Copy(labels);
        }

        // SD below 5 total bets Low, 5 to 10 Medium, 10 to 20 High, 20 and over Very high
        public static VolatilityScale Default()
        {
            return new VolatilityScale(new[] { 5.0, 10.0, 20.0 }, new[] { "Low", "Medium", "High", "Very high" });
        }

        public string Classify(double standardDeviation)
        {
            for (int index = 0; index < Thresholds.Count; index++)
            {
                if (standardDeviation < Thresholds[index])
                {
                    return Labels[index];
                }
            }

            return Labels[Labels.Count - 1];
        }

        public string Describe()
        {
            var bands = new List<string>();
            for (int index = 0; index < Labels.Count; index++)
            {
                string lower = index == 0 ? "0" : Thresholds[index - 1].ToString(System.Globalization.CultureInfo.InvariantCulture);
                string upper = index < Thresholds.Count ? Thresholds[index].ToString(System.Globalization.CultureInfo.InvariantCulture) : "and over";
                bands.Add($"{Labels[index]}: SD {lower} to {upper}");
            }

            return string.Join("; ", bands) + " (total bets per spin)";
        }
    }

    // One payout tier's share of the spins and of the return
    public sealed class TierResult
    {
        public readonly PayoutTier Tier;
        public readonly MathResult<Rational> Probability;
        // E[pay x 1{pay in tier}], in total bets per spin
        public readonly MathResult<Rational> ReturnContribution;
        // ReturnContribution / RTP, or 0 when the RTP is 0
        public readonly Rational ShareOfReturn;

        public TierResult(PayoutTier tier, MathResult<Rational> probability, MathResult<Rational> returnContribution, Rational shareOfReturn)
        {
            Tier = tier;
            Probability = probability;
            ReturnContribution = returnContribution;
            ShareOfReturn = shareOfReturn;
        }
    }

    // P(pay >= Threshold total bets)
    public sealed class LargePayoutOdds
    {
        public readonly Rational Threshold;
        public readonly MathResult<Rational> Probability;

        public LargePayoutOdds(Rational threshold, MathResult<Rational> probability)
        {
            Threshold = threshold;
            Probability = probability;
        }
    }

    // The volatility of one game's spin pay, worked out from its actual payout distribution (in total bets)
    public sealed class VolatilityProfile
    {
        public readonly string Name;
        public readonly CalculationMethod Method;
        // Spins observed for a Monte Carlo profile; 0 for an exact one
        public readonly long Spins;
        public readonly DiscreteDistribution Payouts;
        public readonly MathResult<Rational> HitFrequency;
        // E[pay] = RTP when pays are in total bets
        public readonly MathResult<Rational> ExpectedPayout;
        // E[pay | pay > 0]; null when the game never pays
        public readonly MathResult<Rational> AverageWin;
        public readonly MathResult<Rational> Variance;
        public readonly MathResult<double> StandardDeviation;
        // SD / E[pay]; null when E[pay] is 0
        public readonly MathResult<double> CoefficientOfVariation;
        // Largest possible pay (exact) or largest seen (Monte Carlo)
        public readonly Rational MaximumPayout;
        public readonly IReadOnlyList<TierResult> Tiers;
        public readonly IReadOnlyList<LargePayoutOdds> LargePayouts;
        // Volatility index at 90%: 1.645 x SD. After n spins the average return lies within RTP +- VI / sqrt(n) about 90% of the time
        public readonly double VolatilityIndex90;
        // Spins after which the average return is within +-1 percentage point of the RTP 95% of the time: (1.96 SD / 0.01)^2
        public readonly double SpinsForOnePointPrecision;
        public readonly string VolatilityClass;
        public readonly VolatilityScale Scale;

        public VolatilityProfile(string name, CalculationMethod method, long spins, DiscreteDistribution payouts, MathResult<Rational> hitFrequency, MathResult<Rational> expectedPayout, MathResult<Rational> averageWin, MathResult<Rational> variance, MathResult<double> standardDeviation, MathResult<double> coefficientOfVariation, Rational maximumPayout, IReadOnlyList<TierResult> tiers, IReadOnlyList<LargePayoutOdds> largePayouts, VolatilityScale scale)
        {
            Name = name;
            Method = method;
            Spins = spins;
            Payouts = payouts;
            HitFrequency = hitFrequency;
            ExpectedPayout = expectedPayout;
            AverageWin = averageWin;
            Variance = variance;
            StandardDeviation = standardDeviation;
            CoefficientOfVariation = coefficientOfVariation;
            MaximumPayout = maximumPayout;
            Tiers = ReadOnly.Copy(tiers);
            LargePayouts = ReadOnly.Copy(largePayouts);
            Scale = scale;
            VolatilityIndex90 = 1.6448536269514722 * standardDeviation.Value;
            SpinsForOnePointPrecision = Math.Pow(ConfidenceInterval.Z95 * standardDeviation.Value / 0.01, 2);
            VolatilityClass = scale.Classify(standardDeviation.Value);
        }
    }
}
