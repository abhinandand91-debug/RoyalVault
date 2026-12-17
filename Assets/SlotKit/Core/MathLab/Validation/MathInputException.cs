using System;
using System.Collections.Generic;

namespace SlotMathLab
{
    // Input a calculation cannot use, with every problem found
    public sealed class MathInputException : ArgumentException
    {
        public readonly IReadOnlyList<string> Problems;

        public MathInputException(IReadOnlyList<string> problems) : base(string.Join(" ", problems))
        {
            Problems = ReadOnly.Copy(problems);
        }

        public MathInputException(string problem) : this(new[] { problem })
        {
        }

        // Throws when the list holds any problem
        public static void ThrowIfAny(IReadOnlyList<string> problems)
        {
            if (problems.Count > 0)
            {
                throw new MathInputException(problems);
            }
        }
    }
}
