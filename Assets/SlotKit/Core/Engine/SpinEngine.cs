using System;

namespace SlotKit
{
    // Decides spins: a random stop on every reel, the grid it shows and everything that grid wins
    public sealed class SpinEngine
    {
        private readonly MachineDefinition machine;
        private readonly IRandom random;
        private readonly WinEvaluator evaluator;

        // When set, the next spin stops here instead of at random, then this is cleared
        private int[] forcedStops;

        public SpinEngine(MachineDefinition machine, IRandom random, WinEvaluator evaluator = null)
        {
            this.machine = machine;
            this.random = random;
            this.evaluator = evaluator ?? WinEvaluator.Standard();
        }

        public MachineDefinition Machine
        {
            get
            {
                return machine;
            }
        }

        // True while a forced result is waiting for the next spin
        public bool HasForcedStops
        {
            get
            {
                return forcedStops != null;
            }
        }

        // The next spin stops at these reel positions instead of at random, once (showcase mode and tests).
        // Positions past the end of a strip wrap around.
        public void ForceNextStops(int[] stops)
        {
            if (stops == null)
            {
                throw new ArgumentNullException(nameof(stops));
            }

            if (stops.Length != machine.Reels)
            {
                throw new ArgumentException("Expected one stop per reel (" + machine.Reels + "), got " + stops.Length + ".", nameof(stops));
            }

            forcedStops = (int[])stops.Clone();
        }

        // Drops a forced result that has not been spun yet
        public void ClearForcedStops()
        {
            forcedStops = null;
        }

        public SpinOutcome Spin(long lineBet)
        {
            int[] stops = new int[machine.Reels];
            for (int reel = 0; reel < machine.Reels; reel++)
            {
                stops[reel] = forcedStops != null ? forcedStops[reel] % machine.Strips[reel].Length : random.Next(machine.Strips[reel].Length);
            }

            forcedStops = null;
            return Evaluate(stops, lineBet);
        }

        // The outcome of given stops, without randomness
        public SpinOutcome Evaluate(int[] stops, long lineBet)
        {
            SymbolGrid grid = SymbolGrid.FromStops(machine, stops);
            var outcome = new SpinOutcome(stops, grid, lineBet, lineBet * machine.Paylines.Length);
            evaluator.Evaluate(machine, outcome);
            return outcome;
        }
    }
}
