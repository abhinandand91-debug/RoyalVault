using System.Collections.Generic;
using NUnit.Framework;
using RoyalVault.Core;
using SlotKit;
using SlotMathLab;
using UnityEngine;

namespace RoyalVault.Tests
{
    // Slot Math Lab reel analysis: hand-worked fixtures, exhaustive enumeration, and Royal Vault's real strips
    public sealed class ReelAnalyzerTests
    {
        private const int SymbolA = 0;
        private const int Seal = 4;

        // reel 1 holds two adjacent A's, reel 2 wraps an A round its end, reel 3 is exactly one window long
        private static readonly int[][] FixtureStrips =
        {
            new[] { 0, 0, 1, 2 },
            new[] { 1, 0, 3, 2, 0 },
            new[] { 2, 4, 0 },
        };

        private static readonly int[][] FixtureLines =
        {
            new[] { 1, 1, 1 },
            new[] { 0, 0, 0 },
            new[] { 0, 1, 2 },
        };

        private static MachineModel Fixture()
        {
            var symbols = new[]
            {
                new SymbolModel("A", SymbolRole.Regular),
                new SymbolModel("B", SymbolRole.Regular),
                new SymbolModel("C", SymbolRole.Regular),
                new SymbolModel("W", SymbolRole.Wild),
                new SymbolModel("S", SymbolRole.Scatter),
            };
            return new MachineModel("Fixture", 3, symbols, FixtureStrips, FixtureLines, null);
        }

        private static List<SymbolSet> EverySymbolAndOneWildSet(MachineModel machine, string symbol, string wild)
        {
            var sets = new List<SymbolSet>();
            for (int index = 0; index < machine.Symbols.Count; index++)
            {
                sets.Add(SymbolSet.Single(machine, index));
            }

            sets.Add(SymbolSet.Of(machine, symbol, wild));
            return sets;
        }

        [Test]
        public void AReelsProbabilitiesMatchTheWorkedFixture()
        {
            ReelAnalysis first = ReelAnalyzer.Analyze(Fixture(), 0);
            ReelSymbolStats symbolA = first.For(SymbolA);

            Assert.That(first.Length, Is.EqualTo(4));
            Assert.That(first.Sequence, Is.EqualTo(new[] { 0, 0, 1, 2 }));
            Assert.That(first.Symbols.Count, Is.EqualTo(3));
            Assert.That(symbolA.Occurrences, Is.EqualTo(2));
            Assert.That(symbolA.Probability.Value, Is.EqualTo(new Rational(1, 2)));
            foreach (MathResult<Rational> row in symbolA.RowProbabilities)
            {
                Assert.That(row.Value, Is.EqualTo(new Rational(1, 2)));
            }

            // windows AAB, ABC, BCA, CAA all hold an A; independent rows would claim 7/8
            Assert.That(symbolA.AnyVisible.Value, Is.EqualTo(Rational.One));
            Assert.That(symbolA.IndependentRowsComparison.Value, Is.EqualTo(new Rational(7, 8)));
            Assert.That(symbolA.IndependentRowsComparison.Kind, Is.EqualTo(ResultKind.Analytical));
            Assert.That(symbolA.CountInWindow.ProbabilityOf(1), Is.EqualTo(new Rational(1, 2)));
            Assert.That(symbolA.CountInWindow.ProbabilityOf(2), Is.EqualTo(new Rational(1, 2)));
            Assert.That(symbolA.AnyVisible.Kind, Is.EqualTo(ResultKind.Exact));
        }

        [Test]
        public void WindowsWrapRoundTheEndOfTheStrip()
        {
            MachineModel machine = Fixture();

            // reel 2 stopped at its last position shows A, then B and A from the start of the strip
            Assert.That(machine.SymbolAt(1, 4, 0), Is.EqualTo(0));
            Assert.That(machine.SymbolAt(1, 4, 1), Is.EqualTo(1));
            Assert.That(machine.SymbolAt(1, 4, 2), Is.EqualTo(0));
            // a strip exactly one window long always shows every symbol
            Assert.That(ReelAnalyzer.Analyze(machine, 2).For(Seal).AnyVisible.Value, Is.EqualTo(Rational.One));
        }

        [Test]
        public void TheFixtureMatchesEveryStopCombination()
        {
            MachineModel machine = Fixture();

            ReelBruteForce.AssertMatches(machine, FixtureStrips, 3, FixtureLines, EverySymbolAndOneWildSet(machine, "A", "W"));
        }

        [Test]
        public void RunsAndMatchesOnTheFixtureLine()
        {
            MachineModel machine = Fixture();
            SymbolSet aOrWild = SymbolSet.Of(machine, "A", "W");

            // middle row: reel 1 1/2, reel 2 3/5 (positions 1, 2, 4 read A, W, A one row down), reel 3 1/3
            IReadOnlyList<RunProbability> runs = MultiReelAnalyzer.RunsOnLine(machine, aOrWild, FixtureLines[0]);

            Assert.That(runs[0].Exactly.Value, Is.EqualTo(new Rational(1, 2) * new Rational(2, 5)));
            Assert.That(runs[1].Exactly.Value, Is.EqualTo(new Rational(1, 2) * new Rational(3, 5) * new Rational(2, 3)));
            Assert.That(runs[2].Exactly.Value, Is.EqualTo(new Rational(1, 10)));
            Assert.That(runs[2].TotalCombinations, Is.EqualTo(new System.Numerics.BigInteger(60)));
            Assert.That(runs[2].Exactly.Provenance.Assumptions, Does.Contain("Each reel's stop is drawn independently of the others."));
        }

        [Test]
        public void EnumerationVisitsEveryCombinationAndRefusesTooLargeASpace()
        {
            MachineModel machine = Fixture();
            int visits = 0;

            StopEnumerator.ForEach(machine, new[] { 0, 1, 2 }, 1000, stops => visits++);

            Assert.That(visits, Is.EqualTo(60));
            Assert.That(StopEnumerator.CombinationCount(machine, new[] { 0, 1, 2 }), Is.EqualTo(new System.Numerics.BigInteger(60)));
            Assert.Throws<MathInputException>(() => StopEnumerator.ForEach(machine, new[] { 0, 1, 2 }, 59, stops => visits++));
        }

        [Test]
        public void BrokenMachinesAndUnknownSymbolsAreRejected()
        {
            var symbols = new[] { new SymbolModel("A", SymbolRole.Regular) };
            var tooShort = new[] { new[] { 0, 0 } };
            var unknown = new[] { new[] { 0, 0, 7 } };
            var badLine = new[] { new[] { 5 } };

            Assert.Throws<MathInputException>(() => new MachineModel("short", 3, symbols, tooShort, null, null));
            Assert.Throws<MathInputException>(() => new MachineModel("unknown", 3, symbols, unknown, null, null));
            Assert.Throws<MathInputException>(() => new MachineModel("bad line", 3, symbols, new[] { new[] { 0, 0, 0 } }, badLine, null));
            Assert.Throws<MathInputException>(() => SymbolSet.Of(Fixture(), "ruby"));
            Assert.Throws<MathInputException>(() => MultiReelAnalyzer.OnRow(Fixture(), SymbolSet.Single(Fixture(), SymbolA), 0, 3));
            Assert.Throws<MathInputException>(() => ReelAnalyzer.Analyze(Fixture(), 3));
        }

        [Test]
        public void TheAdapterCopiesRoyalVaultAndNamesWhatItLeavesOut()
        {
            MachineDefinition definition = MachinePresets.RoyalVault5x3();
            int[][] before = Copy(definition.Strips);

            MachineModel machine = new SlotKitMachineSource(definition).Describe();
            ReelReport.Write(machine);

            Assert.That(definition.Strips, Is.EqualTo(before), "the analysis must not change the game's strips");
            Assert.That(machine.Reels, Is.EqualTo(5));
            Assert.That(machine.Rows, Is.EqualTo(3));
            Assert.That(machine.PaylineCount, Is.EqualTo(20));
            Assert.That(new[] { machine.StripLength(0), machine.StripLength(1), machine.StripLength(2), machine.StripLength(3), machine.StripLength(4) }, Is.EqualTo(new[] { 47, 49, 49, 49, 47 }));
            Assert.That(machine.Symbols[machine.SymbolIndex("wild")].Role, Is.EqualTo(SymbolRole.Wild));
            Assert.That(machine.Symbols[machine.SymbolIndex("vault_seal")].Role, Is.EqualTo(SymbolRole.Scatter));
            Assert.That(machine.Symbols[machine.SymbolIndex("crown")].Role, Is.EqualTo(SymbolRole.Jackpot));
            Assert.That(machine.UnmodelledRules, Has.Some.Contains("Treasury"));
            Assert.That(machine.UnmodelledRules, Has.Some.Contains("Random wilds"));
        }

        [Test]
        public void RoyalVaultReelFiguresMatchTheAudit()
        {
            MachineModel machine = new SlotKitMachineSource(MachinePresets.RoyalVault5x3()).Describe();
            int seal = machine.SymbolIndex("vault_seal");
            ReelAnalysis first = ReelAnalyzer.Analyze(machine, 0);

            // one seal per strip: it shows in three of the 47 windows
            Assert.That(first.For(seal).Probability.Value, Is.EqualTo(new Rational(1, 47)));
            Assert.That(first.For(seal).AnyVisible.Value, Is.EqualTo(new Rational(3, 47)));
            Assert.That(first.For(machine.SymbolIndex("wild")), Is.Null, "reel 1 carries no wild");

            DiscreteDistribution seals = MultiReelAnalyzer.CountAnywhere(machine, SymbolSet.Single(machine, seal));
            // 3^5 = 243 windows of 47 x 49 x 49 x 49 x 47 combinations hold five seals
            Assert.That(seals.ProbabilityOf(5), Is.EqualTo(new Rational(243, 259886641)));
            Assert.That(seals.ProbabilityOf(3).ToDouble(), Is.EqualTo(2.122e-3).Within(5e-7));

            foreach (ReelAnalysis reel in ReelAnalyzer.AnalyzeAll(machine))
            {
                foreach (ReelSymbolStats stats in reel.Symbols)
                {
                    Assert.That(stats.AnyVisible.Value <= stats.Probability.Value * 3, Is.True, "a window cannot show a symbol more often than three single rows");
                    Assert.That(stats.RowProbabilities[0].Value, Is.EqualTo(stats.Probability.Value));
                    Assert.That(stats.RowProbabilities[2].Value, Is.EqualTo(stats.Probability.Value));
                }
            }
        }

        [Test]
        public void RoyalVaultClassicMatchesEveryStopCombination()
        {
            MachineDefinition definition = MachinePresets.Classic3x3();
            MachineModel machine = new SlotKitMachineSource(definition).Describe();

            ReelBruteForce.AssertMatches(machine, definition.Strips, 3, definition.Paylines, EverySymbolAndOneWildSet(machine, "ruby", "wild"));
        }

        [Test]
        public void RoyalVaultsFirstThreeReelsMatchEveryStopCombination()
        {
            MachineDefinition definition = MachinePresets.RoyalVault5x3();
            int[][] strips = { definition.Strips[0], definition.Strips[1], definition.Strips[2] };
            int[][] lines = FirstThreeReels(definition.Paylines);
            MachineModel source = new SlotKitMachineSource(definition).Describe();
            var machine = new MachineModel("Royal Vault reels 1-3", 3, source.Symbols, strips, lines, null);

            ReelBruteForce.AssertMatches(machine, strips, 3, lines, EverySymbolAndOneWildSet(machine, "vault_key", "wild"));
        }

        [Test]
        public void TheReelReportExplainsAndTabulatesRoyalVault()
        {
            MachineModel machine = new SlotKitMachineSource(MachinePresets.RoyalVault5x3()).Describe();

            string report = ReelReport.Write(machine);
            Debug.Log("SLOT MATH LAB REEL REPORT BEGIN\n" + report + "\nSLOT MATH LAB REEL REPORT END");
            Debug.Log("SLOT MATH LAB CLASSIC REPORT BEGIN\n" + ReelReport.Write(new SlotKitMachineSource(MachinePresets.Classic3x3()).Describe()) + "\nSLOT MATH LAB CLASSIC REPORT END");

            Assert.That(report, Does.Contain("## Reel 5: 47 stops"));
            Assert.That(report, Does.Contain("1 - (1 - p)^rows"));
            Assert.That(report, Does.Contain("vault_seal (Scatter) anywhere in the window"));
            Assert.That(report, Does.Contain("Not covered by this report"));
        }

        private static int[][] Copy(int[][] rows)
        {
            var copy = new int[rows.Length][];
            for (int rowIndex = 0; rowIndex < rows.Length; rowIndex++)
            {
                copy[rowIndex] = (int[])rows[rowIndex].Clone();
            }

            return copy;
        }

        // Each distinct path of the paylines over the first three reels
        private static int[][] FirstThreeReels(int[][] paylines)
        {
            var distinct = new List<int[]>();
            foreach (int[] payline in paylines)
            {
                int[] start = { payline[0], payline[1], payline[2] };
                bool seen = false;
                foreach (int[] kept in distinct)
                {
                    seen |= kept[0] == start[0] && kept[1] == start[1] && kept[2] == start[2];
                }

                if (!seen)
                {
                    distinct.Add(start);
                }
            }

            return distinct.ToArray();
        }
    }
}
