using System;
using System.Collections.Generic;

namespace SlotMathLab
{
    // What a symbol does, as far as the analysis needs to know
    public enum SymbolRole
    {
        Regular,
        Wild,
        Scatter,
        Jackpot,
    }

    public sealed class SymbolModel
    {
        public readonly string Id;
        public readonly SymbolRole Role;

        public SymbolModel(string id, SymbolRole role)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new MathInputException("A symbol needs an identifier.");
            }

            if (!Enum.IsDefined(typeof(SymbolRole), role))
            {
                throw new MathInputException($"Symbol {id} has an unknown role {(int)role}.");
            }

            Id = id;
            Role = role;
        }

        public override string ToString()
        {
            return Id;
        }
    }

    // A read-only copy of a machine's mathematical configuration; nothing done to it can change the source machine
    public sealed class MachineModel
    {
        public readonly string Name;
        public readonly int Rows;
        public readonly IReadOnlyList<SymbolModel> Symbols;
        // Rules the source has that this model does not describe yet; an analysis must not assume them away
        public readonly IReadOnlyList<string> UnmodelledRules;
        // How the base game pays, or null when the source did not describe it
        public readonly PayRules Pays;

        private readonly int[][] strips;
        private readonly int[][] paylines;

        public MachineModel(string name, int rows, IReadOnlyList<SymbolModel> symbols, IReadOnlyList<IReadOnlyList<int>> strips, IReadOnlyList<IReadOnlyList<int>> paylines, IReadOnlyList<string> unmodelledRules, PayRules pays = null)
        {
            List<string> problems = MachineValidation.Check(rows, symbols, strips, paylines);
            if (string.IsNullOrWhiteSpace(name))
            {
                problems.Insert(0, "The machine needs a name.");
            }

            if (problems.Count == 0)
            {
                problems.AddRange(MachineValidation.CheckPays(rows, symbols, strips.Count, pays));
            }

            MathInputException.ThrowIfAny(problems);
            Pays = pays;
            Name = name;
            Rows = rows;
            Symbols = ReadOnly.Copy(symbols);
            this.strips = Copy(strips);
            this.paylines = Copy(paylines ?? new IReadOnlyList<int>[0]);
            UnmodelledRules = ReadOnly.Copy(unmodelledRules);
        }

        public int Reels
        {
            get
            {
                return strips.Length;
            }
        }

        public int PaylineCount
        {
            get
            {
                return paylines.Length;
            }
        }

        public int StripLength(int reel)
        {
            RequireReel(reel);
            return strips[reel].Length;
        }

        // The symbol index at a place on a reel's strip, wrapping around its end
        public int SymbolOnStrip(int reel, int position)
        {
            RequireReel(reel);
            int length = strips[reel].Length;
            int wrapped = ((position % length) + length) % length;
            return strips[reel][wrapped];
        }

        // The symbol a reel shows in a row (0 = top) when it stops at stop; the window wraps around the strip
        public int SymbolAt(int reel, int stop, int row)
        {
            RequireReel(reel);
            if (stop < 0 || stop >= strips[reel].Length || row < 0 || row >= Rows)
            {
                throw new MathInputException($"Stop {stop}, row {row + 1} is outside reel {reel + 1} of {Name} ({strips[reel].Length} stops, {Rows} rows).");
            }

            return SymbolOnStrip(reel, stop + row);
        }

        // The row a payline crosses on a reel
        public int PaylineRow(int payline, int reel)
        {
            RequireReel(reel);
            if (payline < 0 || payline >= paylines.Length)
            {
                throw new MathInputException($"Payline {payline + 1} is not on {Name}.");
            }

            return paylines[payline][reel];
        }

        private void RequireReel(int reel)
        {
            if (reel < 0 || reel >= strips.Length)
            {
                throw new MathInputException($"Reel {reel + 1} is not on {Name}.");
            }
        }

        public int SymbolIndex(string id)
        {
            for (int symbolIndex = 0; symbolIndex < Symbols.Count; symbolIndex++)
            {
                if (Symbols[symbolIndex].Id == id)
                {
                    return symbolIndex;
                }
            }

            return -1;
        }

        private static int[][] Copy(IReadOnlyList<IReadOnlyList<int>> rows)
        {
            var copy = new int[rows.Count][];
            for (int rowIndex = 0; rowIndex < rows.Count; rowIndex++)
            {
                copy[rowIndex] = new int[rows[rowIndex].Count];
                for (int valueIndex = 0; valueIndex < copy[rowIndex].Length; valueIndex++)
                {
                    copy[rowIndex][valueIndex] = rows[rowIndex][valueIndex];
                }
            }

            return copy;
        }
    }

    // Anything that can describe a machine to the analysis, such as an adapter over a game's own definition
    public interface IMachineMathSource
    {
        MachineModel Describe();
    }

    // Checks on a machine model; returns every problem found, empty when it is sound
    public static class MachineValidation
    {
        public static List<string> Check(int rows, IReadOnlyList<SymbolModel> symbols, IReadOnlyList<IReadOnlyList<int>> strips, IReadOnlyList<IReadOnlyList<int>> paylines)
        {
            var problems = new List<string>();
            if (rows < 1)
            {
                problems.Add($"The window has {rows} rows; it needs at least one.");
            }

            if (symbols == null || symbols.Count == 0)
            {
                problems.Add("The machine has no symbols.");
                return problems;
            }

            CheckSymbols(symbols, problems);

            if (strips == null || strips.Count == 0)
            {
                problems.Add("The machine has no reels.");
                return problems;
            }

            CheckStrips(rows, symbols.Count, strips, problems);
            CheckPaylines(rows, strips.Count, paylines, problems);
            return problems;
        }

        // Pay rules against the machine they pay on; empty when sound or absent
        public static List<string> CheckPays(int rows, IReadOnlyList<SymbolModel> symbols, int reels, PayRules pays)
        {
            var problems = new List<string>();
            if (pays == null)
            {
                return problems;
            }

            int scatter = pays.ScatterSymbol;
            if (scatter < -1 || scatter >= symbols.Count)
            {
                problems.Add($"Scatter symbol index {scatter} is not on the machine.");
            }
            else if (scatter >= 0 && symbols[scatter].Role != SymbolRole.Scatter)
            {
                problems.Add($"Symbol {symbols[scatter].Id} is the scatter but its role is {symbols[scatter].Role}.");
            }

            if (scatter < 0 && pays.ScatterAwards.Count > 0)
            {
                problems.Add("The machine has scatter awards but no scatter symbol.");
            }

            int cells = rows * reels;
            foreach (ScatterAwardModel award in pays.ScatterAwards)
            {
                if (award.Count > cells)
                {
                    problems.Add($"A scatter award needs {award.Count} scatters, more than the {cells} cells of the window.");
                }
            }

            return problems;
        }

        private static void CheckSymbols(IReadOnlyList<SymbolModel> symbols, List<string> problems)
        {
            var seen = new HashSet<string>();
            for (int symbolIndex = 0; symbolIndex < symbols.Count; symbolIndex++)
            {
                if (symbols[symbolIndex] == null)
                {
                    problems.Add($"Symbol {symbolIndex} is missing.");
                }
                else if (!seen.Add(symbols[symbolIndex].Id))
                {
                    problems.Add($"Symbol id {symbols[symbolIndex].Id} is used twice.");
                }
            }
        }

        private static void CheckStrips(int rows, int symbolCount, IReadOnlyList<IReadOnlyList<int>> strips, List<string> problems)
        {
            for (int reel = 0; reel < strips.Count; reel++)
            {
                if (strips[reel] == null || strips[reel].Count < Math.Max(1, rows))
                {
                    problems.Add($"Reel {reel + 1} has fewer symbols than rows.");
                    continue;
                }

                foreach (int symbol in strips[reel])
                {
                    if (symbol < 0 || symbol >= symbolCount)
                    {
                        problems.Add($"Reel {reel + 1} uses unknown symbol index {symbol}.");
                        break;
                    }
                }
            }
        }

        private static void CheckPaylines(int rows, int reels, IReadOnlyList<IReadOnlyList<int>> paylines, List<string> problems)
        {
            if (paylines == null)
            {
                return;
            }

            for (int payline = 0; payline < paylines.Count; payline++)
            {
                if (paylines[payline] == null || paylines[payline].Count != reels)
                {
                    problems.Add($"Payline {payline + 1} does not cross every reel.");
                    continue;
                }

                foreach (int row in paylines[payline])
                {
                    if (row < 0 || row >= rows)
                    {
                        problems.Add($"Payline {payline + 1} uses row {row}, outside the window.");
                        break;
                    }
                }
            }
        }
    }
}
