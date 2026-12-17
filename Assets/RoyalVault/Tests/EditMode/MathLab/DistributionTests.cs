using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;
using SlotMathLab;

namespace RoyalVault.Tests
{
    // Slot Math Lab: distributions and their statistics, exact and from a stream of values
    public sealed class DistributionTests
    {
        private static readonly Provenance DieSpace = new Provenance("uniform", "faces 1 to 6", "one roll of a fair die", "exact", ResultKind.Exact);

        private static DiscreteDistribution FairDie()
        {
            var faces = new List<KeyValuePair<long, long>>();
            for (long face = 1; face <= 6; face++)
            {
                faces.Add(new KeyValuePair<long, long>(face, 1));
            }

            return DiscreteDistribution.FromCounts(faces, DieSpace);
        }

        private static List<Outcome> Outcomes(params long[] valueThenNumeratorThenDenominator)
        {
            var outcomes = new List<Outcome>();
            for (int index = 0; index < valueThenNumeratorThenDenominator.Length; index += 3)
            {
                var probability = new Rational(valueThenNumeratorThenDenominator[index + 1], valueThenNumeratorThenDenominator[index + 2]);
                outcomes.Add(new Outcome(valueThenNumeratorThenDenominator[index], probability));
            }

            return outcomes;
        }

        [Test]
        public void AFairDieHasMeanSevenHalvesAndVarianceThirtyFiveTwelfths()
        {
            DiscreteDistribution die = FairDie();

            Assert.That(DistributionStatistics.Mean(die).Value, Is.EqualTo(new Rational(7, 2)));
            Assert.That(DistributionStatistics.Variance(die).Value, Is.EqualTo(new Rational(35, 12)));
            MathResult<double> deviation = DistributionStatistics.StandardDeviation(die);
            Assert.That(deviation.Value, Is.EqualTo(1.707825127659933).Within(1e-14));
            Assert.That(deviation.Kind, Is.EqualTo(ResultKind.Analytical));
            Assert.That(DistributionStatistics.Probability(die, value => value >= 5, "5 or more").Value, Is.EqualTo(new Rational(1, 3)));
        }

        [Test]
        public void IndependentQuantitiesAddByConvolution()
        {
            DiscreteDistribution twoDice = FairDie().Convolve(FairDie(), "two fair dice");

            Assert.That(twoDice.ProbabilityOf(7), Is.EqualTo(new Rational(1, 6)));
            Assert.That(twoDice.ProbabilityOf(2), Is.EqualTo(new Rational(1, 36)));
            Assert.That(twoDice.Outcomes.Count, Is.EqualTo(11));
            Assert.That(DistributionStatistics.Mean(twoDice).Value, Is.EqualTo((Rational)7));
            Assert.That(DistributionStatistics.Variance(twoDice).Value, Is.EqualTo(new Rational(35, 6)));
            Assert.That(twoDice.Origin.Assumptions, Does.Contain("The two quantities are independent."));
        }

        [Test]
        public void ScalingMultipliesTheMeanAndSquaresIntoTheVariance()
        {
            DiscreteDistribution tripled = FairDie().Scale(3, "three times a die");

            Assert.That(DistributionStatistics.Mean(tripled).Value, Is.EqualTo(new Rational(21, 2)));
            Assert.That(DistributionStatistics.Variance(tripled).Value, Is.EqualTo(new Rational(105, 4)));
        }

        [Test]
        public void ZeroProbabilityValuesAreNotPartOfTheDistribution()
        {
            DiscreteDistribution distribution = DiscreteDistribution.Create(Outcomes(0, 1, 2, 10, 1, 2, 1000, 0, 1), DieSpace);

            Assert.That(distribution.Outcomes.Count, Is.EqualTo(2));
            Assert.That(distribution.MaximumValue, Is.EqualTo((Rational)10));
            Assert.That(distribution.ProbabilityOf(1000), Is.EqualTo(Rational.Zero));
        }

        [Test]
        public void EqualValuesMergeAndACertainValueHasNoSpread()
        {
            DiscreteDistribution merged = DiscreteDistribution.Create(Outcomes(5, 1, 4, 5, 1, 4, 9, 1, 2), DieSpace);
            DiscreteDistribution certain = DiscreteDistribution.Certain(5, DieSpace);

            Assert.That(merged.ProbabilityOf(5), Is.EqualTo(new Rational(1, 2)));
            Assert.That(merged.Outcomes.Count, Is.EqualTo(2));
            Assert.That(DistributionStatistics.Variance(certain).Value, Is.EqualTo(Rational.Zero));
        }

        [Test]
        public void InvalidDistributionsAreRejectedWithTheReason()
        {
            Assert.Throws<MathInputException>(() => DiscreteDistribution.Create(new List<Outcome>(), DieSpace));
            var shortfall = Assert.Throws<MathInputException>(() => DiscreteDistribution.Create(Outcomes(1, 1, 2, 2, 1, 4), DieSpace));
            Assert.That(shortfall.Message, Does.Contain("3/4"));
            Assert.Throws<MathInputException>(() => DiscreteDistribution.Create(Outcomes(1, -1, 2, 2, 3, 2), DieSpace));
            Assert.Throws<MathInputException>(() => DiscreteDistribution.FromCounts(new[] { new KeyValuePair<long, long>(1, -1), new KeyValuePair<long, long>(2, 2) }, DieSpace));
            Assert.Throws<MathInputException>(() => DiscreteDistribution.FromCounts(new[] { new KeyValuePair<long, long>(1, 0) }, DieSpace));
        }

        [Test]
        public void ASampleGivesItsMeanAndBothVariances()
        {
            var sample = new SampleMoments("eight measured values", ResultKind.Simulated);
            foreach (long value in new long[] { 2, 4, 4, 4, 5, 5, 7, 9 })
            {
                sample.Add(value);
            }

            Assert.That(sample.Mean().Value, Is.EqualTo((Rational)5));
            Assert.That(sample.PopulationVariance().Value, Is.EqualTo((Rational)4));
            Assert.That(sample.SampleVariance().Value, Is.EqualTo(new Rational(32, 7)));
            Assert.That(sample.StandardDeviation(false).Value, Is.EqualTo(2.0).Within(1e-15));
            Assert.That(sample.Minimum, Is.EqualTo(2));
            Assert.That(sample.Maximum, Is.EqualTo(9));
            Assert.That(sample.Mean().Kind, Is.EqualTo(ResultKind.Simulated));
        }

        [Test]
        public void EnumeratingEveryEqualOutcomeOnceIsExact()
        {
            var everyFace = new SampleMoments("every face of a fair die once", ResultKind.Exact);
            for (long face = 1; face <= 6; face++)
            {
                everyFace.Add(face);
            }

            Assert.That(everyFace.Mean().Value, Is.EqualTo(DistributionStatistics.Mean(FairDie()).Value));
            Assert.That(everyFace.PopulationVariance().Value, Is.EqualTo(DistributionStatistics.Variance(FairDie()).Value));
            Assert.That(everyFace.Mean().Kind, Is.EqualTo(ResultKind.Exact));
            Assert.That(everyFace.StandardErrorOfMean().Kind, Is.EqualTo(ResultKind.Estimated));
        }

        [Test]
        public void SumsAndSquaresBeyondSixtyFourBitsStayExact()
        {
            var largest = new SampleMoments("three of the largest credit value", ResultKind.Exact);
            largest.Add(long.MaxValue);
            largest.Add(long.MaxValue);
            largest.Add(long.MaxValue);

            Assert.That(largest.Sum, Is.EqualTo(new BigInteger(long.MaxValue) * 3));
            Assert.That(largest.Mean().Value, Is.EqualTo((Rational)long.MaxValue));
            Assert.That(largest.PopulationVariance().Value, Is.EqualTo(Rational.Zero));

            var wide = new SampleMoments("values whose squares overflow a long", ResultKind.Exact);
            wide.Add(4000000000L);
            wide.Add(-4000000000L);
            wide.Add(long.MinValue);
            wide.Add(long.MaxValue);

            Assert.That(wide.Sum, Is.EqualTo(new BigInteger(-1)));
            BigInteger squares = BigInteger.Parse("32000000000000000000") + BigInteger.Pow(long.MinValue, 2) + BigInteger.Pow(long.MaxValue, 2);
            Assert.That(wide.SumOfSquares, Is.EqualTo(squares));
        }

        [Test]
        public void ManySmallValuesRollOverIntoExactTotals()
        {
            var many = new SampleMoments("values near the safe square limit", ResultKind.Exact);
            for (int index = 0; index < 5; index++)
            {
                many.Add(3037000499L);
            }

            Assert.That(many.SumOfSquares, Is.EqualTo(new BigInteger(3037000499L) * 3037000499L * 5));
            Assert.That(many.PopulationVariance().Value, Is.EqualTo(Rational.Zero));
        }

        [Test]
        public void EmptyOrTooSmallSamplesAreRejected()
        {
            var empty = new SampleMoments("no values", ResultKind.Simulated);
            Assert.Throws<MathInputException>(() => empty.Mean());
            Assert.Throws<MathInputException>(() => empty.Minimum.ToString());

            var single = new SampleMoments("one value", ResultKind.Simulated);
            single.Add(5);
            Assert.That(single.PopulationVariance().Value, Is.EqualTo(Rational.Zero));
            Assert.Throws<MathInputException>(() => single.SampleVariance());
            Assert.Throws<MathInputException>(() => new SampleMoments(" ", ResultKind.Exact));
        }
    }
}
