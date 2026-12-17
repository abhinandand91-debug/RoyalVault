using System;
using System.Collections.Generic;
using System.Diagnostics;
using NUnit.Framework;
using RoyalVault.Core;
using SlotKit;
using SlotMathLab;

namespace RoyalVault.Tests
{
    // Slot Math Lab dashboard: the display data must restate the analysis without changing it, the view model must run
    // work off the calling thread, and simulations must report progress and stop when cancelled
    public sealed class DashboardTests
    {
        private static TheorySettings FastSettings()
        {
            return new TheorySettings(20000000, new FeatureAnalysisSettings(100000000, 100000, 7));
        }

        private static MachineEntry Entry(MachineDefinition definition)
        {
            return new MachineEntry(definition.Name, new SlotKitMachineSource(definition), new SlotKitFeatureSource(definition));
        }

        private static MachineTheory Classic()
        {
            return MachineTheory.Build(Entry(MachinePresets.Classic3x3()), FastSettings());
        }

        private sealed class BrokenSource : IMachineMathSource, IFeatureRulesSource
        {
            public MachineModel Describe()
            {
                throw new MathInputException(new[] { "Reel 2 has an empty strip." });
            }

            public FeatureRules DescribeFeatures()
            {
                throw new MathInputException("unused");
            }
        }

        [Test]
        public void Cancelled_Simulation_Stops_With_OperationCanceled()
        {
            MachineModel machine = new SlotKitMachineSource(MachinePresets.Classic3x3()).Describe();
            var control = new SimulationControl(10000000);
            control.Cancel();
            Assert.Throws<OperationCanceledException>(() => MonteCarloBaseGame.Run(machine, 10000000, 3, control));
            Assert.That(control.Completed, Is.EqualTo(SimulationControl.ReportInterval));
        }

        [Test]
        public void Progress_Reaches_Total_And_Does_Not_Change_Results()
        {
            MachineModel machine = new SlotKitMachineSource(MachinePresets.Classic3x3()).Describe();
            var control = new SimulationControl(50000);
            BaseGameStatistics watched = MonteCarloBaseGame.Run(machine, 50000, 11, control);
            BaseGameStatistics plain = MonteCarloBaseGame.Run(machine, 50000, 11);
            Assert.That(control.Completed, Is.EqualTo(50000));
            Assert.That(control.Fraction, Is.EqualTo(1.0));
            Assert.That(watched.TotalRtp.Value, Is.EqualTo(plain.TotalRtp.Value));
            Assert.That(watched.HitRate.Value, Is.EqualTo(plain.HitRate.Value));
        }

        [Test]
        public void Cancelled_Feature_Simulation_Stops()
        {
            MachineDefinition definition = MachinePresets.RoyalVault5x3();
            MachineModel machine = new SlotKitMachineSource(definition).Describe();
            FeatureRules rules = new SlotKitFeatureSource(definition).DescribeFeatures();
            var control = new SimulationControl(5000000);
            control.Cancel();
            Assert.Throws<OperationCanceledException>(() => FeatureGameSimulator.Run(machine, rules, 0, 5000000, 3, control));
        }

        [Test]
        public void Invalid_Machine_Reports_Problems_Instead_Of_Throwing()
        {
            var source = new BrokenSource();
            MachineTheory theory = MachineTheory.Build(new MachineEntry("Broken", source, source), FastSettings());
            Assert.That(theory.Failed, Is.True);
            Assert.That(theory.Problems, Has.Member("Reel 2 has an empty strip."));
        }

        [Test]
        public void Overview_Shows_The_Machine_Configuration()
        {
            MachineDefinition definition = MachinePresets.RoyalVault5x3();
            MachineTheory theory = MachineTheory.Build(Entry(definition), FastSettings());
            Assert.That(theory.Failed, Is.False, string.Join(" ", theory.Problems));
            IReadOnlyList<ValueRow> rows = DashboardData.Overview(theory, null, 0);
            Assert.That(Value(rows, "Reels"), Is.EqualTo(definition.Reels.ToString()));
            Assert.That(Value(rows, "Rows"), Is.EqualTo(definition.Rows.ToString()));
            Assert.That(Value(rows, "Paylines"), Is.EqualTo(definition.Paylines.Length.ToString()));
            int positions = 0;
            foreach (int[] strip in definition.Strips)
            {
                positions += strip.Length;
            }

            Assert.That(Value(rows, "Total reel positions"), Is.EqualTo(DashboardData.Whole(positions)));
            Assert.That(Value(rows, "Base-game RTP"), Is.EqualTo(DashboardData.Percent(theory.Features.BaseGame.Total.Value)));
        }

        private static string Value(IReadOnlyList<ValueRow> rows, string label)
        {
            foreach (ValueRow row in rows)
            {
                if (row.Label == label)
                {
                    return row.Value;
                }
            }

            Assert.Fail("No row " + label);
            return null;
        }

        [Test]
        public void Paytable_Contributions_Add_Up_To_The_Line_Rtp()
        {
            MachineTheory theory = Classic();
            double sum = 0;
            foreach (PaytableRow row in DashboardData.Paytable(theory))
            {
                sum += row.Contribution;
            }

            double lineRtp = theory.Features.BaseGame.Lines.ExpectedPay.Value.ToDouble() / theory.Model.PaylineCount;
            Assert.That(sum, Is.EqualTo(lineRtp).Within(1e-12));
            PaytableRow first = DashboardData.Paytable(theory)[0];
            IReadOnlyList<int> configured = MachinePresets.Classic3x3().Symbols[0].Pays;
            for (int length = 0; length < configured.Count; length++)
            {
                Assert.That(first.PayFor(length), Is.EqualTo(configured[length]));
            }
        }

        [Test]
        public void Rtp_Rows_Add_Up_To_The_Total_Without_Double_Counting()
        {
            MachineTheory theory = MachineTheory.Build(Entry(MachinePresets.RoyalVault5x3()), FastSettings());
            for (int lineBet = 0; lineBet < theory.Rules.LineBets.Count; lineBet++)
            {
                IReadOnlyList<RtpRow> rows = DashboardData.Rtp(theory, lineBet);
                double parts = 0;
                RtpRow total = null;
                foreach (RtpRow row in rows)
                {
                    if (row.IsTotal)
                    {
                        total = row;
                    }
                    else if (row.Kind != ResultKind.Simulated && row.Kind != ResultKind.Estimated)
                    {
                        parts += row.Middle;
                    }
                    else
                    {
                        parts += ValueOf(theory, row.Name);
                    }
                }

                double expected = theory.Features.TotalWithoutJackpots.Value.ToDouble() + (theory.Features.Jackpots.TotalRtp(lineBet, false).ToDouble() + theory.Features.Jackpots.TotalRtp(lineBet, true).ToDouble()) / 2;
                Assert.That(total, Is.Not.Null);
                Assert.That(parts, Is.EqualTo(expected).Within(1e-9));
            }
        }

        private static double ValueOf(MachineTheory theory, string name)
        {
            foreach (RtpContribution contribution in theory.Features.Contributions)
            {
                if (contribution.Name == name)
                {
                    return contribution.Rtp.Value.ToDouble();
                }
            }

            Assert.Fail("No contribution " + name);
            return 0;
        }

        [Test]
        public void Window_And_Histogram_Restate_The_Model()
        {
            MachineTheory theory = Classic();
            for (int reel = 0; reel < theory.Model.Reels; reel++)
            {
                IReadOnlyList<string> window = DashboardData.Window(theory, reel, -1);
                int last = theory.Model.StripLength(reel) - 1;
                for (int row = 0; row < theory.Model.Rows; row++)
                {
                    Assert.That(window[row], Is.EqualTo(theory.Model.Symbols[theory.Model.SymbolAt(reel, last, row)].Id));
                }
            }

            Assert.That(theory.ExactVolatility, Is.Not.Null, "Classic is small enough to enumerate");
            double total = 0;
            foreach (ChartBar bar in DashboardData.Histogram(theory.ExactVolatility))
            {
                total += bar.Value;
            }

            Assert.That(total, Is.EqualTo(1.0).Within(1e-12));
            Assert.That(DashboardData.Histogram(theory.ExactVolatility)[0].Value, Is.EqualTo(1 - theory.ExactStatistics.HitRate.Value.ToDouble()).Within(1e-12));
        }

        [Test]
        public void ViewModel_Analyses_And_Simulates_Off_The_Calling_Thread()
        {
            var model = new DashboardViewModel(FastSettings());
            int changes = 0;
            model.Changed += () => changes++;
            model.SetMachines(new[] { Entry(MachinePresets.Classic3x3()) });
            model.SelectMachine(0);
            Assert.That(model.Status, Is.EqualTo(TheoryStatus.Loading));
            WaitUntilIdle(model);
            Assert.That(model.Status, Is.EqualTo(TheoryStatus.Ready));
            Assert.That(model.SetSimulationSpins(10), Is.Not.Null, "Too few spins is refused");
            Assert.That(model.SetSimulationSpins(20000), Is.Null);
            model.SetSimulationSeed(5);
            model.StartSimulation();
            Assert.That(model.Simulating, Is.True);
            WaitUntilIdle(model);
            SimulationRun run = model.Runs[0];
            Assert.That(run.Status, Is.EqualTo(SimulationStatus.Completed));
            Assert.That(run.CompletedSpins, Is.EqualTo(20000));
            Assert.That(run.Lower, Is.LessThanOrEqualTo(run.Rtp));
            Assert.That(run.Upper, Is.GreaterThanOrEqualTo(run.Rtp));
            Assert.That(model.LastRun, Is.SameAs(run));
            Assert.That(DashboardData.Runs(model.Theory, model.Runs)[0].Expected, Is.EqualTo(model.Theory.Features.BaseGame.Total.Value.ToDouble()));
            Assert.That(changes, Is.GreaterThan(0));
        }

        [Test]
        public void ViewModel_Cancel_Marks_The_Run_Cancelled()
        {
            var model = new DashboardViewModel(FastSettings());
            model.SetMachines(new[] { Entry(MachinePresets.RoyalVault5x3()) });
            model.SelectMachine(0);
            WaitUntilIdle(model);
            model.SetSimulationMode(SimulationMode.FullGame);
            model.SetSimulationSpins(DashboardViewModel.MaximumSpins);
            model.StartSimulation();
            model.CancelSimulation();
            WaitUntilIdle(model);
            Assert.That(model.Runs[0].Status, Is.EqualTo(SimulationStatus.Cancelled));
            Assert.That(model.Runs[0].CompletedSpins, Is.LessThan(DashboardViewModel.MaximumSpins));
            Assert.That(model.Simulating, Is.False);
        }

        private static void WaitUntilIdle(DashboardViewModel model)
        {
            Stopwatch clock = Stopwatch.StartNew();
            while (model.Poll())
            {
                if (clock.Elapsed.TotalSeconds > 300)
                {
                    Assert.Fail("The dashboard work did not finish in 5 minutes.");
                }

                System.Threading.Thread.Sleep(10);
            }
        }
    }
}
