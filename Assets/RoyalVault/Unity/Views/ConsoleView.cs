using System;
using GameKit;
using SlotKit;
using UnityEngine.UI;
using UnityEngine;
using UnityEngine.UIElements;
using Button = UnityEngine.UI.Button;

namespace RoyalVault.Unity
{
    // The control console: balance and win readouts, the bet stepper, auto play, spin, menu and sound.
    // The readouts and small buttons are UI Toolkit (RoyalVaultHud); spin, the gamble offer and the seal meter stay uGUI,
    // placed over the HUD's slots.
    public sealed class ConsoleView : MonoBehaviour
    {
        [Tooltip("The HUD panel the readouts, bet stepper, auto, menu and sound draw in")]
        [SerializeField]
        private UIDocument document;
        [SerializeField]
        private SpinButtonView spin;
        [SerializeField]
        private PanelSlotAnchor spinAnchor;
        [Tooltip("Offered after a base-game win: double or nothing on Ruby's Last Hand")]
        [SerializeField]
        private Button gamble;
        [SerializeField]
        private AttentionHighlight gambleHighlight;
        [SerializeField]
        private PanelSlotAnchor gambleAnchor;
        [SerializeField]
        private PanelSlotAnchor sealAnchor;

        private RoyalVaultHud hud;

        public RectTransform SpinButtonRect => (RectTransform)spin.transform;
        // The UI Toolkit half, for tests and tools
        public RoyalVaultHud Hud
        {
            get
            {
                if (hud == null)
                {
                    hud = new RoyalVaultHud();
                }

                return hud;
            }
        }

        public event Action SpinPressed;
        public event Action BetDownPressed;
        public event Action BetUpPressed;
        public event Action AutoPressed;
        public event Action MenuPressed;
        public event Action SoundPressed;
        public event Action GamblePressed;

        //--------- Unity Methods ------
        private void Awake()
        {
            spin.Pressed += () => SpinPressed?.Invoke();
            Hud.Bet.DownPressed += () => BetDownPressed?.Invoke();
            Hud.Bet.UpPressed += () => BetUpPressed?.Invoke();
            Hud.Auto.Clicked += () => AutoPressed?.Invoke();
            Hud.Menu.Clicked += () => MenuPressed?.Invoke();
            Hud.Sound.Clicked += () => SoundPressed?.Invoke();
            Follow(spinAnchor, Hud.SpinSlot);
            Follow(gambleAnchor, Hud.GambleSlot);
            Follow(sealAnchor, Hud.SealSlot);
            if (gamble != null)
            {
                gamble.onClick.AddListener(() => GamblePressed?.Invoke());
                OfferGamble(false);
            }
        }

        private void OnEnable()
        {
            ToolkitPanel.Attach(document, Hud);
        }

        private void Start()
        {
            ToolkitPanel.Attach(document, Hud);
        }

        private void OnDisable()
        {
            FinishRolls();
        }

        //--------- Unity Methods ------
        public void Setup(UIDocument hudDocument, SpinButtonView spinButton, PanelSlotAnchor spinPlacement)
        {
            document = hudDocument;
            spin = spinButton;
            spinAnchor = spinPlacement;
        }

        public void SetupGamble(Button gambleButton, AttentionHighlight highlight, PanelSlotAnchor placement)
        {
            gamble = gambleButton;
            gambleHighlight = highlight;
            gambleAnchor = placement;
        }

        // The seal meter sits on the console, over the HUD's seal slot
        public void SetupSeal(PanelSlotAnchor placement)
        {
            sealAnchor = placement;
        }

        public void SetBalance(long value, float seconds = 0f)
        {
            Hud.Balance.Set(value, seconds);
        }

        // Rolls the win readout up from 0
        public void ShowWin(long value, float seconds)
        {
            Hud.Win.Roll(0, value, seconds);
        }

        public void ClearWin()
        {
            Hud.Win.Set(0);
        }

        // Sets the win readout straight to value (after a gamble)
        public void SetWin(long value)
        {
            Hud.Win.Set(value, 0.4f);
        }

        public void OfferGamble(bool offered)
        {
            if (gamble == null)
            {
                return;
            }

            if (gambleHighlight == null)
            {
                gamble.gameObject.SetActive(offered);
                return;
            }

            if (offered)
            {
                gambleHighlight.Begin();
            }
            else
            {
                gambleHighlight.End();
                gambleHighlight.gameObject.SetActive(false);
            }
        }

        public void SetBet(BetModel bet)
        {
            Hud.Bet.Value = NumberFormat.Credits(bet.TotalBet);
            Hud.Bet.SetLimits(!bet.IsMin, !bet.IsMax);
        }

        // During free spins the WIN caption shows the spins played, and the multiplier when there is one
        public void SetFreeSpins(FreeSpinState state, int multiplier)
        {
            if (!state.Active)
            {
                Hud.Win.Caption = "WIN";
                return;
            }

            string spins = "FREE SPIN " + Mathf.Max(1, state.Played) + " / " + state.Total;
            Hud.Win.Caption = multiplier > 1 ? spins + "   ×" + multiplier : spins;
        }

        public void SetAuto(bool active, int remaining)
        {
            Hud.Auto.Text = active ? "STOP  " + remaining : "AUTO";
            Hud.Auto.EnableInClassList(RoyalVaultHud.AutoActiveClass, active);
        }

        // Which controls the player may use right now
        public void SetControls(bool betting, bool spinning, BetModel bet)
        {
            Hud.Bet.SetLimits(!bet.IsMin, !bet.IsMax, betting);
            Hud.Menu.SetEnabled(betting);
            spin.SetSpinning(spinning);
        }

        public void SetSoundOn(bool on)
        {
            Hud.Sound.Dimmed = !on;
        }

        // A readout that leaves the screen mid-roll shows its final number, as it would have on arriving
        private void FinishRolls()
        {
            Hud.Balance.Set(Hud.Balance.Target);
            Hud.Win.Set(Hud.Win.Target);
        }

        private static void Follow(PanelSlotAnchor anchor, VisualElement slot)
        {
            if (anchor != null)
            {
                anchor.Follow(slot);
            }
        }
    }
}
