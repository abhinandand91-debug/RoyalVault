using System.Collections.Generic;
using GameKit;
using SlotKit;
using UnityEngine.UIElements;

namespace RoyalVault.Unity
{
    // Every paying symbol on a card with its pays in credits: wild and premiums on top, gems next, card royals below
    public static class PaytableSymbolsPage
    {
        public static List<PayValues> Build(VisualElement page, MachineDefinition machine, ThemeDefinition theme)
        {
            var values = new List<PayValues>();
            List<SymbolDefinition> paying = PayingSymbols(machine);
            List<SymbolDefinition> premiums = paying.FindAll(symbol => Tier(symbol, theme) == 0);
            List<SymbolDefinition> gems = paying.FindAll(symbol => Tier(symbol, theme) == 1);
            List<SymbolDefinition> royals = paying.FindAll(symbol => Tier(symbol, theme) == 2);

            Row(page, premiums, theme, "premium", values);
            Row(page, gems, theme, "gem", values);
            Row(page, royals, theme, "royal", values);
            return values;
        }

        // 0 = wild and treasures, 1 = gems, 2 = card royals
        private static int Tier(SymbolDefinition symbol, ThemeDefinition theme)
        {
            SymbolStyle style = theme.Symbol(symbol.Id) != null ? theme.Symbol(symbol.Id).style : SymbolStyle.Card;
            if (style == SymbolStyle.Card)
            {
                return 2;
            }

            return style == SymbolStyle.Gem ? 1 : 0;
        }

        // Regular symbols and wilds that appear on the reels, best paying first
        private static List<SymbolDefinition> PayingSymbols(MachineDefinition machine)
        {
            var paying = new List<SymbolDefinition>();
            for (int symbolIndex = 0; symbolIndex < machine.Symbols.Length; symbolIndex++)
            {
                SymbolDefinition symbol = machine.Symbols[symbolIndex];
                bool pays = symbol.Kind == SymbolKind.Regular || symbol.Kind == SymbolKind.Wild;
                if (pays && OnReels(machine, symbolIndex))
                {
                    paying.Add(symbol);
                }
            }

            paying.Sort((left, right) => right.Pays[right.Pays.Length - 1].CompareTo(left.Pays[left.Pays.Length - 1]));
            return paying;
        }

        private static bool OnReels(MachineDefinition machine, int symbol)
        {
            foreach (int[] strip in machine.Strips)
            {
                if (System.Array.IndexOf(strip, symbol) >= 0)
                {
                    return true;
                }
            }

            return false;
        }

        // One centred row of cards; the stylesheet places and sizes it by its kind (premium, gem or royal)
        private static void Row(VisualElement page, List<SymbolDefinition> symbols, ThemeDefinition theme, string kind, List<PayValues> values)
        {
            VisualElement row = RoyalVaultPaytable.Box(page, "rv-pay-row", "rv-pay-row--" + kind);
            foreach (SymbolDefinition symbol in symbols)
            {
                values.Add(Card(row, symbol, theme, kind));
            }
        }

        private static PayValues Card(VisualElement row, SymbolDefinition symbol, ThemeDefinition theme, string kind)
        {
            VisualElement card = RoyalVaultPaytable.Box(row, "rv-card", "rv-pay-card", "rv-pay-card--" + kind);
            card.EnableInClassList("rv-pay-card--wild", symbol.Kind == SymbolKind.Wild);
            RoyalVaultPaytable.Box(card, "rv-glow", "rv-pay-card__glow");
            VisualElement icon = RoyalVaultPaytable.Box(card, "rv-symbol-icon", "rv-pay-card__icon");
            icon.style.backgroundImage = new StyleBackground(theme.Symbol(symbol.Id)?.sprite);
            RoyalVaultPaytable.Text(card, theme.SymbolName(symbol.Id, DisplayName(symbol)), "gk-font-label", "rv-pay-card__name");
            return new PayValues(symbol, card);
        }

        // "vault_key" reads as "VAULT KEY"; card royals show only their letter
        private static string DisplayName(SymbolDefinition symbol)
        {
            string id = symbol.Id.StartsWith("card_") ? symbol.Id.Substring(5) : symbol.Id;
            return id.Replace('_', ' ').ToUpperInvariant();
        }
    }
}
