using System.Collections.Generic;

namespace SlotMathLab
{
    // One symbol on one reel: how often it is on the strip and how likely it is to show
    public sealed class ReelSymbolStats
    {
        public readonly int Symbol;
        public readonly int Occurrences;
        // P(symbol) = occurrences / strip length: the chance one stop lands on it
        public readonly MathResult<Rational> Probability;
        // P(symbol in row r), one per row from the top; equal for every row because each row is the strip shifted
        public readonly IReadOnlyList<MathResult<Rational>> RowProbabilities;
        // P(symbol anywhere in the window), counted over stops because the rows of one stop are adjacent, not independent
        public readonly MathResult<Rational> AnyVisible;
        // 1 - (1 - p)^rows: what independent rows would give; shown only to compare, it is not this reel's probability
        public readonly MathResult<Rational> IndependentRowsComparison;
        // How many times it shows in the window: 0 to rows
        public readonly DiscreteDistribution CountInWindow;

        public ReelSymbolStats(int symbol, int occurrences, MathResult<Rational> probability, IReadOnlyList<MathResult<Rational>> rowProbabilities, MathResult<Rational> anyVisible, MathResult<Rational> independentRowsComparison, DiscreteDistribution countInWindow)
        {
            Symbol = symbol;
            Occurrences = occurrences;
            Probability = probability;
            RowProbabilities = ReadOnly.Copy(rowProbabilities);
            AnyVisible = anyVisible;
            IndependentRowsComparison = independentRowsComparison;
            CountInWindow = countInWindow;
        }
    }

    // Everything about one reel's strip
    public sealed class ReelAnalysis
    {
        public readonly int ReelIndex;
        public readonly int Length;
        public readonly IReadOnlyList<int> Sequence;
        // In order of first appearance on the strip
        public readonly IReadOnlyList<ReelSymbolStats> Symbols;
        public readonly string ProbabilitySpace;

        public ReelAnalysis(int reelIndex, int length, IReadOnlyList<int> sequence, IReadOnlyList<ReelSymbolStats> symbols, string probabilitySpace)
        {
            ReelIndex = reelIndex;
            Length = length;
            Sequence = ReadOnly.Copy(sequence);
            Symbols = ReadOnly.Copy(symbols);
            ProbabilitySpace = probabilitySpace;
        }

        // The stats for a symbol, or null when the strip does not hold it
        public ReelSymbolStats For(int symbol)
        {
            foreach (ReelSymbolStats stats in Symbols)
            {
                if (stats.Symbol == symbol)
                {
                    return stats;
                }
            }

            return null;
        }
    }
}
