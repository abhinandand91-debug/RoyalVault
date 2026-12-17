using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace SlotMathLab
{
    public enum SimulationMode
    {
        // Base-game line and scatter pays only: gives convergence, histogram, hit frequency and volatility
        BaseGame,
        // Every feature through the feature state model at one line bet; jackpots reported apart
        FullGame,
    }

    public enum SimulationStatus
    {
        Running,
        Completed,
        Cancelled,
        Failed,
        // Restored after a domain reload: the summary is kept, the charts are not
        Restored,
    }

    // One simulation run as the dashboard shows it. Results are filled in on the main thread when the run finishes.
    public sealed class SimulationRun
    {
        public readonly int Number;
        public readonly string Machine;
        public readonly SimulationMode Mode;
        public readonly long Spins;
        public readonly ulong Seed;
        public readonly int LineBet;
        public readonly DateTime Started;

        public SimulationStatus Status { get; private set; }
        public TimeSpan Duration { get; private set; }
        public long CompletedSpins { get; private set; }
        public double Rtp { get; private set; }
        public double Lower { get; private set; }
        public double Upper { get; private set; }
        // Base-game runs only; NaN otherwise
        public double HitFrequency { get; private set; } = double.NaN;
        public double StandardDeviation { get; private set; } = double.NaN;
        public double MaximumPayout { get; private set; } = double.NaN;
        public string Error { get; private set; }
        public BaseGameStatistics BaseStatistics { get; private set; }
        public VolatilityProfile Volatility { get; private set; }
        public FeatureSimulation FullGame { get; private set; }

        public SimulationRun(int number, string machine, SimulationMode mode, long spins, ulong seed, int lineBet, DateTime started)
        {
            Number = number;
            Machine = machine;
            Mode = mode;
            Spins = spins;
            Seed = seed;
            LineBet = lineBet;
            Started = started;
            Status = SimulationStatus.Running;
        }

        // A summary kept across a domain reload
        public static SimulationRun Restore(int number, string machine, SimulationMode mode, long spins, ulong seed, int lineBet, double rtp, double lower, double upper, double hitFrequency, double standardDeviation, double durationSeconds, string status)
        {
            var run = new SimulationRun(number, machine, mode, spins, seed, lineBet, DateTime.UtcNow);
            run.Rtp = rtp;
            run.Lower = lower;
            run.Upper = upper;
            run.HitFrequency = hitFrequency;
            run.StandardDeviation = standardDeviation;
            run.CompletedSpins = spins;
            run.Duration = TimeSpan.FromSeconds(durationSeconds);
            run.Status = SimulationStatus.Restored;
            run.Error = status;
            return run;
        }

        internal void Finish(BaseGameStatistics statistics, VolatilityProfile volatility, TimeSpan duration)
        {
            BaseStatistics = statistics;
            Volatility = volatility;
            Rtp = statistics.TotalRtp.Value.ToDouble();
            Lower = statistics.RtpInterval.Lower;
            Upper = statistics.RtpInterval.Upper;
            HitFrequency = statistics.HitRate.Value.ToDouble();
            StandardDeviation = statistics.StandardDeviation.Value;
            MaximumPayout = volatility.MaximumPayout.ToDouble();
            Complete(duration, Spins);
        }

        internal void Finish(FeatureSimulation simulation, TimeSpan duration)
        {
            FullGame = simulation;
            FullGameStatistics statistics = simulation.WithoutJackpots;
            Rtp = statistics.Rtp.Value.ToDouble();
            Lower = statistics.RtpInterval.Lower;
            Upper = statistics.RtpInterval.Upper;
            HitFrequency = statistics.HitFrequency.Value.ToDouble();
            StandardDeviation = statistics.StandardDeviation.Value;
            MaximumPayout = statistics.MaximumPayout;
            Complete(duration, Spins);
        }

        internal void Stop(SimulationStatus status, long completed, TimeSpan duration, string error)
        {
            Status = status;
            CompletedSpins = completed;
            Duration = duration;
            Error = error;
        }

        private void Complete(TimeSpan duration, long spins)
        {
            Status = SimulationStatus.Completed;
            Duration = duration;
            CompletedSpins = spins;
        }
    }

    // Runs one simulation on a worker thread so the editor stays responsive; Poll applies the result on the caller's thread
    public sealed class SimulationJob
    {
        private readonly SimulationRun run;
        private readonly SimulationControl control;
        private readonly Task<object> task;
        private readonly DateTime started;

        public SimulationJob(SimulationRun run, MachineEntry entry, int lineBetIndex)
        {
            this.run = run;
            control = new SimulationControl(run.Spins);
            started = DateTime.UtcNow;
            task = Task.Run(() => Execute(entry, lineBetIndex));
        }

        public SimulationRun Run
        {
            get
            {
                return run;
            }
        }

        public double Progress
        {
            get
            {
                return control.Fraction;
            }
        }

        public long CompletedSpins
        {
            get
            {
                return control.Completed;
            }
        }

        public void Cancel()
        {
            control.Cancel();
        }

        // Each run describes its own model so nothing is shared with other threads
        private object Execute(MachineEntry entry, int lineBetIndex)
        {
            MachineModel machine = entry.Machine.Describe();
            if (run.Mode == SimulationMode.BaseGame)
            {
                BaseGameStatistics statistics = MonteCarloBaseGame.Run(machine, run.Spins, run.Seed, control);
                return new KeyValuePair<BaseGameStatistics, VolatilityProfile>(statistics, VolatilityAnalyzer.FromStatistics(machine, statistics));
            }

            FeatureRules rules = entry.Features.DescribeFeatures();
            return FeatureGameSimulator.Run(machine, rules, lineBetIndex, run.Spins, run.Seed, control);
        }

        // True once the run has ended (finished, cancelled or failed) and its result is applied
        public bool Poll()
        {
            if (!task.IsCompleted)
            {
                return false;
            }

            TimeSpan duration = DateTime.UtcNow - started;
            if (task.IsFaulted)
            {
                Exception error = task.Exception.GetBaseException();
                SimulationStatus status = error is OperationCanceledException ? SimulationStatus.Cancelled : SimulationStatus.Failed;
                run.Stop(status, control.Completed, duration, status == SimulationStatus.Cancelled ? null : error.Message);
                return true;
            }

            if (task.IsCanceled)
            {
                run.Stop(SimulationStatus.Cancelled, control.Completed, duration, null);
                return true;
            }

            Apply(task.Result, duration);
            return true;
        }

        private void Apply(object result, TimeSpan duration)
        {
            if (result is KeyValuePair<BaseGameStatistics, VolatilityProfile> baseGame)
            {
                run.Finish(baseGame.Key, baseGame.Value, duration);
                return;
            }

            run.Finish((FeatureSimulation)result, duration);
        }
    }
}
