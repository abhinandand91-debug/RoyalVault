using System.Collections.Generic;
using SlotKit;

namespace SlotMathLab
{
    // Describes a SlotKit machine definition to the analysis; the only part of Slot Math Lab that knows SlotKit's types.
    // It lists every rule it does not translate yet, so no analysis silently ignores one.
    public sealed class SlotKitMachineSource : IMachineMathSource
    {
        private readonly MachineDefinition machine;

        public SlotKitMachineSource(MachineDefinition machine)
        {
            this.machine = machine ?? throw new MathInputException("A machine definition is needed.");
        }

        public MachineModel Describe()
        {
            MathInputException.ThrowIfAny(NegativePays());
            var symbols = new List<SymbolModel>(machine.Symbols.Length);
            foreach (SymbolDefinition symbol in machine.Symbols)
            {
                symbols.Add(new SymbolModel(symbol.Id, Role(symbol.Kind)));
            }

            return new MachineModel(machine.Name, machine.Rows, symbols, machine.Strips, machine.Paylines, Unmodelled(), Pays());
        }

        // The paytable must not hold negative line pays; they are reported, not clamped
        private List<string> NegativePays()
        {
            var problems = new List<string>();
            foreach (SymbolDefinition symbol in machine.Symbols)
            {
                if (symbol == null)
                {
                    problems.Add("A SlotKit symbol definition is missing.");
                    continue;
                }

                for (int count = 0; count < symbol.Pays.Length; count++)
                {
                    if (symbol.Pays[count] < 0)
                    {
                        problems.Add($"{symbol.Id} pays {symbol.Pays[count]} for {count}; line pays cannot be negative.");
                    }
                }
            }

            return problems;
        }

        private static SymbolRole Role(SymbolKind kind)
        {
            switch (kind)
            {
                case SymbolKind.Wild:
                    return SymbolRole.Wild;
                case SymbolKind.Scatter:
                    return SymbolRole.Scatter;
                case SymbolKind.Jackpot:
                    return SymbolRole.Jackpot;
                case SymbolKind.Regular:
                    return SymbolRole.Regular;
                default:
                    throw new MathInputException($"SlotKit symbol kind {(int)kind} has no Slot Math Lab role.");
            }
        }

        private PayRules Pays()
        {
            var awards = new List<ScatterAwardModel>(machine.ScatterAwards.Length);
            foreach (ScatterAward award in machine.ScatterAwards)
            {
                awards.Add(new ScatterAwardModel(award.Count, award.TotalBetMultiplier, award.FreeSpins));
            }

            var table = new List<IReadOnlyList<int>>(machine.Symbols.Length);
            foreach (SymbolDefinition symbol in machine.Symbols)
            {
                table.Add(symbol.Pays);
            }

            return new PayRules(new SlotKitLineEvaluator(machine), machine.FirstIndexOfKind(SymbolKind.Scatter), awards, table);
        }

        private List<string> Unmodelled()
        {
            var rules = new List<string>
            {
            };
            if (machine.ScatterAwards.Length > 0)
            {
                rules.Add("The value of the free spins that scatters award (only the number of spins is counted).");
            }

            if (machine.JackpotTiers.Length > 0)
            {
                rules.Add("Progressive jackpot tiers, seeds and contributions.");
            }

            if (machine.FreeSpinMultiplier != 1)
            {
                rules.Add($"Free spin win multiplier x{machine.FreeSpinMultiplier}.");
            }

            if (machine.ExpandingFreeSpinSymbol)
            {
                rules.Add("Expanding relic symbol during free spins.");
            }

            if (machine.RandomWilds != null && machine.RandomWilds.ChancePerMille > 0)
            {
                rules.Add("Random wilds on losing base-game spins.");
            }

            if (machine.Treasury.Enabled)
            {
                rules.Add("Treasury pick bonus.");
            }

            if (machine.Gamble.Enabled)
            {
                rules.Add("Gamble after a base-game win.");
            }

            return rules;
        }
    }
}
