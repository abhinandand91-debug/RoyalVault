using System.Collections.Generic;
using System.Numerics;

namespace SlotMathLab
{
    // Checks on calculation inputs; each returns every problem found, and is empty when the input is sound
    public static class MathValidation
    {
        public static List<string> Probability(Rational probability, string name)
        {
            var problems = new List<string>();
            if (probability.Sign < 0 || probability > Rational.One)
            {
                problems.Add($"The probability {name} is {probability}, outside 0 to 1.");
            }

            return problems;
        }

        public static List<string> Counts(BigInteger favourable, BigInteger total, string name)
        {
            var problems = new List<string>();
            if (total.Sign <= 0)
            {
                problems.Add($"The space for {name} has {total} outcomes; it needs at least one.");
            }

            if (favourable.Sign < 0 || favourable > total)
            {
                problems.Add($"{name} counts {favourable} favourable outcomes out of {total}.");
            }

            return problems;
        }

        public static List<string> Outcomes(IReadOnlyList<Outcome> outcomes)
        {
            var problems = new List<string>();
            if (outcomes == null || outcomes.Count == 0)
            {
                problems.Add("A distribution needs at least one outcome.");
                return problems;
            }

            Rational total = Rational.Zero;
            foreach (Outcome outcome in outcomes)
            {
                problems.AddRange(Probability(outcome.Probability, $"of value {outcome.Value}"));
                total += outcome.Probability;
            }

            if (total != Rational.One)
            {
                problems.Add($"The probabilities add up to {total}, not exactly 1.");
            }

            return problems;
        }

        public static List<string> ValueCounts(IReadOnlyList<KeyValuePair<long, long>> valueCounts)
        {
            var problems = new List<string>();
            if (valueCounts == null)
            {
                problems.Add("A distribution from counts needs its counts.");
                return problems;
            }

            BigInteger total = BigInteger.Zero;
            foreach (KeyValuePair<long, long> valueCount in valueCounts)
            {
                if (valueCount.Value < 0)
                {
                    problems.Add($"Value {valueCount.Key} has a negative count of {valueCount.Value}.");
                }

                total += valueCount.Value;
            }

            if (total.Sign <= 0)
            {
                problems.Add("A distribution from counts needs at least one counted outcome.");
            }

            return problems;
        }

        public static List<string> Cost(Rational cost, bool mustBePositive)
        {
            var problems = new List<string>();
            if (cost.Sign < 0 || (mustBePositive && cost.IsZero))
            {
                problems.Add($"The cost {cost} must be {(mustBePositive ? "above zero" : "zero or more")}.");
            }

            return problems;
        }
    }
}
