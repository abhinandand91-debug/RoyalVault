using GameKit;
using UnityEngine.UIElements;

namespace RoyalVault.Unity
{
    // The console's UI Toolkit half: readouts, bet stepper, auto, menu and sound, plus the slots the uGUI spin button,
    // gamble offer and seal meter are placed over. Each look's stylesheet lays it out and gives it its art.
    [UxmlElement]
    public partial class RoyalVaultHud : VisualElement
    {
        public const string UssClass = "rv-hud";
        public const string AutoActiveClass = "rv-auto--active";

        private readonly CreditReadout balance = new CreditReadout();
        private readonly CreditReadout win = new CreditReadout();
        private readonly BetStepper bet = new BetStepper();
        private readonly PillButton auto = new PillButton();
        private readonly IconButton menu = new IconButton();
        private readonly IconButton sound = new IconButton();
        private readonly VisualElement spinSlot;
        private readonly VisualElement gambleSlot;
        private readonly VisualElement sealSlot;

        public RoyalVaultHud()
        {
            AddToClassList("gk-skin");
            AddToClassList(UssClass);
            pickingMode = PickingMode.Ignore;

            // Art Deco: a lacquer bar on the bottom edge with a double gold rule
            VisualElement bar = Part(this, "rv-bar");
            Part(bar, "rv-bar__rule");
            Part(bar, "rv-bar__inner-rule");

            // a full-width line through the middle of the screen; the controls hang from its centre like the old console's
            VisualElement band = Part(this, "rv-band");
            Part(band, "rv-deck-fill");
            VisualElement deck = Part(band, "rv-deck");
            Part(deck, "rv-deck__edge");
            Part(deck, "rv-deck__inner-line");
            VisualElement origin = Part(band, "rv-origin");
            Part(origin, "rv-spin-socket");

            balance.Caption = "BALANCE";
            win.Caption = "WIN";
            bet.Caption = "TOTAL BET";
            auto.Text = "AUTO";
            Place(origin, balance, "rv-balance");
            Part(origin, "rv-divider");
            Place(origin, win, "rv-win");
            Place(origin, bet, "rv-bet");
            Place(origin, auto, "rv-auto");
            Place(origin, menu, "rv-menu");
            Place(origin, sound, "rv-sound");
            spinSlot = Part(origin, "rv-spin-slot");
            gambleSlot = Part(origin, "rv-gamble-slot");
            sealSlot = Part(origin, "rv-seal-slot");
            spinSlot.name = "spin-slot";
            gambleSlot.name = "gamble-slot";
            sealSlot.name = "seal-slot";
        }

        public CreditReadout Balance => balance;
        public CreditReadout Win => win;
        public BetStepper Bet => bet;
        public PillButton Auto => auto;
        public IconButton Menu => menu;
        public IconButton Sound => sound;
        public VisualElement SpinSlot => spinSlot;
        public VisualElement GambleSlot => gambleSlot;
        public VisualElement SealSlot => sealSlot;

        private static VisualElement Part(VisualElement parent, string ussClass)
        {
            var part = new VisualElement();
            part.AddToClassList(ussClass);
            part.pickingMode = PickingMode.Ignore;
            parent.Add(part);
            return part;
        }

        private static void Place(VisualElement parent, VisualElement control, string ussClass)
        {
            control.AddToClassList(ussClass);
            parent.Add(control);
        }
    }
}
