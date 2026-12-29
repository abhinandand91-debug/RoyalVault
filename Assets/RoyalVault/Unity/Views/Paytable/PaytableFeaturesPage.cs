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
            Panel(cards, theme, IdOf(machine, SymbolKind.Wild), "WILD", WildText(theme.words));
            Panel(cards, theme, IdOf(machine, SymbolKind.Scatter), theme.words.scatterHeading, SealText(machine, theme.words));
            Panel(cards, theme, IdOf(machine, SymbolKind.Jackpot), theme.words.jackpotHeading, CrownText(machine, theme.words));
            VisualElement notes = RoyalVaultPaytable.Box(page, "rv-notes");
            if (machine.Treasury.Enabled)
            {
                RoyalVaultPaytable.Text(notes, theme.words.treasuryRule, "gk-font-body", "rv-note");
            }

            if (machine.Gamble.Enabled)
            {
                string note = "After a win, gamble it on " + theme.words.gambleName + ": call a colour to double it or a suit to quadruple it, up to "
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

        private static string WildText(ThemeWords words)
        {
            return words.wildRule + "\n\n" +
                   "<color=#E8C77A>A line of wilds pays the top prize.</color>";
        }

        private static string SealText(MachineDefinition machine, ThemeWords words)
        {
            var text = new StringBuilder();
            foreach (ScatterAward award in machine.ScatterAwards)
            {
                text.Append("<color=#E8C77A>").Append(award.Count).Append(' ').Append(words.scatterPlural).Append("</color>  ")
                    .Append(award.FreeSpins).Append(" free spins + ").Append(award.TotalBetMultiplier).Append("× bet\n");
            }

            text.Append('\n').Append(words.scatterRule);
            if (machine.ExpandingFreeSpinSymbol)
            {
                text.Append(" Each round reveals a <color=#E8C77A>").Append(words.relicName).Append("</color> that covers whole reels and pays on every line.");
            }

            if (machine.FreeSpinMultiplier > 1)
            {
                text.Append(" Every free spin win is multiplied by ").Append(machine.FreeSpinMultiplier).Append('.');
            }

            return text.ToString();
        }

        private static string CrownText(MachineDefinition machine, ThemeWords words)
        {
            var text = new StringBuilder();
            for (int index = machine.JackpotTiers.Length - 1; index >= 0; index--)
            {
                JackpotTierDefinition tier = machine.JackpotTiers[index];
                text.Append("<color=#E8C77A>").Append(tier.SymbolCount).Append(' ').Append(words.jackpotPlural).Append("</color>  ").Append(tier.Name).Append(" jackpot\n");
            }

            text.Append('\n').Append(words.jackpotRule).Append(" Jackpots grow with every bet until won.");
            return text.ToString();
        }
    }
}
