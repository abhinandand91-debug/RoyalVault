using System.Collections.Generic;

namespace SlotMathLab
{
    // Simulated whole-game statistics per paid spin: each paid spin's return includes everything it leads to (random
    // wilds, Treasury, its whole free spin round and, in the jackpot series, jackpot pay). Always Simulated, never exact.
    public sealed class FullGameStatistics
    {
        public readonly string Name;
        public readonly long PaidSpins;
        public readonly long TotalBet;
        // Mean credits returned per paid spin, and as a share of the total bet
        public readonly MathResult<Rational> AveragePayout;
        public readonly MathResult<Rational> Rtp;
        public readonly ConfidenceInterval RtpInterval;
        // Sample variance (Bessel) and standard deviation of one paid spin's return, in total bets
        public readonly MathResult<Rational> Variance;
        public readonly MathResult<double> StandardDeviation;
        // Share of paid spins that returned anything
        public readonly MathResult<Rational> HitFrequency;
        public readonly ConfidenceInterval HitFrequencyInterval;
        // Mean return of the paid spins that returned anything, in total bets; zero when nothing won
        public readonly double AverageWin;
        public readonly double MaximumPayout;
        // P(paid spin returns x credits), from the observed counts
        public readonly DiscreteDistribution PayDistribution;

        public FullGameStatistics(string name, long paidSpins, long totalBet, MathResult<Rational> averagePayout, MathResult<Rational> rtp, ConfidenceInterval rtpInterval, MathResult<Rational> variance, MathResult<double> standardDeviation, MathResult<Rational> hitFrequency, ConfidenceInterval hitFrequencyInterval, double averageWin, double maximumPayout, DiscreteDistribution payDistribution)
        {
            Name = name;
            PaidSpins = paidSpins;
            TotalBet = totalBet;
            AveragePayout = averagePayout;
            Rtp = rtp;
            RtpInterval = rtpInterval;
            Variance = variance;
            StandardDeviation = standardDeviation;
            HitFrequency = hitFrequency;
            HitFrequencyInterval = hitFrequencyInterval;
            AverageWin = averageWin;
            MaximumPayout = maximumPayout;
            PayDistribution = payDistribution;
        }

        // P(one paid spin returns at least this many total bets)
        public double ChanceOfAtLeast(Rational totalBets)
        {
            Rational threshold = totalBets * new Rational(TotalBet, 1);
            return PayDistribution.ProbabilityWhere(credits => credits >= threshold).ToDouble();
        }
    }

    // Collects one series of per-paid-spin returns in credits
    internal sealed class FullGameReturns
    {
        private readonly string name;
        private readonly long totalBet;
        private readonly SampleMoments moments;
        private readonly Dictionary<long, long> payCounts = new Dictionary<long, long>();
        private long hits;

        public FullGameReturns(string name, string sample, long totalBet)
        {
            this.name = name;
            this.totalBet = totalBet;
            moments = new SampleMoments(sample, ResultKind.Simulated);
        }

        public void Add(long credits)
        {
            moments.Add(credits);
            if (credits > 0)
            {
                hits++;
            }

            payCounts.TryGetValue(credits, out long seen);
            payCounts[credits] = seen + 1;
        }

        public FullGameStatistics Summarise(string sample, IEnumerable<string> warnings)
        {
            long spins = moments.Count;
            var bet = new Rational(totalBet, 1);
            MathResult<Rational> mean = moments.Mean();
            Rational rtp = mean.Value / bet;
            double standardError = moments.StandardErrorOfMean().Value / totalBet;
            Rational variance = moments.SampleVariance().Value / (bet * bet);
            Provenance rtpOrigin = Origin("RTP = mean credits returned per paid spin / total bet", sample);
            Provenance varianceOrigin = Origin("s^2 = sample variance of credits per paid spin / total bet^2", sample);
            Provenance sdOrigin = Origin("SD = sqrt(s^2), in total bets", sample);
            Provenance hitOrigin = Origin("hit frequency = paid spins returning more than 0 / paid spins", sample);
            double averageWin = hits == 0 ? 0 : (double)moments.Sum / hits / totalBet;
            DiscreteDistribution observed = DiscreteDistribution.FromCounts(new List<KeyValuePair<long, long>>(payCounts), Origin("P(pay = x) = paid spins returning x credits / paid spins", sample));
            return new FullGameStatistics(
                name,
                spins,
                totalBet,
                new MathResult<Rational>(mean.Value, Origin("mean = credits returned / paid spins", sample)),
                new MathResult<Rational>(rtp, rtpOrigin),
                ConfidenceInterval.NormalMean(rtp.ToDouble(), standardError, spins, warnings),
                new MathResult<Rational>(variance, varianceOrigin),
                new MathResult<double>(System.Math.Sqrt(variance.ToDouble()), sdOrigin),
                new MathResult<Rational>(new Rational(hits, spins), hitOrigin),
                ConfidenceInterval.WilsonProportion(hits, spins),
                averageWin,
                (double)moments.Maximum / totalBet,
                observed);
        }

        private static Provenance Origin(string formula, string sample)
        {
            return new Provenance(formula, sample, sample, "Sampled; exact arithmetic on the observed values, with sampling error.", ResultKind.Simulated);
        }
    }
}
