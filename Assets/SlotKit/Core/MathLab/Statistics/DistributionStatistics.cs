using System;

namespace SlotMathLab
{
    // Mean, variance and standard deviation of a distribution with exact probabilities
    public static class DistributionStatistics
    {
        private const string ExactPrecision = "Exact fraction; no rounding.";

        // E[X] = sum of P(x) x
        public static MathResult<Rational> Mean(DiscreteDistribution distribution)
        {
            Provenance provenance = Provenance.Combine("E[X] = sum of P(x) x", Describe(distribution), ExactPrecision, ResultKind.Exact, new[] { distribution.Origin });
            return new MathResult<Rational>(MeanOf(distribution), provenance);
        }

        // Var[X] = sum of P(x) (x - E[X])^2
        public static MathResult<Rational> Variance(DiscreteDistribution distribution)
        {
            Provenance provenance = Provenance.Combine("Var[X] = sum of P(x) (x - E[X])^2", Describe(distribution), ExactPrecision, ResultKind.Exact, new[] { distribution.Origin });
            return new MathResult<Rational>(VarianceOf(distribution), provenance);
        }

        // SD[X] = square root of Var[X], taken in double precision from the exact variance
        public static MathResult<double> StandardDeviation(DiscreteDistribution distribution)
        {
            Rational variance = VarianceOf(distribution);
            Provenance provenance = Provenance.Combine(
                "SD[X] = sqrt(Var[X])",
                $"Var[X] = {variance}",
                "Double-precision square root of an exact variance (relative error about 1e-16).",
                ResultKind.Analytical,
                new[] { distribution.Origin });
            return new MathResult<double>(Math.Sqrt(variance.ToDouble()), provenance);
        }

        // P(X meets a condition), described in words for the report
        public static MathResult<Rational> Probability(DiscreteDistribution distribution, Func<Rational, bool> condition, string eventName)
        {
            Provenance provenance = Provenance.Combine($"P({eventName}) = sum of P(x) where the condition holds", Describe(distribution), ExactPrecision, ResultKind.Exact, new[] { distribution.Origin });
            return new MathResult<Rational>(distribution.ProbabilityWhere(condition), provenance);
        }

        private static Rational MeanOf(DiscreteDistribution distribution)
        {
            Rational mean = Rational.Zero;
            foreach (Outcome outcome in distribution.Outcomes)
            {
                mean += outcome.Probability * outcome.Value;
            }

            return mean;
        }

        private static Rational VarianceOf(DiscreteDistribution distribution)
        {
            Rational mean = MeanOf(distribution);
            Rational variance = Rational.Zero;
            foreach (Outcome outcome in distribution.Outcomes)
            {
                Rational deviation = outcome.Value - mean;
                variance += outcome.Probability * deviation * deviation;
            }

            return variance;
        }

        private static string Describe(DiscreteDistribution distribution)
        {
            return $"{distribution.Outcomes.Count} possible values from {distribution.MinimumValue} to {distribution.MaximumValue}";
        }
    }
}
