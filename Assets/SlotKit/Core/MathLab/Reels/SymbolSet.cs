using System.Collections.Generic;

namespace SlotMathLab
{
    // Symbols that count as a match together, such as "ruby" or "ruby or wild"
    public sealed class SymbolSet
    {
        public readonly string Name;
        public readonly IReadOnlyList<int> Symbols;

        private SymbolSet(string name, List<int> symbols)
        {
            Name = name;
            Symbols = ReadOnly.Copy(symbols);
        }

        // The named symbols of a machine; every id must be on it
        public static SymbolSet Of(MachineModel machine, params string[] ids)
        {
            var symbols = new List<int>(ids.Length);
            var problems = new List<string>();
            foreach (string id in ids)
            {
                int symbol = machine.SymbolIndex(id);
                if (symbol < 0)
                {
                    problems.Add($"{machine.Name} has no symbol {id}.");
                }
                else if (!symbols.Contains(symbol))
                {
                    symbols.Add(symbol);
                }
            }

            if (symbols.Count == 0 && problems.Count == 0)
            {
                problems.Add("A symbol set needs at least one symbol.");
            }

            MathInputException.ThrowIfAny(problems);
            return new SymbolSet(string.Join(" or ", ids), symbols);
        }

        public static SymbolSet Single(MachineModel machine, int symbol)
        {
            if (symbol < 0 || symbol >= machine.Symbols.Count)
            {
                throw new MathInputException($"Symbol index {symbol} is not on {machine.Name}.");
            }

            return new SymbolSet(machine.Symbols[symbol].Id, new List<int> { symbol });
        }

        public bool Contains(int symbol)
        {
            foreach (int member in Symbols)
            {
                if (member == symbol)
                {
                    return true;
                }
            }

            return false;
        }

        public override string ToString()
        {
            return Name;
        }
    }
}
