using System.Collections.Generic;
using GameKit;
using PrimeTween;
using SlotKit;
using UnityEngine;
using UnityEngine.UIElements;

namespace RoyalVault.Unity
{
    // The pay table window: symbols, features and paylines on tabs, written from the machine so it always matches the maths
    public sealed class PaytableView : ToolkitDialogView
    {
        private const float PageFadeSeconds = 0.18f;

        private readonly List<PayValues> pays = new List<PayValues>();
        private RoyalVaultPaytable window;
        private BetModel bet;
        private Label betNote;
        private Tween pageFade;

        // The window's element, for tests and tools
        public RoyalVaultPaytable Window
        {
            get
            {
                if (window == null)
                {
                    window = new RoyalVaultPaytable();
                }

                return window;
            }
        }

        // Each paying symbol's values, best paying first within its row, for tests
        public IReadOnlyList<PayValues> Pays => pays;
        protected override VisualElement Element => Window;

        //--------- Unity Methods ------
        protected override void Awake()
        {
            base.Awake();
            Window.CloseButton.Clicked += Close;
            Window.TabPressed += ShowTab;
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            pageFade.Stop();
        }

        //--------- Unity Methods ------
        public void Build(MachineDefinition machine, ThemeDefinition theme, BetModel betModel)
        {
            bet = betModel;
            Clear();
            pays.AddRange(PaytableSymbolsPage.Build(Window.Symbols, machine, theme));
            betNote = RoyalVaultPaytable.Text(Window.Symbols, "", "gk-font-body", "rv-note", "rv-note--bet");
            PaytableFeaturesPage.Build(Window.Features, machine, theme);
            PaytableLinesPage.Build(Window.Paylines, machine);
            ShowPage(0, false);
        }

        public void Open()
        {
            if (!IsOpen)
            {
                Present();
            }
        }

        public void Close()
        {
            RequestClose();
        }

        // The pays are written for the bet being played as the window opens
        protected override void OnOpening()
        {
            base.OnOpening();
            WriteValues();
        }

        // Shows the tab at index; the tab buttons and the screenshot test call it
        public void ShowPage(int index, bool animate = true)
        {
            int shown = Mathf.Clamp(index, 0, Window.PageCount - 1);
            pageFade.Stop();
            Window.ShowPage(shown);
            VisualElement page = Window.Page(shown);
            if (animate)
            {
                pageFade = ToolkitMotion.Fade(page, 0f, 1f, PageFadeSeconds, Ease.OutCubic);
            }
            else
            {
                page.style.opacity = 1f;
            }
        }

        private void ShowTab(int index)
        {
            ShowPage(index);
        }

        // Pays in credits at the bet being played now
        private void WriteValues()
        {
            if (bet == null)
            {
                return;
            }

            foreach (PayValues values in pays)
            {
                values.Write(bet.LineBet);
            }

            betNote.text = "Wins in credits at your line bet of " + NumberFormat.Credits(bet.LineBet) + " (total bet "
                           + NumberFormat.Credits(bet.TotalBet) + "). Line wins pay left to right.";
        }

        private void Clear()
        {
            for (int pageIndex = 0; pageIndex < Window.PageCount; pageIndex++)
            {
                Window.Page(pageIndex).Clear();
            }

            pays.Clear();
        }
    }
}
