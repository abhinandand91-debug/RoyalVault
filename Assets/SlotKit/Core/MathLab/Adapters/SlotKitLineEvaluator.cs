using SlotKit;

namespace SlotMathLab
{
    // The game's own payline rule (SlotKit's PaylineRule.BestRun), so the analysis never re-implements it
    public sealed class SlotKitLineEvaluator : ILineEvaluator
    {
        private readonly MachineDefinition machine;

        public SlotKitLineEvaluator(MachineDefinition machine)
        {
            this.machine = machine;
        }

        public string Description
        {
            get
            {
                return "SlotKit PaylineRule.BestRun: the better of a run of leading wilds paying as wilds, or the first non-wild symbol extended left to right by wilds; a scatter or jackpot symbol as the first non-wild leaves only the wild run.";
            }
        }

        public bool Evaluate(int[] symbols, out LineHit hit)
        {
            bool pays = PaylineRule.BestRun(machine, symbols, out int symbol, out int count, out int pay);
            hit = new LineHit { Symbol = symbol, Count = count, Pay = pay };
            return pays;
        }
    }
}
