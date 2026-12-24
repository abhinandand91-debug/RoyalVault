using System.Collections.Generic;
using GameKit;
using SlotKit;
using UnityEngine.UIElements;

namespace RoyalVault.Unity
{
    // A symbol's pays in credits at the current line bet, one row per count, best count first
    public sealed class PayValues
    {
        private readonly List<Label> values = new List<Label>();
        private readonly List<long> pays = new List<long>();

        public PayValues(SymbolDefinition symbol, VisualElement card)
        {
            VisualElement rows = RoyalVaultPaytable.Box(card, "rv-pay-card__rows");
            for (int count = symbol.Pays.Length - 1; count >= 0; count--)
            {
                if (symbol.Pays[count] <= 0)
                {
                    continue;
                }

                VisualElement row = RoyalVaultPaytable.Box(rows, "rv-pay-card__row");
                RoyalVaultPaytable.Text(row, count + "×", "gk-font-heading", "rv-pay-card__count");
                values.Add(RoyalVaultPaytable.Text(row, "", "gk-font-heading", "rv-pay-card__value"));
                pays.Add(symbol.Pays[count]);
            }
        }

        // The rows' texts, best count first, for tests
        public IReadOnlyList<Label> Values => values;

        public void Write(long lineBet)
        {
            for (int rowIndex = 0; rowIndex < values.Count; rowIndex++)
            {
                values[rowIndex].text = NumberFormat.Credits(pays[rowIndex] * lineBet);
            }
        }
    }
}
