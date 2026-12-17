using System.Collections.Generic;
using NUnit.Framework;
using SlotMathLab;

namespace RoyalVault.Tests
{
    // Checks the reel analyzers against every stop combination of a machine, built straight from the raw strips with its
    // own window code, so it shares nothing with what it checks
    public static class ReelBruteForce
    {
        private sealed class Tally
        {
            public long[,] OnRow;
            public long[] Anywhere;
            public long[,] OnLine;
            public long[,] ExactlyOnLine;
            public long[] ExactlyAnywhere;
            public Dictionary<int, long> Count = new Dictionary<int, long>();
        }

        public static void AssertMatches(MachineModel machine, int[][] strips, int rows, int[][] lines, IReadOnlyList<SymbolSet> sets)
        {
            int reels = strips.Length;
            var tallies = new Tally[sets.Count];
            for (int setIndex = 0; setIndex < sets.Count; setIndex++)
            {
                tallies[setIndex] = new Tally
                {
                    OnRow = new long[reels, rows],
                    Anywhere = new long[reels],
                    OnLine = new long[lines.Length, reels + 1],
                    ExactlyOnLine = new long[lines.Length, reels + 1],
                    ExactlyAnywhere = new long[reels + 1],
                };
            }

            var anyMatch = new long[lines.Length, reels + 1];
            var stops = new int[reels];
            long total = 0;
            var grid = new int[reels, rows];
            do
            {
                total++;
                Fill(strips, rows, stops, grid);
                for (int setIndex = 0; setIndex < sets.Count; setIndex++)
                {
                    Count(sets[setIndex], grid, reels, rows, lines, tallies[setIndex]);
                }

                CountAnyMatch(grid, reels, lines, anyMatch);
            }
            while (Next(strips, stops));

            for (int setIndex = 0; setIndex < sets.Count; setIndex++)
            {
                Compare(machine, sets[setIndex], tallies[setIndex], total, reels, rows, lines);
            }

            for (int line = 0; line < lines.Length; line++)
            {
                for (int length = 1; length <= reels; length++)
                {
                    Assert.That(MultiReelAnalyzer.AnyMatchOnLine(machine, lines[line], length).Value, Is.EqualTo(new Rational(anyMatch[line, length], total)), $"any match, line {line + 1}, {length} reels");
                }
            }
        }

        private static void Fill(int[][] strips, int rows, int[] stops, int[,] grid)
        {
            for (int reel = 0; reel < strips.Length; reel++)
            {
                for (int row = 0; row < rows; row++)
                {
                    grid[reel, row] = strips[reel][(stops[reel] + row) % strips[reel].Length];
                }
            }
        }

        private static bool Next(int[][] strips, int[] stops)
        {
            for (int reel = stops.Length - 1; reel >= 0; reel--)
            {
                stops[reel]++;
                if (stops[reel] < strips[reel].Length)
                {
                    return true;
                }

                stops[reel] = 0;
            }

            return false;
        }

        private static void Count(SymbolSet set, int[,] grid, int reels, int rows, int[][] lines, Tally tally)
        {
            var anywhere = new bool[reels];
            int cells = 0;
            for (int reel = 0; reel < reels; reel++)
            {
                for (int row = 0; row < rows; row++)
                {
                    if (set.Contains(grid[reel, row]))
                    {
                        tally.OnRow[reel, row]++;
                        anywhere[reel] = true;
                        cells++;
                    }
                }

                if (anywhere[reel])
                {
                    tally.Anywhere[reel]++;
                }
            }

            tally.Count.TryGetValue(cells, out long seen);
            tally.Count[cells] = seen + 1;
            tally.ExactlyAnywhere[RunLength(anywhere)]++;
            for (int line = 0; line < lines.Length; line++)
            {
                var onLine = new bool[reels];
                for (int reel = 0; reel < reels; reel++)
                {
                    onLine[reel] = set.Contains(grid[reel, lines[line][reel]]);
                }

                int run = RunLength(onLine);
                tally.ExactlyOnLine[line, run]++;
                for (int length = 1; length <= run; length++)
                {
                    tally.OnLine[line, length]++;
                }
            }
        }

        private static void CountAnyMatch(int[,] grid, int reels, int[][] lines, long[,] anyMatch)
        {
            for (int line = 0; line < lines.Length; line++)
            {
                int first = grid[0, lines[line][0]];
                for (int length = 1; length <= reels; length++)
                {
                    if (grid[length - 1, lines[line][length - 1]] != first)
                    {
                        break;
                    }

                    anyMatch[line, length]++;
                }
            }
        }

        private static int RunLength(bool[] matches)
        {
            int run = 0;
            while (run < matches.Length && matches[run])
            {
                run++;
            }

            return run;
        }

        private static void Compare(MachineModel machine, SymbolSet set, Tally tally, long total, int reels, int rows, int[][] lines)
        {
            for (int reel = 0; reel < reels; reel++)
            {
                for (int row = 0; row < rows; row++)
                {
                    Assert.That(MultiReelAnalyzer.OnRow(machine, set, reel, row).Value, Is.EqualTo(new Rational(tally.OnRow[reel, row], total)), $"{set} reel {reel + 1} row {row + 1}");
                }

                Assert.That(MultiReelAnalyzer.Anywhere(machine, set, reel).Value, Is.EqualTo(new Rational(tally.Anywhere[reel], total)), $"{set} anywhere on reel {reel + 1}");
            }

            for (int line = 0; line < lines.Length; line++)
            {
                IReadOnlyList<RunProbability> runs = MultiReelAnalyzer.RunsOnLine(machine, set, lines[line]);
                for (int length = 1; length <= reels; length++)
                {
                    Assert.That(MultiReelAnalyzer.OnLine(machine, set, lines[line], length).Value, Is.EqualTo(new Rational(tally.OnLine[line, length], total)), $"{set} on line {line + 1}, {length} reels");
                    Assert.That(runs[length - 1].AtLeast.Value, Is.EqualTo(new Rational(tally.OnLine[line, length], total)), $"{set} at least {length} on line {line + 1}");
                    Assert.That(runs[length - 1].Exactly.Value, Is.EqualTo(new Rational(tally.ExactlyOnLine[line, length], total)), $"{set} exactly {length} on line {line + 1}");
                    Assert.That((long)runs[length - 1].ExactlyCombinations, Is.EqualTo(tally.ExactlyOnLine[line, length]), $"{set} combinations of exactly {length} on line {line + 1}");
                }
            }

            IReadOnlyList<RunProbability> visibleRuns = MultiReelAnalyzer.RunsAnywhere(machine, set);
            long atLeast = total - tally.ExactlyAnywhere[0];
            for (int length = 1; length <= reels; length++)
            {
                Assert.That(visibleRuns[length - 1].Exactly.Value, Is.EqualTo(new Rational(tally.ExactlyAnywhere[length], total)), $"{set} exactly {length} visible from the left");
                Assert.That(visibleRuns[length - 1].AtLeast.Value, Is.EqualTo(new Rational(atLeast, total)), $"{set} at least {length} visible from the left");
                Assert.That(MultiReelAnalyzer.AnywhereOnReels(machine, set, length).Value, Is.EqualTo(new Rational(atLeast, total)), $"{set} visible on each of {length} reels");
                atLeast -= tally.ExactlyAnywhere[length];
            }

            DiscreteDistribution count = MultiReelAnalyzer.CountAnywhere(machine, set);
            foreach (KeyValuePair<int, long> cells in tally.Count)
            {
                Assert.That(count.ProbabilityOf(cells.Key), Is.EqualTo(new Rational(cells.Value, total)), $"{set} shown {cells.Key} times");
            }

            Assert.That(count.Outcomes.Count, Is.EqualTo(tally.Count.Count), $"{set} count values");
        }
    }
}
