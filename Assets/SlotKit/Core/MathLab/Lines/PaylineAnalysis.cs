using System.Collections.Generic;
using System.Numerics;

namespace SlotMathLab
{
    // One way a payline pays: a symbol, a run length and its pay, with how many stop combinations give it
    public sealed class WinningCombination
    {
        public readonly int Symbol;
        public readonly int Count;
        // In line bets
        public readonly int Pay;
        public readonly BigInteger Combinations;
        public readonly MathResult<Rational> Probability;
        // Pay x probability, in line bets per spin
        public readonly MathResult<Rational> ExpectedPay;

        public WinningCombination(int symbol, int count, int pay, BigInteger combinations, MathResult<Rational> probability, MathResult<Rational> expectedPay)
        {
            Symbol = symbol;
            Count = count;
            Pay = pay;
            Combinations = combinations;
            Probability = probability;
            ExpectedPay = expectedPay;
        }
    }

    // Everything one payline pays, over all stop combinations
    public sealed class LineAnalysis
    {
        public readonly int Payline;
        public readonly IReadOnlyList<int> Rows;
        // Best paying first
        public readonly IReadOnlyList<WinningCombination> Wins;
        // In line bets per spin
        public readonly MathResult<Rational> ExpectedPay;
        public readonly MathResult<Rational> HitProbability;
        public readonly BigInteger TotalCombinations;

        public LineAnalysis(int payline, IReadOnlyList<int> rows, IReadOnlyList<WinningCombination> wins, MathResult<Rational> expectedPay, MathResult<Rational> hitProbability, BigInteger totalCombinations)
        {
            Payline = payline;
            Rows = ReadOnly.Copy(rows);
            Wins = ReadOnly.Copy(wins);
            ExpectedPay = expectedPay;
            HitProbability = hitProbability;
            TotalCombinations = totalCombinations;
        }
    }

    // Every payline of a machine and their sum
    public sealed class PaylineAnalysis
    {
        public readonly IReadOnlyList<LineAnalysis> Lines;
        // Sum over paylines by linearity, in line bets per spin
        public readonly MathResult<Rational> ExpectedPay;
        // Symbol tuples the line rule was run on, against the stop combinations a full enumeration would visit
        public readonly long SymbolStatesEvaluated;
        public readonly int DistinctLineDistributions;

        public PaylineAnalysis(IReadOnlyList<LineAnalysis> lines, MathResult<Rational> expectedPay, long symbolStatesEvaluated, int distinctLineDistributions)
        {
            Lines = ReadOnly.Copy(lines);
            ExpectedPay = expectedPay;
            SymbolStatesEvaluated = symbolStatesEvaluated;
            DistinctLineDistributions = distinctLineDistributions;
        }
    }
}
