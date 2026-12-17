using System.Collections.Generic;

namespace SlotMathLab
{
    // Exact statistics of each reel strip, by going through every stop of the reel once
    public static class ReelAnalyzer
    {
        private const string ExactPrecision = "Exact fraction; no rounding.";
        private const string UniformStop = "Each stop of the strip is equally likely.";

        public static IReadOnlyList<ReelAnalysis> AnalyzeAll(MachineModel machine)
        {
            var reels = new List<ReelAnalysis>(machine.Reels);
            for (int reel = 0; reel < machine.Reels; reel++)
            {
                reels.Add(Analyze(machine, reel));
            }

            return ReadOnly.Copy(reels);
        }

        public static ReelAnalysis Analyze(MachineModel machine, int reel)
        {
            if (reel < 0 || reel >= machine.Reels)
            {
                throw new MathInputException($"Reel {reel + 1} is not on {machine.Name}.");
            }

            int length = machine.StripLength(reel);
            string space = $"one stop of reel {reel + 1} of {machine.Name}: {length} equally likely stops; the window shows {machine.Rows} adjacent strip positions, wrapping at the end";
            var sequence = new int[length];
            var order = new List<int>();
            for (int position = 0; position < length; position++)
            {
                sequence[position] = machine.SymbolOnStrip(reel, position);
                if (!order.Contains(sequence[position]))
                {
                    order.Add(sequence[position]);
                }
            }

            var symbols = new List<ReelSymbolStats>(order.Count);
            foreach (int symbol in order)
            {
                symbols.Add(SymbolStats(machine, reel, symbol, space));
            }

            return new ReelAnalysis(reel, length, sequence, symbols, space);
        }

        private static ReelSymbolStats SymbolStats(MachineModel machine, int reel, int symbol, string space)
        {
            int length = machine.StripLength(reel);
            string name = $"{machine.Symbols[symbol].Id} on reel {reel + 1}";
            int occurrences = 0;
            var rowStops = new int[machine.Rows];
            var countStops = new long[machine.Rows + 1];
            for (int stop = 0; stop < length; stop++)
            {
                if (machine.SymbolOnStrip(reel, stop) == symbol)
                {
                    occurrences++;
                }

                int shown = 0;
                for (int row = 0; row < machine.Rows; row++)
                {
                    if (machine.SymbolAt(reel, stop, row) == symbol)
                    {
                        rowStops[row]++;
                        shown++;
                    }
                }

                countStops[shown]++;
            }

            MathResult<Rational> probability = Counted("P(symbol) = occurrences / strip length", $"{name}: {occurrences} of {length} positions", new Rational(occurrences, length), space);
            var rows = new List<MathResult<Rational>>(machine.Rows);
            for (int row = 0; row < machine.Rows; row++)
            {
                string formula = $"P(row {row + 1}) = #stops s with strip[(s + {row}) mod L] = symbol / L";
                rows.Add(Counted(formula, $"{name}: {rowStops[row]} of {length} stops", new Rational(rowStops[row], length), space));
            }

            long visibleStops = length - countStops[0];
            MathResult<Rational> anyVisible = Counted("P(any row) = #stops whose window holds the symbol / L", $"{name}: {visibleStops} of {length} stops", new Rational(visibleStops, length), space);
            return new ReelSymbolStats(symbol, occurrences, probability, rows, anyVisible, IndependentRows(probability, machine.Rows, name), CountDistribution(countStops, name, space));
        }

        private static MathResult<Rational> Counted(string formula, string inputs, Rational value, string space)
        {
            return new MathResult<Rational>(value, new Provenance(formula, inputs, space, ExactPrecision, ResultKind.Exact, new[] { UniformStop }));
        }

        // The figure independent rows would give; kept to show why the window must be counted instead
        private static MathResult<Rational> IndependentRows(MathResult<Rational> probability, int rows, string name)
        {
            Rational value = Rational.One - (Rational.One - probability.Value).Pow(rows);
            Provenance provenance = Provenance.Combine(
                "1 - (1 - p)^rows",
                $"{name}: p = {probability.Value}, rows = {rows}",
                ExactPrecision,
                ResultKind.Analytical,
                new[] { probability.Provenance },
                new[] { "Comparison only: it treats the rows as independent draws, which a reel's adjacent window is not." });
            return new MathResult<Rational>(value, provenance);
        }

        private static DiscreteDistribution CountDistribution(long[] countStops, string name, string space)
        {
            var counts = new List<KeyValuePair<long, long>>(countStops.Length);
            for (int shown = 0; shown < countStops.Length; shown++)
            {
                counts.Add(new KeyValuePair<long, long>(shown, countStops[shown]));
            }

            var origin = new Provenance("P(k shown) = #stops whose window holds it k times / L", name, space, ExactPrecision, ResultKind.Exact, new[] { UniformStop });
            return DiscreteDistribution.FromCounts(counts, origin);
        }
    }
}
