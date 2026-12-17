using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace SlotMathLab
{
    // A Markdown volatility report: what each measure means, how volatility is classified, the figures, the tier and
    // large-payout tables, and (for Monte Carlo) RTP convergence and the comparison with exact figures
    public static class VolatilityReport
    {
        public static string Write(VolatilityProfile profile, BaseGameStatistics sampled, IReadOnlyList<ComparisonRow> comparison, Rational? exactRtp)
        {
            var text = new StringBuilder();
            text.AppendLine($"# Volatility: {profile.Name} ({CalculationMethodText.Label(profile.Method)})");
            text.AppendLine();
            WriteConcepts(text);
            WriteMethod(text, profile);
            WriteSummary(text, profile);
            WriteTiers(text, profile);
            WriteLarge(text, profile);
            WriteConvergence(text, sampled, exactRtp);
            WriteComparison(text, comparison);
            return text.ToString();
        }

        private static void WriteConcepts(StringBuilder text)
        {
            text.AppendLine("## What the measures mean");
            text.AppendLine();
            text.AppendLine("- **RTP** is the long-run average pay per unit bet, E[pay]. It says nothing about how that pay arrives.");
            text.AppendLine("- **Hit frequency** is P(pay > 0): how often a spin pays anything, including wins smaller than the bet.");
            text.AppendLine("- **Payout frequency** is how often each size of win happens (the tier and large-payout tables); **payout magnitude** is how big wins are when they come (average win, maximum, tier sizes).");
            text.AppendLine("- **Variance** is E[(pay - RTP)^2], the average squared distance of a spin's pay from the RTP, in total bets squared. **Standard deviation** is its square root, in total bets, so it compares directly with pay sizes.");
            text.AppendLine("- Two games can share an RTP and differ completely in volatility: frequent small wins give a low SD, rare large wins give a high SD. Volatility here is measured by the SD of the actual payout distribution.");
            text.AppendLine();
        }

        private static void WriteMethod(StringBuilder text, VolatilityProfile profile)
        {
            text.AppendLine("## Methodology");
            text.AppendLine();
            text.AppendLine("- Pays are per spin in total bets. Every figure comes from the payout distribution below, not from labels or rules of thumb.");
            text.AppendLine($"- Volatility class bands (this tool's convention, not an industry or regulatory standard): {profile.Scale.Describe()}.");
            text.AppendLine("- Volatility index (90%) = 1.645 x SD; after n spins the average return lies within RTP +- VI / sqrt(n) about 90% of the time (normal approximation).");
            text.AppendLine("- Spins for +-1 point = (1.96 x SD / 0.01)^2: spins after which the average return is within one percentage point of the RTP 95% of the time (normal approximation).");
            if (profile.Method == CalculationMethod.MonteCarloEstimate)
            {
                text.AppendLine($"- Monte Carlo: every figure is measured from {profile.Spins.ToString("N0", CultureInfo.InvariantCulture)} sampled spins. Payouts rarer than about 1 in that many spins are probably missing, so the SD, maximum and large-payout odds understate the tail; use exact analysis for rare outcomes.");
            }

            text.AppendLine();
        }

        private static void WriteSummary(StringBuilder text, VolatilityProfile profile)
        {
            text.AppendLine("## Summary");
            text.AppendLine();
            text.AppendLine("| Measure | Value |");
            text.AppendLine("|---|---:|");
            text.AppendLine($"| Expected payout (RTP) | {Percent(profile.ExpectedPayout.Value)} |");
            text.AppendLine($"| Hit frequency | {Percent(profile.HitFrequency.Value)} (1 in {OneIn(profile.HitFrequency.Value)}) |");
            text.AppendLine($"| Average win (when it pays) | {Number(profile.AverageWin == null ? 0.0 : profile.AverageWin.Value.ToDouble())} total bets |");
            text.AppendLine($"| Variance | {Number(profile.Variance.Value.ToDouble())} total bets squared |");
            text.AppendLine($"| Standard deviation | {Number(profile.StandardDeviation.Value)} total bets |");
            text.AppendLine($"| Coefficient of variation | {(profile.CoefficientOfVariation == null ? "n/a" : Number(profile.CoefficientOfVariation.Value))} |");
            text.AppendLine($"| Maximum payout | {Number(profile.MaximumPayout.ToDouble())} total bets |");
            text.AppendLine($"| Volatility index (90%) | {Number(profile.VolatilityIndex90)} |");
            text.AppendLine($"| Spins for RTP +-1 point (95%) | {profile.SpinsForOnePointPrecision.ToString("N0", CultureInfo.InvariantCulture)} |");
            text.AppendLine($"| Volatility class | {profile.VolatilityClass} |");
            text.AppendLine();
        }

        private static void WriteTiers(StringBuilder text, VolatilityProfile profile)
        {
            text.AppendLine("## Win frequency and RTP by payout tier");
            text.AppendLine();
            text.AppendLine("| Tier | Range (total bets) | Probability | 1 in | Return | Share of RTP |");
            text.AppendLine("|---|---|---:|---:|---:|---:|");
            foreach (TierResult tier in profile.Tiers)
            {
                text.AppendLine($"| {tier.Tier.Name} | {tier.Tier.RangeText()} | {Percent(tier.Probability.Value)} | {OneIn(tier.Probability.Value)} | {Percent(tier.ReturnContribution.Value)} | {Percent(tier.ShareOfReturn)} |");
            }

            text.AppendLine();
        }

        private static void WriteLarge(StringBuilder text, VolatilityProfile profile)
        {
            text.AppendLine("## Probability of large payouts");
            text.AppendLine();
            text.AppendLine("| Pay at least | Probability | 1 in |");
            text.AppendLine("|---:|---:|---:|");
            foreach (LargePayoutOdds odds in profile.LargePayouts)
            {
                text.AppendLine($"| {odds.Threshold}x | {odds.Probability.Value} | {OneIn(odds.Probability.Value)} |");
            }

            text.AppendLine();
        }

        private static void WriteConvergence(StringBuilder text, BaseGameStatistics sampled, Rational? exactRtp)
        {
            if (sampled == null || sampled.Convergence.Count == 0)
            {
                return;
            }

            string target = exactRtp.HasValue ? Percent(exactRtp.Value) : "unknown";
            text.AppendLine($"## RTP convergence (exact target {target})");
            text.AppendLine();
            text.AppendLine("| Spins | Running RTP | 95% interval |");
            text.AppendLine("|---:|---:|---|");
            foreach (ConvergencePoint point in sampled.Convergence)
            {
                text.AppendLine($"| {point.Spins.ToString("N0", CultureInfo.InvariantCulture)} | {Percent(point.Rtp)} | {Percent(point.Lower)} to {Percent(point.Upper)} |");
            }

            text.AppendLine();
        }

        private static void WriteComparison(StringBuilder text, IReadOnlyList<ComparisonRow> comparison)
        {
            if (comparison == null)
            {
                return;
            }

            text.AppendLine("## Simulation against exact figures");
            text.AppendLine();
            text.AppendLine("| Measure | Exact | Monte Carlo | 95% interval | Exact inside |");
            text.AppendLine("|---|---:|---:|---|---|");
            foreach (ComparisonRow row in comparison)
            {
                string exact = row.Exact.HasValue ? Number(row.Exact.Value) : "not computed";
                string interval = row.IntervalLower.HasValue ? $"{Number(row.IntervalLower.Value)} to {Number(row.IntervalUpper.Value)}" : "none";
                string inside = InsideText(row.ExactWithinInterval);
                text.AppendLine($"| {row.Metric} | {exact} | {Number(row.Simulated)} | {interval} | {inside} |");
            }

            text.AppendLine();
        }

        private static string InsideText(bool? inside)
        {
            if (!inside.HasValue)
            {
                return "n/a";
            }

            if (inside.Value)
            {
                return "yes";
            }

            return "NO";
        }

        private static string Number(double value)
        {
            return value.ToString("0.#####", CultureInfo.InvariantCulture);
        }

        private static string Percent(Rational value)
        {
            return Percent(value.ToDouble());
        }

        private static string Percent(double value)
        {
            return (value * 100.0).ToString("0.####", CultureInfo.InvariantCulture) + "%";
        }

        private static string OneIn(Rational probability)
        {
            if (probability.IsZero)
            {
                return "never";
            }

            return (1.0 / probability.ToDouble()).ToString("#,0.#", CultureInfo.InvariantCulture);
        }
    }
}
