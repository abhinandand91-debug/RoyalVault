using System.Collections.Generic;
using NUnit.Framework;
using RoyalVault.Core;
using SlotKit;
using SlotMathLab;
using UnityEngine;

namespace RoyalVault.Tests
{
    // Slot Math Lab volatility: two games with the same RTP and different spreads, tiers, chart data and sampling
    public sealed class VolatilityTests
    {
        // 3 reels of {A, B}, 1 row, 1 line: A A A pays 4 and B B B pays 3, each 1 in 8; RTP = 7/8
        private static MachineDefinition SteadyGame()
        {
            return new MachineDefinition
            {
                Name = "Steady",
                Reels = 3,
                Rows = 1,
                Symbols = new[]
                {
                    new SymbolDefinition("A", SymbolKind.Regular, new[] { 0, 0, 0, 4 }),
                    new SymbolDefinition("B", SymbolKind.Regular, new[] { 0, 0, 0, 3 }),
                },
                Strips = new[] { new[] { 0, 1 }, new[] { 0, 1 }, new[] { 0, 1 } },
                Paylines = new[] { new[] { 0, 0, 0 } },
            };
        }

        // 3 reels of {A, B, B, B}, 1 row, 1 line: only A A A pays, 56, 1 in 64; RTP = 56/64 = 7/8
        private static MachineDefinition SpikyGame()
        {
            return new MachineDefinition
            {
                Name = "Spiky",
                Reels = 3,
                Rows = 1,
                Symbols = new[]
                {
                    new SymbolDefinition("A", SymbolKind.Regular, new[] { 0, 0, 0, 56 }),
                    new SymbolDefinition("B", SymbolKind.Regular),
                },
                Strips = new[] { new[] { 0, 1, 1, 1 }, new[] { 0, 1, 1, 1 }, new[] { 0, 1, 1, 1 } },
                Paylines = new[] { new[] { 0, 0, 0 } },
            };
        }

        private static MachineModel Model(MachineDefinition definition)
        {
            return new SlotKitMachineSource(definition).Describe();
        }

        private static VolatilityProfile ExactProfile(MachineModel machine)
        {
            return VolatilityAnalyzer.FromStatistics(machine, FullOutcomeEnumerator.Run(machine, 1000000));
        }

        [Test]
        public void EqualRtpGamesHaveDifferentVariances()
        {
            MachineModel steady = Model(SteadyGame());
            MachineModel spiky = Model(SpikyGame());

            VolatilityProfile low = ExactProfile(steady);
            VolatilityProfile high = ExactProfile(spiky);

            Assert.That(BaseGameRtp.Analyze(steady).Total.Value, Is.EqualTo(new Rational(7, 8)));
            Assert.That(BaseGameRtp.Analyze(spiky).Total.Value, Is.EqualTo(new Rational(7, 8)));
            Assert.That(low.ExpectedPayout.Value, Is.EqualTo(high.ExpectedPayout.Value), "same expected return");
            // Var = E[X^2] - E[X]^2: 25/8 - 49/64 = 151/64 against 49 - 49/64 = 3087/64
            Assert.That(low.Variance.Value, Is.EqualTo(new Rational(151, 64)));
            Assert.That(high.Variance.Value, Is.EqualTo(new Rational(3087, 64)));
            Assert.That(low.StandardDeviation.Value, Is.EqualTo(System.Math.Sqrt(151.0) / 8.0).Within(1e-12));
            Assert.That(high.StandardDeviation.Value, Is.EqualTo(System.Math.Sqrt(3087.0) / 8.0).Within(1e-12));
            Assert.That(high.CoefficientOfVariation.Value, Is.EqualTo(System.Math.Sqrt(3087.0) / 7.0).Within(1e-12));
            Assert.That(low.Variance.Kind, Is.EqualTo(ResultKind.Exact));
        }

        [Test]
        public void FrequencyAndMagnitudeSeparateTheTwoGames()
        {
            VolatilityProfile low = ExactProfile(Model(SteadyGame()));
            VolatilityProfile high = ExactProfile(Model(SpikyGame()));

            Assert.That(low.HitFrequency.Value, Is.EqualTo(new Rational(1, 4)));
            Assert.That(high.HitFrequency.Value, Is.EqualTo(new Rational(1, 64)));
            Assert.That(low.AverageWin.Value, Is.EqualTo(new Rational(7, 2)));
            Assert.That(high.AverageWin.Value, Is.EqualTo(new Rational(56, 1)));
            Assert.That(low.MaximumPayout, Is.EqualTo(new Rational(4, 1)));
            Assert.That(high.MaximumPayout, Is.EqualTo(new Rational(56, 1)));
            Assert.That(Large(low, 10), Is.EqualTo(Rational.Zero));
            Assert.That(Large(high, 50), Is.EqualTo(new Rational(1, 64)));
            Assert.That(Large(high, 100), Is.EqualTo(Rational.Zero));
            Assert.That(Tier(low, "1x to 5x").Probability.Value, Is.EqualTo(new Rational(1, 4)));
            Assert.That(Tier(low, "1x to 5x").ShareOfReturn, Is.EqualTo(Rational.One));
            Assert.That(Tier(high, "Epic (50x to 100x)").ShareOfReturn, Is.EqualTo(Rational.One));
            Assert.That(Tier(high, "No win").Probability.Value, Is.EqualTo(new Rational(63, 64)));
            Assert.That(low.VolatilityClass, Is.EqualTo("Low"));
            Assert.That(high.VolatilityClass, Is.EqualTo("Medium"));
        }

        [Test]
        public void TiersAndChartDataAccountForEverySpinAndAllOfTheReturn()
        {
            foreach (VolatilityProfile profile in new[] { ExactProfile(Model(SteadyGame())), ExactProfile(Model(SpikyGame())), ExactProfile(Model(MachinePresets.Classic3x3())) })
            {
                AssertAccountsForEverything(ChartData.TierDistribution(profile), profile, "tiers");
                AssertAccountsForEverything(ChartData.PayoutHistogram(profile), profile, "histogram");
                foreach (Outcome outcome in profile.Payouts.Outcomes)
                {
                    int holding = 0;
                    foreach (TierResult tier in profile.Tiers)
                    {
                        if (tier.Tier.Contains(outcome.Value))
                        {
                            holding++;
                        }
                    }

                    Assert.That(holding, Is.EqualTo(1), $"{profile.Name} pay {outcome.Value} is in exactly one tier");
                }

                IReadOnlyList<WinFrequencyPoint> curve = ChartData.WinFrequency(profile);
                Assert.That(curve[0].ProbabilityAtLeast, Is.EqualTo(profile.HitFrequency.Value), "every win pays at least the smallest win");
                Assert.That(curve[curve.Count - 1].Payout, Is.EqualTo(profile.MaximumPayout));
                for (int point = 1; point < curve.Count; point++)
                {
                    Assert.That(curve[point].ProbabilityAtLeast < curve[point - 1].ProbabilityAtLeast, Is.True, "the curve falls");
                }
            }
        }

        [Test]
        public void ClassicVolatilityMatchesTheAuditAndItsSimulation()
        {
            MachineModel classic = Model(MachinePresets.Classic3x3());
            VolatilityProfile exact = ExactProfile(classic);
            BaseGameStatistics sampled = MonteCarloBaseGame.Run(classic, 200000, 6);
            VolatilityProfile estimate = VolatilityAnalyzer.FromStatistics(classic, sampled);

            IReadOnlyList<ComparisonRow> rows = ChartData.SimulationComparison(exact.ExpectedPayout.Value, exact, sampled, estimate);
            string report = VolatilityReport.Write(exact, null, null, exact.ExpectedPayout.Value) + "\n" + VolatilityReport.Write(estimate, sampled, rows, exact.ExpectedPayout.Value);
            Debug.Log("SLOT MATH LAB CLASSIC VOLATILITY BEGIN\n" + report + "\nSLOT MATH LAB CLASSIC VOLATILITY END");

            Assert.That(exact.ExpectedPayout.Value, Is.EqualTo(new Rational(1347, 1456)));
            Assert.That(exact.StandardDeviation.Value, Is.EqualTo(3.3393).Within(1e-4), "Phase 1 audit");
            Assert.That(rows[0].ExactWithinInterval, Is.True, "RTP");
            Assert.That(rows[1].ExactWithinInterval, Is.True, "hit frequency");
            Assert.That(estimate.StandardDeviation.Value, Is.EqualTo(exact.StandardDeviation.Value).Within(0.05 * exact.StandardDeviation.Value));
            Assert.That(estimate.Method, Is.EqualTo(CalculationMethod.MonteCarloEstimate));
            Assert.That(estimate.Variance.Kind, Is.EqualTo(ResultKind.Simulated));
            Assert.That(estimate.ExpectedPayout.Value, Is.EqualTo(sampled.TotalRtp.Value), "the observed distribution has the sample's mean");
        }

        [Test]
        public void ConvergenceIsRecordedAtLogSpacedCheckpointsAndReproduces()
        {
            MachineModel classic = Model(MachinePresets.Classic3x3());

            BaseGameStatistics first = MonteCarloBaseGame.Run(classic, 1234, 9);
            BaseGameStatistics second = MonteCarloBaseGame.Run(classic, 1234, 9);

            var spins = new List<long>();
            foreach (ConvergencePoint point in first.Convergence)
            {
                spins.Add(point.Spins);
            }

            Assert.That(spins, Is.EqualTo(new long[] { 10, 20, 50, 100, 200, 500, 1000, 1234 }));
            Assert.That(first.Convergence[first.Convergence.Count - 1].Rtp, Is.EqualTo(first.TotalRtp.Value.ToDouble()).Within(1e-12));
            Assert.That(first.Convergence[3].Rtp, Is.EqualTo(second.Convergence[3].Rtp));
            Assert.That(first.Convergence[3].Lower, Is.LessThanOrEqualTo(first.Convergence[3].Rtp));
        }

        [Test]
        public void RoyalVaultBaseGameVolatilityIsReportedAsAnEstimate()
        {
            MachineModel royalVault = Model(MachinePresets.RoyalVault5x3());
            Rational exactRtp = BaseGameRtp.Analyze(royalVault).Total.Value;
            BaseGameStatistics sampled = MonteCarloBaseGame.Run(royalVault, 1000000, 20261217);

            VolatilityProfile estimate = VolatilityAnalyzer.FromStatistics(royalVault, sampled);
            IReadOnlyList<ComparisonRow> rows = ChartData.SimulationComparison(exactRtp, null, sampled, estimate);
            string report = VolatilityReport.Write(estimate, sampled, rows, exactRtp);
            Debug.Log("SLOT MATH LAB ROYAL VAULT VOLATILITY BEGIN\n" + report + "\nSLOT MATH LAB ROYAL VAULT VOLATILITY END");

            Assert.That(rows[0].ExactWithinInterval, Is.True, "exact RTP inside the sampled interval");
            Assert.That(rows[1].Exact, Is.Null, "no exact hit frequency is claimed for Royal Vault");
            Assert.That(report, Does.Contain("not an industry or regulatory standard"));
            Assert.That(report, Does.Contain("understate the tail"));
        }

        [Test]
        public void InvalidTiersScalesAndPayoutsAreRejected()
        {
            var origin = new Provenance("test", "test", "test", "exact", ResultKind.Exact);
            DiscreteDistribution negative = DiscreteDistribution.Create(new List<Outcome> { new Outcome(-1, new Rational(1, 2)), new Outcome(2, new Rational(1, 2)) }, origin);
            DiscreteDistribution nothing = DiscreteDistribution.Certain(0, origin);

            Assert.Throws<MathInputException>(() => PayoutTierSet.FromThresholds(new[] { "a", "b", "c" }, new Rational[] { 5, 2 }));
            Assert.Throws<MathInputException>(() => PayoutTierSet.FromThresholds(new[] { "a", "b" }, new Rational[] { 5 }));
            Assert.Throws<MathInputException>(() => new VolatilityScale(new[] { 5.0, 5.0 }, new[] { "a", "b", "c" }));
            Assert.Throws<MathInputException>(() => VolatilityAnalyzer.Analyze("negative", negative, CalculationMethod.ExactAnalytical, 0, null, null, null));
            VolatilityProfile never = VolatilityAnalyzer.Analyze("never pays", nothing, CalculationMethod.ExactAnalytical, 0, null, null, null);
            Assert.That(never.AverageWin, Is.Null);
            Assert.That(never.CoefficientOfVariation, Is.Null);
            Assert.That(VolatilityScale.Default().Classify(4.999), Is.EqualTo("Low"));
            Assert.That(VolatilityScale.Default().Classify(5.0), Is.EqualTo("Medium"));
            Assert.That(VolatilityScale.Default().Classify(20.0), Is.EqualTo("Very high"));
        }

        private static Rational Large(VolatilityProfile profile, long threshold)
        {
            foreach (LargePayoutOdds odds in profile.LargePayouts)
            {
                if (odds.Threshold == threshold)
                {
                    return odds.Probability.Value;
                }
            }

            throw new System.ArgumentException($"No threshold {threshold}");
        }

        private static TierResult Tier(VolatilityProfile profile, string name)
        {
            foreach (TierResult tier in profile.Tiers)
            {
                if (tier.Tier.Name == name)
                {
                    return tier;
                }
            }

            throw new System.ArgumentException($"No tier {name}");
        }

        private static void AssertAccountsForEverything(IReadOnlyList<HistogramBar> bars, VolatilityProfile profile, string chart)
        {
            Rational probability = Rational.Zero;
            Rational returned = Rational.Zero;
            foreach (HistogramBar bar in bars)
            {
                probability += bar.Probability;
                returned += bar.ReturnContribution;
            }

            Assert.That(probability, Is.EqualTo(Rational.One), $"{profile.Name} {chart} probability");
            Assert.That(returned, Is.EqualTo(profile.ExpectedPayout.Value), $"{profile.Name} {chart} return");
        }
    }
}
