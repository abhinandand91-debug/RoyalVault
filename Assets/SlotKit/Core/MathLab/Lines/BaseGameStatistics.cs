using System;
using System.Collections.Generic;
using System.Numerics;

namespace SlotMathLab
{
    // Spin-level figures that depend on how the paylines and scatter move together: hit rate, spread and the
    // whole pay distribution. They need every outcome (or a sample), not just per-line expectations.
    public sealed class BaseGameStatistics
    {
        public readonly CalculationMethod Method;
        public readonly long Spins;
        // Fractions of the total bet
        public readonly MathResult<Rational> LineRtp;
        public readonly MathResult<Rational> ScatterRtp;
        public readonly MathResult<Rational> TotalRtp;
        public readonly MathResult<Rational> HitRate;
        // In total bets
        public readonly MathResult<double> StandardDeviation;
        // Sampling error of TotalRtp, as a fraction of the total bet; 0 when exact
        public readonly double RtpStandardError;
        public readonly long MaxWinLineBets;
        // The distribution of the spin's pay in line bets: exact from full enumeration, observed (Simulated) from Monte Carlo
        public readonly DiscreteDistribution PayDistribution;
        // Only from Monte Carlo: the running RTP at log-spaced checkpoints
        public readonly IReadOnlyList<ConvergencePoint> Convergence;
        // Only from Monte Carlo: 95% intervals for TotalRtp and HitRate, with their assumptions and warnings
        public readonly ConfidenceInterval RtpInterval;
        public readonly ConfidenceInterval HitRateInterval;

        public BaseGameStatistics(CalculationMethod method, long spins, MathResult<Rational> lineRtp, MathResult<Rational> scatterRtp, MathResult<Rational> totalRtp, MathResult<Rational> hitRate, MathResult<double> standardDeviation, double rtpStandardError, long maxWinLineBets, DiscreteDistribution payDistribution, ConfidenceInterval rtpInterval = null, ConfidenceInterval hitRateInterval = null, IReadOnlyList<ConvergencePoint> convergence = null)
        {
            Convergence = ReadOnly.Copy(convergence);
            RtpInterval = rtpInterval;
            HitRateInterval = hitRateInterval;
            Method = method;
            Spins = spins;
            LineRtp = lineRtp;
            ScatterRtp = scatterRtp;
            TotalRtp = totalRtp;
            HitRate = hitRate;
            StandardDeviation = standardDeviation;
            RtpStandardError = rtpStandardError;
            MaxWinLineBets = maxWinLineBets;
            PayDistribution = payDistribution;
        }
    }

    // Exact base-game statistics by visiting every stop combination once; refuses spaces over the limit
    public static class FullOutcomeEnumerator
    {
        private const string Assumption = "Each stop combination is equally likely.";

        // The line-rule evaluations a full enumeration needs: combinations x paylines
        public static BigInteger EvaluationCost(MachineModel machine)
        {
            return StopEnumerator.CombinationCount(machine, AllReels(machine)) * Math.Max(1, machine.PaylineCount);
        }

        public static BaseGameStatistics Run(MachineModel machine, long combinationLimit)
        {
            var spin = new BaseGameSpin(machine);
            var counts = new Dictionary<long, long>();
            BigInteger lineSum = BigInteger.Zero;
            BigInteger scatterSum = BigInteger.Zero;
            long combinations = 0;
            long hits = 0;
            long maxWin = 0;
            StopEnumerator.ForEach(machine, AllReels(machine), combinationLimit, stops =>
            {
                spin.Evaluate(stops);
                combinations++;
                lineSum += spin.LinePay;
                scatterSum += spin.ScatterPay;
                if (spin.Total > 0)
                {
                    hits++;
                }

                maxWin = Math.Max(maxWin, spin.Total);
                counts.TryGetValue(spin.Total, out long seen);
                counts[spin.Total] = seen + 1;
            });

            return Summarise(machine, counts, lineSum, scatterSum, combinations, hits, maxWin);
        }

        private static BaseGameStatistics Summarise(MachineModel machine, Dictionary<long, long> counts, BigInteger lineSum, BigInteger scatterSum, long combinations, long hits, long maxWin)
        {
            string space = $"all {combinations} stop combinations of {machine.Name}";
            var lineBetsPerSpin = new Rational(machine.PaylineCount, 1);
            var distributionOrigin = new Provenance("P(pay = x) = combinations paying x line bets / all combinations", machine.Name, space, "Exact fraction; no rounding.", ResultKind.Exact, new[] { Assumption });
            DiscreteDistribution pay = DiscreteDistribution.FromCounts(new List<KeyValuePair<long, long>>(counts), distributionOrigin);
            MathResult<Rational> line = Exact(new Rational(lineSum, combinations) / lineBetsPerSpin, "line RTP = sum of line pays / (combinations x paylines)", $"{lineSum} line bets over {combinations} combinations", space);
            MathResult<Rational> scatter = Exact(new Rational(scatterSum, combinations) / lineBetsPerSpin, "scatter RTP = sum of scatter pays / (combinations x paylines)", $"{scatterSum} line bets over {combinations} combinations", space);
            MathResult<Rational> total = Exact(line.Value + scatter.Value, "RTP = (line + scatter pays) / total wagered", machine.Name, space);
            MathResult<Rational> hitRate = Exact(new Rational(hits, combinations), "hit rate = combinations paying anything / all combinations", $"{hits} of {combinations}", space);
            MathResult<double> spread = DistributionStatistics.StandardDeviation(pay);
            var spreadInTotalBets = InTotalBets(spread, machine.PaylineCount);
            return new BaseGameStatistics(CalculationMethod.ExactEnumerated, combinations, line, scatter, total, hitRate, spreadInTotalBets, 0, maxWin, pay);
        }

        // A standard deviation in line bets, restated in total bets
        internal static MathResult<double> InTotalBets(MathResult<double> lineBets, int paylines)
        {
            Provenance provenance = Provenance.Combine("SD in total bets = SD in line bets / paylines", $"{paylines} paylines", "Double precision.", ResultKind.Analytical, new[] { lineBets.Provenance });
            return new MathResult<double>(lineBets.Value / paylines, provenance);
        }

        private static MathResult<Rational> Exact(Rational value, string formula, string inputs, string space)
        {
            return new MathResult<Rational>(value, new Provenance(formula, inputs, space, "Exact fraction; no rounding.", ResultKind.Exact, new[] { Assumption }));
        }

        internal static int[] AllReels(MachineModel machine)
        {
            var reels = new int[machine.Reels];
            for (int reel = 0; reel < machine.Reels; reel++)
            {
                reels[reel] = reel;
            }

            return reels;
        }
    }
}
