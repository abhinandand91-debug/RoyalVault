using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace SlotMathLab
{
    public enum DashboardSection
    {
        Overview,
        MachineInspector,
        ReelAnalyzer,
        PaytableAnalyzer,
        TheoreticalRtp,
        Simulation,
        Volatility,
        BonusFeatures,
        JackpotAnalysis,
        Reports,
    }

    public enum TheoryStatus
    {
        None,
        Loading,
        Ready,
        Failed,
    }

    // The dashboard's state and commands, independent of any UI toolkit. Long work runs on worker threads; the view
    // calls Poll from its own update loop, which applies finished work and raises Changed on the view's thread.
    public sealed class DashboardViewModel
    {
        public const long MinimumSpins = 100;
        public const long MaximumSpins = 1000000000;

        private readonly List<MachineEntry> machines = new List<MachineEntry>();
        private readonly List<SimulationRun> runs = new List<SimulationRun>();
        private readonly TheorySettings settings;
        private Task<MachineTheory> theoryTask;
        private SimulationJob job;
        private int nextRunNumber = 1;

        public DashboardViewModel(TheorySettings settings)
        {
            this.settings = settings ?? TheorySettings.Default();
            SimulationSpins = 1000000;
            SimulationSeed = 1;
        }

        // Raised on the view's thread whenever anything shown may have changed
        public event Action Changed;

        public IReadOnlyList<MachineEntry> Machines
        {
            get
            {
                return machines;
            }
        }

        public int SelectedMachine { get; private set; } = -1;
        public DashboardSection Section { get; private set; }
        public int LineBetIndex { get; private set; }
        public TheoryStatus Status { get; private set; }
        public MachineTheory Theory { get; private set; }
        public long SimulationSpins { get; private set; }
        public ulong SimulationSeed { get; private set; }
        public SimulationMode SimulationMode { get; private set; }
        public string Message { get; private set; }

        public IReadOnlyList<SimulationRun> Runs
        {
            get
            {
                return runs;
            }
        }

        public SimulationRun ActiveRun
        {
            get
            {
                return job != null ? job.Run : null;
            }
        }

        public double SimulationProgress
        {
            get
            {
                return job != null ? job.Progress : 0;
            }
        }

        public bool Simulating
        {
            get
            {
                return job != null;
            }
        }

        // The newest finished run for the selected machine, or null
        public SimulationRun LastRun
        {
            get
            {
                for (int index = runs.Count - 1; index >= 0; index--)
                {
                    bool finished = runs[index].Status == SimulationStatus.Completed || runs[index].Status == SimulationStatus.Restored;
                    if (finished && runs[index].Machine == SelectedName)
                    {
                        return runs[index];
                    }
                }

                return null;
            }
        }

        public string SelectedName
        {
            get
            {
                return SelectedMachine >= 0 ? machines[SelectedMachine].Name : null;
            }
        }

        public void SetMachines(IEnumerable<MachineEntry> entries)
        {
            machines.Clear();
            machines.AddRange(entries);
            SelectedMachine = -1;
            Theory = null;
            Status = TheoryStatus.None;
            Raise();
        }

        public void SelectMachine(int index)
        {
            if (index < 0 || index >= machines.Count)
            {
                return;
            }

            SelectedMachine = index;
            LineBetIndex = 0;
            Theory = null;
            Status = TheoryStatus.Loading;
            MachineEntry entry = machines[index];
            TheorySettings theorySettings = settings;
            theoryTask = Task.Run(() => MachineTheory.Build(entry, theorySettings));
            Raise();
        }

        public void SelectSection(DashboardSection section)
        {
            Section = section;
            Raise();
        }

        public void SelectLineBet(int index)
        {
            if (Theory == null || Theory.Failed || index < 0 || index >= Theory.Rules.LineBets.Count)
            {
                return;
            }

            LineBetIndex = index;
            Raise();
        }

        // Returns the problem with the value, or null when it was accepted
        public string SetSimulationSpins(long spins)
        {
            if (spins < MinimumSpins || spins > MaximumSpins)
            {
                return $"Spins must be between {MinimumSpins} and {MaximumSpins}.";
            }

            SimulationSpins = spins;
            Raise();
            return null;
        }

        public void SetSimulationSeed(ulong seed)
        {
            SimulationSeed = seed;
            Raise();
        }

        public void SetSimulationMode(SimulationMode mode)
        {
            SimulationMode = mode;
            Raise();
        }

        public bool CanStartSimulation
        {
            get
            {
                return job == null && Status == TheoryStatus.Ready;
            }
        }

        public void StartSimulation()
        {
            if (!CanStartSimulation)
            {
                return;
            }

            MachineEntry entry = machines[SelectedMachine];
            int lineBet = Theory.Rules.LineBets[LineBetIndex];
            var run = new SimulationRun(nextRunNumber, entry.Name, SimulationMode, SimulationSpins, SimulationSeed, lineBet, DateTime.UtcNow);
            nextRunNumber++;
            runs.Add(run);
            job = new SimulationJob(run, entry, LineBetIndex);
            Message = null;
            Raise();
        }

        public void CancelSimulation()
        {
            if (job != null)
            {
                job.Cancel();
            }
        }

        // Stops background work, e.g. before a domain reload; finished results stay
        public void Shutdown()
        {
            CancelSimulation();
            if (job != null)
            {
                job.Run.Stop(SimulationStatus.Cancelled, job.CompletedSpins, DateTime.UtcNow - job.Run.Started, "Stopped by a script reload.");
                job = null;
            }
        }

        public void ClearRuns()
        {
            runs.RemoveAll(run => run.Status != SimulationStatus.Running);
            Raise();
        }

        public void RestoreRun(SimulationRun run)
        {
            runs.Add(run);
            nextRunNumber = Math.Max(nextRunNumber, run.Number + 1);
        }

        // Applies finished work and raises Changed if any; returns true while work is still running (the view keeps
        // polling and reads SimulationProgress itself, so progress does not rebuild the whole view)
        public bool Poll()
        {
            bool changed = PollTheory();
            if (job != null && job.Poll())
            {
                Message = job.Run.Status == SimulationStatus.Failed ? "Simulation failed: " + job.Run.Error : null;
                job = null;
                changed = true;
            }

            if (changed)
            {
                Raise();
            }

            return job != null || Status == TheoryStatus.Loading;
        }

        private bool PollTheory()
        {
            if (theoryTask == null || !theoryTask.IsCompleted)
            {
                return false;
            }

            Task<MachineTheory> finished = theoryTask;
            theoryTask = null;
            if (finished.IsFaulted)
            {
                Theory = null;
                Status = TheoryStatus.Failed;
                Message = "Analysis failed: " + finished.Exception.GetBaseException().Message;
                return true;
            }

            MachineTheory theory = finished.Result;
            if (theory.Name != SelectedName)
            {
                return false;
            }

            Theory = theory;
            Status = theory.Failed ? TheoryStatus.Failed : TheoryStatus.Ready;
            LineBetIndex = 0;
            return true;
        }

        private void Raise()
        {
            Changed?.Invoke();
        }
    }
}
