using System;
using System.Collections.Generic;
using NUnit.Framework;
using SlotKit;
using SlotMathLab;

namespace RoyalVault.Tests
{
    // Slot Math Lab final validation: feature results checked by a second, independent method. The Treasury against
    // every random path through the game's own draw, free spins against a dynamic programme that does not use Wald's
    // identity, and jackpot accounting against the game's own pools.
    public sealed class ValidationTests
    {
        private const double Sigmas = 4.5;

        // Replays every sequence of IRandom answers once, depth first; each sequence's probability is 1 / (product of ranges)
        private sealed class EveryPath : IRandom
        {
            private readonly List<int> choices = new List<int>();
            private readonly List<int> ranges = new List<int>();
            private int position;

            public Rational Probability { get; private set; }

            public void Begin()
            {
                position = 0;
                Probability = Rational.One;
            }

            public int Next(int maxExclusive)
            {
                if (position == choices.Count)
                {
                    choices.Add(0);
                    ranges.Add(maxExclusive);
                }
                else if (ranges[position] != maxExclusive)
                {
                    throw new InvalidOperationException("The draw asked a different question on a replayed path.");
                }

                int choice = choices[position];
                position++;
                Probability = Probability * new Rational(1, maxExclusive);
                return choice;
            }

            // Moves to the next unvisited path; false once every path has been visited
            public bool Advance()
            {
                choices.RemoveRange(position, choices.Count - position);
                ranges.RemoveRange(position, ranges.Count - position);
                for (int index = choices.Count - 1; index >= 0; index--)
                {
                    if (choices[index] + 1 < ranges[index])
                    {
                        choices[index]++;
                        choices.RemoveRange(index + 1, choices.Count - index - 1);
                        ranges.RemoveRange(index + 1, ranges.Count - index - 1);
                        return true;
                    }
                }

                return false;
            }
        }

        private static MachineDefinition TreasuryGame(TreasurySettings treasury)
        {
            return new MachineDefinition
            {
                Name = "Treasury fixture",
                Reels = 3,
                Rows = 1,
                Symbols = new[]
                {
                    new SymbolDefinition("A", SymbolKind.Regular, new[] { 0, 0, 0, 8 }),
                    new SymbolDefinition("K", SymbolKind.Regular),
                },
                Strips = new[] { new[] { 0, 1 }, new[] { 0, 1 }, new[] { 0, 1 } },
                Paylines = new[] { new[] { 0, 0, 0 } },
                Treasury = treasury,
            };
        }

        private static TreasurySettings Urns(int urns, int eyes, int shields, int multipliers, int[] values, int[] weights)
        {
            return new TreasurySettings
            {
                Enabled = true,
                KeySymbol = "K",
                KeyReels = new[] { 0, 1, 2 },
                Urns = urns,
                Eyes = eyes,
                Shields = shields,
                Multipliers = multipliers,
                CreditValues = values,
                CreditWeights = weights,
            };
        }

        [Test]
        public void TreasuryAnalysisEqualsEveryPathOfTheGamesDraw()
        {
            TreasurySettings[] cases =
            {
                Urns(6, 1, 1, 1, new[] { 1, 3 }, new[] { 2, 1 }),
                Urns(7, 2, 0, 1, new[] { 2, 5 }, new[] { 1, 1 }),
                Urns(6, 2, 1, 1, new[] { 1 }, new[] { 1 }),
                Urns(6, 1, 2, 1, new[] { 4 }, new[] { 1 }),
            };
            foreach (TreasurySettings settings in cases)
            {
                MachineDefinition machine = TreasuryGame(settings);
                TreasuryAnalysis exact = TreasuryAnalyzer.Analyze(new SlotKitFeatureSource(machine).DescribeFeatures().Treasury);
                var payouts = new Dictionary<Rational, Rational>();
                var picks = new Dictionary<Rational, Rational>();
                long paths = EnumerateDraws(settings, payouts, picks);
                string label = $"{settings.Urns} urns, {settings.Eyes} eyes, {settings.Shields} shields ({paths} paths)";
                AssertSameDistribution(exact.Payout, payouts, label + " pay");
                AssertSameDistribution(exact.Picks, picks, label + " picks");
            }
        }

        private static long EnumerateDraws(TreasurySettings settings, Dictionary<Rational, Rational> payouts, Dictionary<Rational, Rational> picks)
        {
            var random = new EveryPath();
            long paths = 0;
            do
            {
                random.Begin();
                TreasuryRound round = TreasuryRound.Draw(settings, random, 1, new List<GridPosition>());
                AddTo(payouts, round.Amount, random.Probability);
                AddTo(picks, round.Picks, random.Probability);
                paths++;
            }
            while (random.Advance());
            return paths;
        }

        private static void AddTo(Dictionary<Rational, Rational> distribution, long value, Rational probability)
        {
            if (distribution.TryGetValue(value, out Rational seen))
            {
                distribution[value] = seen + probability;
                return;
            }

            distribution[value] = probability;
        }

        private static void AssertSameDistribution(DiscreteDistribution exact, Dictionary<Rational, Rational> enumerated, string label)
        {
            Rational total = Rational.Zero;
            foreach (KeyValuePair<Rational, Rational> pair in enumerated)
            {
                total += pair.Value;
                Assert.That(exact.ProbabilityOf(pair.Key), Is.EqualTo(pair.Value), $"{label}: P({pair.Key})");
            }

            Assert.That(total, Is.EqualTo(Rational.One), label + ": paths cover everything");
            Assert.That(exact.Outcomes.Count, Is.EqualTo(enumerated.Count), label + ": same outcomes");
        }

        // 3 reels of {A, B, S}, 1 row, 1 line: AAA pays 5, BBB pays 2, SSS pays 2 total bets and 3 free spins at x2.
        // Per free spin, worked by hand: P(AAA) = P(BBB) = P(SSS) = 1/27, so the pay is 2 x (5 + 2 + 2) / 27 = 2/3 and the
        // spins added are 3/27 = 1/9.
        private static MachineDefinition RetriggerGame()
        {
            return new MachineDefinition
            {
                Name = "Retrigger fixture",
                Reels = 3,
                Rows = 1,
                Symbols = new[]
                {
                    new SymbolDefinition("A", SymbolKind.Regular, new[] { 0, 0, 0, 5 }),
                    new SymbolDefinition("B", SymbolKind.Regular, new[] { 0, 0, 0, 2 }),
                    new SymbolDefinition("S", SymbolKind.Scatter),
                },
                Strips = new[] { new[] { 0, 1, 2 }, new[] { 0, 1, 2 }, new[] { 0, 1, 2 } },
                Paylines = new[] { new[] { 0, 0, 0 } },
                ScatterAwards = new[] { new ScatterAward(3, 2, 3) },
                FreeSpinMultiplier = 2,
            };
        }

        [Test]
        public void FreeSpinRoundValueMatchesADynamicProgramme()
        {
            MachineDefinition definition = RetriggerGame();
            MachineModel machine = new SlotKitMachineSource(definition).Describe();
            FeatureRules rules = new SlotKitFeatureSource(definition).DescribeFeatures();
            FeatureGameAnalysis analysis = FeatureGameAnalyzer.Analyze(machine, rules, new FeatureAnalysisSettings(1000000, 1000, 1));
            FreeSpinAwardAnalysis award = analysis.FreeSpins.Awards[0];

            // Pay and spins played over a round, by value iteration on the spins left; no linearity is assumed
            double[] pay = RoundValues(new[] { 10.0, 4.0, 4.0 }, new[] { 0, 0, 3 }, 1.0 / 27, 400);
            double[] spins = RoundValues(new[] { 1.0, 1.0, 1.0 }, new[] { 0, 0, 3 }, 1.0 / 27, 400, 1.0);
            Assert.That(pay[3], Is.EqualTo(award.ExpectedPayout.Value.ToDouble()).Within(1e-12), "round pay");
            Assert.That(spins[3], Is.EqualTo(award.ExpectedSpins.Value.ToDouble()).Within(1e-12), "round length");
            // Wald's identity by hand: 3 spins x (2/3) / (1 - 1/9) = 9/4; 3 / (8/9) = 27/8
            Assert.That(award.ExpectedPayout.Value, Is.EqualTo(new Rational(9, 4)));
            Assert.That(award.ExpectedSpins.Value, Is.EqualTo(new Rational(27, 8)));
        }

        // value[n] = expected total over a round with n spins left. Each listed outcome has the given probability and the
        // rest pay nothing and add nothing; every spin also earns perSpin (1 to count spins, 0 to sum pay).
        private static double[] RoundValues(double[] pays, int[] added, double probability, int maximumSpins, double perSpin = 0)
        {
            var value = new double[maximumSpins + 1];
            double rest = 1 - probability * pays.Length;
            for (int iteration = 0; iteration < 2000; iteration++)
            {
                var next = new double[maximumSpins + 1];
                for (int left = 1; left <= maximumSpins; left++)
                {
                    double total = perSpin + rest * value[left - 1];
                    for (int outcome = 0; outcome < pays.Length; outcome++)
                    {
                        int after = Math.Min(maximumSpins, left - 1 + added[outcome]);
                        total += probability * (pays[outcome] * (1 - perSpin) + value[after]);
                    }

                    next[left] = total;
                }

                value = next;
            }

            return value;
        }

        // 3 reels of {J, A}, 1 row: two jackpot symbols win T1 (seed 100, 1%), three win T2 (seed 1000, 0.5%)
        private static MachineDefinition JackpotGame()
        {
            return new MachineDefinition
            {
                Name = "Jackpot fixture",
                Reels = 3,
                Rows = 1,
                Symbols = new[]
                {
                    new SymbolDefinition("A", SymbolKind.Regular),
                    new SymbolDefinition("J", SymbolKind.Jackpot),
                },
                Strips = new[] { new[] { 1, 0 }, new[] { 1, 0 }, new[] { 1, 0 } },
                Paylines = new[] { new[] { 0, 0, 0 } },
                JackpotTiers = new[] { new JackpotTierDefinition("T1", 2, 100, 1.0), new JackpotTierDefinition("T2", 3, 1000, 0.5) },
                LineBets = new[] { 1, 3 },
            };
        }

        [Test]
        public void JackpotLongRunRtpMatchesTheGamesOwnPools()
        {
            MachineDefinition definition = JackpotGame();
            JackpotAnalysis jackpots = FeatureGameAnalyzer.Analyze(new SlotKitMachineSource(definition).Describe(), new SlotKitFeatureSource(definition).DescribeFeatures(), new FeatureAnalysisSettings(1000000, 1000, 1)).Jackpots;
            for (int lineBetIndex = 0; lineBetIndex < definition.LineBets.Length; lineBetIndex++)
            {
                SampleMoments paid = PlayJackpots(definition, lineBetIndex, 400000, 31 + lineBetIndex);
                long totalBet = definition.LineBets[lineBetIndex] * definition.Paylines.Length;
                double rtp = paid.Mean().Value.ToDouble() / totalBet;
                double error = paid.StandardErrorOfMean().Value / totalBet;
                double lower = jackpots.TotalRtp(lineBetIndex, false).ToDouble();
                double upper = jackpots.TotalRtp(lineBetIndex, true).ToDouble();
                Assert.That(rtp, Is.GreaterThanOrEqualTo(lower - Sigmas * error), $"line bet {definition.LineBets[lineBetIndex]}: game {rtp} below {lower}");
                Assert.That(rtp, Is.LessThanOrEqualTo(upper + Sigmas * error), $"line bet {definition.LineBets[lineBetIndex]}: game {rtp} above {upper}");
            }
        }

        // Jackpot credits paid on each spin by SlotKit's real spin flow, pools and all
        private static SampleMoments PlayJackpots(MachineDefinition machine, int lineBetIndex, long spins, int seed)
        {
            var session = new GameSession(machine, null);
            session.Wallet.Credit(long.MaxValue / 4);
            for (int level = 0; level < lineBetIndex; level++)
            {
                session.Bet.Increase();
            }

            var random = new SeededRandom(seed);
            var flow = new SpinFlow(session, new SpinEngine(machine, random), StandardFeatures.Create(random));
            var paid = new SampleMoments($"{spins} spins of SlotKit's spin flow", ResultKind.Simulated);
            flow.SpinPaid += context => paid.Add(context.Outcome.JackpotAmount);
            for (long spin = 0; spin < spins; spin++)
            {
                flow.RequestSpin();
                flow.ReelsStopped();
                flow.PresentationDone();
            }

            return paid;
        }
    }
}
