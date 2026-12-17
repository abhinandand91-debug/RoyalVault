using System.Collections.Generic;

namespace SlotMathLab
{
    // One spin's window that features may change (random wilds), evaluated with the machine's own line rule
    internal sealed class FeatureGrid
    {
        private readonly MachineModel machine;
        private readonly int[,] cells;
        private readonly int[] lineSymbols;

        public FeatureGrid(MachineModel machine)
        {
            if (machine.Pays == null)
            {
                throw new MathInputException($"{machine.Name} has no pay rules.");
            }

            this.machine = machine;
            cells = new int[machine.Reels, machine.Rows];
            lineSymbols = new int[machine.Reels];
        }

        public int this[int reel, int row]
        {
            get
            {
                return cells[reel, row];
            }
            set
            {
                cells[reel, row] = value;
            }
        }

        public void Fill(int[] stops)
        {
            for (int reel = 0; reel < machine.Reels; reel++)
            {
                for (int row = 0; row < machine.Rows; row++)
                {
                    cells[reel, row] = machine.SymbolAt(reel, stops[reel], row);
                }
            }
        }

        // Sum of every payline's win, in line bets
        public long LinePay()
        {
            long pay = 0;
            for (int payline = 0; payline < machine.PaylineCount; payline++)
            {
                for (int reel = 0; reel < machine.Reels; reel++)
                {
                    lineSymbols[reel] = cells[reel, machine.PaylineRow(payline, reel)];
                }

                if (machine.Pays.Lines.Evaluate(lineSymbols, out LineHit hit))
                {
                    PaylineAnalyzer.RequireValidHit(machine, hit);
                    pay = CreditMath.Add(pay, hit.Pay);
                }
            }

            return pay;
        }

        public int Count(int symbol)
        {
            int count = 0;
            for (int reel = 0; reel < machine.Reels; reel++)
            {
                count += CountOnReel(symbol, reel);
            }

            return count;
        }

        public int CountOnReel(int symbol, int reel)
        {
            int count = 0;
            for (int row = 0; row < machine.Rows; row++)
            {
                if (cells[reel, row] == symbol)
                {
                    count++;
                }
            }

            return count;
        }

        // Every listed reel shows the symbol at least once
        public bool OnEveryReel(int symbol, IReadOnlyList<int> reels)
        {
            foreach (int reel in reels)
            {
                if (CountOnReel(symbol, reel) == 0)
                {
                    return false;
                }
            }

            return true;
        }

        // Cells holding regular symbols, as reel * rows + row
        public void RegularCells(List<int> into)
        {
            into.Clear();
            for (int reel = 0; reel < machine.Reels; reel++)
            {
                for (int row = 0; row < machine.Rows; row++)
                {
                    if (machine.Symbols[cells[reel, row]].Role == SymbolRole.Regular)
                    {
                        into.Add(reel * machine.Rows + row);
                    }
                }
            }
        }

        public void SetCell(int cell, int symbol)
        {
            cells[cell / machine.Rows, cell % machine.Rows] = symbol;
        }

        public int GetCell(int cell)
        {
            return cells[cell / machine.Rows, cell % machine.Rows];
        }
    }
}
