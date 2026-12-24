using System.Text;
using SlotKit;
using UnityEngine.UIElements;

namespace RoyalVault.Unity
{
    // The special symbols side by side: the wild, the Vault Seal's free spins and the Crown's jackpots
    public static class PaytableFeaturesPage
    {
        // The old text's line pitch: Cormorant Garamond's own at 19 px, drawn in a little
        private const string BodyPitch = "<line-height=22.25px>";

        public static void Build(VisualElement page, MachineDefinition machine, ThemeDefinition theme)
        {
            VisualElement cards = RoyalVaultPaytable.Box(page, "rv-features");
            Panel(cards, theme, IdOf(machine, SymbolKind.Wild), "WILD", WildText());
            Panel(cards, theme, IdOf(machine, SymbolKind.Scatter), "VAULT SEAL", SealText(machine));
            Panel(cards, theme, IdOf(machine, SymbolKind.Jackpot), "CROWN JACKPOTS", CrownText(machine));
            VisualElement notes = RoyalVaultPaytable.Box(page, "rv-notes");
            if (machine.Treasury.Enabled)
            {
                string note = "A Vault Key on reels 1, 3 and 5 opens the Treasury: pick urns for credits, a multiplier or an ankh's shield, "
                              + "until the guardian's eye is found.";
                RoyalVaultPaytable.Text(notes, note, "gk-font-body", "rv-note");
            }

            if (machine.Gamble.Enabled)
            {
                string note = "After a win, gamble it on Ruby's Last Hand: call a colour to double it or a suit to quadruple it, up to "
                              + machine.Gamble.MaxRounds + " times.";
                RoyalVaultPaytable.Text(notes, note, "gk-font-body", "rv-note");
            }
        }

        private static string IdOf(MachineDefinition machine, SymbolKind kind)
        {
            foreach (SymbolDefinition symbol in machine.Symbols)
            {
                if (symbol.Kind == kind)
                {
                    return symbol.Id;
                }
            }

            return null;
        }

        private static void Panel(VisualElement cards, ThemeDefinition theme, string symbolId, string heading, string body)
        {
            VisualElement card = RoyalVaultPaytable.Box(cards, "rv-card", "rv-feature");
            RoyalVaultPaytable.Box(card, "rv-glow", "rv-feature__glow");
            VisualElement icon = RoyalVaultPaytable.Box(card, "rv-symbol-icon", "rv-feature__icon");
            icon.style.backgroundImage = new StyleBackground(symbolId != null ? theme.Symbol(symbolId)?.sprite : null);
            RoyalVaultPaytable.Text(card, heading, "gk-font-heading", "rv-feature__heading");
            RoyalVaultPaytable.Box(card, "rv-feature__rule");
            RoyalVaultPaytable.Text(card, BodyPitch + body, "gk-font-body", "rv-feature__body");
        }

        private static string WildText()
        {
            return "Stands in for every symbol except the Vault Seal and the Crown, completing the best win on each line.\n\n" +
                   "<color=#E8C77A>A line of wilds pays the top prize.</color>";
        }

        private static string SealText(MachineDefinition machine)
        {
            var text = new StringBuilder();
            foreach (ScatterAward award in machine.ScatterAwards)
            {
                text.Append("<color=#E8C77A>").Append(award.Count).Append(" seals</color>  ")
                    .Append(award.FreeSpins).Append(" free spins + ").Append(award.TotalBetMultiplier).Append("× bet\n");
            }

            text.Append("\nSeals pay anywhere.");
            if (machine.ExpandingFreeSpinSymbol)
            {
                text.Append(" Each round reveals a <color=#E8C77A>Sealed Relic</color> that covers whole reels and pays on every line.");
            }

            if (machine.FreeSpinMultiplier > 1)
            {
                text.Append(" Every free spin win is multiplied by ").Append(machine.FreeSpinMultiplier).Append('.');
            }

            return text.ToString();
        }

        private static string CrownText(MachineDefinition machine)
        {
            var text = new StringBuilder();
            for (int index = machine.JackpotTiers.Length - 1; index >= 0; index--)
            {
                JackpotTierDefinition tier = machine.JackpotTiers[index];
                text.Append("<color=#E8C77A>").Append(tier.SymbolCount).Append(" crowns</color>  ").Append(tier.Name).Append(" jackpot\n");
            }

            text.Append("\nCrowns count anywhere on the reels. Jackpots grow with every bet until won.");
            return text.ToString();
        }
    }
}
