using System.Collections.Generic;
using System.Numerics;

namespace SlotMathLab
{
    // One part of the return, as a fraction of the total bet, and how it was obtained
    public sealed class RtpContribution
    {
        public readonly string Name;
        public readonly CalculationMethod Method;
        public readonly MathResult<Rational> Rtp;

        public RtpContribution(string name, CalculationMethod method, MathResult<Rational> rtp)
        {
            Name = name;
            Method = method;
            Rtp = rtp;
        }
    }

    // What computing the base game a given way costs, in evaluations of the line rule
    public sealed class ComputationCost
    {
        public readonly BigInteger StopCombinations;
        public readonly BigInteger FullEnumerationEvaluations;
        public readonly long SymbolStatesEvaluated;
        public readonly int DistinctLineDistributions;

        public ComputationCost(BigInteger stopCombinations, BigInteger fullEnumerationEvaluations, long symbolStatesEvaluated, int distinctLineDistributions)
        {
            StopCombinations = stopCombinations;
            FullEnumerationEvaluations = fullEnumerationEvaluations;
            SymbolStatesEvaluated = symbolStatesEvaluated;
            DistinctLineDistributions = distinctLineDistributions;
        }
    }

    public sealed class BaseGameRtpResult
    {
        public readonly string WagerBasis;
        public readonly PaylineAnalysis Lines;
        // Null when the machine has no scatter awards
        public readonly ScatterAnalysis Scatter;
        public readonly IReadOnlyList<RtpContribution> Contributions;
        // Base-game line and scatter pays only; see Unmodelled for what is left out
        public readonly MathResult<Rational> Total;
        public readonly ComputationCost Cost;
        public readonly IReadOnlyList<string> Unmodelled;
        public readonly IReadOnlyList<string> Assumptions;

        public BaseGameRtpResult(string wagerBasis, PaylineAnalysis lines, ScatterAnalysis scatter, IReadOnlyList<RtpContribution> contributions, MathResult<Rational> total, ComputationCost cost, IReadOnlyList<string> unmodelled, IReadOnlyList<string> assumptions)
        {
            WagerBasis = wagerBasis;
            Lines = lines;
            Scatter = scatter;
            Contributions = ReadOnly.Copy(contributions);
            Total = total;
            Cost = cost;
            Unmodelled = ReadOnly.Copy(unmodelled);
            Assumptions = ReadOnly.Copy(assumptions);
        }
    }

    // Theoretical base-game RTP = expected base-game pay / total bet, from exact per-line and scatter expectations
    // added by linearity (which holds whether or not the paylines and scatter are correlated, and they are)
    public static class BaseGameRtp
    {
        public static BaseGameRtpResult Analyze(MachineModel machine)
        {
            PaylineAnalysis lines = PaylineAnalyzer.AnalyzeAll(machine);
            ScatterAnalysis scatter = ScatterAnalyzer.Analyze(machine);
            Rational paylines = machine.PaylineCount;
            var contributions = new List<RtpContribution>
            {
                new RtpContribution("Base-game line pays", CalculationMethod.ExactEnumerated, ExpectedValues.ReturnToPlayer(lines.ExpectedPay, paylines)),
            };
            if (scatter != null)
            {
                contributions.Add(new RtpContribution("Scatter pays", CalculationMethod.ExactAnalytical, scatter.ExpectedPay));
            }

            var parts = new MathResult<Rational>[contributions.Count];
            for (int part = 0; part < parts.Length; part++)
            {
                parts[part] = contributions[part].Rtp;
            }

            MathResult<Rational> total = ExpectedValues.Sum($"base-game RTP of {machine.Name} from line and scatter pays", parts);
            var cost = new ComputationCost(
                StopEnumerator.CombinationCount(machine, FullOutcomeEnumerator.AllReels(machine)),
                FullOutcomeEnumerator.EvaluationCost(machine),
                lines.SymbolStatesEvaluated,
                lines.DistinctLineDistributions);
            return new BaseGameRtpResult(WagerBasis(machine), lines, scatter, contributions, total, cost, machine.UnmodelledRules, Assumptions(machine));
        }

        private static string WagerBasis(MachineModel machine)
        {
            return $"Total bet = line bet x {machine.PaylineCount} paylines. Line pays are paytable value x line bet; scatter pays are multiplier x total bet. RTP = expected pay / total bet, so it does not depend on the bet level for these pays.";
        }

        private static List<string> Assumptions(MachineModel machine)
        {
            return new List<string>
            {
                "Each reel stops uniformly at one of its strip positions, independently of the other reels.",
                $"The window shows {machine.Rows} adjacent strip positions per reel, wrapping at the strip's end.",
                "Every payline is evaluated by the machine's own line rule and every line's win is paid; the lines are correlated, so only their expectations are added.",
                "Only the highest scatter award reached pays.",
                "Base-game spins with no feature changing the grid after the stop (see the unmodelled mechanics).",
            };
        }
    }
}
