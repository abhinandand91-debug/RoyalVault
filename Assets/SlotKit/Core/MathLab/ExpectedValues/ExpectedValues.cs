using System.Collections.Generic;

namespace SlotMathLab
{
    // Expected payout, profit, return to player, feature reward and jackpot contribution, in exact fractions
    public static class ExpectedValues
    {
        private const string ExactPrecision = "Exact fraction; no rounding.";

        // EV = sum of P(i) X(i), the expected payout of one play
        public static MathResult<Rational> Payout(DiscreteDistribution payout)
        {
            return DistributionStatistics.Mean(payout);
        }

        // E[A + B + ...] = E[A] + E[B] + ...; true for any expectations, whether or not the parts are independent
        public static MathResult<Rational> Sum(string description, params MathResult<Rational>[] expectations)
        {
            if (expectations == null || expectations.Length == 0)
            {
                throw new MathInputException($"{description} needs at least one expected value.");
            }

            Rational total = Rational.Zero;
            var sources = new List<Provenance>(expectations.Length);
            var values = new List<string>(expectations.Length);
            foreach (MathResult<Rational> expectation in expectations)
            {
                total += expectation.Value;
                sources.Add(expectation.Provenance);
                values.Add(expectation.Value.ToString());
            }

            Provenance provenance = Provenance.Combine(
                "E[A + B + ...] = E[A] + E[B] + ... (linearity of expectation; needs no independence)",
                $"{description}: " + string.Join(" + ", values),
                ExactPrecision,
                ResultKind.Exact,
                sources);
            return new MathResult<Rational>(total, provenance);
        }

        // Expected profit for the player = E[payout] - cost; negative is the expected loss
        public static MathResult<Rational> Profit(MathResult<Rational> expectedPayout, Rational cost)
        {
            MathInputException.ThrowIfAny(MathValidation.Cost(cost, false));
            Provenance provenance = Provenance.Combine("E[profit] = E[payout] - cost", $"E[payout] = {expectedPayout.Value}, cost = {cost}", ExactPrecision, ResultKind.Exact, new[] { expectedPayout.Provenance });
            return new MathResult<Rational>(expectedPayout.Value - cost, provenance);
        }

        // Return to player = E[payout] / cost, as a fraction of what was staked
        public static MathResult<Rational> ReturnToPlayer(MathResult<Rational> expectedPayout, Rational cost)
        {
            MathInputException.ThrowIfAny(MathValidation.Cost(cost, true));
            Provenance provenance = Provenance.Combine("RTP = E[payout] / cost", $"E[payout] = {expectedPayout.Value}, cost = {cost}", ExactPrecision, ResultKind.Exact, new[] { expectedPayout.Provenance });
            return new MathResult<Rational>(expectedPayout.Value / cost, provenance);
        }

        // E[reward] = P(trigger) x E[reward | triggered], the law of total expectation when an untriggered feature pays 0
        public static MathResult<Rational> FeatureReward(MathResult<Rational> triggerProbability, MathResult<Rational> rewardWhenTriggered, string featureName)
        {
            MathInputException.ThrowIfAny(MathValidation.Probability(triggerProbability.Value, featureName + " trigger"));
            Provenance provenance = Provenance.Combine(
                "E[reward] = P(trigger) x E[reward | trigger]",
                $"{featureName}: P(trigger) = {triggerProbability.Value}, E[reward | trigger] = {rewardWhenTriggered.Value}",
                ExactPrecision,
                ResultKind.Exact,
                new[] { triggerProbability.Provenance, rewardWhenTriggered.Provenance },
                new[] { $"{featureName} pays nothing when it is not triggered." });
            return new MathResult<Rational>(triggerProbability.Value * rewardWhenTriggered.Value, provenance);
        }

        // Credits one paid bet adds to a progressive pool = rate x bet; fixed by the rules, so exact
        public static MathResult<Rational> JackpotContribution(Rational paidBet, Rational contributionRate, string tierName)
        {
            MathInputException.ThrowIfAny(MathValidation.Cost(paidBet, false));
            MathInputException.ThrowIfAny(MathValidation.Probability(contributionRate, tierName + " contribution rate"));
            var provenance = new Provenance(
                "contribution = rate x paid bet",
                $"{tierName}: rate = {contributionRate}, paid bet = {paidBet}",
                "one paid bet",
                ExactPrecision,
                ResultKind.Exact);
            return new MathResult<Rational>(contributionRate * paidBet, provenance);
        }

        // Long-run share of each paid bet returned by a progressive tier = rate + P(hit) x seed / bet
        public static MathResult<Rational> SteadyStateJackpotReturn(MathResult<Rational> hitProbability, Rational seed, Rational contributionRate, Rational paidBet, string tierName)
        {
            MathInputException.ThrowIfAny(MathValidation.Probability(hitProbability.Value, tierName + " hit"));
            MathInputException.ThrowIfAny(MathValidation.Probability(contributionRate, tierName + " contribution rate"));
            MathInputException.ThrowIfAny(MathValidation.Cost(paidBet, true));
            MathInputException.ThrowIfAny(MathValidation.Cost(seed, false));
            Provenance provenance = Provenance.Combine(
                "jackpot RTP = rate + P(hit per paid bet) x seed / paid bet",
                $"{tierName}: rate = {contributionRate}, P(hit) = {hitProbability.Value}, seed = {seed}, paid bet = {paidBet}",
                "Exact fraction of the long-run formula; the formula itself is an average over an unbounded run.",
                ResultKind.Analytical,
                new[] { hitProbability.Provenance },
                new[]
                {
                    "Long run: every contributed credit is eventually paid out by a win of the tier.",
                    "Every paid bet is the same size and the hit probability does not change.",
                    "Rounding of the pool to whole or part credits is ignored.",
                });
            return new MathResult<Rational>(contributionRate + hitProbability.Value * seed / paidBet, provenance);
        }
    }
}
