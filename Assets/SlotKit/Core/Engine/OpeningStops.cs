using System;
using System.Collections.Generic;

namespace SlotKit
{
    // Reel stops for a first screen worth looking at: the richest symbols that win nothing and trigger nothing
    public static class OpeningStops
    {
        private const int ChoicesPerReel = 8;

        // worth rates a symbol id; a symbol rated below zero is never shown. Null when no such screen exists.
        public static int[] Pick(MachineDefinition machine, Func<int, int> worth)
        {
            var choices = new List<int>[machine.Reels];
            for (int reel = 0; reel < machine.Reels; reel++)
            {
                choices[reel] = Richest(machine, reel, worth);
            }

            var engine = new SpinEngine(machine, null);
            var stops = new int[machine.Reels];
            return Search(engine, choices, stops, 0) ? stops : null;
        }

        private static List<int> Richest(MachineDefinition machine, int reel, Func<int, int> worth)
        {
            int[] strip = machine.Strips[reel];
            var scored = new List<KeyValuePair<int, int>>();
            for (int stop = 0; stop < strip.Length; stop++)
            {
                int score = 0;
                bool allowed = true;
                for (int row = 0; row < machine.Rows; row++)
                {
                    int value = worth(strip[(stop + row) % strip.Length]);
                    allowed &= value >= 0;
                    score += value;
                }

                if (allowed)
                {
                    scored.Add(new KeyValuePair<int, int>(stop, score));
                }
            }

            scored.Sort((a, b) => a.Value != b.Value ? b.Value.CompareTo(a.Value) : a.Key.CompareTo(b.Key));
            var best = new List<int>();
            for (int i = 0; i < scored.Count && i < ChoicesPerReel; i++)
            {
                best.Add(scored[i].Key);
            }

            return best;
        }

        private static bool Search(SpinEngine engine, List<int>[] choices, int[] stops, int reel)
        {
            if (reel == stops.Length)
            {
                SpinOutcome outcome = engine.Evaluate(stops, 1);
                return outcome.LineWins.Count == 0 && outcome.Scatter == null && outcome.JackpotTier < 0;
            }

            foreach (int stop in choices[reel])
            {
                stops[reel] = stop;
                if (Search(engine, choices, stops, reel + 1))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
