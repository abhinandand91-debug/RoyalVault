using System.Collections.Generic;
using System.Numerics;

namespace SlotMathLab
{
    // A run of matching symbols from the leftmost reel
    public sealed class RunProbability
    {
        public readonly int Length;
        // The first Length reels match, whatever the next reel shows
        public readonly MathResult<Rational> AtLeast;
        // The first Length reels match and the next one does not (the last reel has no next one)
        public readonly MathResult<Rational> Exactly;
        // Stop combinations of the whole machine giving exactly this run, out of TotalCombinations
        public readonly BigInteger ExactlyCombinations;
        public readonly BigInteger TotalCombinations;

        public RunProbability(int length, MathResult<Rational> atLeast, MathResult<Rational> exactly, BigInteger exactlyCombinations, BigInteger totalCombinations)
        {
            Length = length;
            AtLeast = atLeast;
            Exactly = exactly;
            ExactlyCombinations = exactlyCombinations;
            TotalCombinations = totalCombinations;
        }
    }

    // Probabilities across reels. Reels stop independently, so events on different reels multiply; rows of one reel
    // come from one stop, so a reel's own event is always counted over its stops, never built from independent rows.
    public static class MultiReelAnalyzer
    {
        private const string ExactPrecision = "Exact fraction; no rounding.";
        private const string UniformStop = "Each stop of a strip is equally likely.";
        private const string IndependentReels = "Each reel's stop is drawn independently of the others.";

        // P(the set shows in this row of this reel)
        public static MathResult<Rational> OnRow(MachineModel machine, SymbolSet set, int reel, int row)
        {
            RequireRow(machine, row);
            long stops = CountStops(machine, set, reel, row);
            return ReelEvent(machine, reel, stops, $"{set} in row {row + 1} of reel {reel + 1}", "P = #stops showing the set in the row / L");
        }

        // P(the set shows anywhere in the window of this reel)
        public static MathResult<Rational> Anywhere(MachineModel machine, SymbolSet set, int reel)
        {
            long stops = CountStops(machine, set, reel, -1);
            return ReelEvent(machine, reel, stops, $"{set} anywhere on reel {reel + 1}", "P = #stops whose window holds the set / L");
        }

        // P(the set shows on every one of the first reelCount reels, in the given row of each)
        public static MathResult<Rational> OnLine(MachineModel machine, SymbolSet set, IReadOnlyList<int> rows, int reelCount)
        {
            RequireLine(machine, rows, reelCount);
            var events = new MathResult<Rational>[reelCount];
            for (int reel = 0; reel < reelCount; reel++)
            {
                events[reel] = OnRow(machine, set, reel, rows[reel]);
            }

            return Product($"{set} on the first {reelCount} reels of the line {Describe(rows)}", events);
        }

        // P(the set shows somewhere on every one of the first reelCount reels)
        public static MathResult<Rational> AnywhereOnReels(MachineModel machine, SymbolSet set, int reelCount)
        {
            RequireReelCount(machine, reelCount);
            var events = new MathResult<Rational>[reelCount];
            for (int reel = 0; reel < reelCount; reel++)
            {
                events[reel] = Anywhere(machine, set, reel);
            }

            return Product($"{set} visible on each of the first {reelCount} reels", events);
        }

        // Runs of 1 to all reels along a line: P(at least k) = product of the first k reels, P(exactly k) adds a miss on reel k + 1
        public static IReadOnlyList<RunProbability> RunsOnLine(MachineModel machine, SymbolSet set, IReadOnlyList<int> rows)
        {
            RequireLine(machine, rows, machine.Reels);
            var hits = new long[machine.Reels];
            for (int reel = 0; reel < machine.Reels; reel++)
            {
                RequireRow(machine, rows[reel]);
                hits[reel] = CountStops(machine, set, reel, rows[reel]);
            }

            return Runs(machine, hits, $"{set} along the line {Describe(rows)}", "P(set in its row of reel i) = #stops / L_i");
        }

        // Runs of 1 to all reels where the set may show in any row of each reel
        public static IReadOnlyList<RunProbability> RunsAnywhere(MachineModel machine, SymbolSet set)
        {
            var hits = new long[machine.Reels];
            for (int reel = 0; reel < machine.Reels; reel++)
            {
                hits[reel] = CountStops(machine, set, reel, -1);
            }

            return Runs(machine, hits, $"{set} visible on consecutive reels from the left", "P(set anywhere on reel i) = #stops whose window holds it / L_i");
        }

        // P(the first reelCount reels of a line all show the same symbol, whichever it is); symbols exclude each other in a cell
        public static MathResult<Rational> AnyMatchOnLine(MachineModel machine, IReadOnlyList<int> rows, int reelCount)
        {
            RequireLine(machine, rows, reelCount);
            Rational total = Rational.Zero;
            var sources = new List<Provenance>();
            for (int symbol = 0; symbol < machine.Symbols.Count; symbol++)
            {
                MathResult<Rational> match = OnLine(machine, SymbolSet.Single(machine, symbol), rows, reelCount);
                total += match.Value;
                sources.Add(match.Provenance);
            }

            Provenance provenance = Provenance.Combine(
                "P(any match) = sum over symbols s of P(s on every reel of the line)",
                $"{machine.Symbols.Count} symbols, first {reelCount} reels of the line {Describe(rows)}",
                ExactPrecision,
                ResultKind.Exact,
                sources,
                new[] { "A cell shows one symbol, so matches on different symbols are disjoint and add." },
                Space(machine, reelCount));
            return new MathResult<Rational>(total, provenance);
        }

        // How many cells of the whole window show the set: each reel's count over its stops, convolved across reels
        public static DiscreteDistribution CountAnywhere(MachineModel machine, SymbolSet set)
        {
            DiscreteDistribution total = null;
            for (int reel = 0; reel < machine.Reels; reel++)
            {
                DiscreteDistribution onReel = WindowCount(machine, set, reel);
                if (total == null)
                {
                    total = onReel;
                }
                else
                {
                    total = total.Convolve(onReel, $"{set} count on reels 1 to {reel + 1}");
                }
            }

            return total;
        }

        // How many cells of one reel's window show the set, over its stops
        public static DiscreteDistribution WindowCount(MachineModel machine, SymbolSet set, int reel)
        {
            var countStops = new long[machine.Rows + 1];
            for (int stop = 0; stop < machine.StripLength(reel); stop++)
            {
                countStops[ShownInWindow(machine, set, reel, stop)]++;
            }

            var counts = new List<KeyValuePair<long, long>>(countStops.Length);
            for (int shown = 0; shown < countStops.Length; shown++)
            {
                counts.Add(new KeyValuePair<long, long>(shown, countStops[shown]));
            }

            var origin = new Provenance("P(k cells) = #stops whose window shows the set k times / L", $"{set} on reel {reel + 1}", Space(machine, reel, reel + 1), ExactPrecision, ResultKind.Exact, new[] { UniformStop });
            return DiscreteDistribution.FromCounts(counts, origin);
        }

        private static IReadOnlyList<RunProbability> Runs(MachineModel machine, long[] hits, string name, string perReelFormula)
        {
            var allReels = new List<int>();
            for (int reel = 0; reel < machine.Reels; reel++)
            {
                allReels.Add(reel);
            }

            BigInteger total = StopEnumerator.CombinationCount(machine, allReels);
            var runs = new List<RunProbability>(machine.Reels);
            BigInteger matching = BigInteger.One;
            for (int length = 1; length <= machine.Reels; length++)
            {
                matching *= hits[length - 1];
                // combinations: the matching reels' hits, a miss on the next reel, anything on the rest
                BigInteger atLeastCount = matching * Rest(machine, length);
                BigInteger exactlyCount = atLeastCount;
                if (length < machine.Reels)
                {
                    exactlyCount = matching * (machine.StripLength(length) - hits[length]) * Rest(machine, length + 1);
                }

                runs.Add(new RunProbability(
                    length,
                    RunResult("P(at least k) = product over reels i <= k of p_i", $"{name}: at least {length}", new Rational(atLeastCount, total), perReelFormula, machine),
                    RunResult("P(exactly k) = product over i <= k of p_i x (1 - p_(k+1))", $"{name}: exactly {length}", new Rational(exactlyCount, total), perReelFormula, machine),
                    exactlyCount,
                    total));
            }

            return ReadOnly.Copy(runs);
        }

        private static BigInteger Rest(MachineModel machine, int fromReel)
        {
            BigInteger rest = BigInteger.One;
            for (int reel = fromReel; reel < machine.Reels; reel++)
            {
                rest *= machine.StripLength(reel);
            }

            return rest;
        }

        private static MathResult<Rational> RunResult(string formula, string inputs, Rational value, string perReelFormula, MachineModel machine)
        {
            var provenance = new Provenance(formula + "; " + perReelFormula, inputs, Space(machine, 0, machine.Reels), ExactPrecision, ResultKind.Exact, new[] { UniformStop, IndependentReels });
            return new MathResult<Rational>(value, provenance);
        }

        private static MathResult<Rational> ReelEvent(MachineModel machine, int reel, long stops, string name, string formula)
        {
            int length = machine.StripLength(reel);
            var provenance = new Provenance(formula, $"{name}: {stops} of {length} stops", Space(machine, reel, reel + 1), ExactPrecision, ResultKind.Exact, new[] { UniformStop });
            return new MathResult<Rational>(new Rational(stops, length), provenance);
        }

        private static MathResult<Rational> Product(string name, MathResult<Rational>[] events)
        {
            Rational product = Rational.One;
            var sources = new List<Provenance>(events.Length);
            foreach (MathResult<Rational> reelEvent in events)
            {
                product *= reelEvent.Value;
                sources.Add(reelEvent.Provenance);
            }

            Provenance provenance = Provenance.Combine("P(all reels) = product of each reel's probability", name, ExactPrecision, ResultKind.Exact, sources, new[] { IndependentReels });
            return new MathResult<Rational>(product, provenance);
        }

        // Stops of a reel showing the set in a row, or anywhere in the window when row is -1
        private static long CountStops(MachineModel machine, SymbolSet set, int reel, int row)
        {
            RequireReel(machine, reel);
            long count = 0;
            for (int stop = 0; stop < machine.StripLength(reel); stop++)
            {
                bool shows;
                if (row < 0)
                {
                    shows = ShownInWindow(machine, set, reel, stop) > 0;
                }
                else
                {
                    shows = set.Contains(machine.SymbolAt(reel, stop, row));
                }

                if (shows)
                {
                    count++;
                }
            }

            return count;
        }

        private static int ShownInWindow(MachineModel machine, SymbolSet set, int reel, int stop)
        {
            int shown = 0;
            for (int row = 0; row < machine.Rows; row++)
            {
                if (set.Contains(machine.SymbolAt(reel, stop, row)))
                {
                    shown++;
                }
            }

            return shown;
        }

        private static string Space(MachineModel machine, int reelCount)
        {
            return Space(machine, 0, reelCount);
        }

        private static string Space(MachineModel machine, int firstReel, int endReel)
        {
            var lengths = new List<string>();
            for (int reel = firstReel; reel < endReel; reel++)
            {
                lengths.Add(machine.StripLength(reel).ToString());
            }

            return $"stops of reels {firstReel + 1} to {endReel} of {machine.Name} ({string.Join(" x ", lengths)} equally likely combinations)";
        }

        private static string Describe(IReadOnlyList<int> rows)
        {
            var text = new List<string>(rows.Count);
            foreach (int row in rows)
            {
                text.Add((row + 1).ToString());
            }

            return "(rows " + string.Join("-", text) + ")";
        }

        private static void RequireReel(MachineModel machine, int reel)
        {
            if (reel < 0 || reel >= machine.Reels)
            {
                throw new MathInputException($"Reel {reel + 1} is not on {machine.Name}.");
            }
        }

        private static void RequireRow(MachineModel machine, int row)
        {
            if (row < 0 || row >= machine.Rows)
            {
                throw new MathInputException($"Row {row + 1} is outside the {machine.Rows}-row window.");
            }
        }

        private static void RequireReelCount(MachineModel machine, int reelCount)
        {
            if (reelCount < 1 || reelCount > machine.Reels)
            {
                throw new MathInputException($"{reelCount} reels is outside 1 to {machine.Reels}.");
            }
        }

        private static void RequireLine(MachineModel machine, IReadOnlyList<int> rows, int reelCount)
        {
            RequireReelCount(machine, reelCount);
            if (rows == null || rows.Count < reelCount)
            {
                throw new MathInputException($"The line needs a row for each of the first {reelCount} reels.");
            }
        }
    }
}
