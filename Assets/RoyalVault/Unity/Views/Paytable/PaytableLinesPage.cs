using SlotKit;
using UnityEngine.UIElements;

namespace RoyalVault.Unity
{
    // Every payline as a small grid of the reels with its cells lit
    public static class PaytableLinesPage
    {
        public static void Build(VisualElement page, MachineDefinition machine)
        {
            VisualElement lines = RoyalVaultPaytable.Box(page, "rv-lines");
            for (int paylineIndex = 0; paylineIndex < machine.Paylines.Length; paylineIndex++)
            {
                Line(lines, machine, paylineIndex);
            }

            string note = "Wins pay left to right from the first reel, on all " + machine.Paylines.Length + " lines. Only the highest win on each line pays.";
            RoyalVaultPaytable.Text(page, note, "gk-font-body", "rv-note", "rv-note--lines");
        }

        private static void Line(VisualElement lines, MachineDefinition machine, int index)
        {
            VisualElement card = RoyalVaultPaytable.Box(lines, "rv-card", "rv-line");
            RoyalVaultPaytable.Text(card, (index + 1).ToString(), "gk-font-heading", "rv-line__number");
            VisualElement grid = RoyalVaultPaytable.Box(card, "rv-line__grid");
            int[] rows = machine.Paylines[index];
            for (int reel = 0; reel < machine.Reels; reel++)
            {
                VisualElement column = RoyalVaultPaytable.Box(grid, "rv-line__reel");
                for (int row = 0; row < machine.Rows; row++)
                {
                    VisualElement cell = RoyalVaultPaytable.Box(column, "rv-line__cell");
                    cell.EnableInClassList("rv-line__cell--lit", rows[reel] == row);
                }
            }
        }
    }
}
