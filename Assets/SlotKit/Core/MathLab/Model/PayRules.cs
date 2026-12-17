using System.Collections.Generic;

namespace SlotMathLab
{
    // The win on one payline: which symbol paid, how many in the run and the pay in line bets
    public struct LineHit
    {
        public int Symbol;
        public int Count;
        public int Pay;
    }

    // Evaluates the symbols on one payline, left to right, exactly as the game does
    public interface ILineEvaluator
    {
        // A plain-language statement of the rule, for reports
        string Description { get; }

        // False when the line pays nothing; symbols holds one symbol per reel and must not be kept
        bool Evaluate(int[] symbols, out LineHit hit);
    }

    // Count or more scatters anywhere in the window pay the total bet times a multiplier and award free spins
    public sealed class ScatterAwardModel
    {
        public readonly int Count;
        public readonly int TotalBetMultiplier;
        public readonly int FreeSpins;

        public ScatterAwardModel(int count, int totalBetMultiplier, int freeSpins)
        {
            var problems = new List<string>();
            if (count < 1)
            {
                problems.Add($"A scatter award needs at least one scatter, not {count}.");
            }

            if (totalBetMultiplier < 0)
            {
                problems.Add($"A scatter award cannot pay a negative multiplier ({totalBetMultiplier}).");
            }

            if (freeSpins < 0)
            {
                problems.Add($"A scatter award cannot give a negative number of free spins ({freeSpins}).");
            }

            MathInputException.ThrowIfAny(problems);
            Count = count;
            TotalBetMultiplier = totalBetMultiplier;
            FreeSpins = freeSpins;
        }
    }

    // How a machine pays in the base game: its line rule, its scatter and the wager the pays are measured against
    public sealed class PayRules
    {
        public readonly ILineEvaluator Lines;
        // The scatter symbol index, or -1 when the machine has none
        public readonly int ScatterSymbol;
        // Only the highest award reached pays
        public readonly IReadOnlyList<ScatterAwardModel> ScatterAwards;
        // The configured line pay table, per symbol by run length, for display; empty when the source does not give it.
        // Analysis never reads it: pays always come from the line evaluator.
        public readonly IReadOnlyList<IReadOnlyList<int>> LinePayTable;

        public PayRules(ILineEvaluator lines, int scatterSymbol, IReadOnlyList<ScatterAwardModel> scatterAwards, IReadOnlyList<IReadOnlyList<int>> linePayTable = null)
        {
            if (lines == null)
            {
                throw new MathInputException("Pay rules need a line evaluator.");
            }

            MathInputException.ThrowIfAny(CheckAwards(scatterAwards));
            Lines = lines;
            ScatterSymbol = scatterSymbol;
            ScatterAwards = ReadOnly.Copy(scatterAwards);
            var table = new List<IReadOnlyList<int>>();
            if (linePayTable != null)
            {
                foreach (IReadOnlyList<int> pays in linePayTable)
                {
                    table.Add(ReadOnly.Copy(pays));
                }
            }

            LinePayTable = ReadOnly.Copy(table);
        }

        private static List<string> CheckAwards(IReadOnlyList<ScatterAwardModel> awards)
        {
            var problems = new List<string>();
            var counts = new HashSet<int>();
            if (awards == null)
            {
                return problems;
            }

            foreach (ScatterAwardModel award in awards)
            {
                if (award == null)
                {
                    problems.Add("A scatter award is missing.");
                }
                else if (!counts.Add(award.Count))
                {
                    problems.Add($"Two scatter awards both need {award.Count} scatters.");
                }
            }

            return problems;
        }

        // The award paid for this many scatters: the highest one reached, or null
        public ScatterAwardModel AwardFor(long scatters)
        {
            ScatterAwardModel best = null;
            foreach (ScatterAwardModel award in ScatterAwards)
            {
                bool reached = scatters >= award.Count;
                if (reached && (best == null || award.Count > best.Count))
                {
                    best = award;
                }
            }

            return best;
        }
    }
}
