using System.Collections.Generic;
using NUnit.Framework;
using SlotMathLab;

namespace RoyalVault.Tests
{
    // Slot Math Lab: expected payout, profit, RTP, feature and jackpot values on a small machine worked by hand
    public sealed class ExpectedValueTests
    {
        private static readonly Provenance ToySpace = new Provenance("counted", "100 equally likely stops", "one spin of a 100-stop toy machine", "exact", ResultKind.Exact);

        // 90 stops pay nothing, 9 pay 5 and 1 pays 50, for a bet of 1
        private static DiscreteDistribution ToyPayout()
        {
            var counts = new List<KeyValuePair<long, long>>
            {
                new KeyValuePair<long, long>(0, 90),
                new KeyValuePair<long, long>(5, 9),
                new KeyValuePair<long, long>(50, 1),
            };
            return DiscreteDistribution.FromCounts(counts, ToySpace);
        }

        [Test]
        public void ExpectedPayoutProfitAndReturnToPlayer()
        {
            MathResult<Rational> payout = ExpectedValues.Payout(ToyPayout());

            Assert.That(payout.Value, Is.EqualTo(new Rational(19, 20)));
            Assert.That(ExpectedValues.Profit(payout, 1).Value, Is.EqualTo(new Rational(-1, 20)));
            Assert.That(ExpectedValues.ReturnToPlayer(payout, 1).Value, Is.EqualTo(new Rational(19, 20)));
            Assert.That(ExpectedValues.ReturnToPlayer(payout, 2).Value, Is.EqualTo(new Rational(19, 40)));
            Assert.That(payout.Provenance.Formula, Does.Contain("sum of P(x) x"));
        }

        [Test]
        public void ExpectedValuesAddEvenWhenThePartsAreCorrelated()
        {
            // the same spin counted twice is as correlated as two parts can be; the sum is still the mean of twice the payout
            MathResult<Rational> once = ExpectedValues.Payout(ToyPayout());
            MathResult<Rational> doubled = ExpectedValues.Payout(ToyPayout().Scale(2, "the payout twice"));

            MathResult<Rational> sum = ExpectedValues.Sum("the payout plus itself", once, once);

            Assert.That(sum.Value, Is.EqualTo(doubled.Value));
            Assert.That(sum.Provenance.Formula, Does.Contain("needs no independence"));
        }

        [Test]
        public void AFeaturePaysItsTriggerChanceTimesItsValue()
        {
            MathResult<Rational> trigger = ProbabilityMath.OfEvent(1, 501, "the Treasury opens", "one base spin (toy figure)");
            var value = new MathResult<Rational>(new Rational(217, 10), new Provenance("enumerated", "urn orders", "one Treasury round", "exact", ResultKind.Exact));

            MathResult<Rational> reward = ExpectedValues.FeatureReward(trigger, value, "Treasury");

            Assert.That(reward.Value, Is.EqualTo(new Rational(217, 5010)));
            Assert.That(reward.Provenance.Assumptions, Does.Contain("Treasury pays nothing when it is not triggered."));
        }

        [Test]
        public void JackpotContributionAndItsLongRunReturn()
        {
            Rational halfPercent = new Rational(1, 200);

            MathResult<Rational> contribution = ExpectedValues.JackpotContribution(100, halfPercent, "MINOR");
            MathResult<Rational> hit = ProbabilityMath.Given(new Rational(1, 1000), "MINOR hit", "one paid spin", ResultKind.Exact, "test figure");
            MathResult<Rational> longRun = ExpectedValues.SteadyStateJackpotReturn(hit, 500, halfPercent, 100, "MINOR");

            Assert.That(contribution.Value, Is.EqualTo(new Rational(1, 2)));
            Assert.That(contribution.Kind, Is.EqualTo(ResultKind.Exact));
            Assert.That(longRun.Value, Is.EqualTo(new Rational(1, 100)));
            Assert.That(longRun.Kind, Is.EqualTo(ResultKind.Analytical));
            Assert.That(longRun.Provenance.Assumptions.Count, Is.EqualTo(3));
        }

        [Test]
        public void ImpossibleCostsAndRatesAreRejected()
        {
            MathResult<Rational> payout = ExpectedValues.Payout(ToyPayout());
            MathResult<Rational> hit = ProbabilityMath.Given(new Rational(1, 1000), "hit", "one spin", ResultKind.Exact, "test");

            Assert.Throws<MathInputException>(() => ExpectedValues.ReturnToPlayer(payout, 0));
            Assert.Throws<MathInputException>(() => ExpectedValues.Profit(payout, -1));
            Assert.Throws<MathInputException>(() => ExpectedValues.JackpotContribution(100, new Rational(3, 2), "MINOR"));
            Assert.Throws<MathInputException>(() => ExpectedValues.SteadyStateJackpotReturn(hit, 500, new Rational(1, 200), 0, "MINOR"));
            Assert.Throws<MathInputException>(() => ExpectedValues.Sum("nothing"));
        }

        [Test]
        public void AZeroChanceFeatureIsWorthNothing()
        {
            MathResult<Rational> never = ProbabilityMath.OfEvent(0, 100, "the feature", "one spin");
            var value = new MathResult<Rational>(1000, new Provenance("given", "1000", "one round", "exact", ResultKind.Exact));

            Assert.That(ExpectedValues.FeatureReward(never, value, "feature").Value, Is.EqualTo(Rational.Zero));
        }
    }
}
