using System;
using System.Numerics;

namespace SlotMathLab
{
    // Exact counting; results are whole numbers of any size, so they never overflow
    public static class Combinatorics
    {
        // n! = 1 x 2 x ... x n, with 0! = 1
        public static BigInteger Factorial(int count)
        {
            RequireNonNegative(count, nameof(count));
            BigInteger result = BigInteger.One;
            for (int factor = 2; factor <= count; factor++)
            {
                result *= factor;
            }

            return result;
        }

        // C(n, k) = n! / (k! (n - k)!), the ways to choose k of n; 0 when k is outside 0 to n
        public static BigInteger Choose(int total, int chosen)
        {
            RequireNonNegative(total, nameof(total));
            if (chosen < 0 || chosen > total)
            {
                return BigInteger.Zero;
            }

            int smaller = Math.Min(chosen, total - chosen);
            BigInteger result = BigInteger.One;
            for (int step = 1; step <= smaller; step++)
            {
                // exact at every step: the running value is C(total - smaller + step, step)
                result = result * (total - smaller + step) / step;
            }

            return result;
        }

        // P(n, k) = n! / (n - k)!, the ordered ways to pick k of n; 0 when k is outside 0 to n
        public static BigInteger Permutations(int total, int chosen)
        {
            RequireNonNegative(total, nameof(total));
            if (chosen < 0 || chosen > total)
            {
                return BigInteger.Zero;
            }

            BigInteger result = BigInteger.One;
            for (int factor = total - chosen + 1; factor <= total; factor++)
            {
                result *= factor;
            }

            return result;
        }

        // (g1 + g2 + ...)! / (g1! g2! ...), the distinct orders of items in groups of identical items
        public static BigInteger Multinomial(params int[] groupSizes)
        {
            int total = 0;
            BigInteger divisor = BigInteger.One;
            foreach (int groupSize in groupSizes)
            {
                RequireNonNegative(groupSize, nameof(groupSizes));
                total = CheckedTotal(total, groupSize);
                divisor *= Factorial(groupSize);
            }

            return Factorial(total) / divisor;
        }

        private static int CheckedTotal(int total, int groupSize)
        {
            try
            {
                return checked(total + groupSize);
            }
            catch (OverflowException)
            {
                throw new MathInputException("The group sizes add up to more than a 32-bit count.");
            }
        }

        private static void RequireNonNegative(int value, string name)
        {
            if (value < 0)
            {
                throw new MathInputException($"{name} is {value}; counts cannot be negative.");
            }
        }
    }
}
