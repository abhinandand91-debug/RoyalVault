using System.Collections.Generic;

namespace SlotMathLab
{
    // The exact Treasury round: what it pays, how long it lasts and how often each urn is reached
    public sealed class TreasuryAnalysis
    {
        public readonly TreasuryRules Rules;
        // The value of one credit urn, in total bets, by its weight
        public readonly DiscreteDistribution CreditValue;
        // Urns opened before the round ends
        public readonly DiscreteDistribution Picks;
        // The round's pay in total bets
        public readonly DiscreteDistribution Payout;
        public readonly MathResult<Rational> ExpectedPayout;
        public readonly MathResult<double> PayoutStandardDeviation;
        public readonly Rational MaximumPayout;
        // The round ends on the first eye it reveals (no shield was found before it)
        public readonly MathResult<Rational> EndsOnFirstEye;
        // The round ends before every urn is open
        public readonly MathResult<Rational> EndsEarly;
        public readonly MathResult<Rational> MultiplierFound;
        public readonly MathResult<Rational> ShieldFound;
        public readonly MathResult<Rational> ExpectedCreditUrnsOpened;
        public readonly IReadOnlyList<string> Rule;

        public TreasuryAnalysis(TreasuryRules rules, DiscreteDistribution creditValue, DiscreteDistribution picks, DiscreteDistribution payout, MathResult<Rational> endsOnFirstEye, MathResult<Rational> endsEarly, MathResult<Rational> multiplierFound, MathResult<Rational> shieldFound, MathResult<Rational> expectedCreditUrnsOpened, IReadOnlyList<string> rule)
        {
            Rules = rules;
            CreditValue = creditValue;
            Picks = picks;
            Payout = payout;
            ExpectedPayout = DistributionStatistics.Mean(payout);
            PayoutStandardDeviation = DistributionStatistics.StandardDeviation(payout);
            MaximumPayout = payout.MaximumValue;
            EndsOnFirstEye = endsOnFirstEye;
            EndsEarly = endsEarly;
            MultiplierFound = multiplierFound;
            ShieldFound = shieldFound;
            ExpectedCreditUrnsOpened = expectedCreditUrnsOpened;
            Rule = ReadOnly.Copy(rule);
        }
    }

    // Walks the round pick by pick. The game fills the urns, shuffles them uniformly and, when the first urn is not a
    // credit urn, swaps it with a uniformly chosen credit urn; every arrangement with a credit urn first is then equally
    // likely, so the urns after the first are drawn without replacement from the rest. Credit values are drawn
    // independently by weight before the shuffle, so they are independent of the order.
    public static class TreasuryAnalyzer
    {
        private const string ExactPrecision = "Exact fraction; no rounding.";

        // keyName labels the key symbol in the rule text; the symbol index is used when it is null
        public static TreasuryAnalysis Analyze(TreasuryRules rules, string keyName = null)
        {
            if (rules == null)
            {
                throw new MathInputException("The machine has no Treasury.");
            }

            var walk = new RoundWalk(rules);
            walk.Run();
            DiscreteDistribution creditValue = CreditValue(rules);
            Provenance space = Space(rules);
            return new TreasuryAnalysis(
                rules,
                creditValue,
                DiscreteDistribution.Create(walk.PicksOutcomes(), space),
                Payout(walk, creditValue, space),
                Result(walk.EndedOnFirstEye, "P(the first eye revealed ends the round)", space),
                Result(walk.EndedEarly, "P(the round ends before every urn is open)", space),
                Result(walk.MultiplierFound, "P(the multiplier urn is opened before the round ends)", space),
                Result(walk.ShieldFound, "P(a shield urn is opened before the round ends)", space),
                Result(walk.ExpectedCredits, "E[credit urns opened]", space),
                RuleText(rules, keyName ?? $"symbol {rules.KeySymbol}"));
        }

        private static DiscreteDistribution CreditValue(TreasuryRules rules)
        {
            long total = 0;
            foreach (int weight in rules.CreditWeights)
            {
                total += weight;
            }

            var outcomes = new List<Outcome>();
            for (int index = 0; index < rules.CreditValues.Count; index++)
            {
                if (rules.CreditWeights[index] > 0)
                {
                    outcomes.Add(new Outcome(rules.CreditValues[index], new Rational(rules.CreditWeights[index], total)));
                }
            }

            var origin = new Provenance("P(value) = weight / sum of weights", "Treasury credit values and weights", "one credit urn", ExactPrecision, ResultKind.Exact);
            return DiscreteDistribution.Create(outcomes, origin);
        }

        // Pay = (sum of the opened credit urns) x (1 + multipliers opened); the sum of n credit urns is the n-fold
        // convolution of the credit value distribution
        private static DiscreteDistribution Payout(RoundWalk walk, DiscreteDistribution creditValue, Provenance space)
        {
            var sums = new Dictionary<int, DiscreteDistribution>();
            var outcomes = new List<Outcome>();
            foreach (KeyValuePair<(int credits, int multiplier), Rational> ending in walk.Endings)
            {
                DiscreteDistribution sum = SumOf(ending.Key.credits, creditValue, sums);
                foreach (Outcome outcome in sum.Outcomes)
                {
                    outcomes.Add(new Outcome(outcome.Value * ending.Key.multiplier, outcome.Probability * ending.Value));
                }
            }

            return DiscreteDistribution.Create(outcomes, space);
        }

        private static DiscreteDistribution SumOf(int credits, DiscreteDistribution creditValue, Dictionary<int, DiscreteDistribution> sums)
        {
            if (sums.TryGetValue(credits, out DiscreteDistribution known))
            {
                return known;
            }

            DiscreteDistribution sum = creditValue;
            for (int added = 1; added < credits; added++)
            {
                sum = sum.Convolve(creditValue, $"sum of {added + 1} credit urns");
            }

            sums[credits] = sum;
            return sum;
        }

        private static Provenance Space(TreasuryRules rules)
        {
            string space = $"every arrangement of {rules.Urns} urns ({rules.CreditUrns} credit, {rules.Eyes} eye, {rules.Shields} shield, {rules.Multipliers} multiplier) with a credit urn first, equally likely, and independent weighted credit values";
            return new Provenance(
                "Pick-by-pick walk: P(next urn is a kind) = unopened urns of that kind / unopened urns; credit sums by convolution",
                "Treasury rules",
                space,
                ExactPrecision,
                ResultKind.Exact,
                new[] { "The player's choice of urn cannot change the odds: the game reveals the next prize of an order fixed when the round opens." });
        }

        private static MathResult<Rational> Result(Rational value, string formula, Provenance space)
        {
            return new MathResult<Rational>(value, Provenance.Combine(formula, "Treasury rules", ExactPrecision, ResultKind.Exact, new[] { space }));
        }

        private static List<string> RuleText(TreasuryRules rules, string keyName)
        {
            return new List<string>
            {
                $"Opens on a base-game spin showing {keyName} on every key reel ({string.Join(", ", ReelNumbers(rules.KeyReels))}), judged on the grid after random wilds.",
                "The first urn always holds credits; later urns are revealed in a random order fixed when the round opens.",
                "An eye ends the round unless a shield found earlier blocks it; each shield blocks one eye.",
                "Each multiplier urn adds 1 to the round's multiplier (starting at 1), which applies to every credit collected.",
                "Paid apart from the spin's win and never multiplied by free spins.",
            };
        }

        private static List<int> ReelNumbers(IReadOnlyList<int> reels)
        {
            var numbers = new List<int>();
            foreach (int reel in reels)
            {
                numbers.Add(reel + 1);
            }

            return numbers;
        }

        // The round as a Markov chain over (unopened urns of each kind, shields held, credits and multipliers opened)
        private sealed class RoundWalk
        {
            private readonly TreasuryRules rules;
            private readonly Dictionary<int, Rational> picks = new Dictionary<int, Rational>();

            public readonly Dictionary<(int credits, int multiplier), Rational> Endings = new Dictionary<(int credits, int multiplier), Rational>();
            public Rational EndedOnFirstEye = Rational.Zero;
            public Rational EndedEarly = Rational.Zero;
            public Rational MultiplierFound = Rational.Zero;
            public Rational ShieldFound = Rational.Zero;
            public Rational ExpectedCredits = Rational.Zero;

            public RoundWalk(TreasuryRules rules)
            {
                this.rules = rules;
            }

            public void Run()
            {
                var start = new WalkState
                {
                    Credits = rules.CreditUrns - 1,
                    Eyes = rules.Eyes,
                    Shields = rules.Shields,
                    Multipliers = rules.Multipliers,
                    CreditsOpened = 1,
                    Opened = 1,
                };
                Step(start, Rational.One);
            }

            public List<Outcome> PicksOutcomes()
            {
                var outcomes = new List<Outcome>();
                foreach (KeyValuePair<int, Rational> pick in picks)
                {
                    outcomes.Add(new Outcome(pick.Key, pick.Value));
                }

                return outcomes;
            }

            private void Step(WalkState state, Rational probability)
            {
                int unopened = state.Credits + state.Eyes + state.Shields + state.Multipliers;
                if (unopened == 0)
                {
                    End(state, probability);
                    return;
                }

                if (state.Credits > 0)
                {
                    WalkState next = state;
                    next.Credits--;
                    next.CreditsOpened++;
                    next.Opened++;
                    Step(next, probability * new Rational(state.Credits, unopened));
                }

                if (state.Shields > 0)
                {
                    WalkState next = state;
                    next.Shields--;
                    next.ShieldsHeld++;
                    next.ShieldSeen = true;
                    next.Opened++;
                    Step(next, probability * new Rational(state.Shields, unopened));
                }

                if (state.Multipliers > 0)
                {
                    WalkState next = state;
                    next.Multipliers--;
                    next.MultipliersOpened++;
                    next.Opened++;
                    Step(next, probability * new Rational(state.Multipliers, unopened));
                }

                if (state.Eyes > 0)
                {
                    OpenEye(state, probability * new Rational(state.Eyes, unopened));
                }
            }

            private void OpenEye(WalkState state, Rational probability)
            {
                WalkState next = state;
                next.Eyes--;
                next.Opened++;
                bool firstEye = !state.EyeSeen;
                next.EyeSeen = true;
                if (state.ShieldsHeld > 0)
                {
                    next.ShieldsHeld--;
                    Step(next, probability);
                    return;
                }

                if (firstEye)
                {
                    EndedOnFirstEye += probability;
                }

                int unopened = next.Credits + next.Eyes + next.Shields + next.Multipliers;
                if (unopened > 0)
                {
                    EndedEarly += probability;
                }

                End(next, probability);
            }

            private void End(WalkState state, Rational probability)
            {
                var key = (state.CreditsOpened, 1 + state.MultipliersOpened);
                Endings.TryGetValue(key, out Rational seen);
                Endings[key] = seen + probability;
                picks.TryGetValue(state.Opened, out Rational seenPicks);
                picks[state.Opened] = seenPicks + probability;
                ExpectedCredits += probability * state.CreditsOpened;
                if (state.MultipliersOpened > 0)
                {
                    MultiplierFound += probability;
                }

                if (state.ShieldSeen)
                {
                    ShieldFound += probability;
                }
            }
        }

        private struct WalkState
        {
            public int Credits;
            public int Eyes;
            public int Shields;
            public int Multipliers;
            public int CreditsOpened;
            public int MultipliersOpened;
            public int ShieldsHeld;
            public int Opened;
            public bool ShieldSeen;
            public bool EyeSeen;
        }
    }
}
