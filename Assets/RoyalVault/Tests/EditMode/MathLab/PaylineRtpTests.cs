using NUnit.Framework;
using RoyalVault.Core;
using SlotKit;
using SlotMathLab;
using UnityEngine;

namespace RoyalVault.Tests
{
    // Slot Math Lab payline, scatter and base-game RTP: a hand-worked fixture, full enumeration, the game's own
    // win evaluation and Royal Vault's real machines
    public sealed class PaylineRtpTests
    {
        // 3 reels, 1 row, 1 payline: reel 1 {A, W, S}, reel 2 {A, B}, reel 3 {A, S}; 12 equally likely combinations
        private static MachineDefinition HandFixture()
        {
            return new MachineDefinition
            {
                Name = "Hand fixture",
                Reels = 3,
                Rows = 1,
                Symbols = new[]
                {
                    new SymbolDefinition("A", SymbolKind.Regular, new[] { 0, 0, 0, 10 }),
                    new SymbolDefinition("B", SymbolKind.Regular, new[] { 0, 0, 2, 5 }),
                    new SymbolDefinition("W", SymbolKind.Wild, new[] { 0, 0, 0, 50 }),
                    new SymbolDefinition("S", SymbolKind.Scatter),
                },
                Strips = new[] { new[] { 0, 2, 3 }, new[] { 0, 1 }, new[] { 0, 3 } },
                Paylines = new[] { new[] { 0, 0, 0 } },
                ScatterAwards = new[] { new ScatterAward(2, 3, 5) },
            };
        }

        private static MachineModel Model(MachineDefinition definition)
        {
            return new SlotKitMachineSource(definition).Describe();
        }

        [Test]
        public void TheHandWorkedFixtureMatchesItsArithmetic()
        {
            MachineModel machine = Model(HandFixture());

            BaseGameRtpResult rtp = BaseGameRtp.Analyze(machine);
            LineAnalysis line = rtp.Lines.Lines[0];

            // paying lines: A A A = 10, W A A = 10, W B A = 2, W B S = 2; an S first leaves only a wild run, which is empty
            Assert.That(line.ExpectedPay.Value, Is.EqualTo(new Rational(24, 12)));
            Assert.That(line.HitProbability.Value, Is.EqualTo(new Rational(4, 12)));
            Assert.That(line.Wins.Count, Is.EqualTo(2));
            Assert.That(line.Wins[0].Pay, Is.EqualTo(10));
            Assert.That(line.Wins[0].Combinations, Is.EqualTo(new System.Numerics.BigInteger(2)));
            // S A S and S B S: two scatters pay 3 total bets, 2 times in 12
            Assert.That(rtp.Scatter.ProbabilityOfExactly(2), Is.EqualTo(new Rational(1, 6)));
            Assert.That(rtp.Scatter.ExpectedPay.Value, Is.EqualTo(new Rational(1, 2)));
            Assert.That(rtp.Scatter.ExpectedFreeSpins.Value, Is.EqualTo(new Rational(5, 6)));
            Assert.That(rtp.Total.Value, Is.EqualTo(new Rational(5, 2)));
            Assert.That(rtp.Total.Kind, Is.EqualTo(ResultKind.Exact));
            Assert.That(rtp.Contributions[0].Method, Is.EqualTo(CalculationMethod.ExactEnumerated));
            Assert.That(rtp.Contributions[1].Method, Is.EqualTo(CalculationMethod.ExactAnalytical));
        }

        [Test]
        public void FullEnumerationOfTheFixtureAgreesAndGivesTheSpinDistribution()
        {
            MachineModel machine = Model(HandFixture());

            BaseGameStatistics enumerated = FullOutcomeEnumerator.Run(machine, 1000);

            Assert.That(enumerated.Method, Is.EqualTo(CalculationMethod.ExactEnumerated));
            Assert.That(enumerated.Spins, Is.EqualTo(12));
            Assert.That(enumerated.TotalRtp.Value, Is.EqualTo(new Rational(5, 2)));
            Assert.That(enumerated.HitRate.Value, Is.EqualTo(new Rational(1, 2)));
            Assert.That(enumerated.PayDistribution.ProbabilityOf(10), Is.EqualTo(new Rational(1, 6)));
            Assert.That(enumerated.PayDistribution.ProbabilityOf(3), Is.EqualTo(new Rational(1, 6)));
            Assert.That(enumerated.PayDistribution.ProbabilityOf(0), Is.EqualTo(new Rational(1, 2)));
            Assert.That(enumerated.MaxWinLineBets, Is.EqualTo(10));
        }

        [Test]
        public void ClassicAnalyticalRtpEqualsFullEnumerationAndTheAudit()
        {
            MachineModel machine = Model(MachinePresets.Classic3x3());

            BaseGameRtpResult rtp = BaseGameRtp.Analyze(machine);
            BaseGameStatistics enumerated = FullOutcomeEnumerator.Run(machine, 100000);

            Assert.That(rtp.Contributions[0].Rtp.Value, Is.EqualTo(new Rational(1245, 1352)), "Phase 1 audit line EV per line bet");
            Assert.That(enumerated.LineRtp.Value, Is.EqualTo(rtp.Contributions[0].Rtp.Value));
            Assert.That(enumerated.ScatterRtp.Value, Is.EqualTo(rtp.Scatter.ExpectedPay.Value));
            Assert.That(enumerated.TotalRtp.Value, Is.EqualTo(rtp.Total.Value));
            Assert.That(rtp.Total.Value.ToDouble(), Is.EqualTo(0.925137).Within(5e-7));
            Assert.That(enumerated.HitRate.Value.ToDouble(), Is.EqualTo(0.108147).Within(5e-7));
            Assert.That(enumerated.StandardDeviation.Value, Is.EqualTo(3.3393).Within(1e-4));
            Assert.That(enumerated.MaxWinLineBets, Is.EqualTo(202), "40.4 total bets on 5 lines");
        }

        [Test]
        public void EveryClassicSpinPaysWhatTheGameItselfPays()
        {
            MachineDefinition definition = MachinePresets.Classic3x3();
            MachineModel machine = Model(definition);
            var spin = new BaseGameSpin(machine);
            WinEvaluator game = WinEvaluator.Standard();
            int mismatches = 0;

            StopEnumerator.ForEach(machine, new[] { 0, 1, 2 }, 100000, stops =>
            {
                spin.Evaluate(stops);
                if (spin.Total != GamePay(definition, game, stops))
                {
                    mismatches++;
                }
            });

            Assert.That(mismatches, Is.EqualTo(0));
        }

        [Test]
        public void SampledRoyalVaultSpinsPayWhatTheGameItselfPays()
        {
            MachineDefinition definition = MachinePresets.RoyalVault5x3();
            MachineModel machine = Model(definition);
            var spin = new BaseGameSpin(machine);
            var random = new SeededRandomSource(7);
            WinEvaluator game = WinEvaluator.Standard();
            var stops = new int[5];

            for (int sample = 0; sample < 20000; sample++)
            {
                for (int reel = 0; reel < 5; reel++)
                {
                    stops[reel] = random.Next(machine.StripLength(reel));
                }

                spin.Evaluate(stops);
                Assert.That(spin.Total, Is.EqualTo(GamePay(definition, game, stops)), $"stops {string.Join(",", stops)}");
            }
        }

        [Test]
        public void RoyalVaultLinesAndScattersAreExact()
        {
            MachineModel machine = Model(MachinePresets.RoyalVault5x3());

            BaseGameRtpResult rtp = BaseGameRtp.Analyze(machine);
            ScatterAnalysis scatter = rtp.Scatter;
            Rational expectedScatter = scatter.ProbabilityOfExactly(3) * 2 + scatter.ProbabilityOfExactly(4) * 10 + scatter.ProbabilityOfExactly(5) * 50;

            Assert.That(rtp.Contributions[0].Rtp.Value, Is.EqualTo(new Rational(178030575, 259886641)), "Phase 1 audit line EV per line bet");
            Assert.That(rtp.Lines.Lines.Count, Is.EqualTo(20));
            Assert.That(rtp.Lines.DistinctLineDistributions, Is.EqualTo(1));
            foreach (LineAnalysis line in rtp.Lines.Lines)
            {
                Assert.That(line.ExpectedPay.Value, Is.EqualTo(rtp.Lines.Lines[0].ExpectedPay.Value));
            }

            Assert.That(scatter.ProbabilityOfExactly(5), Is.EqualTo(new Rational(243, 259886641)));
            Assert.That(scatter.ProbabilityOfExactly(3).ToDouble(), Is.EqualTo(2.122e-3).Within(5e-7));
            Assert.That(scatter.ProbabilityOfExactly(4).ToDouble(), Is.EqualTo(7.044e-5).Within(5e-9));
            Assert.That(scatter.ExpectedPay.Value, Is.EqualTo(expectedScatter));
            Assert.That(rtp.Total.Value, Is.EqualTo(rtp.Contributions[0].Rtp.Value + expectedScatter));
            Assert.That(rtp.Cost.StopCombinations, Is.EqualTo(new System.Numerics.BigInteger(259886641)));
            Assert.That(rtp.Unmodelled, Has.Some.Contains("Random wilds"));
            Assert.That(rtp.Unmodelled, Has.Some.Contains("Treasury"));
        }

        [Test]
        public void RoyalVaultMonteCarloAgreesWithTheExactRtpAndIsReproducible()
        {
            MachineModel machine = Model(MachinePresets.RoyalVault5x3());
            Rational exact = BaseGameRtp.Analyze(machine).Total.Value;

            BaseGameStatistics sampled = MonteCarloBaseGame.Run(machine, 200000, 20261217);
            BaseGameStatistics again = MonteCarloBaseGame.Run(machine, 20000, 99);
            BaseGameStatistics repeat = MonteCarloBaseGame.Run(machine, 20000, 99);

            Assert.That(sampled.Method, Is.EqualTo(CalculationMethod.MonteCarloEstimate));
            Assert.That(sampled.TotalRtp.Kind, Is.EqualTo(ResultKind.Simulated));
            Assert.That(System.Math.Abs(sampled.TotalRtp.Value.ToDouble() - exact.ToDouble()), Is.LessThan(5 * sampled.RtpStandardError));
            Assert.That(again.TotalRtp.Value, Is.EqualTo(repeat.TotalRtp.Value));
            Assert.That(again.HitRate.Value, Is.EqualTo(repeat.HitRate.Value));
        }

        [Test]
        public void MissingRulesAndUnaffordableEnumerationAreRefused()
        {
            var symbols = new[] { new SymbolModel("A", SymbolRole.Regular) };
            var withoutPays = new MachineModel("No pays", 1, symbols, new[] { new[] { 0 } }, new[] { new[] { 0 } }, null);
            MachineModel royalVault = Model(MachinePresets.RoyalVault5x3());

            Assert.Throws<MathInputException>(() => PaylineAnalyzer.AnalyzeAll(withoutPays));
            Assert.Throws<MathInputException>(() => ScatterAnalyzer.Analyze(withoutPays));
            Assert.Throws<MathInputException>(() => FullOutcomeEnumerator.Run(royalVault, 1000000));
            Assert.Throws<MathInputException>(() => MonteCarloBaseGame.Run(royalVault, 1, 1));
            Assert.Throws<MathInputException>(() => new SeededRandomSource(1).Next(0));
        }

        [Test]
        public void TheRtpReportsLabelEveryFigure()
        {
            MachineModel royalVault = Model(MachinePresets.RoyalVault5x3());
            MachineModel classic = Model(MachinePresets.Classic3x3());

            string royalReport = BaseGameRtpReport.Write(royalVault, BaseGameRtp.Analyze(royalVault), MonteCarloBaseGame.Run(royalVault, 1000000, 20261217));
            string classicReport = BaseGameRtpReport.Write(classic, BaseGameRtp.Analyze(classic), FullOutcomeEnumerator.Run(classic, 100000));
            Debug.Log("SLOT MATH LAB RTP REPORT BEGIN\n" + royalReport + "\nSLOT MATH LAB RTP REPORT END");
            Debug.Log("SLOT MATH LAB CLASSIC RTP REPORT BEGIN\n" + classicReport + "\nSLOT MATH LAB CLASSIC RTP REPORT END");

            Assert.That(royalReport, Does.Contain("Exact enumerated"));
            Assert.That(royalReport, Does.Contain("Exact analytical"));
            Assert.That(royalReport, Does.Contain("Monte Carlo estimate"));
            Assert.That(royalReport, Does.Contain("Unmodelled mechanics"));
            Assert.That(royalReport, Does.Contain("does not verify"));
            Assert.That(classicReport, Does.Contain("Spin statistics (Exact enumerated"));
        }

        // What SlotKit's own win rules pay for these stops, in line bets (line bet 1, total bet = paylines)
        private static long GamePay(MachineDefinition definition, WinEvaluator game, int[] stops)
        {
            var outcome = new SpinOutcome((int[])stops.Clone(), SymbolGrid.FromStops(definition, stops), 1, definition.Paylines.Length);
            game.Evaluate(definition, outcome);
            long pay = outcome.LineAmount;
            if (outcome.Scatter != null)
            {
                pay += outcome.Scatter.Amount;
            }

            return pay;
        }
    }
}
