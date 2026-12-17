namespace SlotMathLab
{
    // The running RTP of a Monte Carlo run after a number of spins, with its 95% normal interval; for a convergence chart
    public sealed class ConvergencePoint
    {
        public readonly long Spins;
        // Fractions of the total bet
        public readonly double Rtp;
        public readonly double StandardError;
        public readonly double Lower;
        public readonly double Upper;

        public ConvergencePoint(long spins, double rtp, double standardError)
        {
            Spins = spins;
            Rtp = rtp;
            StandardError = standardError;
            Lower = rtp - ConfidenceInterval.Z95 * standardError;
            Upper = rtp + ConfidenceInterval.Z95 * standardError;
        }

        // Checkpoints at 10, 20, 50, 100, 200, 500, ... so a log-scale chart gets even spacing
        public static long NextCheckpoint(long current)
        {
            long decade = 10;
            while (true)
            {
                foreach (long step in new long[] { 1, 2, 5 })
                {
                    if (decade * step > current)
                    {
                        return decade * step;
                    }
                }

                decade *= 10;
            }
        }
    }
}
