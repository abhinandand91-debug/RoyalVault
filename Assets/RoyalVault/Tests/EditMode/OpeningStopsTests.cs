using NUnit.Framework;
using RoyalVault.Core;
using SlotKit;

namespace RoyalVault.Tests
{
    // The first screen must look rich without ever looking like a win
    public sealed class OpeningStopsTests
    {
        [Test]
        public void TheOpeningScreenWinsNothingAndHidesTheTriggers()
        {
            MachineDefinition machine = MachinePresets.RoyalVault5x3();
            int scatter = machine.FirstIndexOfKind(SymbolKind.Scatter);
            int crown = machine.FirstIndexOfKind(SymbolKind.Jackpot);

            int[] stops = OpeningStops.Pick(machine, symbol => symbol == scatter || symbol == crown ? -1 : 1);

            Assert.IsNotNull(stops);
            SpinOutcome outcome = new SpinEngine(machine, null).Evaluate(stops, 1);
            Assert.IsEmpty(outcome.LineWins);
            Assert.IsEmpty(outcome.Grid.PositionsOf(scatter));
            Assert.IsEmpty(outcome.Grid.PositionsOf(crown));
        }
    }
}
