using System;
using System.Collections.Generic;
using System.Numerics;

namespace SlotMathLab
{
    // One value a random quantity can take and its probability
    public readonly struct Outcome
    {
        public readonly Rational Value;
        public readonly Rational Probability;

        public Outcome(Rational value, Rational probability)
        {
            Value = value;
            Probability = probability;
        }

        public override string ToString()
        {
            return $"{Value} with {Probability}";
        }
    }

    // A random quantity with finitely many values and exact probabilities that add up to exactly 1
    public sealed class DiscreteDistribution
    {
        // Possible values, smallest first; values with probability 0 are left out
        private readonly Outcome[] outcomes;
        private readonly IReadOnlyList<Outcome> outcomesView;

        public readonly Provenance Origin;

        private DiscreteDistribution(Outcome[] outcomes, Provenance origin)
        {
            this.outcomes = outcomes;
            outcomesView = Array.AsReadOnly(outcomes);
            Origin = origin ?? throw new ArgumentNullException(nameof(origin), "A distribution needs its provenance.");
        }

        public IReadOnlyList<Outcome> Outcomes
        {
            get
            {
                return outcomesView;
            }
        }

        public Rational MinimumValue
        {
            get
            {
                return outcomes[0].Value;
            }
        }

        public Rational MaximumValue
        {
            get
            {
                return outcomes[outcomes.Length - 1].Value;
            }
        }

        // From values and probabilities; equal values are merged
        public static DiscreteDistribution Create(IReadOnlyList<Outcome> outcomes, Provenance origin)
        {
            MathInputException.ThrowIfAny(MathValidation.Outcomes(outcomes));
            return new DiscreteDistribution(Merge(outcomes), origin);
        }

        // From how many equally likely outcomes give each value
        public static DiscreteDistribution FromCounts(IReadOnlyList<KeyValuePair<long, long>> valueCounts, Provenance origin)
        {
            MathInputException.ThrowIfAny(MathValidation.ValueCounts(valueCounts));
            BigInteger total = BigInteger.Zero;
            foreach (KeyValuePair<long, long> valueCount in valueCounts)
            {
                total += valueCount.Value;
            }

            var outcomes = new List<Outcome>(valueCounts.Count);
            foreach (KeyValuePair<long, long> valueCount in valueCounts)
            {
                outcomes.Add(new Outcome(valueCount.Key, new Rational(valueCount.Value, total)));
            }

            return new DiscreteDistribution(Merge(outcomes), origin);
        }

        // A quantity that always takes one value
        public static DiscreteDistribution Certain(Rational value, Provenance origin)
        {
            return new DiscreteDistribution(new[] { new Outcome(value, Rational.One) }, origin);
        }

        // P(X = value)
        public Rational ProbabilityOf(Rational value)
        {
            foreach (Outcome outcome in outcomes)
            {
                if (outcome.Value == value)
                {
                    return outcome.Probability;
                }
            }

            return Rational.Zero;
        }

        // P(X meets the condition)
        public Rational ProbabilityWhere(Func<Rational, bool> condition)
        {
            Rational total = Rational.Zero;
            foreach (Outcome outcome in outcomes)
            {
                if (condition(outcome.Value))
                {
                    total += outcome.Probability;
                }
            }

            return total;
        }

        // The distribution of X + Y, where Y is independent of X
        public DiscreteDistribution Convolve(DiscreteDistribution other, string description)
        {
            if (other == null)
            {
                throw new MathInputException("Convolution needs a second distribution.");
            }

            var sums = new List<Outcome>(outcomes.Length * other.outcomes.Length);
            foreach (Outcome left in outcomes)
            {
                foreach (Outcome right in other.outcomes)
                {
                    sums.Add(new Outcome(left.Value + right.Value, left.Probability * right.Probability));
                }
            }

            Provenance origin = Provenance.Combine(
                "P(X + Y = s) = sum over x of P(X = x) P(Y = s - x)",
                description,
                "Exact fractions; no rounding.",
                ResultKind.Exact,
                new[] { Origin, other.Origin },
                new[] { "The two quantities are independent." });
            return new DiscreteDistribution(Merge(sums), origin);
        }

        // The distribution of c X
        public DiscreteDistribution Scale(Rational factor, string description)
        {
            var scaled = new List<Outcome>(outcomes.Length);
            foreach (Outcome outcome in outcomes)
            {
                scaled.Add(new Outcome(outcome.Value * factor, outcome.Probability));
            }

            Provenance origin = Provenance.Combine($"Y = {factor} X", description, "Exact fractions; no rounding.", ResultKind.Exact, new[] { Origin });
            return new DiscreteDistribution(Merge(scaled), origin);
        }

        private static Outcome[] Merge(IReadOnlyList<Outcome> outcomes)
        {
            var byValue = new Dictionary<Rational, Rational>();
            foreach (Outcome outcome in outcomes)
            {
                if (outcome.Probability.IsZero)
                {
                    continue;
                }

                byValue.TryGetValue(outcome.Value, out Rational probability);
                byValue[outcome.Value] = probability + outcome.Probability;
            }

            var merged = new List<Outcome>(byValue.Count);
            foreach (KeyValuePair<Rational, Rational> entry in byValue)
            {
                merged.Add(new Outcome(entry.Key, entry.Value));
            }

            merged.Sort(CompareValues);
            return merged.ToArray();
        }

        private static int CompareValues(Outcome left, Outcome right)
        {
            return left.Value.CompareTo(right.Value);
        }
    }
}
