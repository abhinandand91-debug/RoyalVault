using System;
using System.Collections.Generic;
using System.Globalization;

namespace SlotMathLab
{
    // A seeded, reproducible random source (SplitMix64). For analysis only: it makes no security claim
    public sealed class SeededRandomSource
    {
        private ulong state;

        public SeededRandomSource(ulong seed)
        {
            state = seed;
        }

        public ulong NextBits()
        {
            state += 0x9E3779B97F4A7C15UL;
            ulong mixed = state;
            mixed = (mixed ^ (mixed >> 30)) * 0xBF58476D1CE4E5B9UL;
            mixed = (mixed ^ (mixed >> 27)) * 0x94D049BB133111EBUL;
            return mixed ^ (mixed >> 31);
        }

        // Uniform in [0, bound), without modulo bias
        public int Next(int bound)
        {
            if (bound <= 0)
            {
                throw new MathInputException("The bound must be positive.");
            }

            ulong range = (ulong)bound;
            ulong limit = ulong.MaxValue - (ulong.MaxValue % range);
            ulong bits = NextBits();
            while (bits >= limit)
            {
                bits = NextBits();
            }

            return (int)(bits % range);
        }
    }

    // Monte Carlo estimate of base-game figures for spaces too large to enumerate; every figure is labelled
    // Simulated and carries its standard error
    public static class MonteCarloBaseGame
    {
        // control (optional) receives progress and can cancel the run from another thread
        public static BaseGameStatistics Run(MachineModel machine, long spins, ulong seed, SimulationControl control = null)
        {
            if (spins < 2)
            {
                throw new MathInputException("Monte Carlo needs at least two spins.");
            }

            var random = new SeededRandomSource(seed);
            var spin = new BaseGameSpin(machine);
            string sample = $"{spins} seeded random spins of {machine.Name} (SplitMix64 seed {seed})";
            var total = new SampleMoments(sample, ResultKind.Simulated);
            var line = new SampleMoments(sample, ResultKind.Simulated);
            var scatter = new SampleMoments(sample, ResultKind.Simulated);
            var hit = new SampleMoments(sample, ResultKind.Simulated);
            var stops = new int[machine.Reels];
            var payCounts = new Dictionary<long, long>();
            var convergence = new List<ConvergencePoint>();
            long nextCheckpoint = ConvergencePoint.NextCheckpoint(0);
            long maxWin = 0;
            for (long spinIndex = 0; spinIndex < spins; spinIndex++)
            {
                for (int reel = 0; reel < machine.Reels; reel++)
                {
                    stops[reel] = random.Next(machine.StripLength(reel));
                }

                spin.Evaluate(stops);
                total.Add(spin.Total);
                line.Add(spin.LinePay);
                scatter.Add(spin.ScatterPay);
                hit.Add(spin.Total > 0 ? 1 : 0);
                maxWin = Math.Max(maxWin, spin.Total);
                payCounts.TryGetValue(spin.Total, out long seen);
                payCounts[spin.Total] = seen + 1;
                SimulationControl.Tick(control, spinIndex + 1, spins);
                bool lastSpin = spinIndex + 1 == spins;
                if (spinIndex + 1 == nextCheckpoint || lastSpin)
                {
                    convergence.Add(Checkpoint(total, machine.PaylineCount));
                    nextCheckpoint = ConvergencePoint.NextCheckpoint(spinIndex + 1);
                }
            }

            DiscreteDistribution observed = DiscreteDistribution.FromCounts(new List<KeyValuePair<long, long>>(payCounts), new Provenance("P(pay = x) = spins paying x line bets / spins", sample, sample, "Exact fraction of observed counts; sampling error not included.", ResultKind.Simulated, new[] { "The spins are independent uniform draws of every reel's stop." }));
            return Summarise(machine, spins, total, line, scatter, hit, maxWin, observed, convergence);
        }

        private static ConvergencePoint Checkpoint(SampleMoments total, int paylines)
        {
            double rtp = total.Mean().Value.ToDouble() / paylines;
            double standardError = total.StandardErrorOfMean().Value / paylines;
            return new ConvergencePoint(total.Count, rtp, standardError);
        }

        private static BaseGameStatistics Summarise(MachineModel machine, long spins, SampleMoments total, SampleMoments line, SampleMoments scatter, SampleMoments hit, long maxWin, DiscreteDistribution observed, List<ConvergencePoint> convergence)
        {
            var lines = new Rational(machine.PaylineCount, 1);
            MathResult<Rational> totalRtp = PerTotalBet(total.Mean(), lines);
            double standardError = total.StandardErrorOfMean().Value / machine.PaylineCount;
            long hits = (long)hit.Sum;
            ConfidenceInterval rtpInterval = ConfidenceInterval.NormalMean(totalRtp.Value.ToDouble(), standardError, spins, RareWinWarnings(total, maxWin, spins));
            return new BaseGameStatistics(
                CalculationMethod.MonteCarloEstimate,
                spins,
                PerTotalBet(line.Mean(), lines),
                PerTotalBet(scatter.Mean(), lines),
                totalRtp,
                hit.Mean(),
                FullOutcomeEnumerator.InTotalBets(total.StandardDeviation(true), machine.PaylineCount),
                standardError,
                maxWin,
                observed,
                rtpInterval,
                ConfidenceInterval.WilsonProportion(hits, spins),
                convergence);
        }

        // When a few rare spins carry much of the pay, the sample mean is skewed and its normal interval too narrow
        private static List<string> RareWinWarnings(SampleMoments total, long maxWin, long spins)
        {
            var warnings = new List<string>
            {
                $"Outcomes rarer than about 1 in {spins} spins are likely missing from the sample, so their share of the return is not represented; take such outcomes (top scatter awards, jackpots once modelled) from exact analysis.",
            };
            if (total.Sum.Sign > 0)
            {
                double share = (double)maxWin / (double)total.Sum;
                if (share > 0.01)
                {
                    warnings.Add($"The single largest win supplied {share.ToString("P1", CultureInfo.InvariantCulture)} of all pay in the sample; rare large wins dominate, so the interval may be too narrow.");
                }
            }

            return warnings;
        }

        // A mean in line bets per spin, restated as a fraction of the total bet
        private static MathResult<Rational> PerTotalBet(MathResult<Rational> meanLineBets, Rational lines)
        {
            Provenance provenance = Provenance.Combine("RTP = mean pay in line bets / paylines", $"paylines = {lines}", "Exact fraction of the sample's exact sums; sampling error not included.", ResultKind.Simulated, new[] { meanLineBets.Provenance });
            return new MathResult<Rational>(meanLineBets.Value / lines, provenance);
        }
    }
}
