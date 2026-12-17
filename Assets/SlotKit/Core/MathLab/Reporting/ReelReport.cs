using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace SlotMathLab
{
    // A Markdown report of a machine's reel strips: the strips, each reel's probability table, the comparison with
    // independent rows, runs across reels and how every figure was worked out
    public static class ReelReport
    {
        private const int PositionsPerStripLine = 12;

        public static string Write(MachineModel machine)
        {
            IReadOnlyList<ReelAnalysis> reels = ReelAnalyzer.AnalyzeAll(machine);
            var text = new StringBuilder();
            text.AppendLine($"# Reel strips: {machine.Name}");
            text.AppendLine();
            WriteMethod(text, machine);
            foreach (ReelAnalysis reel in reels)
            {
                WriteReel(text, machine, reel);
            }

            WriteAcrossReels(text, machine);
            WriteUnmodelled(text, machine);
            return text.ToString();
        }

        private static void WriteMethod(StringBuilder text, MachineModel machine)
        {
            text.AppendLine("## How these figures are worked out");
            text.AppendLine();
            text.AppendLine($"- A reel stops at one of its L strip positions, each equally likely. The window then shows that position and the next {machine.Rows - 1}, wrapping from the end of the strip to its start.");
            text.AppendLine("- P(symbol) = occurrences / L. P(symbol in row r) counts the stops s with strip[(s + r) mod L] = symbol; every row gives the same figure, because each row is the strip shifted by r.");
            text.AppendLine("- The rows of one reel are not independent draws: they are adjacent positions of one strip. So P(anywhere in the window) is counted over the stops, not taken as 1 - (1 - p)^rows. The tables show both to make the difference visible.");
            text.AppendLine("- Reels stop independently, so events on different reels multiply, and counts across reels combine by convolution.");
            text.AppendLine("- Every figure is an exact fraction over the stops (Exact); the percentages are rounded for display only.");
            text.AppendLine();
        }

        private static void WriteReel(StringBuilder text, MachineModel machine, ReelAnalysis reel)
        {
            text.AppendLine($"## Reel {reel.ReelIndex + 1}: {reel.Length} stops, {reel.Symbols.Count} distinct symbols");
            text.AppendLine();
            text.AppendLine("```");
            for (int position = 0; position < reel.Length; position++)
            {
                text.Append($"{position,3}:{machine.Symbols[reel.Sequence[position]].Id,-10}");
                bool lineEnds = (position + 1) % PositionsPerStripLine == 0 || position == reel.Length - 1;
                if (lineEnds)
                {
                    text.AppendLine();
                }
            }

            text.AppendLine("```");
            text.AppendLine();
            WriteReelTable(text, machine, reel);
        }

        private static void WriteReelTable(StringBuilder text, MachineModel machine, ReelAnalysis reel)
        {
            var header = new StringBuilder("| Symbol | Count | P(symbol) |");
            var rule = new StringBuilder("|---|---:|---:|");
            for (int row = 0; row < machine.Rows; row++)
            {
                header.Append($" Row {row + 1} |");
                rule.Append("---:|");
            }

            header.Append(" Anywhere (counted) | 1 - (1 - p)^rows | Difference |");
            rule.Append("---:|---:|---:|");
            text.AppendLine(header.ToString());
            text.AppendLine(rule.ToString());
            foreach (ReelSymbolStats stats in reel.Symbols)
            {
                var line = new StringBuilder($"| {machine.Symbols[stats.Symbol].Id} | {stats.Occurrences} | {Fraction(stats.Probability.Value)} |");
                foreach (MathResult<Rational> row in stats.RowProbabilities)
                {
                    line.Append($" {Percent(row.Value)} |");
                }

                Rational difference = stats.IndependentRowsComparison.Value - stats.AnyVisible.Value;
                line.Append($" {Fraction(stats.AnyVisible.Value)} | {Percent(stats.IndependentRowsComparison.Value)} | {SignedPercent(difference)} |");
                text.AppendLine(line.ToString());
            }

            text.AppendLine();
        }

        private static void WriteAcrossReels(StringBuilder text, MachineModel machine)
        {
            int middle = machine.Rows / 2;
            var middleLine = new int[machine.Reels];
            for (int reel = 0; reel < machine.Reels; reel++)
            {
                middleLine[reel] = middle;
            }

            text.AppendLine($"## Runs from the leftmost reel, row {middle + 1} on every reel");
            text.AppendLine();
            text.AppendLine("P(exactly k) needs the first k reels to show the symbol in that row and reel k + 1 not to. These are symbol matches only; line pays and wild substitution are not applied.");
            text.AppendLine();
            WriteRunHeader(text, machine);
            for (int symbol = 0; symbol < machine.Symbols.Count; symbol++)
            {
                WriteRunRow(text, machine.Symbols[symbol].Id, MultiReelAnalyzer.RunsOnLine(machine, SymbolSet.Single(machine, symbol), middleLine));
            }

            text.AppendLine();
            text.AppendLine("## Runs from the leftmost reel, anywhere in each window");
            text.AppendLine();
            WriteRunHeader(text, machine);
            for (int symbol = 0; symbol < machine.Symbols.Count; symbol++)
            {
                WriteRunRow(text, machine.Symbols[symbol].Id, MultiReelAnalyzer.RunsAnywhere(machine, SymbolSet.Single(machine, symbol)));
            }

            text.AppendLine();
            WriteCounts(text, machine);
        }

        private static void WriteRunHeader(StringBuilder text, MachineModel machine)
        {
            var header = new StringBuilder("| Symbol |");
            var rule = new StringBuilder("|---|");
            for (int length = 1; length <= machine.Reels; length++)
            {
                header.Append($" Exactly {length} |");
                rule.Append("---:|");
            }

            text.AppendLine(header.ToString());
            text.AppendLine(rule.ToString());
        }

        private static void WriteRunRow(StringBuilder text, string name, IReadOnlyList<RunProbability> runs)
        {
            var line = new StringBuilder($"| {name} |");
            foreach (RunProbability run in runs)
            {
                line.Append($" {OneIn(run.Exactly.Value)} |");
            }

            text.AppendLine(line.ToString());
        }

        private static void WriteCounts(StringBuilder text, MachineModel machine)
        {
            for (int symbol = 0; symbol < machine.Symbols.Count; symbol++)
            {
                SymbolRole role = machine.Symbols[symbol].Role;
                if (role != SymbolRole.Scatter && role != SymbolRole.Jackpot)
                {
                    continue;
                }

                DiscreteDistribution count = MultiReelAnalyzer.CountAnywhere(machine, SymbolSet.Single(machine, symbol));
                text.AppendLine($"## {machine.Symbols[symbol].Id} ({role}) anywhere in the window");
                text.AppendLine();
                text.AppendLine("| Count | Probability | 1 in |");
                text.AppendLine("|---:|---:|---:|");
                foreach (Outcome outcome in count.Outcomes)
                {
                    text.AppendLine($"| {outcome.Value} | {Fraction(outcome.Probability)} | {OneIn(outcome.Probability)} |");
                }

                text.AppendLine();
            }
        }

        private static void WriteUnmodelled(StringBuilder text, MachineModel machine)
        {
            if (machine.UnmodelledRules.Count == 0)
            {
                return;
            }

            text.AppendLine("## Not covered by this report");
            text.AppendLine();
            foreach (string rule in machine.UnmodelledRules)
            {
                text.AppendLine($"- {rule}");
            }

            text.AppendLine();
        }

        private static string Fraction(Rational value)
        {
            return $"{value} ({Percent(value)})";
        }

        private static string Percent(Rational value)
        {
            return (value.ToDouble() * 100.0).ToString("0.###", CultureInfo.InvariantCulture) + "%";
        }

        private static string SignedPercent(Rational value)
        {
            string percent = Percent(value);
            if (value.Sign > 0)
            {
                return "+" + percent;
            }

            return percent;
        }

        private static string OneIn(Rational probability)
        {
            if (probability.IsZero)
            {
                return "never";
            }

            return "1 in " + (1.0 / probability.ToDouble()).ToString("#,0.#", CultureInfo.InvariantCulture);
        }
    }
}
