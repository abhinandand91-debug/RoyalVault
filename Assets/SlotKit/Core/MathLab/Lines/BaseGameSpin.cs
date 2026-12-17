namespace SlotMathLab
{
    // The base-game pay of one set of stops, from the machine's line rule and scatter awards only; used by full
    // enumeration and Monte Carlo sampling. Pays are in line bets: total bet = line bet x paylines.
    public sealed class BaseGameSpin
    {
        private readonly MachineModel machine;
        private readonly int[] lineSymbols;

        public BaseGameSpin(MachineModel machine)
        {
            if (machine.Pays == null)
            {
                throw new MathInputException($"{machine.Name} has no pay rules.");
            }

            this.machine = machine;
            lineSymbols = new int[machine.Reels];
        }

        public long LinePay { get; private set; }
        public long ScatterPay { get; private set; }

        public long Total
        {
            get
            {
                return LinePay + ScatterPay;
            }
        }

        // Evaluates the stops and keeps the line and scatter pays
        public void Evaluate(int[] stops)
        {
            LinePay = 0;
            for (int payline = 0; payline < machine.PaylineCount; payline++)
            {
                for (int reel = 0; reel < machine.Reels; reel++)
                {
                    lineSymbols[reel] = machine.SymbolAt(reel, stops[reel], machine.PaylineRow(payline, reel));
                }

                if (machine.Pays.Lines.Evaluate(lineSymbols, out LineHit hit))
                {
                    PaylineAnalyzer.RequireValidHit(machine, hit);
                    LinePay = CreditMath.Add(LinePay, hit.Pay);
                }
            }

            ScatterPay = ScatterPayFor(stops);
        }

        private long ScatterPayFor(int[] stops)
        {
            if (machine.Pays.ScatterSymbol < 0)
            {
                return 0;
            }

            long scatters = 0;
            for (int reel = 0; reel < machine.Reels; reel++)
            {
                for (int row = 0; row < machine.Rows; row++)
                {
                    if (machine.SymbolAt(reel, stops[reel], row) == machine.Pays.ScatterSymbol)
                    {
                        scatters++;
                    }
                }
            }

            ScatterAwardModel award = machine.Pays.AwardFor(scatters);
            if (award == null)
            {
                return 0;
            }

            return CreditMath.Multiply(award.TotalBetMultiplier, machine.PaylineCount);
        }
    }
}
