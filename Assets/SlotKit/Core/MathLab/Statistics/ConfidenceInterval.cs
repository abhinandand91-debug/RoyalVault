using System;
using System.Collections.Generic;

namespace SlotMathLab
{
    // A 95% confidence interval for an estimate, with how it was built, what it assumes and when not to trust it
    public sealed class ConfidenceInterval
    {
        // Two-sided 95% quantile of the standard normal distribution
        public const double Z95 = 1.959963984540054;

        public readonly double Lower;
        public readonly double Upper;
        public readonly double Level;
        public readonly string Method;
        public readonly IReadOnlyList<string> Assumptions;
        public readonly IReadOnlyList<string> Warnings;

        private ConfidenceInterval(double lower, double upper, string method, IEnumerable<string> assumptions, IEnumerable<string> warnings)
        {
            Lower = lower;
            Upper = upper;
            Level = 0.95;
            Method = method;
            Assumptions = ReadOnly.Copy(assumptions);
            Warnings = ReadOnly.Copy(warnings);
        }

        // mean +- 1.96 SE; rests on the central limit theorem, which converges slowly when rare large values carry the mean
        public static ConfidenceInterval NormalMean(double mean, double standardError, long samples, IEnumerable<string> warnings)
        {
            RequireSamples(samples);
            if (standardError < 0 || double.IsNaN(standardError))
            {
                throw new MathInputException($"A standard error cannot be {standardError}.");
            }

            var assumptions = new[]
            {
                "The samples are independent draws from one distribution.",
                "The sample mean is close to normally distributed (central limit theorem).",
            };
            return new ConfidenceInterval(mean - Z95 * standardError, mean + Z95 * standardError, "Normal approximation: mean +- 1.96 standard errors", assumptions, warnings);
        }

        // Wilson score interval for a proportion; stays inside [0, 1] and behaves for small counts, unlike p +- 1.96 SE
        public static ConfidenceInterval WilsonProportion(long successes, long trials)
        {
            RequireSamples(trials);
            if (successes < 0 || successes > trials)
            {
                throw new MathInputException($"{successes} successes out of {trials} trials is impossible.");
            }

            double proportion = (double)successes / trials;
            double zSquared = Z95 * Z95;
            double centre = (proportion + zSquared / (2.0 * trials)) / (1.0 + zSquared / trials);
            double halfWidth = Z95 * Math.Sqrt(proportion * (1.0 - proportion) / trials + zSquared / (4.0 * trials * (double)trials)) / (1.0 + zSquared / trials);
            var warnings = new List<string>();
            if (successes < 10 || trials - successes < 10)
            {
                warnings.Add($"Only {Math.Min(successes, trials - successes)} of the {trials} trials fall on the rarer side; the interval's coverage is approximate.");
            }

            return new ConfidenceInterval(Math.Max(0.0, centre - halfWidth), Math.Min(1.0, centre + halfWidth), "Wilson score interval (95%)", new[] { "The trials are independent with one fixed success probability." }, warnings);
        }

        // The same interval for factor x the estimate, where factor is an exact positive constant
        public ConfidenceInterval Scaled(double factor, string note)
        {
            if (factor <= 0 || double.IsNaN(factor))
            {
                throw new MathInputException($"An interval can only be scaled by a positive factor, not {factor}.");
            }

            return new ConfidenceInterval(Lower * factor, Upper * factor, Method + ", " + note, Assumptions, Warnings);
        }

        // An interval for a sum of an exactly known part and this estimate
        public ConfidenceInterval Shifted(double exactPart, string note)
        {
            return new ConfidenceInterval(Lower + exactPart, Upper + exactPart, Method + ", " + note, Assumptions, Warnings);
        }

        private static void RequireSamples(long samples)
        {
            if (samples < 2)
            {
                throw new MathInputException("A confidence interval needs at least two samples.");
            }
        }
    }
}
