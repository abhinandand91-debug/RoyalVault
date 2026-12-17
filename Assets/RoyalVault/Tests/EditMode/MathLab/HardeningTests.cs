using System;
using System.Collections.Generic;
using NUnit.Framework;
using RoyalVault.Core;
using SlotKit;
using SlotMathLab;

namespace RoyalVault.Tests
{
    // Slot Math Lab hardening: read-only results, input validation, exact arithmetic, sampling statistics and invariants
    public sealed class HardeningTests
    {
        private sealed class FixedLineEvaluator : ILineEvaluator
        {
            private readonly LineHit hit;

            public FixedLineEvaluator(LineHit hit)
            {
                this.hit = hit;
            }

            public string Description
            {
                get
                {
                    return "Test rule that always reports the same win.";
                }
            }

            public bool Evaluate(int[] symbols, out LineHit result)
            {
                result = hit;
                return true;
            }
        }

        private static readonly SymbolModel[] TwoSymbols =
        {
            new SymbolModel("A", SymbolRole.Regular),
            new SymbolModel("S", SymbolRole.Scatter),
        };

        private static readonly int[][] TwoReels = { new[] { 0, 1, 0 }, new[] { 1, 0, 0 } };

        private static MachineModel RoyalVault()
        {
            return new SlotKitMachineSource(MachinePresets.RoyalVault5x3()).Describe();
        }

        private static MachineModel Classic()
        {
            return new SlotKitMachineSource(MachinePresets.Classic3x3()).Describe();
        }

        private static PayRules ScatterPays(params ScatterAwardModel[] awards)
        {
            return new PayRules(new FixedLineEvaluator(new LineHit { Symbol = 0, Count = 1, Pay = 1 }), 1, awards);
        }

        private static MachineModel TwoReelMachine(PayRules pays)
        {
            return new MachineModel("Two reels", 1, TwoSymbols, TwoReels, new[] { new[] { 0, 0 } }, null, pays);
        }

        // A list a caller could cast back to a mutable collection would let them change a result
        private static void AssertReadOnly<T>(IReadOnlyList<T> list, string name)
        {
            Assert.That(list is List<T>, Is.False, $"{name} is a List");
            Assert.That(list is T[], Is.False, $"{name} is an array");
            var mutable = list as IList<T>;
            if (mutable != null)
            {
                Assert.That(mutable.IsReadOnly, Is.True, $"{name} accepts changes");
                Assert.Throws<NotSupportedException>(() => mutable.Add(default(T)), name);
            }
        }

        [Test]
        public void ExposedCollectionsCannotBeCastAndChanged()
        {
            MachineModel machine = RoyalVault();
            BaseGameRtpResult rtp = BaseGameRtp.Analyze(machine);
            ReelAnalysis reel = ReelAnalyzer.Analyze(machine, 0);
            var error = Assert.Throws<MathInputException>(() => SymbolSet.Of(machine, "nothing"));

            AssertReadOnly(machine.Symbols, "MachineModel.Symbols");
            AssertReadOnly(machine.UnmodelledRules, "MachineModel.UnmodelledRules");
            AssertReadOnly(machine.Pays.ScatterAwards, "PayRules.ScatterAwards");
            AssertReadOnly(rtp.Total.Provenance.Assumptions, "Provenance.Assumptions");
            AssertReadOnly(rtp.Scatter.Count.Outcomes, "DiscreteDistribution.Outcomes");
            AssertReadOnly(rtp.Scatter.Awards, "ScatterAnalysis.Awards");
            AssertReadOnly(rtp.Lines.Lines, "PaylineAnalysis.Lines");
            AssertReadOnly(rtp.Lines.Lines[0].Rows, "LineAnalysis.Rows");
            AssertReadOnly(rtp.Lines.Lines[0].Wins, "LineAnalysis.Wins");
            AssertReadOnly(rtp.Contributions, "BaseGameRtpResult.Contributions");
            AssertReadOnly(rtp.Unmodelled, "BaseGameRtpResult.Unmodelled");
            AssertReadOnly(rtp.Assumptions, "BaseGameRtpResult.Assumptions");
            AssertReadOnly(reel.Sequence, "ReelAnalysis.Sequence");
            AssertReadOnly(reel.Symbols, "ReelAnalysis.Symbols");
            AssertReadOnly(reel.Symbols[0].RowProbabilities, "ReelSymbolStats.RowProbabilities");
            AssertReadOnly(ReelAnalyzer.AnalyzeAll(machine), "ReelAnalyzer.AnalyzeAll");
            AssertReadOnly(MultiReelAnalyzer.RunsAnywhere(machine, SymbolSet.Of(machine, "wild")), "MultiReelAnalyzer.RunsAnywhere");
            AssertReadOnly(SymbolSet.Of(machine, "wild").Symbols, "SymbolSet.Symbols");
            AssertReadOnly(error.Problems, "MathInputException.Problems");
        }

        [Test]
        public void ModelsKeepTheirOwnCopiesOfWhatTheyWereGiven()
        {
            var symbols = new List<SymbolModel>(TwoSymbols);
            int[][] strips = { new[] { 0, 1, 0 }, new[] { 1, 0, 0 } };
            var unmodelled = new List<string> { "Something" };
            var machine = new MachineModel("Copies", 1, symbols, strips, new[] { new[] { 0, 0 } }, unmodelled);

            symbols.Clear();
            strips[0][0] = 1;
            unmodelled.Add("Another");

            Assert.That(machine.Symbols.Count, Is.EqualTo(2));
            Assert.That(machine.SymbolOnStrip(0, 0), Is.EqualTo(0));
            Assert.That(machine.UnmodelledRules.Count, Is.EqualTo(1));
        }

        [Test]
        public void InvalidSymbolsAndMachinesAreRejectedWithTheirProblems()
        {
            var nullSymbol = new SymbolModel[] { new SymbolModel("A", SymbolRole.Regular), null };
            var duplicate = new[] { new SymbolModel("A", SymbolRole.Regular), new SymbolModel("A", SymbolRole.Wild) };

            Assert.Throws<MathInputException>(() => new SymbolModel(" ", SymbolRole.Regular));
            Assert.Throws<MathInputException>(() => new SymbolModel("X", (SymbolRole)99));
            StringAssert.Contains("missing", Assert.Throws<MathInputException>(() => new MachineModel("Null", 1, nullSymbol, TwoReels, null, null)).Message);
            StringAssert.Contains("used twice", Assert.Throws<MathInputException>(() => new MachineModel("Twice", 1, duplicate, TwoReels, null, null)).Message);
            StringAssert.Contains("needs a name", Assert.Throws<MathInputException>(() => new MachineModel(" ", 1, TwoSymbols, TwoReels, null, null)).Message);
            Assert.Throws<MathInputException>(() => new MachineModel("No reels", 1, TwoSymbols, new int[0][], null, null));
            Assert.Throws<MathInputException>(() => new MachineModel("Bad symbol", 1, TwoSymbols, new[] { new[] { 0, 5 } }, null, null));
            Assert.Throws<MathInputException>(() => new MachineModel("Zero rows", 0, TwoSymbols, TwoReels, null, null));
        }

        [Test]
        public void InvalidReelAndPaylineReferencesAreRejected()
        {
            MachineModel machine = TwoReelMachine(null);

            Assert.Throws<MathInputException>(() => machine.StripLength(2));
            Assert.Throws<MathInputException>(() => machine.SymbolOnStrip(-1, 0));
            Assert.Throws<MathInputException>(() => machine.SymbolAt(0, 3, 0));
            Assert.Throws<MathInputException>(() => machine.SymbolAt(0, 0, 1));
            Assert.Throws<MathInputException>(() => machine.PaylineRow(1, 0));
            Assert.Throws<MathInputException>(() => machine.PaylineRow(0, 2));
            Assert.Throws<MathInputException>(() => StopEnumerator.ForEach(machine, new[] { 0, 4 }, 100, IgnoreStops));
        }

        [Test]
        public void InvalidPayRulesAreRejectedWithTheirProblems()
        {
            var evaluator = new FixedLineEvaluator(new LineHit { Symbol = 0, Count = 1, Pay = 1 });

            Assert.Throws<MathInputException>(() => new ScatterAwardModel(0, 1, 0));
            Assert.Throws<MathInputException>(() => new ScatterAwardModel(2, -1, 0));
            Assert.Throws<MathInputException>(() => new ScatterAwardModel(2, 1, -5));
            Assert.Throws<MathInputException>(() => new PayRules(null, -1, null));
            StringAssert.Contains("both need", Assert.Throws<MathInputException>(() => ScatterPays(new ScatterAwardModel(2, 1, 0), new ScatterAwardModel(2, 3, 0))).Message);
            StringAssert.Contains("missing", Assert.Throws<MathInputException>(() => ScatterPays(new ScatterAwardModel[] { null })).Message);
            StringAssert.Contains("not on the machine", Assert.Throws<MathInputException>(() => TwoReelMachine(new PayRules(evaluator, -2, null))).Message);
            StringAssert.Contains("not on the machine", Assert.Throws<MathInputException>(() => TwoReelMachine(new PayRules(evaluator, 2, null))).Message);
            StringAssert.Contains("its role is Regular", Assert.Throws<MathInputException>(() => TwoReelMachine(new PayRules(evaluator, 0, null))).Message);
            StringAssert.Contains("no scatter symbol", Assert.Throws<MathInputException>(() => TwoReelMachine(new PayRules(evaluator, -1, new[] { new ScatterAwardModel(2, 1, 0) }))).Message);
            StringAssert.Contains("more than the 2 cells", Assert.Throws<MathInputException>(() => TwoReelMachine(ScatterPays(new ScatterAwardModel(3, 1, 0)))).Message);
        }

        [Test]
        public void TheAdapterRejectsNegativePaysAndUnknownKinds()
        {
            MachineDefinition negative = MachinePresets.Classic3x3();
            negative.Symbols[0] = new SymbolDefinition(negative.Symbols[0].Id, SymbolKind.Regular, new[] { 0, 0, 0, -5 });
            MachineDefinition unknownKind = MachinePresets.Classic3x3();
            unknownKind.Symbols[0] = new SymbolDefinition(unknownKind.Symbols[0].Id, (SymbolKind)42, new[] { 0, 0, 0, 5 });

            StringAssert.Contains("cannot be negative", Assert.Throws<MathInputException>(() => new SlotKitMachineSource(negative).Describe()).Message);
            StringAssert.Contains("no Slot Math Lab role", Assert.Throws<MathInputException>(() => new SlotKitMachineSource(unknownKind).Describe()).Message);
        }

        [Test]
        public void ALineRuleReportingAnImpossibleWinIsRejected()
        {
            var negativePay = new PayRules(new FixedLineEvaluator(new LineHit { Symbol = 0, Count = 1, Pay = -3 }), -1, null);
            var unknownSymbol = new PayRules(new FixedLineEvaluator(new LineHit { Symbol = 9, Count = 1, Pay = 3 }), -1, null);
            var tooLong = new PayRules(new FixedLineEvaluator(new LineHit { Symbol = 0, Count = 3, Pay = 3 }), -1, null);

            Assert.Throws<MathInputException>(() => PaylineAnalyzer.AnalyzeAll(TwoReelMachine(negativePay)));
            Assert.Throws<MathInputException>(() => PaylineAnalyzer.AnalyzeAll(TwoReelMachine(unknownSymbol)));
            Assert.Throws<MathInputException>(() => PaylineAnalyzer.AnalyzeAll(TwoReelMachine(tooLong)));
            Assert.Throws<MathInputException>(() => new BaseGameSpin(TwoReelMachine(negativePay)).Evaluate(new[] { 0, 0 }));
        }

        [Test]
        public void InvalidDistributionsAreRejected()
        {
            var origin = new Provenance("test", "test", "test", "exact", ResultKind.Exact);
            var missingProbability = new List<Outcome> { new Outcome(1, new Rational(1, 2)), new Outcome(2, new Rational(1, 3)) };

            Assert.Throws<MathInputException>(() => DiscreteDistribution.Create(null, origin));
            StringAssert.Contains("5/6", Assert.Throws<MathInputException>(() => DiscreteDistribution.Create(missingProbability, origin)).Message);
            Assert.Throws<MathInputException>(() => DiscreteDistribution.FromCounts(null, origin));
            Assert.Throws<MathInputException>(() => DiscreteDistribution.Certain(1, origin).Convolve(null, "nothing"));
        }

        [Test]
        public void SampleStatisticsAreExactAndStable()
        {
            var moments = new SampleMoments("textbook sample", ResultKind.Estimated);
            foreach (long value in new long[] { 2, 4, 4, 4, 5, 5, 7, 9 })
            {
                moments.Add(value);
            }

            // values near 10^12 differing by 0, 1, 2: subtracting squares in doubles would lose the variance entirely
            var offset = new SampleMoments("offset sample", ResultKind.Estimated);
            foreach (long value in new long[] { 1000000000000L, 1000000000001L, 1000000000002L })
            {
                offset.Add(value);
            }

            Assert.That(moments.PopulationVariance().Value, Is.EqualTo(new Rational(4, 1)));
            Assert.That(moments.SampleVariance().Value, Is.EqualTo(new Rational(32, 7)));
            Assert.That(moments.StandardDeviation(false).Value, Is.EqualTo(2.0).Within(1e-15));
            Assert.That(moments.StandardDeviation(true).Value, Is.EqualTo(Math.Sqrt(32.0 / 7.0)).Within(1e-15));
            Assert.That(moments.StandardErrorOfMean().Value, Is.EqualTo(Math.Sqrt(4.0 / 7.0)).Within(1e-15));
            Assert.That(moments.StandardErrorOfMean().Kind, Is.EqualTo(ResultKind.Estimated));
            Assert.That(offset.PopulationVariance().Value, Is.EqualTo(new Rational(2, 3)));
            Assert.That(offset.SampleVariance().Value, Is.EqualTo(Rational.One));
        }

        [Test]
        public void ConfidenceIntervalsMatchTheirFormulas()
        {
            ConfidenceInterval normal = ConfidenceInterval.NormalMean(0.9, 0.01, 1000, null);
            ConfidenceInterval half = ConfidenceInterval.WilsonProportion(5, 10);
            ConfidenceInterval none = ConfidenceInterval.WilsonProportion(0, 10);

            Assert.That(normal.Lower, Is.EqualTo(0.9 - 0.01959963984540054).Within(1e-15));
            Assert.That(normal.Upper, Is.EqualTo(0.9 + 0.01959963984540054).Within(1e-15));
            // published Wilson 95% intervals: 5 of 10 gives 0.2366 to 0.7634, 0 of 10 gives 0 to 0.2775
            Assert.That(half.Lower, Is.EqualTo(0.2366).Within(1e-4));
            Assert.That(half.Upper, Is.EqualTo(0.7634).Within(1e-4));
            Assert.That(none.Lower, Is.EqualTo(0.0).Within(1e-12));
            Assert.That(none.Upper, Is.EqualTo(0.2775).Within(1e-4));
            Assert.That(none.Warnings.Count, Is.EqualTo(1), "too few events to trust the coverage");
            Assert.Throws<MathInputException>(() => ConfidenceInterval.WilsonProportion(11, 10));
            Assert.Throws<MathInputException>(() => ConfidenceInterval.NormalMean(1, -1, 10, null));
        }

        [Test]
        public void SeededSamplingIsReproducibleAndItsIntervalsHoldTheExactValues()
        {
            var first = new SeededRandomSource(42);
            var second = new SeededRandomSource(42);
            var other = new SeededRandomSource(43);
            bool differs = false;
            for (int draw = 0; draw < 1000; draw++)
            {
                int value = first.Next(47);
                Assert.That(value, Is.EqualTo(second.Next(47)));
                Assert.That(value, Is.InRange(0, 46));
                differs |= value != other.Next(47);
            }

            MachineModel classic = Classic();
            BaseGameStatistics exact = FullOutcomeEnumerator.Run(classic, 100000);
            BaseGameStatistics sampled = MonteCarloBaseGame.Run(classic, 100000, 20261217);

            Assert.That(differs, Is.True, "different seeds give different draws");
            Assert.That(exact.TotalRtp.Value.ToDouble(), Is.InRange(sampled.RtpInterval.Lower, sampled.RtpInterval.Upper));
            Assert.That(exact.HitRate.Value.ToDouble(), Is.InRange(sampled.HitRateInterval.Lower, sampled.HitRateInterval.Upper));
            Assert.That(sampled.RtpInterval.Warnings, Has.Some.Contains("rarer than"));
            Assert.That(sampled.TotalRtp.Kind, Is.EqualTo(ResultKind.Simulated));
            Assert.That(exact.RtpInterval, Is.Null, "an exact figure has no sampling interval");
        }

        [Test]
        public void EveryDistributionSumsToExactlyOne()
        {
            foreach (MachineModel machine in new[] { RoyalVault(), Classic() })
            {
                foreach (ReelAnalysis reel in ReelAnalyzer.AnalyzeAll(machine))
                {
                    Rational symbols = Rational.Zero;
                    foreach (ReelSymbolStats stats in reel.Symbols)
                    {
                        symbols += stats.Probability.Value;
                        AssertSumsToOne(stats.CountInWindow, $"{machine.Name} reel {reel.ReelIndex + 1} {stats.Symbol}");
                    }

                    Assert.That(symbols, Is.EqualTo(Rational.One), $"{machine.Name} reel {reel.ReelIndex + 1} symbols");
                }

                for (int symbol = 0; symbol < machine.Symbols.Count; symbol++)
                {
                    AssertSumsToOne(MultiReelAnalyzer.CountAnywhere(machine, SymbolSet.Single(machine, symbol)), $"{machine.Name} symbol {symbol} count");
                }

                ScatterAnalysis scatter = ScatterAnalyzer.Analyze(machine);
                Rational awards = Rational.Zero;
                foreach (ScatterAwardOdds odds in scatter.Awards)
                {
                    awards += odds.Probability.Value;
                }

                Assert.That(awards, Is.EqualTo(scatter.TriggerProbability.Value));
                Assert.That(awards, Is.EqualTo(scatter.Count.ProbabilityWhere(count => count >= machine.Pays.ScatterAwards[0].Count)));
            }

            AssertSumsToOne(FullOutcomeEnumerator.Run(Classic(), 100000).PayDistribution, "Classic spin pay");
        }

        [Test]
        public void LineWinsAreConsistentAndNeverNegative()
        {
            foreach (MachineModel machine in new[] { RoyalVault(), Classic() })
            {
                BaseGameRtpResult rtp = BaseGameRtp.Analyze(machine);
                foreach (LineAnalysis line in rtp.Lines.Lines)
                {
                    Rational wins = Rational.Zero;
                    Rational expected = Rational.Zero;
                    foreach (WinningCombination win in line.Wins)
                    {
                        Assert.That(win.Pay, Is.GreaterThan(0));
                        Assert.That(win.ExpectedPay.Value >= Rational.Zero, Is.True);
                        wins += win.Probability.Value;
                        expected += win.ExpectedPay.Value;
                    }

                    Assert.That(wins, Is.EqualTo(line.HitProbability.Value), "the wins of one line exclude each other");
                    Assert.That(line.HitProbability.Value <= Rational.One, Is.True);
                    Assert.That(expected, Is.EqualTo(line.ExpectedPay.Value));
                }

                foreach (RtpContribution contribution in rtp.Contributions)
                {
                    Assert.That(contribution.Rtp.Value >= Rational.Zero, Is.True, contribution.Name);
                }
            }
        }

        [Test]
        public void CorrelatedPaylinesStillMatchFullEnumeration()
        {
            // two rows, two paylines on the same reels: their wins move together, yet expectations add exactly
            var definition = new MachineDefinition
            {
                Name = "Two-row fixture",
                Reels = 3,
                Rows = 2,
                Symbols = new[]
                {
                    new SymbolDefinition("A", SymbolKind.Regular, new[] { 0, 0, 1, 4 }),
                    new SymbolDefinition("B", SymbolKind.Regular, new[] { 0, 0, 0, 7 }),
                    new SymbolDefinition("W", SymbolKind.Wild, new[] { 0, 0, 0, 20 }),
                    new SymbolDefinition("S", SymbolKind.Scatter),
                },
                Strips = new[] { new[] { 0, 2, 1, 3 }, new[] { 0, 1, 2 }, new[] { 1, 0, 3, 0, 2 } },
                Paylines = new[] { new[] { 0, 0, 0 }, new[] { 1, 1, 1 }, new[] { 0, 1, 0 } },
                ScatterAwards = new[] { new ScatterAward(2, 2, 3), new ScatterAward(3, 9, 5) },
            };
            MachineModel machine = new SlotKitMachineSource(definition).Describe();

            BaseGameRtpResult rtp = BaseGameRtp.Analyze(machine);
            BaseGameStatistics enumerated = FullOutcomeEnumerator.Run(machine, 1000);

            Assert.That(enumerated.LineRtp.Value, Is.EqualTo(rtp.Contributions[0].Rtp.Value));
            Assert.That(enumerated.ScatterRtp.Value, Is.EqualTo(rtp.Scatter.ExpectedPay.Value));
            Assert.That(enumerated.TotalRtp.Value, Is.EqualTo(rtp.Total.Value));
        }

        [Test]
        public void StopEnumerationVisitsEveryCombinationExactlyOnce()
        {
            foreach (MachineModel machine in new[] { TwoReelMachine(null), Classic() })
            {
                int[] reels = FullReelList(machine);
                var seen = new HashSet<string>();
                long visits = 0;
                StopEnumerator.ForEach(machine, reels, 100000, stops =>
                {
                    visits++;
                    for (int reel = 0; reel < stops.Length; reel++)
                    {
                        Assert.That(stops[reel], Is.InRange(0, machine.StripLength(reel) - 1));
                    }

                    seen.Add(string.Join(",", stops));
                });

                Assert.That(visits, Is.EqualTo((long)StopEnumerator.CombinationCount(machine, reels)), "no combination missing or repeated");
                Assert.That(seen.Count, Is.EqualTo(visits), "no duplicates");
            }
        }

        private static void IgnoreStops(int[] stops)
        {
        }

        private static int[] FullReelList(MachineModel machine)
        {
            var reels = new int[machine.Reels];
            for (int reel = 0; reel < reels.Length; reel++)
            {
                reels[reel] = reel;
            }

            return reels;
        }

        private static void AssertSumsToOne(DiscreteDistribution distribution, string name)
        {
            Rational total = Rational.Zero;
            foreach (Outcome outcome in distribution.Outcomes)
            {
                total += outcome.Probability;
            }

            Assert.That(total, Is.EqualTo(Rational.One), name);
        }
    }
}
