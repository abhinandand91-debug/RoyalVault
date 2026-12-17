using System;
using System.Threading;

namespace SlotMathLab
{
    // Progress and cancellation shared between a sampling run on a worker thread and whoever watches it
    public sealed class SimulationControl
    {
        // How often, in spins, a run reports progress and checks for cancellation
        public const long ReportInterval = 4096;

        private long completed;
        private int cancelRequested;

        public SimulationControl(long total)
        {
            if (total < 1)
            {
                throw new MathInputException("A simulation needs at least one spin.");
            }

            Total = total;
        }

        public long Total { get; }

        public long Completed
        {
            get
            {
                return Interlocked.Read(ref completed);
            }
        }

        public double Fraction
        {
            get
            {
                return (double)Completed / Total;
            }
        }

        public bool CancelRequested
        {
            get
            {
                return Volatile.Read(ref cancelRequested) == 1;
            }
        }

        public void Cancel()
        {
            Interlocked.Exchange(ref cancelRequested, 1);
        }

        // Called by the run; throws OperationCanceledException once cancellation is asked for
        public void Report(long done)
        {
            Interlocked.Exchange(ref completed, done);
            if (CancelRequested)
            {
                throw new OperationCanceledException("The simulation was cancelled.");
            }
        }

        // Reports every ReportInterval spins and on the last one
        public static void Tick(SimulationControl control, long done, long total)
        {
            if (control == null)
            {
                return;
            }

            if (done % ReportInterval == 0 || done == total)
            {
                control.Report(done);
            }
        }
    }
}
