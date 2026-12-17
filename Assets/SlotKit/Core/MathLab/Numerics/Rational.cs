using System;
using System.Globalization;
using System.Numerics;

namespace SlotMathLab
{
    // An exact fraction of two whole numbers of any size, kept reduced with a positive denominator; it cannot overflow
    public readonly struct Rational : IEquatable<Rational>, IComparable<Rational>
    {
        public static readonly Rational Zero = new Rational(BigInteger.Zero, BigInteger.One, true);
        public static readonly Rational One = new Rational(BigInteger.One, BigInteger.One, true);

        private readonly BigInteger numerator;
        // Zero only in a default-constructed value, which reads as 0/1
        private readonly BigInteger denominator;

        public Rational(BigInteger numerator, BigInteger denominator)
        {
            if (denominator.IsZero)
            {
                throw new DivideByZeroException("A fraction cannot have a zero denominator.");
            }

            if (denominator.Sign < 0)
            {
                numerator = -numerator;
                denominator = -denominator;
            }

            BigInteger divisor = BigInteger.GreatestCommonDivisor(numerator, denominator);
            if (divisor > BigInteger.One)
            {
                numerator /= divisor;
                denominator /= divisor;
            }

            this.numerator = numerator;
            this.denominator = denominator;
        }

        private Rational(BigInteger numerator, BigInteger denominator, bool reduced)
        {
            this.numerator = numerator;
            this.denominator = denominator;
        }

        public BigInteger Numerator
        {
            get
            {
                return numerator;
            }
        }

        public BigInteger Denominator
        {
            get
            {
                if (denominator.IsZero)
                {
                    return BigInteger.One;
                }

                return denominator;
            }
        }

        public int Sign
        {
            get
            {
                return numerator.Sign;
            }
        }

        public bool IsZero
        {
            get
            {
                return numerator.IsZero;
            }
        }

        public static implicit operator Rational(long value)
        {
            return new Rational(value, BigInteger.One, true);
        }

        public static implicit operator Rational(BigInteger value)
        {
            return new Rational(value, BigInteger.One, true);
        }

        public static Rational operator +(Rational left, Rational right)
        {
            return new Rational(left.numerator * right.Denominator + right.numerator * left.Denominator, left.Denominator * right.Denominator);
        }

        public static Rational operator -(Rational left, Rational right)
        {
            return new Rational(left.numerator * right.Denominator - right.numerator * left.Denominator, left.Denominator * right.Denominator);
        }

        public static Rational operator -(Rational value)
        {
            return new Rational(-value.numerator, value.Denominator, true);
        }

        public static Rational operator *(Rational left, Rational right)
        {
            return new Rational(left.numerator * right.numerator, left.Denominator * right.Denominator);
        }

        public static Rational operator /(Rational left, Rational right)
        {
            if (right.IsZero)
            {
                throw new DivideByZeroException("Cannot divide by a zero fraction.");
            }

            return new Rational(left.numerator * right.Denominator, left.Denominator * right.numerator);
        }

        public static bool operator ==(Rational left, Rational right)
        {
            return left.Equals(right);
        }

        public static bool operator !=(Rational left, Rational right)
        {
            return !left.Equals(right);
        }

        public static bool operator <(Rational left, Rational right)
        {
            return left.CompareTo(right) < 0;
        }

        public static bool operator >(Rational left, Rational right)
        {
            return left.CompareTo(right) > 0;
        }

        public static bool operator <=(Rational left, Rational right)
        {
            return left.CompareTo(right) <= 0;
        }

        public static bool operator >=(Rational left, Rational right)
        {
            return left.CompareTo(right) >= 0;
        }

        // This value raised to a whole, non-negative power
        public Rational Pow(int exponent)
        {
            if (exponent < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(exponent), "Only non-negative powers are supported.");
            }

            return new Rational(BigInteger.Pow(numerator, exponent), BigInteger.Pow(Denominator, exponent), true);
        }

        // The nearest double, to within about one unit in the last place; tiny values may lose precision as subnormals
        public double ToDouble()
        {
            if (numerator.IsZero)
            {
                return 0.0;
            }

            BigInteger magnitude = BigInteger.Abs(numerator);
            int shift = 64 + BitLength(Denominator) - BitLength(magnitude);
            BigInteger scaled;
            if (shift >= 0)
            {
                scaled = (magnitude << shift) / Denominator;
            }
            else
            {
                scaled = magnitude / (Denominator << -shift);
            }

            double result = ScaleByPowerOfTwo((double)scaled, -shift);
            if (numerator.Sign < 0)
            {
                return -result;
            }

            return result;
        }

        public bool Equals(Rational other)
        {
            return numerator == other.numerator && Denominator == other.Denominator;
        }

        public override bool Equals(object other)
        {
            return other is Rational rational && Equals(rational);
        }

        public override int GetHashCode()
        {
            return numerator.GetHashCode() * 397 ^ Denominator.GetHashCode();
        }

        public int CompareTo(Rational other)
        {
            return (numerator * other.Denominator).CompareTo(other.numerator * Denominator);
        }

        public override string ToString()
        {
            if (Denominator.IsOne)
            {
                return numerator.ToString(CultureInfo.InvariantCulture);
            }

            return numerator.ToString(CultureInfo.InvariantCulture) + "/" + Denominator.ToString(CultureInfo.InvariantCulture);
        }

        // Bits needed to write a non-negative whole number
        private static int BitLength(BigInteger value)
        {
            byte[] bytes = value.ToByteArray();
            int top = bytes.Length - 1;
            while (top > 0 && bytes[top] == 0)
            {
                top--;
            }

            int bits = top * 8;
            int highByte = bytes[top];
            while (highByte > 0)
            {
                bits++;
                highByte >>= 1;
            }

            return bits;
        }

        private static double ScaleByPowerOfTwo(double value, int exponent)
        {
            const int step = 1000;
            while (exponent > step)
            {
                value *= Math.Pow(2.0, step);
                exponent -= step;
            }

            while (exponent < -step)
            {
                value *= Math.Pow(2.0, -step);
                exponent += step;
            }

            return value * Math.Pow(2.0, exponent);
        }
    }
}
