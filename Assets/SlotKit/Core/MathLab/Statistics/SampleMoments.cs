using System;
using System.Numerics;

namespace SlotMathLab
{
    // Mean and variance of a stream of whole-credit values, summed exactly so no amount of data can overflow or round.
    // Use Exact when every equally likely outcome of a space is added once, Simulated or Estimated for a sample.
    public sealed class SampleMoments
    {
        // The largest magnitude whose square still fits in a long
        private const long SafeSquareLimit = 3037000499L;

        private readonly string sampleName;
        private readonly ResultKind kind;
        private long count;
        // running totals in longs, moved into the exact totals before they could overflow
        private long pendingSum;
        private long pendingSquares;
        private BigInteger sum;
        private BigInteger sumOfSquares;
        private long minimum;
        private long maximum;

        public SampleMoments(string sampleName, ResultKind kind)
        {
            if (string.IsNullOrWhiteSpace(sampleName))
            {
                throw new MathInputException("A sample needs a description of what it holds.");
            }

            this.sampleName = sampleName;
            this.kind = kind;
        }

        public long Count
        {
            get
            {
                return count;
            }
        }

        public long Minimum
        {
            get
            {
                RequireCount(1);
                return minimum;
            }
        }

        public long Maximum
        {
            get
            {
                RequireCount(1);
                return maximum;
            }
        }

        public BigInteger Sum
        {
            get
            {
                return sum + pendingSum;
            }
        }

        public BigInteger SumOfSquares
        {
            get
            {
                return sumOfSquares + pendingSquares;
            }
        }

        public void Add(long value)
        {
            count = CreditMath.Add(count, 1);
            TrackRange(value);
            AddToSum(value);
            AddToSquares(value);
        }

        // Mean = sum of x / n
        public MathResult<Rational> Mean()
        {
            RequireCount(1);
            return new MathResult<Rational>(new Rational(Sum, count), Describe("mean = sum of x / n", "Exact fraction of exact sums; no rounding."));
        }

        // Population variance = (n sum of x^2 - (sum of x)^2) / n^2
        public MathResult<Rational> PopulationVariance()
        {
            RequireCount(1);
            BigInteger total = Sum;
            BigInteger spread = count * SumOfSquares - total * total;
            BigInteger countValue = count;
            return new MathResult<Rational>(new Rational(spread, countValue * countValue), Describe("Var = (n sum x^2 - (sum x)^2) / n^2", "Exact fraction of exact sums; no rounding."));
        }

        // Sample variance with Bessel's correction = (n sum of x^2 - (sum of x)^2) / (n (n - 1))
        public MathResult<Rational> SampleVariance()
        {
            RequireCount(2);
            BigInteger total = Sum;
            BigInteger spread = count * SumOfSquares - total * total;
            BigInteger countValue = count;
            Provenance provenance = Describe("s^2 = (n sum x^2 - (sum x)^2) / (n (n - 1))", "Exact fraction of exact sums; an unbiased estimate of the population variance.");
            return new MathResult<Rational>(new Rational(spread, countValue * (countValue - 1)), provenance);
        }

        // Standard deviation, population or sample, as a double square root of the exact variance
        public MathResult<double> StandardDeviation(bool sample)
        {
            MathResult<Rational> variance = sample ? SampleVariance() : PopulationVariance();
            Provenance provenance = Provenance.Combine(
                "SD = sqrt(variance)",
                $"variance = {variance.Value}",
                "Double-precision square root of an exact variance (relative error about 1e-16).",
                ResultKind.Analytical,
                new[] { variance.Provenance });
            return new MathResult<double>(Math.Sqrt(variance.Value.ToDouble()), provenance);
        }

        // Standard error of the mean = s / sqrt(n); it measures sampling error, so the result is never Exact
        public MathResult<double> StandardErrorOfMean()
        {
            MathResult<Rational> variance = SampleVariance();
            Provenance provenance = Provenance.Combine(
                "SE = sqrt(s^2 / n)",
                $"s^2 = {variance.Value}, n = {count}",
                "Double-precision square root.",
                ResultKind.Estimated,
                new[] { variance.Provenance },
                new[] { "The values are independent draws from one distribution." });
            return new MathResult<double>(Math.Sqrt((variance.Value / count).ToDouble()), provenance);
        }

        private void TrackRange(long value)
        {
            if (count == 1 || value < minimum)
            {
                minimum = value;
            }

            if (count == 1 || value > maximum)
            {
                maximum = value;
            }
        }

        private void AddToSum(long value)
        {
            bool overflows = (value > 0 && pendingSum > long.MaxValue - value) || (value < 0 && pendingSum < long.MinValue - value);
            if (overflows)
            {
                sum += pendingSum;
                pendingSum = 0;
            }

            pendingSum += value;
        }

        private void AddToSquares(long value)
        {
            if (value < -SafeSquareLimit || value > SafeSquareLimit)
            {
                sumOfSquares += (BigInteger)value * value;
                return;
            }

            long square = value * value;
            if (pendingSquares > long.MaxValue - square)
            {
                sumOfSquares += pendingSquares;
                pendingSquares = 0;
            }

            pendingSquares += square;
        }

        private Provenance Describe(string formula, string precision)
        {
            return new Provenance(formula, $"n = {count}, sum = {Sum}", sampleName, precision, kind);
        }

        private void RequireCount(int needed)
        {
            if (count < needed)
            {
                throw new MathInputException($"{sampleName} has {count} values; this needs at least {needed}.");
            }
        }
    }
}
