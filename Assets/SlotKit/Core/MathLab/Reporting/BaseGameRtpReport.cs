using System.Collections.Generic;
using System.Globalization;
using System.Numerics;
using System.Text;

namespace SlotMathLab
{
    // A Markdown report of a machine's theoretical base-game RTP: wager basis, contributions with how each was
    // obtained, line and scatter breakdowns, spin statistics, computational cost, assumptions and what is left out
    public static class BaseGameRtpReport
    {
        // statistics may be null, from full enumeration or from Monte Carlo
        public static string Write(MachineModel machine, BaseGameRtpResult rtp, BaseGameStatistics statistics)
        {
            var text = new StringBuilder();
            text.AppendLine($"# Theoretical base-game RTP: {machine.Name}");
            text.AppendLine();
            text.AppendLine("## Wager basis");
            text.AppendLine();
            text.AppendLine(rtp.WagerBasis);
            text.AppendLine();
            WriteContributions(text, rtp);
            WriteStatistics(text, statistics);
            WriteScatter(text, machine, rtp.Scatter);
            WriteBySymbolAndLength(text, machine, rtp.Lines);
            WriteByPayline(text, rtp.Lines);
            WriteCost(text, rtp.Cost);
            WriteList(text, "Assumptions", rtp.Assumptions);
            WriteList(text, "Unmodelled mechanics (not in this RTP)", rtp.Unmodelled);
            text.AppendLine("This is the RTP of the modelled base-game pays only. It does not verify the machine's advertised total RTP: every unmodelled mechanic above must be accounted for first.");
            return text.ToString();
        }

        private static void WriteContributions(StringBuilder text, BaseGameRtpResult rtp)
        {
            text.AppendLine("## Contributions");
            text.AppendLine();
            text.AppendLine("| Contribution | Method | RTP (exact) | RTP |");
            text.AppendLine("|---|---|---:|---:|");
            foreach (RtpContribution contribution in rtp.Contributions)
            {
                text.AppendLine($"| {contribution.Name} | {CalculationMethodText.Label(contribution.Method)} | {contribution.Rtp.Value} | {Percent(contribution.Rtp.Value)} |");
            }

            text.AppendLine($"| **Modelled base game** | Exact analytical (sum by linearity) | {rtp.Total.Value} | **{Percent(rtp.Total.Value)}** |");
            text.AppendLine();
            text.AppendLine("RTP = expected pay / total bet x 100. The paylines share reels, so their wins are correlated; expected values still add (linearity of expectation), so the sum is exact. Variance and hit rate do not add this way and come from the spin statistics below.");
            text.AppendLine();
        }

        private static void WriteStatistics(StringBuilder text, BaseGameStatistics statistics)
        {
            if (statistics == null)
            {
                return;
            }

            string label = CalculationMethodText.Label(statistics.Method);
            text.AppendLine($"## Spin statistics ({label}, {Whole(statistics.Spins)} spins)");
            text.AppendLine();
            text.AppendLine("| Figure | Value |");
            text.AppendLine("|---|---:|");
            text.AppendLine($"| Line RTP | {Percent(statistics.LineRtp.Value)} |");
            text.AppendLine($"| Scatter RTP | {Percent(statistics.ScatterRtp.Value)} |");
            text.AppendLine($"| Base RTP | {Percent(statistics.TotalRtp.Value)}{ErrorText(statistics)} |");
            text.AppendLine($"| Hit rate | {Percent(statistics.HitRate.Value)} |");
            text.AppendLine($"| Standard deviation | {statistics.StandardDeviation.Value.ToString("0.####", CultureInfo.InvariantCulture)} total bets |");
            text.AppendLine($"| Largest win seen | {statistics.MaxWinLineBets} line bets |");
            text.AppendLine();
            WriteInterval(text, "Base RTP", statistics.RtpInterval, 100.0, "%");
            WriteInterval(text, "Hit rate", statistics.HitRateInterval, 100.0, "%");
        }

        private static void WriteInterval(StringBuilder text, string name, ConfidenceInterval interval, double scale, string unit)
        {
            if (interval == null)
            {
                return;
            }

            string lower = (interval.Lower * scale).ToString("0.###", CultureInfo.InvariantCulture);
            string upper = (interval.Upper * scale).ToString("0.###", CultureInfo.InvariantCulture);
            text.AppendLine($"{name}, 95% interval: {lower}{unit} to {upper}{unit} ({interval.Method}).");
            foreach (string assumption in interval.Assumptions)
            {
                text.AppendLine($"- Assumes: {assumption}");
            }

            foreach (string warning in interval.Warnings)
            {
                text.AppendLine($"- Caution: {warning}");
            }

            text.AppendLine();
        }

        private static string ErrorText(BaseGameStatistics statistics)
        {
            if (statistics.Method != CalculationMethod.MonteCarloEstimate)
            {
                return "";
            }

            return " ± " + (statistics.RtpStandardError * 100.0).ToString("0.###", CultureInfo.InvariantCulture) + "% (1 standard error)";
        }

        private static void WriteScatter(StringBuilder text, MachineModel machine, ScatterAnalysis scatter)
        {
            if (scatter == null)
            {
                return;
            }

            text.AppendLine($"## Scatter: {machine.Symbols[scatter.Symbol].Id} anywhere in the window (Exact analytical)");
            text.AppendLine();
            text.AppendLine("| Scatters | Probability | 1 in |");
            text.AppendLine("|---:|---:|---:|");
            foreach (Outcome outcome in scatter.Count.Outcomes)
            {
                text.AppendLine($"| {outcome.Value} | {outcome.Probability} | {OneIn(outcome.Probability)} |");
            }

            text.AppendLine();
            text.AppendLine("| Award | Pays | Free spins | P(paid) | 1 in | RTP |");
            text.AppendLine("|---|---:|---:|---:|---:|---:|");
            foreach (ScatterAwardOdds odds in scatter.Awards)
            {
                Rational rtp = odds.Probability.Value * odds.Award.TotalBetMultiplier;
                text.AppendLine($"| {odds.Award.Count}+ | {odds.Award.TotalBetMultiplier} total bets | {odds.Award.FreeSpins} | {odds.Probability.Value} | {OneIn(odds.Probability.Value)} | {Percent(rtp)} |");
            }

            text.AppendLine();
            text.AppendLine($"Free spins awarded per base-game spin: {scatter.ExpectedFreeSpins.Value.ToDouble().ToString("0.######", CultureInfo.InvariantCulture)} (their value is not modelled here).");
            text.AppendLine();
        }

        private static void WriteBySymbolAndLength(StringBuilder text, MachineModel machine, PaylineAnalysis lines)
        {
            var bySymbol = new SortedDictionary<string, Rational>();
            var combinations = new SortedDictionary<string, BigInteger>();
            var probability = new SortedDictionary<string, Rational>();
            var pays = new Dictionary<string, int>();
            foreach (LineAnalysis line in lines.Lines)
            {
                foreach (WinningCombination win in line.Wins)
                {
                    string key = machine.Symbols[win.Symbol].Id + " x" + win.Count;
                    Add(bySymbol, key, win.ExpectedPay.Value);
                    combinations.TryGetValue(key, out BigInteger seen);
                    combinations[key] = seen + win.Combinations;
                    Add(probability, key, win.Probability.Value);
                    pays[key] = win.Pay;
                }
            }

            Rational paylines = machine.PaylineCount;
            text.AppendLine("## Line pays by symbol and match length (Exact enumerated, all paylines)");
            text.AppendLine();
            text.AppendLine("| Winning combination | Pay (line bets) | P per line (avg) | 1 in (per line) | RTP share |");
            text.AppendLine("|---|---:|---:|---:|---:|");
            foreach (KeyValuePair<string, Rational> entry in bySymbol)
            {
                Rational perLine = probability[entry.Key] / paylines;
                text.AppendLine($"| {entry.Key} | {pays[entry.Key]} | {Percent(perLine)} | {OneIn(perLine)} | {Percent(entry.Value / paylines)} |");
            }

            text.AppendLine();
        }

        private static void Add(SortedDictionary<string, Rational> totals, string key, Rational value)
        {
            totals.TryGetValue(key, out Rational seen);
            totals[key] = seen + value;
        }

        private static void WriteByPayline(StringBuilder text, PaylineAnalysis lines)
        {
            text.AppendLine("## Line pays by payline (Exact enumerated)");
            text.AppendLine();
            text.AppendLine("| Payline | Rows | E[pay] (line bets) | P(line pays) |");
            text.AppendLine("|---:|---|---:|---:|");
            foreach (LineAnalysis line in lines.Lines)
            {
                text.AppendLine($"| {line.Payline + 1} | {RowText(line.Rows)} | {line.ExpectedPay.Value} ({line.ExpectedPay.Value.ToDouble().ToString("0.######", CultureInfo.InvariantCulture)}) | {Percent(line.HitProbability.Value)} |");
            }

            text.AppendLine();
            text.AppendLine($"Distinct line distributions computed: {lines.DistinctLineDistributions}. Each row of a reel shows every strip position once over its stops, so every payline sees the same symbol odds on every reel and pays the same in expectation; lines differ only in how they move together.");
            text.AppendLine();
        }

        private static void WriteCost(StringBuilder text, ComputationCost cost)
        {
            text.AppendLine("## Computational strategy");
            text.AppendLine();
            text.AppendLine("| Strategy | Work | Used for |");
            text.AppendLine("|---|---:|---|");
            text.AppendLine($"| Full outcome enumeration | {Whole(cost.StopCombinations)} combinations, {Whole(cost.FullEnumerationEvaluations)} line evaluations | Exact spin statistics where affordable (small machines and fixtures) |");
            text.AppendLine($"| Per-payline symbol-state aggregation | {Whole(cost.SymbolStatesEvaluated)} symbol tuples | Exact line pays (Exact enumerated) |");
            text.AppendLine("| Scatter count by convolution (dynamic programming over reels) | (rows + 1) states per reel | Exact scatter odds (Exact analytical) |");
            text.AppendLine("| Seeded Monte Carlo | chosen number of spins | Hit rate and spread when full enumeration is too costly (estimate) |");
            text.AppendLine();
        }

        private static void WriteList(StringBuilder text, string title, IReadOnlyList<string> items)
        {
            text.AppendLine($"## {title}");
            text.AppendLine();
            foreach (string item in items)
            {
                text.AppendLine($"- {item}");
            }

            text.AppendLine();
        }

        private static string RowText(IReadOnlyList<int> rows)
        {
            var text = new List<string>(rows.Count);
            foreach (int row in rows)
            {
                text.Add((row + 1).ToString());
            }

            return string.Join("-", text);
        }

        private static string Whole(BigInteger value)
        {
            return value.ToString("N0", CultureInfo.InvariantCulture);
        }

        private static string Percent(Rational value)
        {
            return (value.ToDouble() * 100.0).ToString("0.####", CultureInfo.InvariantCulture) + "%";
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
