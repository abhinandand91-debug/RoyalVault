using System.Collections.Generic;
using System.Numerics;
using System.Text;

namespace SlotMathLab
{
    // Exact payline pays by symbol-state aggregation. A payline reads one row on each reel, and reels stop
    // independently, so the line's symbols are independent across reels with P(symbol s on reel i) = stops
    // showing s in that row / L_i. Grouping each reel's stops by the symbol they show turns the
    // L_1 x ... x L_n stop combinations into a few distinct symbol tuples, each weighted by its number of
    // combinations; the machine's own line rule is run once per tuple. Paylines are NOT treated as independent
    // of each other: each line's expectation is exact on its own, and expectations add by linearity.
    public static class PaylineAnalyzer
    {
        private const string ExactPrecision = "Exact fraction; no rounding.";
        private const string UniformStop = "Each stop of a strip is equally likely.";
        private const string IndependentReels = "Each reel's stop is drawn independently of the others.";

        private sealed class SymbolStates
        {
            public int[][] Symbols;
            public long[][] Stops;
        }

        private sealed class LineTally
        {
            public Dictionary<(int Symbol, int Count, int Pay), BigInteger> Combinations = new Dictionary<(int Symbol, int Count, int Pay), BigInteger>();
            public long StatesEvaluated;
        }

        public static PaylineAnalysis AnalyzeAll(MachineModel machine)
        {
            RequirePays(machine);
            if (machine.PaylineCount == 0)
            {
                throw new MathInputException($"{machine.Name} has no paylines.");
            }

            var cache = new Dictionary<string, LineTally>();
            var lines = new List<LineAnalysis>(machine.PaylineCount);
            long evaluated = 0;
            var parts = new MathResult<Rational>[machine.PaylineCount];
            for (int payline = 0; payline < machine.PaylineCount; payline++)
            {
                SymbolStates states = StatesOf(machine, RowsOf(machine, payline));
                string key = Signature(states);
                if (!cache.TryGetValue(key, out LineTally tally))
                {
                    tally = Tally(machine, states);
                    cache.Add(key, tally);
                    evaluated += tally.StatesEvaluated;
                }

                lines.Add(Describe(machine, payline, tally));
                parts[payline] = lines[payline].ExpectedPay;
            }

            MathResult<Rational> total = ExpectedValues.Sum($"pay of all {machine.PaylineCount} paylines of {machine.Name} in line bets per spin (linearity: the lines are correlated, which does not change the sum of their expectations)", parts);
            return new PaylineAnalysis(lines, total, evaluated, cache.Count);
        }

        // One payline on its own
        public static LineAnalysis Analyze(MachineModel machine, int payline)
        {
            RequirePays(machine);
            if (payline < 0 || payline >= machine.PaylineCount)
            {
                throw new MathInputException($"Payline {payline + 1} is not on {machine.Name}.");
            }

            return Describe(machine, payline, Tally(machine, StatesOf(machine, RowsOf(machine, payline))));
        }

        private static void RequirePays(MachineModel machine)
        {
            if (machine.Pays == null)
            {
                throw new MathInputException($"{machine.Name} has no pay rules; payline mathematics cannot assume them.");
            }
        }

        private static int[] RowsOf(MachineModel machine, int payline)
        {
            var rows = new int[machine.Reels];
            for (int reel = 0; reel < machine.Reels; reel++)
            {
                rows[reel] = machine.PaylineRow(payline, reel);
            }

            return rows;
        }

        // Each reel's stops grouped by the symbol they show in the line's row
        private static SymbolStates StatesOf(MachineModel machine, int[] rows)
        {
            var states = new SymbolStates { Symbols = new int[machine.Reels][], Stops = new long[machine.Reels][] };
            for (int reel = 0; reel < machine.Reels; reel++)
            {
                var stopsBySymbol = new SortedDictionary<int, long>();
                for (int stop = 0; stop < machine.StripLength(reel); stop++)
                {
                    int symbol = machine.SymbolAt(reel, stop, rows[reel]);
                    stopsBySymbol.TryGetValue(symbol, out long seen);
                    stopsBySymbol[symbol] = seen + 1;
                }

                states.Symbols[reel] = new int[stopsBySymbol.Count];
                states.Stops[reel] = new long[stopsBySymbol.Count];
                int index = 0;
                foreach (KeyValuePair<int, long> entry in stopsBySymbol)
                {
                    states.Symbols[reel][index] = entry.Key;
                    states.Stops[reel][index] = entry.Value;
                    index++;
                }
            }

            return states;
        }

        // Lines whose reels show the same symbols in the same numbers share one distribution
        private static string Signature(SymbolStates states)
        {
            var key = new StringBuilder();
            for (int reel = 0; reel < states.Symbols.Length; reel++)
            {
                for (int index = 0; index < states.Symbols[reel].Length; index++)
                {
                    key.Append(states.Symbols[reel][index]).Append(':').Append(states.Stops[reel][index]).Append(',');
                }

                key.Append('|');
            }

            return key.ToString();
        }

        // Runs the line rule once per symbol tuple, weighting each win by the stop combinations giving it
        private static LineTally Tally(MachineModel machine, SymbolStates states)
        {
            var tally = new LineTally();
            int reels = machine.Reels;
            var choice = new int[reels];
            var symbols = new int[reels];
            while (true)
            {
                BigInteger weight = BigInteger.One;
                for (int reel = 0; reel < reels; reel++)
                {
                    symbols[reel] = states.Symbols[reel][choice[reel]];
                    weight *= states.Stops[reel][choice[reel]];
                }

                tally.StatesEvaluated++;
                if (machine.Pays.Lines.Evaluate(symbols, out LineHit hit))
                {
                    RequireValidHit(machine, hit);
                    var key = (hit.Symbol, hit.Count, hit.Pay);
                    tally.Combinations.TryGetValue(key, out BigInteger seen);
                    tally.Combinations[key] = seen + weight;
                }

                if (!Advance(states, choice))
                {
                    return tally;
                }
            }
        }

        private static bool Advance(SymbolStates states, int[] choice)
        {
            for (int reel = choice.Length - 1; reel >= 0; reel--)
            {
                choice[reel]++;
                if (choice[reel] < states.Symbols[reel].Length)
                {
                    return true;
                }

                choice[reel] = 0;
            }

            return false;
        }

        // The line rule is external code; a win it reports must name a real symbol and a run the line can hold
        internal static void RequireValidHit(MachineModel machine, LineHit hit)
        {
            bool knownSymbol = hit.Symbol >= 0 && hit.Symbol < machine.Symbols.Count;
            bool possibleRun = hit.Count >= 1 && hit.Count <= machine.Reels;
            if (!knownSymbol || !possibleRun)
            {
                throw new MathInputException($"The line rule reported symbol {hit.Symbol} x{hit.Count}, which {machine.Name} cannot show on one line.");
            }

            if (hit.Pay <= 0)
            {
                throw new MathInputException($"The line rule reported a win of {hit.Pay} line bets; a win must pay more than zero.");
            }
        }

        private static LineAnalysis Describe(MachineModel machine, int payline, LineTally tally)
        {
            int[] rows = RowsOf(machine, payline);
            BigInteger total = BigInteger.One;
            var lengths = new List<string>(machine.Reels);
            for (int reel = 0; reel < machine.Reels; reel++)
            {
                total *= machine.StripLength(reel);
                lengths.Add(machine.StripLength(reel).ToString());
            }

            string name = $"payline {payline + 1} {RowText(rows)} of {machine.Name}";
            string space = $"stops of all reels of {machine.Name} ({string.Join(" x ", lengths)} = {total} equally likely combinations), grouped by the symbol each reel shows on the payline";
            var wins = new List<WinningCombination>(tally.Combinations.Count);
            Rational expected = Rational.Zero;
            BigInteger hits = BigInteger.Zero;
            foreach (KeyValuePair<(int Symbol, int Count, int Pay), BigInteger> entry in tally.Combinations)
            {
                int symbol = entry.Key.Symbol;
                int count = entry.Key.Count;
                int pay = entry.Key.Pay;
                string winName = $"{machine.Symbols[symbol].Id} x{count} paying {pay} on {name}";
                var probability = Exact(new Rational(entry.Value, total), "P = combinations giving the win / all combinations", $"{winName}: {entry.Value} of {total}", space);
                var expectedPay = Exact(probability.Value * pay, "E = pay x P", $"{winName}: {pay} x {probability.Value}", space);
                wins.Add(new WinningCombination(symbol, count, pay, entry.Value, probability, expectedPay));
                expected += expectedPay.Value;
                hits += entry.Value;
            }

            wins.Sort(CompareWins);
            var lineExpected = Exact(expected, "E[line pay] = sum over symbol tuples t of pay(t) x product of P(reel i shows t_i in its row)", $"{name}: {wins.Count} paying combinations, rule: {machine.Pays.Lines.Description}", space);
            var hitProbability = Exact(new Rational(hits, total), "P(line pays) = paying combinations / all combinations", $"{name}: {hits} of {total}", space);
            return new LineAnalysis(payline, rows, wins, lineExpected, hitProbability, total);
        }

        private static int CompareWins(WinningCombination left, WinningCombination right)
        {
            if (left.Pay != right.Pay)
            {
                return right.Pay.CompareTo(left.Pay);
            }

            if (left.Symbol != right.Symbol)
            {
                return left.Symbol.CompareTo(right.Symbol);
            }

            return right.Count.CompareTo(left.Count);
        }

        private static MathResult<Rational> Exact(Rational value, string formula, string inputs, string space)
        {
            var provenance = new Provenance(formula, inputs, space, ExactPrecision, ResultKind.Exact, new[] { UniformStop, IndependentReels });
            return new MathResult<Rational>(value, provenance);
        }

        private static string RowText(int[] rows)
        {
            var text = new List<string>(rows.Length);
            foreach (int row in rows)
            {
                text.Add((row + 1).ToString());
            }

            return "(rows " + string.Join("-", text) + ")";
        }
    }
}
