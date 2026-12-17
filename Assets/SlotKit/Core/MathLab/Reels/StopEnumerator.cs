using System;
using System.Collections.Generic;
using System.Numerics;

namespace SlotMathLab
{
    // Visits every combination of stops on chosen reels once; refuses spaces larger than the caller allows
    public static class StopEnumerator
    {
        // The number of stop combinations: the product of the chosen reels' strip lengths
        public static BigInteger CombinationCount(MachineModel machine, IReadOnlyList<int> reels)
        {
            BigInteger count = BigInteger.One;
            foreach (int reel in reels)
            {
                count *= machine.StripLength(reel);
            }

            return count;
        }

        // Calls visit with the stops of reels[0], reels[1], ...; the array is reused, so copy it to keep it
        public static void ForEach(MachineModel machine, IReadOnlyList<int> reels, long limit, Action<int[]> visit)
        {
            Require(machine, reels, limit);
            var stops = new int[reels.Count];
            while (true)
            {
                visit(stops);
                if (!Advance(machine, reels, stops))
                {
                    return;
                }
            }
        }

        private static void Require(MachineModel machine, IReadOnlyList<int> reels, long limit)
        {
            var problems = new List<string>();
            if (reels.Count == 0)
            {
                problems.Add("Enumeration needs at least one reel.");
            }

            foreach (int reel in reels)
            {
                if (reel < 0 || reel >= machine.Reels)
                {
                    problems.Add($"Reel {reel + 1} is not on {machine.Name}.");
                }
            }

            MathInputException.ThrowIfAny(problems);
            BigInteger count = CombinationCount(machine, reels);
            if (count > limit)
            {
                throw new MathInputException($"Enumerating {count} stop combinations exceeds the limit of {limit}; use an analytical method or raise the limit knowingly.");
            }
        }

        // Moves to the next combination like an odometer, last reel fastest; false after the last one
        private static bool Advance(MachineModel machine, IReadOnlyList<int> reels, int[] stops)
        {
            for (int position = reels.Count - 1; position >= 0; position--)
            {
                stops[position]++;
                if (stops[position] < machine.StripLength(reels[position]))
                {
                    return true;
                }

                stops[position] = 0;
            }

            return false;
        }
    }
}
