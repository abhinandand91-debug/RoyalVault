using NUnit.Framework;
using SlotMathLab;

namespace RoyalVault.Tests
{
    // Slot Math Lab: probability rules against values worked out by hand
    public sealed class ProbabilityTests
    {
        private const string Die = "one roll of a fair six-sided die";

        [Test]
        public void EqualOutcomesGiveFavourableOverTotal()
        {
            MathResult<Rational> six = ProbabilityMath.OfEvent(1, 6, "a six", Die);

            Assert.That(six.Value, Is.EqualTo(new Rational(1, 6)));
            Assert.That(six.Kind, Is.EqualTo(ResultKind.Exact));
            Assert.That(six.Provenance.Assumptions, Does.Contain("Every outcome in the space is equally likely."));
            Assert.That(six.Provenance.ProbabilitySpace, Is.EqualTo(Die));
        }

        [Test]
        public void ImpossibleAndCertainEvents()
        {
            MathResult<Rational> seven = ProbabilityMath.OfEvent(0, 6, "a seven", Die);

            Assert.That(seven.Value, Is.EqualTo(Rational.Zero));
            Assert.That(ProbabilityMath.Complement(seven, "not a seven").Value, Is.EqualTo(Rational.One));
            Assert.That(ProbabilityMath.AllOf("a seven and a six", seven, ProbabilityMath.OfEvent(1, 6, "a six", Die)).Value, Is.EqualTo(Rational.Zero));
        }

        [Test]
        public void IndependentEventsMultiplyAndCombine()
        {
            MathResult<Rational> six = ProbabilityMath.OfEvent(1, 6, "a six", Die);

            MathResult<Rational> both = ProbabilityMath.AllOf("two sixes", six, six);
            MathResult<Rational> either = ProbabilityMath.AnyOf("at least one six", six, six);

            Assert.That(both.Value, Is.EqualTo(new Rational(1, 36)));
            Assert.That(either.Value, Is.EqualTo(new Rational(11, 36)));
            Assert.That(both.Provenance.Assumptions, Does.Contain("The events are mutually independent."));
        }

        [Test]
        public void ConditionalProbabilityDividesByTheCondition()
        {
            const string deck = "one card from a 52-card deck";
            MathResult<Rational> king = ProbabilityMath.OfEvent(4, 52, "a king", deck);
            MathResult<Rational> face = ProbabilityMath.OfEvent(12, 52, "a face card", deck);

            MathResult<Rational> kingGivenFace = ProbabilityMath.Conditional(king, face, "king given face card");

            Assert.That(kingGivenFace.Value, Is.EqualTo(new Rational(1, 3)));
        }

        [Test]
        public void ConditionsThatCannotHappenOrInconsistentInputsAreRejected()
        {
            MathResult<Rational> never = ProbabilityMath.OfEvent(0, 6, "a seven", Die);
            MathResult<Rational> six = ProbabilityMath.OfEvent(1, 6, "a six", Die);

            Assert.Throws<MathInputException>(() => ProbabilityMath.Conditional(never, never, "six given seven"));
            Assert.Throws<MathInputException>(() => ProbabilityMath.Conditional(six, never, "six given seven"));
            Assert.Throws<MathInputException>(() => ProbabilityMath.Conditional(ProbabilityMath.OfEvent(2, 6, "1 or 2", Die), six, "inconsistent"));
        }

        [Test]
        public void BinomialAndHypergeometricCounts()
        {
            MathResult<Rational> heads = ProbabilityMath.OfEvent(1, 2, "heads", "one fair coin toss");

            Assert.That(ProbabilityMath.BinomialExactly(3, 2, heads, "two heads in three tosses").Value, Is.EqualTo(new Rational(3, 8)));
            Assert.That(ProbabilityMath.BinomialExactly(3, 4, heads, "four heads in three tosses").Value, Is.EqualTo(Rational.Zero));
            // one of the Treasury's 2 eyes among the first 3 of 12 urns: C(2,1) C(10,2) / C(12,3)
            Assert.That(ProbabilityMath.HypergeometricExactly(12, 2, 3, 1, "one eye in three urns").Value, Is.EqualTo(new Rational(9, 22)));
            Assert.That(ProbabilityMath.HypergeometricExactly(12, 2, 3, 3, "three eyes in three urns").Value, Is.EqualTo(Rational.Zero));
        }

        [Test]
        public void ProbabilitiesAndCountsOutsideTheirRangeAreRejected()
        {
            Assert.Throws<MathInputException>(() => ProbabilityMath.Given(new Rational(3, 2), "too likely", "test", ResultKind.Exact, "test"));
            Assert.Throws<MathInputException>(() => ProbabilityMath.Given(new Rational(-1, 2), "negative", "test", ResultKind.Exact, "test"));
            Assert.Throws<MathInputException>(() => ProbabilityMath.OfEvent(7, 6, "seven of six", Die));
            Assert.Throws<MathInputException>(() => ProbabilityMath.OfEvent(0, 0, "empty space", Die));
            Assert.Throws<MathInputException>(() => ProbabilityMath.AllOf("nothing"));
            Assert.Throws<MathInputException>(() => ProbabilityMath.HypergeometricExactly(5, 6, 1, 1, "more marked than items"));
        }

        [Test]
        public void ACombinedResultIsNoMoreCertainThanItsLeastCertainInput()
        {
            MathResult<Rational> exact = ProbabilityMath.OfEvent(1, 6, "a six", Die);
            MathResult<Rational> measured = ProbabilityMath.Given(new Rational(1, 50), "a burst", "simulated spins", ResultKind.Simulated, "1,000 simulated spins");

            MathResult<Rational> both = ProbabilityMath.AllOf("a six and a burst", exact, measured);

            Assert.That(both.Kind, Is.EqualTo(ResultKind.Simulated));
            Assert.That(both.Provenance.ProbabilitySpace, Does.Contain(Die).And.Contain("simulated spins"));
        }
    }
}
