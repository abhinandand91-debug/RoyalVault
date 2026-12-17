using NUnit.Framework;
using RoyalVault.Core;
using SlotKit;
using SlotMathLab;

namespace RoyalVault.Tests
{
    // Whole-game statistics from the full-game simulator: they restate the run's own tallies, match exact values where
    // a machine has no features, and keep jackpot pay apart (and unsimulated for shared pools)
    public sealed class FullGameTests
    {
        private static MachineModel Model(MachineDefinition definition)
        {
            return new SlotKitMachineSource(definition).Describe();
        }

        private static FeatureRules Rules(MachineDefinition definition)
        {
            return new SlotKitFeatureSource(definition).DescribeFeatures();
        }

        // 3 reels of {A, B, C}, one line, no features: AAA pays 10, BBB pays 5, each with chance 1/27.
        // Exact per spin: mean 5/9, variance 350/81, hit frequency 2/27, average win 7.5.
        private static MachineDefinition LinesOnly()
        {
            return new MachineDefinition
            {
                Name = "Lines only",
                Reels = 3,
                Rows = 1,
                Symbols = new[]
                {
                    new SymbolDefinition("A", SymbolKind.Regular, new[] { 0, 0, 0, 10 }),
                    new SymbolDefinition("B", SymbolKind.Regular, new[] { 0, 0, 0, 5 }),
                    new SymbolDefinition("C", SymbolKind.Regular),
                },
                Strips = new[] { new[] { 0, 1, 2 }, new[] { 0, 1, 2 }, new[] { 0, 1, 2 } },
                Paylines = new[] { new[] { 0, 0, 0 } },
                LineBets = new[] { 1 },
            };
        }

        // 3 reels of {J, A}: each reel shows J with chance 1/2. Nothing pays on lines.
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
        public void WithoutFeatures_WholeGameStatisticsMatchTheExactBaseGame()
        {
            MachineDefinition definition = LinesOnly();
            const long spins = 200000;
            FeatureSimulation run = FeatureGameSimulator.Run(Model(definition), Rules(definition), 0, spins, 20261218);
            FullGameStatistics statistics = run.WithoutJackpots;

            double hitError = System.Math.Sqrt((2.0 / 27) * (25.0 / 27) / spins);
            Assert.That(statistics.HitFrequency.Value.ToDouble(), Is.EqualTo(2.0 / 27).Within(5 * hitError));
            Assert.That(statistics.Rtp.Value.ToDouble(), Is.EqualTo(5.0 / 9).Within(5 * System.Math.Sqrt(350.0 / 81 / spins)));
            Assert.That(statistics.Variance.Value.ToDouble(), Is.EqualTo(350.0 / 81).Within(0.2));
            Assert.That(statistics.StandardDeviation.Value, Is.EqualTo(System.Math.Sqrt(350.0 / 81)).Within(0.025));
            Assert.That(statistics.AverageWin, Is.EqualTo(7.5).Within(0.1));
            Assert.That(statistics.MaximumPayout, Is.EqualTo(10));
            Assert.That(statistics.Rtp.Kind, Is.EqualTo(ResultKind.Simulated));
            Assert.That(statistics.StandardDeviation.Kind, Is.EqualTo(ResultKind.Simulated));
        }

        [Test]
        public void WholeGameStatisticsRestateTheRunsOwnTallies()
        {
            MachineDefinition definition = MachinePresets.RoyalVault5x3();
            FeatureSimulation run = FeatureGameSimulator.Run(Model(definition), Rules(definition), definition.DefaultLineBetIndex, 100000, 7);
            FullGameStatistics without = run.WithoutJackpots;
            FullGameStatistics with = run.WithJackpots;
            Assert.That(with, Is.Not.Null);
            Assert.That(run.JackpotsNotSimulated, Is.Null);

            var wagered = new Rational(run.Wagered, 1);
            Rational featurePay = new Rational(run.BasePay + run.RandomWildPay + run.TreasuryPay + run.FreeSpinPay, 1);
            Assert.That(without.Rtp.Value, Is.EqualTo(featurePay / wagered), "the series adds up to the feature tallies");
            Assert.That(with.Rtp.Value - without.Rtp.Value, Is.EqualTo(new Rational(run.JackpotPay, 1) / wagered), "jackpot pay is counted once, only in the jackpot series");
            Assert.That(run.RtpWithoutJackpots.Value, Is.EqualTo(without.Rtp.Value));
            Assert.That(without.AveragePayout.Value / new Rational(without.TotalBet, 1), Is.EqualTo(without.Rtp.Value));
            Assert.That(without.AverageWin * without.HitFrequency.Value.ToDouble(), Is.EqualTo(without.Rtp.Value.ToDouble()).Within(1e-12));
            Assert.That(with.HitFrequency.Value >= without.HitFrequency.Value, Is.True);
            Assert.That(with.MaximumPayout, Is.GreaterThanOrEqualTo(without.MaximumPayout));

            Rational total = Rational.Zero;
            Rational mean = Rational.Zero;
            foreach (Outcome outcome in without.PayDistribution.Outcomes)
            {
                total += outcome.Probability;
                mean += outcome.Probability * outcome.Value;
            }

            Assert.That(total, Is.EqualTo(Rational.One));
            Assert.That(mean, Is.EqualTo(without.AveragePayout.Value));
        }

        [Test]
        public void SharedJackpotsAreNotSimulatedAsALocalPool()
        {
            MachineDefinition definition = JackpotGame();
            var tiers = new[]
            {
                new JackpotTierRules("Fixed", 2, 50, Rational.Zero, JackpotKind.Fixed),
                new JackpotTierRules("Shared", 3, 1000, new Rational(1, 100), JackpotKind.Shared),
            };
            var rules = new FeatureRules(new FreeSpinRules(1, false, null, null), null, null, tiers, 1, false, new[] { 1 }, 100);
            Assert.That(FeatureGameSimulator.JackpotProblem(rules), Does.Contain("Shared"));

            FeatureSimulation run = FeatureGameSimulator.Run(Model(definition), rules, 0, 20000, 11);
            Assert.That(run.WithJackpots, Is.Null, "no return including jackpots is reported");
            Assert.That(run.JackpotsNotSimulated, Does.Contain("shared"));
            Assert.That(run.JackpotHits[1], Is.GreaterThan(0), "shared hits are still counted");
            Assert.That(run.JackpotPay, Is.EqualTo(50 * run.JackpotHits[0]), "only the fixed tier pays");
            Assert.That(DashboardData.FullGame(run).Count, Is.EqualTo(2));
            Assert.That(DashboardData.FullGame(run)[1].Rows[0].Label, Is.EqualTo("Not simulated"));
        }

        [Test]
        public void LocalJackpotsAreSimulated()
        {
            MachineDefinition definition = JackpotGame();
            FeatureSimulation run = FeatureGameSimulator.Run(Model(definition), Rules(definition), 0, 20000, 11);
            Assert.That(FeatureGameSimulator.JackpotProblem(Rules(definition)), Is.Null);
            Assert.That(run.WithJackpots, Is.Not.Null);
            Assert.That(run.WithJackpots.Rtp.Value > run.WithoutJackpots.Rtp.Value, Is.True);
            Assert.That(run.WithoutJackpots.Rtp.Value, Is.EqualTo(Rational.Zero), "lines never pay on this fixture");
        }
    }
}
