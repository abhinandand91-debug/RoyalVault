using System.Collections.Generic;
using NUnit.Framework;
using RoyalVault.Core;
using SlotKit;
using SlotMathLab;
using UnityEngine;

namespace RoyalVault.Tests
{
    // Slot Math Lab features: hand-checked fixtures for each feature, statistical checks against SlotKit's own code,
    // and the feature reports for both machines
    public sealed class FeatureTests
    {
        // Allowed distance, in standard errors, between a seeded sample and the value it estimates
        private const double Sigmas = 4.5;

        // 3 reels of {A, B, S, B}, 1 row, 1 line: AAA pays 10, BBB pays 4; SSS pays 1 total bet and 2 free spins at x2;
        // the relic is A or B
        private static MachineDefinition RelicGame()
        {
            return new MachineDefinition
            {
                Name = "Relic fixture",
                Reels = 3,
                Rows = 1,
                Symbols = new[]
                {
                    new SymbolDefinition("A", SymbolKind.Regular, new[] { 0, 0, 0, 10 }),
                    new SymbolDefinition("B", SymbolKind.Regular, new[] { 0, 0, 0, 4 }),
                    new SymbolDefinition("S", SymbolKind.Scatter),
                },
                Strips = new[] { new[] { 0, 1, 2, 1 }, new[] { 0, 1, 2, 1 }, new[] { 0, 1, 2, 1 } },
                Paylines = new[] { new[] { 0, 0, 0 } },
                ScatterAwards = new[] { new ScatterAward(3, 1, 2) },
                FreeSpinMultiplier = 2,
                ExpandingFreeSpinSymbol = true,
            };
        }

        // 3 reels of {A, K}, 1 row, 1 line: AAA pays 8; K is the Treasury key on every reel; half of losing spins get
        // one random wild
        private static MachineDefinition WildGame()
        {
            return new MachineDefinition
            {
                Name = "Wild fixture",
                Reels = 3,
                Rows = 1,
                Symbols = new[]
                {
                    new SymbolDefinition("A", SymbolKind.Regular, new[] { 0, 0, 0, 8 }),
                    new SymbolDefinition("K", SymbolKind.Regular),
                    new SymbolDefinition("W", SymbolKind.Wild, new[] { 0, 0, 0, 0 }),
                },
                Strips = new[] { new[] { 0, 1 }, new[] { 0, 1 }, new[] { 0, 1 } },
                Paylines = new[] { new[] { 0, 0, 0 } },
                RandomWilds = new RandomWildSettings { ChancePerMille = 500, MinWilds = 1, MaxWilds = 1 },
                Treasury = new TreasurySettings { Enabled = true, KeySymbol = "K", KeyReels = new[] { 0, 1, 2 } },
            };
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

        private static MachineModel Model(MachineDefinition definition)
        {
            return new SlotKitMachineSource(definition).Describe();
        }

        private static FeatureRules Rules(MachineDefinition definition)
        {
            return new SlotKitFeatureSource(definition).DescribeFeatures();
        }

        private static FeatureGameAnalysis Analyze(MachineDefinition definition, long evaluationLimit)
        {
            return FeatureGameAnalyzer.Analyze(Model(definition), Rules(definition), new FeatureAnalysisSettings(evaluationLimit, 200000, 7));
        }

        private static TreasuryRules TreasuryOf(int urns, int eyes, int shields, int multipliers, int[] values, int[] weights)
        {
            return new TreasuryRules(0, new[] { 0 }, urns, eyes, shields, multipliers, values, weights);
        }

        [Test]
        public void TreasuryRoundsMatchHandCounts()
        {
            // First urn credit; then {credit, eye} in random order: one or two credits of value 1 or 3, half each
            TreasuryAnalysis plain = TreasuryAnalyzer.Analyze(TreasuryOf(3, 1, 0, 0, new[] { 1, 3 }, new[] { 1, 1 }));
            Assert.That(plain.ExpectedPayout.Value, Is.EqualTo(new Rational(3, 1)));
            Assert.That(plain.Payout.ProbabilityOf(1), Is.EqualTo(new Rational(1, 4)));
            Assert.That(plain.Payout.ProbabilityOf(2), Is.EqualTo(new Rational(1, 8)));
            Assert.That(plain.Payout.ProbabilityOf(4), Is.EqualTo(new Rational(1, 4)));
            Assert.That(plain.Payout.ProbabilityOf(6), Is.EqualTo(new Rational(1, 8)));
            Assert.That(plain.MaximumPayout, Is.EqualTo(new Rational(6, 1)));
            Assert.That(plain.EndsOnFirstEye.Value, Is.EqualTo(Rational.One));
            Assert.That(plain.EndsEarly.Value, Is.EqualTo(new Rational(1, 2)));
            Assert.That(plain.ExpectedPayout.Kind, Is.EqualTo(ResultKind.Exact));

            // One credit of 2, then the six orders of {eye, shield, multiplier}: pays 2, 2, 4, 4, 4, 4
            TreasuryAnalysis guarded = TreasuryAnalyzer.Analyze(TreasuryOf(4, 1, 1, 1, new[] { 2 }, new[] { 1 }));
            Assert.That(guarded.ExpectedPayout.Value, Is.EqualTo(new Rational(10, 3)));
            Assert.That(guarded.EndsOnFirstEye.Value, Is.EqualTo(new Rational(1, 2)));
            Assert.That(guarded.EndsEarly.Value, Is.EqualTo(new Rational(1, 2)));
            Assert.That(guarded.Picks.ProbabilityOf(2), Is.EqualTo(new Rational(1, 3)));
            Assert.That(guarded.Picks.ProbabilityOf(3), Is.EqualTo(new Rational(1, 6)));
            Assert.That(guarded.Picks.ProbabilityOf(4), Is.EqualTo(new Rational(1, 2)));
            Assert.That(guarded.MultiplierFound.Value, Is.EqualTo(new Rational(2, 3)));
            Assert.That(guarded.ShieldFound.Value, Is.EqualTo(new Rational(1, 2)));
            Assert.That(guarded.MaximumPayout, Is.EqualTo(new Rational(4, 1)));
        }

        [Test]
        public void TreasuryAnalysisMatchesTheGamesDraw()
        {
            MachineDefinition machine = MachinePresets.RoyalVault5x3();
            TreasuryAnalysis exact = TreasuryAnalyzer.Analyze(Rules(machine).Treasury);
            var random = new SeededRandom(11);
            const int rounds = 200000;
            var picks = new Dictionary<int, long>();
            double sum = 0;
            for (int round = 0; round < rounds; round++)
            {
                TreasuryRound drawn = TreasuryRound.Draw(machine.Treasury, random, 1, new List<GridPosition>());
                sum += drawn.Amount;
                picks.TryGetValue(drawn.Picks, out long seen);
                picks[drawn.Picks] = seen + 1;
            }

            double standardError = exact.PayoutStandardDeviation.Value / System.Math.Sqrt(rounds);
            Assert.That(sum / rounds, Is.EqualTo(exact.ExpectedPayout.Value.ToDouble()).Within(Sigmas * standardError), "mean round pay");
            foreach (Outcome outcome in exact.Picks.Outcomes)
            {
                double probability = outcome.Probability.ToDouble();
                picks.TryGetValue((int)outcome.Value.Numerator, out long count);
                double spread = Sigmas * System.Math.Sqrt(probability * (1 - probability) / rounds);
                Assert.That((double)count / rounds, Is.EqualTo(probability).Within(spread), $"rounds of {outcome.Value} picks");
            }
        }

        [Test]
        public void FreeSpinsAndRelicMatchHandCounts()
        {
            FeatureGameAnalysis analysis = Analyze(RelicGame(), 1000000);
            FreeSpinAnalysis freeSpins = analysis.FreeSpins;

            Assert.That(analysis.BaseGame.Total.Value, Is.EqualTo(new Rational(43, 64)));
            Assert.That(freeSpins.TriggerProbability.Value, Is.EqualTo(new Rational(1, 64)));
            Assert.That(freeSpins.SpinsAwardedPerSpin.Value, Is.EqualTo(new Rational(1, 32)));
            Assert.That(freeSpins.ExpectedSpinsPerRound.Value, Is.EqualTo(new Rational(64, 31)));
            // No retrigger in a 2-spin round: (63/64)^2
            Assert.That(freeSpins.RetriggerProbability.Value, Is.EqualTo(new Rational(127, 4096)));
            Assert.That(freeSpins.FreeSpinsPerPaidSpin.Value, Is.EqualTo(new Rational(1, 31)));
            // Per free spin at x2: lines 21/16 + scatter 1/32 + relic (5/32 + 1/2) / 2 x 2 = 2 line bets
            Assert.That(freeSpins.Relics[0].ExpectedPay.Value, Is.EqualTo(new Rational(5, 32)));
            Assert.That(freeSpins.Relics[1].ExpectedPay.Value, Is.EqualTo(new Rational(1, 2)));
            Assert.That(freeSpins.Relics[1].ReelsShowing.ProbabilityOf(3), Is.EqualTo(new Rational(1, 8)));
            Assert.That(freeSpins.PayPerSpin.Value, Is.EqualTo(new Rational(2, 1)));
            Assert.That(freeSpins.ExpectedRoundPayout.Value, Is.EqualTo(new Rational(128, 31)));
            Assert.That(freeSpins.Rtp.Value, Is.EqualTo(new Rational(2, 31)));
            Assert.That(analysis.TotalWithoutJackpots.Value, Is.EqualTo(new Rational(1461, 1984)));
            Assert.That(analysis.TotalWithoutJackpots.Kind, Is.EqualTo(ResultKind.Exact));
            Assert.That(analysis.TotalWithoutJackpotsInterval, Is.Null);
        }

        [Test]
        public void RandomWildsAndTreasuryInteractionMatchHandCounts()
        {
            FeatureGameAnalysis analysis = Analyze(WildGame(), 1000000);
            RandomWildAnalysis wilds = analysis.RandomWilds;

            Assert.That(wilds.Method, Is.EqualTo(CalculationMethod.ExactEnumerated));
            Assert.That(wilds.Eligible.Value, Is.EqualTo(new Rational(7, 8)));
            Assert.That(wilds.TriggerProbability.Value, Is.EqualTo(new Rational(7, 16)));
            Assert.That(wilds.WildsPlaced.ProbabilityOf(1), Is.EqualTo(Rational.One));
            Assert.That(wilds.WildsPerReel[0].Value, Is.EqualTo(new Rational(1, 3)));
            // Only AAK, AKA, KAA can be completed, by the wild landing on the K: 3 grids x 1/3 x 8 over 7 eligible
            Assert.That(wilds.ExtraPayWhenTriggered.Value, Is.EqualTo(new Rational(8, 7)));
            Assert.That(wilds.WinWhenTriggered.Value, Is.EqualTo(new Rational(1, 7)));
            Assert.That(wilds.Rtp.Value, Is.EqualTo(new Rational(1, 2)));
            // KKK opens the Treasury, is eligible, and any wild burns a key reel's only key
            Assert.That(analysis.TreasuryTriggerBeforeWilds.Value, Is.EqualTo(new Rational(1, 8)));
            Assert.That(wilds.TreasuryCancelled.Value, Is.EqualTo(new Rational(1, 16)));
            Assert.That(analysis.TreasuryTrigger.Value, Is.EqualTo(new Rational(1, 16)));
            Rational treasury = analysis.Treasury.ExpectedPayout.Value;
            Assert.That(analysis.TotalWithoutJackpots.Value, Is.EqualTo(new Rational(3, 2) + treasury / 16));
        }

        [Test]
        public void SampledRandomWildsAgreeWithEnumeration()
        {
            FeatureGameAnalysis exact = Analyze(WildGame(), 1000000);
            FeatureGameAnalysis sampled = Analyze(WildGame(), 0);

            Assert.That(sampled.RandomWilds.Method, Is.EqualTo(CalculationMethod.MonteCarloEstimate));
            Assert.That(sampled.TotalWithoutJackpots.Kind, Is.EqualTo(ResultKind.Simulated));
            ConfidenceInterval interval = sampled.RandomWilds.RtpInterval;
            double halfWidth = (interval.Upper - interval.Lower) / 2;
            double allowed = halfWidth / ConfidenceInterval.Z95 * Sigmas;
            Assert.That(sampled.RandomWilds.Rtp.Value.ToDouble(), Is.EqualTo(exact.RandomWilds.Rtp.Value.ToDouble()).Within(allowed));
            ConfidenceInterval total = sampled.TotalWithoutJackpotsInterval;
            double totalAllowed = (total.Upper - total.Lower) / 2 / ConfidenceInterval.Z95 * Sigmas;
            Assert.That(sampled.TotalWithoutJackpots.Value.ToDouble(), Is.EqualTo(exact.TotalWithoutJackpots.Value.ToDouble()).Within(totalAllowed));
        }

        [Test]
        public void JackpotsMatchHandCounts()
        {
            FeatureGameAnalysis analysis = Analyze(JackpotGame(), 1000000);
            JackpotTierAnalysis low = analysis.Jackpots.Tiers[0];
            JackpotTierAnalysis high = analysis.Jackpots.Tiers[1];

            Assert.That(low.Rules.Contribution, Is.EqualTo(new Rational(1, 100)));
            Assert.That(low.HitProbability.Value, Is.EqualTo(new Rational(3, 8)));
            Assert.That(high.HitProbability.Value, Is.EqualTo(new Rational(1, 8)));
            Assert.That(low.HitsPerPaidSpin.Value, Is.EqualTo(new Rational(3, 8)), "no free spins");
            // Line bet 1: 1 unit of 1/100 credit per spin; RTP = 1/100 + 3/8 x 100, less up to 99/100 dropped per win
            JackpotBetAnalysis lowAtOne = low.ByLineBet[0];
            Assert.That(lowAtOne.RtpUpper.Value, Is.EqualTo(new Rational(3751, 100)));
            Assert.That(lowAtOne.RtpLower.Value, Is.EqualTo(new Rational(29711, 800)));
            Assert.That(lowAtOne.AverageAward.Value, Is.EqualTo(new Rational(100, 1) + new Rational(2, 75)));
            Assert.That(lowAtOne.LiabilityLower.Value, Is.EqualTo(new Rational(1, 60)));
            Assert.That(lowAtOne.RtpUpper.Kind, Is.EqualTo(ResultKind.Analytical));
            // Line bet 3 on T2: 0.5% of 3 is 1.5 units, which the game's banker's rounding makes 2
            JackpotBetAnalysis highAtThree = high.ByLineBet[1];
            Assert.That(highAtThree.GrowthPerPaidSpin, Is.EqualTo(new Rational(1, 50)));
            Assert.That(highAtThree.RtpUpper.Value, Is.EqualTo(new Rational(6251, 150)));
        }

        [Test]
        public void FixedAndSharedJackpotsAreTreatedApart()
        {
            MachineDefinition definition = JackpotGame();
            var tiers = new[]
            {
                new JackpotTierRules("Fixed", 2, 50, Rational.Zero, JackpotKind.Fixed),
                new JackpotTierRules("Shared", 3, 1000, new Rational(1, 100), JackpotKind.Shared),
            };
            var rules = new FeatureRules(new FreeSpinRules(1, false, null, null), null, null, tiers, 1, false, new[] { 1 }, 100);
            JackpotAnalysis jackpots = JackpotAnalyzer.Analyze(Model(definition), rules, null);

            JackpotBetAnalysis fixedTier = jackpots.Tiers[0].ByLineBet[0];
            Assert.That(fixedTier.RtpUpper.Value, Is.EqualTo(new Rational(75, 4)));
            Assert.That(fixedTier.RtpLower.Value, Is.EqualTo(new Rational(75, 4)));
            Assert.That(fixedTier.RtpUpper.Kind, Is.EqualTo(ResultKind.Exact));
            Assert.That(fixedTier.LiabilityUpper.Value, Is.EqualTo(Rational.Zero));
            Assert.That(jackpots.Tiers[1].NotAnalysed, Is.Not.Null);
            Assert.That(jackpots.Tiers[1].ByLineBet.Count, Is.EqualTo(0));
            Assert.Throws<MathInputException>(MakeFixedWithContribution);
        }

        private static void MakeFixedWithContribution()
        {
            new JackpotTierRules("Bad", 2, 50, new Rational(1, 100), JackpotKind.Fixed).ToString();
        }

        [Test]
        public void GameContributionRatesAreReadExactly()
        {
            FeatureRules royal = Rules(MachinePresets.RoyalVault5x3());
            Assert.That(royal.Jackpots[0].Contribution, Is.EqualTo(new Rational(1, 200)));
            Assert.That(royal.Jackpots[1].Contribution, Is.EqualTo(new Rational(1, 250)));
            Assert.That(royal.Jackpots[2].Contribution, Is.EqualTo(new Rational(3, 500)));
            Assert.That(royal.Jackpots[0].Kind, Is.EqualTo(JackpotKind.Local));
            Assert.That(royal.FreeSpins.RelicPool.Count, Is.EqualTo(11), "every regular symbol");
            Assert.That(royal.RandomWilds.ChancePerMille, Is.EqualTo(20));
            Assert.That(Rules(MachinePresets.Classic3x3()).Jackpots[0].Contribution, Is.EqualTo(new Rational(1, 125)));
            Assert.That(JackpotAnalyzer.RoundHalfToEven(new Rational(5, 2)), Is.EqualTo(new System.Numerics.BigInteger(2)));
            Assert.That(JackpotAnalyzer.RoundHalfToEven(new Rational(7, 2)), Is.EqualTo(new System.Numerics.BigInteger(4)));
            Assert.That(JackpotAnalyzer.RoundHalfToEven(new Rational(-5, 2)), Is.EqualTo(new System.Numerics.BigInteger(-2)));
            Assert.That(JackpotAnalyzer.RoundHalfToEven(new Rational(249, 100)), Is.EqualTo(new System.Numerics.BigInteger(2)));
        }

        [Test]
        public void InvalidFeatureRulesAreRejected()
        {
            Assert.Throws<MathInputException>(NoCreditUrns);
            Assert.Throws<MathInputException>(RelicWithoutPool);
            Assert.Throws<MathInputException>(EndlessFreeSpins);
        }

        private static void NoCreditUrns()
        {
            TreasuryOf(3, 2, 1, 0, new[] { 1 }, new[] { 1 }).ToString();
        }

        private static void RelicWithoutPool()
        {
            new FreeSpinRules(1, true, new int[0], null).ToString();
        }

        // SSS on 1 in 8 spins awards 8 free spins: one spin awards 1 on average, so a round never ends on average
        private static void EndlessFreeSpins()
        {
            MachineDefinition definition = RelicGame();
            definition.Strips = new[] { new[] { 2, 0 }, new[] { 2, 0 }, new[] { 2, 0 } };
            definition.ScatterAwards = new[] { new ScatterAward(3, 0, 8) };
            Analyze(definition, 1000000).ToString();
        }

        [Test]
        public void FixturesMatchTheRealGameFlow()
        {
            foreach (MachineDefinition definition in new[] { RelicGame(), WildGame() })
            {
                FeatureGameAnalysis analysis = Analyze(definition, 1000000);
                GameRun game = PlayGame(definition, 300000, 5);
                FeatureSimulation model = FeatureGameSimulator.Run(Model(definition), Rules(definition), definition.DefaultLineBetIndex, 300000, 9);
                AssertNear(game.Rtp, game.StandardError, analysis, $"{definition.Name}: SlotKit spin flow");
                AssertNear(model.RtpWithoutJackpots.Value.ToDouble(), HalfWidth(model.RtpWithoutJackpotsInterval) / ConfidenceInterval.Z95, analysis, $"{definition.Name}: Math Lab state model");
            }
        }

        private static void AssertNear(double sampled, double standardError, FeatureGameAnalysis analysis, string label)
        {
            double analysisError = analysis.TotalWithoutJackpotsInterval == null ? 0 : HalfWidth(analysis.TotalWithoutJackpotsInterval) / ConfidenceInterval.Z95;
            double allowed = Sigmas * System.Math.Sqrt(standardError * standardError + analysisError * analysisError);
            Assert.That(sampled, Is.EqualTo(analysis.TotalWithoutJackpots.Value.ToDouble()).Within(allowed), label);
        }

        private static double HalfWidth(ConfidenceInterval interval)
        {
            return (interval.Upper - interval.Lower) / 2;
        }

        // What SlotKit's real spin flow paid, apart from jackpots, per paid spin and everything it led to
        private sealed class GameRun
        {
            public long PaidSpins;
            public long TotalBet;
            public long JackpotPay;
            public long FreeSpinRounds;
            public long TreasuryRounds;
            public long[] JackpotHits;
            public SampleMoments Returns;

            public double Rtp
            {
                get
                {
                    return Returns.Mean().Value.ToDouble() / TotalBet;
                }
            }

            public double StandardError
            {
                get
                {
                    return Returns.StandardErrorOfMean().Value / TotalBet;
                }
            }
        }

        private static GameRun PlayGame(MachineDefinition machine, long paidSpins, int seed)
        {
            var session = new GameSession(machine, null);
            session.Wallet.Credit(long.MaxValue / 4);
            var random = new SeededRandom(seed);
            var flow = new SpinFlow(session, new SpinEngine(machine, random), StandardFeatures.Create(random));
            var run = new GameRun
            {
                TotalBet = session.Bet.TotalBet,
                JackpotHits = new long[machine.JackpotTiers.Length],
                Returns = new SampleMoments($"{paidSpins} paid spins of SlotKit's spin flow", ResultKind.Simulated),
            };
            long cycle = 0;
            bool more = false;
            flow.SpinStarted += context => StartCycle(run, context, ref cycle);
            flow.SpinPaid += context => cycle += Paid(run, session, context);
            flow.SpinFinished += context => more = context.ContinueAutomatically;
            while (run.PaidSpins < paidSpins || more)
            {
                flow.RequestSpin();
                flow.ReelsStopped();
                flow.PresentationDone();
            }

            run.Returns.Add(cycle);
            return run;
        }

        private static void StartCycle(GameRun run, SpinContext context, ref long cycle)
        {
            if (context.IsFreeSpin)
            {
                return;
            }

            if (run.PaidSpins > 0)
            {
                run.Returns.Add(cycle);
            }

            cycle = 0;
            run.PaidSpins++;
        }

        private static long Paid(GameRun run, GameSession session, SpinContext context)
        {
            SpinOutcome outcome = context.Outcome;
            run.JackpotPay += outcome.JackpotAmount;
            if (outcome.JackpotTier >= 0)
            {
                run.JackpotHits[outcome.JackpotTier]++;
            }

            if (!context.IsFreeSpin && outcome.FreeSpinsAwarded > 0)
            {
                run.FreeSpinRounds++;
            }

            long paid = outcome.TotalWin - outcome.JackpotAmount;
            if (session.Treasury.Round != null)
            {
                run.TreasuryRounds++;
                paid += session.Treasury.Collect(session.Wallet);
            }

            return paid;
        }

        [Test]
        public void ClassicFeatureReport()
        {
            MachineDefinition definition = MachinePresets.Classic3x3();
            string report = Report(definition, 1000000, 1000000);
            Debug.Log("SLOT MATH LAB CLASSIC FEATURES BEGIN\n" + report + "\nSLOT MATH LAB CLASSIC FEATURES END");
        }

        [Test]
        public void RoyalVaultFeatureReport()
        {
            MachineDefinition definition = MachinePresets.RoyalVault5x3();
            string report = Report(definition, 2000000, 1000000);
            Debug.Log("SLOT MATH LAB ROYAL VAULT FEATURES BEGIN\n" + report + "\nSLOT MATH LAB ROYAL VAULT FEATURES END");
        }

        // Full-game reconciliation: the analysis against Math Lab's state model and SlotKit's real spin flow, each run
        // with several independent seeds. Every run, and the pooled runs, must agree within the stated error.
        [Test]
        public void RoyalVaultReconcilesAcrossIndependentSeeds()
        {
            MachineDefinition definition = MachinePresets.RoyalVault5x3();
            MachineModel machine = Model(definition);
            FeatureRules rules = Rules(definition);
            int betIndex = definition.DefaultLineBetIndex;
            FeatureGameAnalysis analysis = FeatureGameAnalyzer.Analyze(machine, rules, new FeatureAnalysisSettings(100000000, 1000000, 20261217));
            var text = new System.Text.StringBuilder();
            text.AppendLine("| Run | Seed | Paid spins | Base | Random wilds | Treasury (net) | Free spins | RTP without jackpots (95%) | Jackpots | RTP with jackpots |");
            text.AppendLine("|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|");
            var means = new List<double>();
            var errors = new List<double>();
            foreach (ulong seed in new ulong[] { 101, 202, 303, 404 })
            {
                FeatureSimulation run = FeatureGameSimulator.Run(machine, rules, betIndex, 500000, seed);
                double error = HalfWidth(run.RtpWithoutJackpotsInterval) / ConfidenceInterval.Z95;
                AssertNear(run.RtpWithoutJackpots.Value.ToDouble(), error, analysis, $"state model seed {seed}");
                means.Add(run.RtpWithoutJackpots.Value.ToDouble());
                errors.Add(error);
                text.AppendLine($"| Math Lab model | {seed} | {run.PaidSpins} | {Share(run, run.BasePay)} | {Share(run, run.RandomWildPay)} | {Share(run, run.TreasuryPay)} | {Share(run, run.FreeSpinPay)} | {Pct(run.WithoutJackpots.Rtp.Value.ToDouble())} ({Pct(run.WithoutJackpots.RtpInterval.Lower)} to {Pct(run.WithoutJackpots.RtpInterval.Upper)}) | {Share(run, run.JackpotPay)} | {Pct(run.WithJackpots.Rtp.Value.ToDouble())} |");
            }

            foreach (int seed in new[] { 505, 606, 707 })
            {
                GameRun game = PlayGame(definition, 300000, seed);
                AssertNear(game.Rtp, game.StandardError, analysis, $"SlotKit spin flow seed {seed}");
                means.Add(game.Rtp);
                errors.Add(game.StandardError);
                text.AppendLine($"| SlotKit spin flow | {seed} | {game.PaidSpins} | | | | | {Pct(game.Rtp)} (+-{Pct(ConfidenceInterval.Z95 * game.StandardError)}) | {Pct((double)game.JackpotPay / (game.PaidSpins * game.TotalBet))} | |");
            }

            double pooledMean = 0;
            double pooledVariance = 0;
            for (int runIndex = 0; runIndex < means.Count; runIndex++)
            {
                double weight = 1 / (errors[runIndex] * errors[runIndex]);
                pooledMean += weight * means[runIndex];
                pooledVariance += weight;
            }

            pooledMean /= pooledVariance;
            double pooledError = System.Math.Sqrt(1 / pooledVariance);
            AssertNear(pooledMean, pooledError, analysis, "all runs pooled");
            Rational treasuryNet = analysis.TreasuryTrigger.Value * analysis.Treasury.ExpectedPayout.Value;
            text.AppendLine($"| Analysis | | | {Pct(analysis.BaseGame.Total.Value.ToDouble())} | {Pct(analysis.RandomWilds.Rtp.Value.ToDouble())} | {Pct(treasuryNet.ToDouble())} | {Pct(analysis.FreeSpins.Rtp.Value.ToDouble())} | {Pct(analysis.TotalWithoutJackpots.Value.ToDouble())} ({Pct(analysis.TotalWithoutJackpotsInterval.Lower)} to {Pct(analysis.TotalWithoutJackpotsInterval.Upper)}) | {Pct(analysis.Jackpots.TotalRtp(betIndex, false).ToDouble())} to {Pct(analysis.Jackpots.TotalRtp(betIndex, true).ToDouble())} long run | |");
            text.AppendLine($"| Pooled (inverse-variance) | | | | | | | {Pct(pooledMean)} (+-{Pct(ConfidenceInterval.Z95 * pooledError)}) | | |");
            Debug.Log("SLOT MATH LAB RECONCILIATION BEGIN\n" + text + "SLOT MATH LAB RECONCILIATION END");
        }

        private static string Share(FeatureSimulation run, long credits)
        {
            return Pct(run.Share(credits));
        }

        private static string Pct(double value)
        {
            return (value * 100).ToString("0.000", System.Globalization.CultureInfo.InvariantCulture) + "%";
        }

        // Analyses the machine, runs the state model and SlotKit's real flow at the default bet, checks they agree
        // within the stated error and returns the report with the real-flow comparison added
        private static string Report(MachineDefinition definition, long wildSamples, long paidSpins)
        {
            MachineModel machine = Model(definition);
            FeatureRules rules = Rules(definition);
            FeatureGameAnalysis analysis = FeatureGameAnalyzer.Analyze(machine, rules, new FeatureAnalysisSettings(100000000, wildSamples, 20261217));
            FeatureSimulation model = FeatureGameSimulator.Run(machine, rules, definition.DefaultLineBetIndex, paidSpins, 20261218);
            GameRun game = PlayGame(definition, paidSpins, 20261219);

            AssertNear(model.RtpWithoutJackpots.Value.ToDouble(), HalfWidth(model.RtpWithoutJackpotsInterval) / ConfidenceInterval.Z95, analysis, "Math Lab state model");
            AssertNear(game.Rtp, game.StandardError, analysis, "SlotKit spin flow");
            AssertCount(model.FreeSpinRounds, analysis.FreeSpins.TriggerProbability.Value.ToDouble(), paidSpins, "state model free spin rounds");
            AssertCount(game.FreeSpinRounds, analysis.FreeSpins.TriggerProbability.Value.ToDouble(), paidSpins, "game free spin rounds");
            for (int tier = 0; tier < analysis.Jackpots.Tiers.Count; tier++)
            {
                double rate = analysis.Jackpots.Tiers[tier].HitsPerPaidSpin.Value.ToDouble();
                AssertCount(game.JackpotHits[tier], rate, paidSpins, $"game {analysis.Jackpots.Tiers[tier].Rules.Name} hits");
            }

            return FeatureReport.Write(machine, analysis, model) + GameSection(definition, analysis, game, paidSpins);
        }

        // Counts of a rare event: Poisson spread, with a floor of 3 so a near-zero expectation is not over-strict
        private static void AssertCount(long count, double rate, long trials, string label)
        {
            double expected = rate * trials;
            double allowed = Sigmas * System.Math.Sqrt(System.Math.Max(expected, 3.0));
            Assert.That((double)count, Is.EqualTo(expected).Within(allowed), label);
        }

        private static string GameSection(MachineDefinition definition, FeatureGameAnalysis analysis, GameRun game, long paidSpins)
        {
            var text = new System.Text.StringBuilder();
            text.AppendLine("## Check against SlotKit's real spin flow (Monte Carlo)");
            text.AppendLine();
            text.AppendLine($"{Whole(paidSpins)} paid spins of {definition.Name} through SpinFlow and StandardFeatures (the game's own code), seed 20261219, line bet {definition.LineBets[definition.DefaultLineBetIndex]}.");
            text.AppendLine();
            double lower = game.Rtp - ConfidenceInterval.Z95 * game.StandardError;
            double upper = game.Rtp + ConfidenceInterval.Z95 * game.StandardError;
            text.AppendLine("| Measure | Game | Analysis |");
            text.AppendLine("|---|---:|---:|");
            text.AppendLine($"| RTP without jackpots | {Percent(game.Rtp)} (95%: {Percent(lower)} to {Percent(upper)}) | {Percent(analysis.TotalWithoutJackpots.Value.ToDouble())} |");
            text.AppendLine($"| Free spin rounds | {Whole(game.FreeSpinRounds)} | {Decimal(analysis.FreeSpins.TriggerProbability.Value.ToDouble() * paidSpins)} expected |");
            if (analysis.TreasuryTrigger != null)
            {
                text.AppendLine($"| Treasury rounds | {Whole(game.TreasuryRounds)} | {Decimal(analysis.TreasuryTrigger.Value.ToDouble() * paidSpins)} expected |");
            }

            for (int tier = 0; tier < analysis.Jackpots.Tiers.Count; tier++)
            {
                JackpotTierAnalysis jackpot = analysis.Jackpots.Tiers[tier];
                text.AppendLine($"| {jackpot.Rules.Name} hits | {Whole(game.JackpotHits[tier])} | {Decimal(jackpot.HitsPerPaidSpin.Value.ToDouble() * paidSpins)} expected |");
            }

            text.AppendLine($"| Jackpot pay (finite run, pools from seed) | {Whole(game.JackpotPay)} credits | not comparable to the long-run RTP |");
            text.AppendLine();
            return text.ToString();
        }

        private static string Whole(long value)
        {
            return value.ToString("N0", System.Globalization.CultureInfo.InvariantCulture);
        }

        private static string Decimal(double value)
        {
            return value.ToString("N1", System.Globalization.CultureInfo.InvariantCulture);
        }

        private static string Percent(double value)
        {
            return (value * 100.0).ToString("0.####", System.Globalization.CultureInfo.InvariantCulture) + "%";
        }
    }
}
