using System;

namespace SlotMathLab
{
    // Whole-credit arithmetic that throws instead of wrapping when a value no longer fits in 64 bits
    public static class CreditMath
    {
        public static long Add(long left, long right)
        {
            try
            {
                return checked(left + right);
            }
            catch (OverflowException)
            {
                throw new OverflowException($"{left} + {right} credits does not fit in a 64-bit credit value.");
            }
        }

        public static long Multiply(long left, long right)
        {
            try
            {
                return checked(left * right);
            }
            catch (OverflowException)
            {
                throw new OverflowException($"{left} x {right} credits does not fit in a 64-bit credit value.");
            }
        }
    }
}
