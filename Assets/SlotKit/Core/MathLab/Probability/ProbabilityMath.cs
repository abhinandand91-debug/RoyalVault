using System.Collections.Generic;
using System.Numerics;

namespace SlotMathLab
{
    // Exact probability rules; each result says which rule produced it and what it assumed
    public static class ProbabilityMath
    {
        private const string ExactPrecision = "Exact fraction; no rounding.";
        private const string Independence = "The events are mutually independent.";

        // P(A) = favourable / total, in a space of equally likely outcomes
        public static MathResult<Rational> OfEvent(BigInteger favourable, BigInteger total, string eventName, string probabilitySpace)
        {
            MathInputException.ThrowIfAny(MathValidation.Counts(favourable, total, eventName));
            var provenance = new Provenance(
                "P(A) = favourable / total",
                $"{eventName}: {favourable} of {total} outcomes",
                probabilitySpace,
                ExactPrecision,
                ResultKind.Exact,
                new[] { "Every outcome in the space is equally likely." });
            return new MathResult<Rational>(new Rational(favourable, total), provenance);
        }

        // A probability given directly, such as a configured chance, described by where it comes from
        public static MathResult<Rational> Given(Rational probability, string eventName, string probabilitySpace, ResultKind kind, string source)
        {
            MathInputException.ThrowIfAny(MathValidation.Probability(probability, eventName));
            var provenance = new Provenance("P(A) given", $"{eventName} = {probability} ({source})", probabilitySpace, ExactPrecision, kind);
            return new MathResult<Rational>(probability, provenance);
        }

        // P(not A) = 1 - P(A)
        public static MathResult<Rational> Complement(MathResult<Rational> probability, string eventName)
        {
            RequireProbability(probability, eventName);
            Provenance provenance = Provenance.Combine("P(not A) = 1 - P(A)", $"P(A) = {probability.Value}", ExactPrecision, ResultKind.Exact, new[] { probability.Provenance });
            return new MathResult<Rational>(Rational.One - probability.Value, provenance);
        }

        // P(A and B and ...) = P(A) P(B) ..., for independent events
        public static MathResult<Rational> AllOf(string eventName, params MathResult<Rational>[] independentEvents)
        {
            RequireEvents(independentEvents, eventName);
            Rational product = Rational.One;
            foreach (MathResult<Rational> independentEvent in independentEvents)
            {
                product *= independentEvent.Value;
            }

            Provenance provenance = Provenance.Combine("P(A and B ...) = P(A) x P(B) x ...", Describe(independentEvents), ExactPrecision, ResultKind.Exact, Sources(independentEvents), new[] { Independence });
            return new MathResult<Rational>(product, provenance);
        }

        // P(A or B or ...) = 1 - (1 - P(A)) (1 - P(B)) ..., for independent events
        public static MathResult<Rational> AnyOf(string eventName, params MathResult<Rational>[] independentEvents)
        {
            RequireEvents(independentEvents, eventName);
            Rational noneHappen = Rational.One;
            foreach (MathResult<Rational> independentEvent in independentEvents)
            {
                noneHappen *= Rational.One - independentEvent.Value;
            }

            Provenance provenance = Provenance.Combine("P(A or B ...) = 1 - (1 - P(A)) x (1 - P(B)) x ...", Describe(independentEvents), ExactPrecision, ResultKind.Exact, Sources(independentEvents), new[] { Independence });
            return new MathResult<Rational>(Rational.One - noneHappen, provenance);
        }

        // P(A | B) = P(A and B) / P(B); undefined when P(B) is 0
        public static MathResult<Rational> Conditional(MathResult<Rational> jointProbability, MathResult<Rational> conditionProbability, string eventName)
        {
            RequireProbability(jointProbability, eventName + " (joint)");
            RequireProbability(conditionProbability, eventName + " (condition)");
            var problems = new List<string>();
            if (conditionProbability.Value.IsZero)
            {
                problems.Add($"P({eventName}) is undefined: the condition has probability 0.");
            }
            else if (jointProbability.Value > conditionProbability.Value)
            {
                problems.Add($"P(A and B) = {jointProbability.Value} exceeds P(B) = {conditionProbability.Value}; the inputs are inconsistent.");
            }

            MathInputException.ThrowIfAny(problems);
            Provenance provenance = Provenance.Combine(
                "P(A | B) = P(A and B) / P(B)",
                $"P(A and B) = {jointProbability.Value}, P(B) = {conditionProbability.Value}",
                ExactPrecision,
                ResultKind.Exact,
                new[] { jointProbability.Provenance, conditionProbability.Provenance });
            return new MathResult<Rational>(jointProbability.Value / conditionProbability.Value, provenance);
        }

        // P(exactly k of n) = C(n, k) p^k (1 - p)^(n - k), for n independent trials of equal chance p
        public static MathResult<Rational> BinomialExactly(int trials, int successes, MathResult<Rational> successProbability, string eventName)
        {
            RequireProbability(successProbability, eventName);
            if (trials < 0)
            {
                throw new MathInputException($"{eventName} has {trials} trials; it needs zero or more.");
            }

            Rational chance = successProbability.Value;
            Rational value = Rational.Zero;
            if (successes >= 0 && successes <= trials)
            {
                value = (Rational)Combinatorics.Choose(trials, successes) * chance.Pow(successes) * (Rational.One - chance).Pow(trials - successes);
            }

            Provenance provenance = Provenance.Combine(
                "P(X = k) = C(n, k) p^k (1 - p)^(n - k)",
                $"n = {trials}, k = {successes}, p = {chance}",
                ExactPrecision,
                ResultKind.Exact,
                new[] { successProbability.Provenance },
                new[] { "The trials are independent and each succeeds with the same probability." });
            return new MathResult<Rational>(value, provenance);
        }

        // P(exactly k marked in n draws) = C(K, k) C(N - K, n - k) / C(N, n), drawing without replacement
        public static MathResult<Rational> HypergeometricExactly(int population, int marked, int draws, int markedDrawn, string eventName)
        {
            var problems = new List<string>();
            if (population < 0 || marked < 0 || marked > population || draws < 0 || draws > population)
            {
                problems.Add($"{eventName}: population {population}, marked {marked} and draws {draws} are inconsistent.");
            }

            MathInputException.ThrowIfAny(problems);
            // Choose gives 0 for an impossible count, so an impossible k has probability 0
            BigInteger favourable = Combinatorics.Choose(marked, markedDrawn) * Combinatorics.Choose(population - marked, draws - markedDrawn);
            BigInteger total = Combinatorics.Choose(population, draws);
            var provenance = new Provenance(
                "P(X = k) = C(K, k) C(N - K, n - k) / C(N, n)",
                $"N = {population}, K = {marked}, n = {draws}, k = {markedDrawn}",
                $"every set of {draws} items drawn from {population}",
                ExactPrecision,
                ResultKind.Exact,
                new[] { "Every set of drawn items is equally likely (drawing without replacement)." });
            return new MathResult<Rational>(new Rational(favourable, total), provenance);
        }

        private static void RequireProbability(MathResult<Rational> probability, string eventName)
        {
            MathInputException.ThrowIfAny(MathValidation.Probability(probability.Value, eventName));
        }

        private static void RequireEvents(MathResult<Rational>[] events, string eventName)
        {
            if (events == null || events.Length == 0)
            {
                throw new MathInputException($"{eventName} needs at least one event.");
            }

            foreach (MathResult<Rational> probability in events)
            {
                RequireProbability(probability, eventName);
            }
        }

        private static string Describe(MathResult<Rational>[] events)
        {
            var values = new List<string>();
            foreach (MathResult<Rational> probability in events)
            {
                values.Add(probability.Value.ToString());
            }

            return "P = " + string.Join(", ", values);
        }

        private static IEnumerable<Provenance> Sources(MathResult<Rational>[] events)
        {
            foreach (MathResult<Rational> probability in events)
            {
                yield return probability.Provenance;
            }
        }
    }
}
