using System;
using System.Collections;
using GameKit;
using PrimeTween;
using SlotKit;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RoyalVault.Unity
{
    // The Treasury: twelve sealed urns; each one the player opens shows the next prize SlotKit drew, until the guardian's
    // eye ends the round. The view never decides anything, it only shows the round
    public sealed class TreasuryView : DialogView
    {

        //--------- Unity Methods ------
        protected override void OnDisable()
        {
            base.OnDisable();
            StopPulses();
        }
        //--------- Unity Methods ------
        // The vault door's moving parts
        [Serializable]
        public struct DoorParts
        {
            public CanvasGroup group;
            public RectTransform left;
            public RectTransform right;
            public RectTransform ringOuter;
            public RectTransform ringInner;
            public Image spill;
        }

        // The parts of one urn
        [Serializable]
        public sealed class UrnParts
        {
            public RectTransform root;
            public Button button;
            public Image body;
            public Image crack;
            public Image glow;
            public Image icon;
            public TextMeshProUGUI label;
        }

        private static readonly Color EyeRed = new Color(1f, 0.22f, 0.18f, 1f);

        [SerializeField]
        private RectTransform board;
        [SerializeField]
        private TextMeshProUGUI prompt;
        [SerializeField]
        private CountingText collected;
        [SerializeField]
        private TextMeshProUGUI multiplier;
        [SerializeField]
        private Image shield;
        [SerializeField]
        private UrnParts[] urns = new UrnParts[0];
        [SerializeField]
        private UiParticleEmitter burst;
        [SerializeField]
        private Image flash;
        [SerializeField]
        private Button tapArea;
        [Tooltip("Cracks spreading over an urn, smallest first")]
        [SerializeField]
        private Sprite[] cracks = new Sprite[0];
        [Tooltip("Seconds without a tap before an urn is opened for the player")]
        [SerializeField, Range(2f, 20f)]
        private float idleSeconds = 8f;
        [Tooltip("Seconds between picks when the game opens the urns itself (auto play)")]
        [SerializeField, Range(0.2f, 2f)]
        private float autoPickSeconds = 0.7f;
        [Tooltip("Optional vault door over the board: its rings turn, then its halves part")]
        [SerializeField]
        private DoorParts door;

        // Half the door's width, and how far each half slides
        public const float DoorHalf = 165f;
        private const float DoorTravel = 440f;

        private Tween[] pulses = new Tween[0];
        private long totalBet;
        private Sprite eye;
        private Sprite ankh;
        private bool[] opened = new bool[0];
        private int tapped = -1;
        private bool skipped;

        // An urn starts to crack
        public event Action Cracked;
        // An urn shows its prize; true when an eye got through and the round ends
        public event Action<UrnPrize, bool> Revealed;
        // The round's total is shown
        public event Action<long> Totalled;
        // The vault door turns open
        public event Action DoorOpened;

        private TreasuryRound round;
        private ThemeWords words = new ThemeWords();
        private bool automatic;

        public void Setup(RectTransform boardRect, TextMeshProUGUI promptText, CountingText collectedText, TextMeshProUGUI multiplierText,
                          Image shieldIcon, UrnParts[] urnParts, UiParticleEmitter burstEmitter, Image flashImage, Button tap, Sprite[] crackSprites)
        {
            board = boardRect;
            prompt = promptText;
            collected = collectedText;
            multiplier = multiplierText;
            shield = shieldIcon;
            urns = urnParts;
            burst = burstEmitter;
            flash = flashImage;
            tapArea = tap;
            cracks = crackSprites;
        }

        public void SetupDoor(DoorParts vaultDoor)
        {
            door = vaultDoor;
        }

        public void Bind(ThemeDefinition theme)
        {
            words = theme.words;
            eye = theme.eye;
            ankh = theme.Symbol("ankh")?.sprite;
            shield.sprite = ankh;
            opened = new bool[urns.Length];
            pulses = new Tween[urns.Length];
            for (int urnIndex = 0; urnIndex < urns.Length; urnIndex++)
            {
                int index = urnIndex;
                urns[urnIndex].button.onClick.AddListener(() => Tap(index));
            }

            tapArea.onClick.AddListener(() => skipped = true);
        }

        // Waits its turn with the dialog manager, then runs the whole round; automatic opens the urns without waiting for taps
        public IEnumerator Play(TreasuryRound treasuryRound, bool automaticPicks)
        {
            round = treasuryRound;
            automatic = automaticPicks;
            yield return Present();
        }

        // The door opens, urns are picked until the round ends, the board shows what was missed, and the total counts up
        protected override IEnumerator Content()
        {
            if (door.group != null)
            {
                yield return OpenDoor();
            }

            for (int pick = 0; pick < round.Picks; pick++)
            {
                yield return WaitForPick(automatic);
                SetButtons(false);
                Urn prize = round.Order[pick];
                bool ends = prize.Prize == UrnPrize.Eye && round.ShieldsAfter(pick) == 0;
                yield return Break(tapped, prize, ends);
                ShowProgress(round, pick + 1);
            }

            yield return Waits.Seconds(0.6f);
            ShowUnopened(round);
            yield return Total(round);
            yield return Hold(automatic ? 1.6f : 3.5f);
        }

        // The rings turn against each other, cyan light spills from the seam and the halves part, showing the urns
        private IEnumerator OpenDoor()
        {
            yield return Waits.Seconds(0.45f);
            DoorOpened?.Invoke();
            Tween.LocalEulerAngles(door.ringOuter, Vector3.zero, new Vector3(0f, 0f, -150f), 1.5f, Ease.InOutCubic);
            Tween.LocalEulerAngles(door.ringInner, Vector3.zero, new Vector3(0f, 0f, 150f), 1.5f, Ease.InOutCubic);
            Tween.Alpha(door.spill, 0f, 0.9f, 0.6f, Ease.OutCubic);
            yield return Waits.Seconds(0.55f);
            Tween.UIAnchoredPositionX(door.left, -DoorHalf, -DoorHalf - DoorTravel, 0.95f, Ease.InOutCubic);
            Tween.UIAnchoredPositionX(door.right, DoorHalf, DoorHalf + DoorTravel, 0.95f, Ease.InOutCubic);
            yield return Tween.Alpha(door.group, 1f, 0f, 0.95f, Ease.InCubic).ToYieldInstruction();
            door.group.gameObject.SetActive(false);
        }

        protected override void OnOpening()
        {
            totalBet = round.TotalBet;
            tapArea.gameObject.SetActive(false);
            prompt.text = words.treasuryPick;
            prompt.color = Color.white;
            collected.Set(0);
            multiplier.text = "x1";
            shield.enabled = false;
            if (door.group != null)
            {
                ResetDoor();
            }

            flash.color = new Color(EyeRed.r, EyeRed.g, EyeRed.b, 0f);
            for (int urnIndex = 0; urnIndex < urns.Length; urnIndex++)
            {
                ResetUrn(urns[urnIndex], urnIndex);
            }
        }

        private void ResetDoor()
        {
            door.group.gameObject.SetActive(true);
            door.group.alpha = 1f;
            door.left.anchoredPosition = new Vector2(-DoorHalf, 0f);
            door.right.anchoredPosition = new Vector2(DoorHalf, 0f);
            door.ringOuter.localRotation = Quaternion.identity;
            door.ringInner.localRotation = Quaternion.identity;
            Color light = door.spill.color;
            door.spill.color = new Color(light.r, light.g, light.b, 0f);
        }

        private void ResetUrn(UrnParts urn, int index)
        {
            opened[index] = false;
            urn.body.enabled = true;
            urn.body.color = Color.white;
            urn.crack.enabled = false;
            urn.icon.enabled = false;
            urn.label.text = "";
            urn.label.alpha = 1f;
            urn.root.localScale = Vector3.one;
            urn.root.localRotation = Quaternion.identity;
            Tween.Scale(urn.root, 0.3f, 1f, 0.4f, Ease.OutBack, startDelay: 0.25f + index * 0.04f);
            pulses[index].Stop();
            pulses[index] = Tween.Alpha(urn.glow, 0.15f, 0.55f, 1.1f, Ease.InOutSine, cycles: -1, cycleMode: CycleMode.Yoyo,
                                        startDelay: index * 0.09f);
        }

        // Waits for a tap, opening an urn for the player after a while (or straight away in auto play)
        private IEnumerator WaitForPick(bool automatic)
        {
            tapped = -1;
            SetButtons(true);
            float limit = automatic ? autoPickSeconds : idleSeconds;
            for (float waited = 0f; tapped < 0 && waited < limit; waited += Time.deltaTime)
            {
                yield return null;
            }

            if (tapped < 0)
            {
                tapped = RandomClosedUrn();
            }
        }

        // The first tap wins; the board locks at once so a second tap in the same frame cannot replace it
        private void Tap(int index)
        {
            if (tapped >= 0 || opened[index])
            {
                return;
            }

            tapped = index;
            SetButtons(false);
        }

        private int RandomClosedUrn()
        {
            int closed = 0;
            foreach (bool isOpen in opened)
            {
                closed += isOpen ? 0 : 1;
            }

            int pick = UnityEngine.Random.Range(0, closed);
            for (int openedIndex = 0; openedIndex < opened.Length; openedIndex++)
            {
                if (opened[openedIndex])
                {
                    continue;
                }

                if (pick == 0)
                {
                    return openedIndex;
                }

                pick--;
            }

            return 0;
        }

        private void SetButtons(bool live)
        {
            for (int urnIndex = 0; urnIndex < urns.Length; urnIndex++)
            {
                urns[urnIndex].button.interactable = live && !opened[urnIndex];
            }
        }

        // The urn shakes, cracks and bursts, and its prize rises out of the dust
        private IEnumerator Break(int index, Urn prize, bool ends)
        {
            UrnParts urn = urns[index];
            opened[index] = true;
            pulses[index].Stop();
            urn.glow.color = new Color(1f, 0.85f, 0.5f, 0.9f);
            Cracked?.Invoke();
            Tween.ShakeLocalRotation(urn.root, new Vector3(0f, 0f, 9f), 0.32f, 18);
            urn.crack.enabled = true;
            foreach (Sprite crack in cracks)
            {
                urn.crack.sprite = crack;
                yield return Waits.Seconds(0.09f);
            }

            urn.crack.enabled = false;
            Tween.Scale(urn.body.transform, 1f, 1.3f, 0.18f, Ease.OutCubic);
            yield return Tween.Alpha(urn.body, 1f, 0f, 0.18f, Ease.OutCubic).ToYieldInstruction();
            urn.body.enabled = false;
            urn.body.transform.localScale = Vector3.one;
            burst.Origin = urn.root.anchoredPosition;
            burst.Burst(prize.Prize == UrnPrize.Eye ? 26 : 40, 2.2f);
            Paint(urn, prize, 1f);
            Tween.Scale(urn.icon.transform, 0.2f, 1f, 0.35f, Ease.OutBack);
            Tween.Scale(urn.label.transform, 0.2f, 1f, 0.35f, Ease.OutBack);
            Tween.Alpha(urn.glow, 0.9f, 0.2f, 0.6f, Ease.OutCubic);
            Revealed?.Invoke(prize.Prize, ends);
            if (prize.Prize == UrnPrize.Eye)
            {
                yield return EyeFound(ends);
            }
            else
            {
                prompt.text = Caption(prize);
                yield return Waits.Seconds(0.35f);
            }
        }

        private IEnumerator EyeFound(bool ends)
        {
            prompt.text = ends ? words.treasuryEnd : words.treasuryShielded;
            prompt.color = ends ? EyeRed : Color.white;
            if (ends)
            {
                Tween.ShakeLocalPosition(board, new Vector3(18f, 10f, 0f), 0.45f, 22);
                yield return Tween.Alpha(flash, 0f, 0.45f, 0.08f, Ease.OutCubic).ToYieldInstruction();
                yield return Tween.Alpha(flash, 0.45f, 0f, 0.5f, Ease.InOutSine).ToYieldInstruction();
            }
            else
            {
                Tween.Scale(shield.transform, 1f, 1.35f, 0.25f, Ease.OutCubic, cycles: 2, cycleMode: CycleMode.Yoyo);
                yield return Waits.Seconds(0.55f);
            }
        }

        private string Caption(Urn prize)
        {
            switch (prize.Prize)
            {
                case UrnPrize.Multiplier:
                    return words.treasuryGrows;
                case UrnPrize.Shield:
                    return words.treasuryShieldFound;
                default:
                    return "PICK AGAIN";
            }
        }

        // An urn's prize: credits as a number, a multiplier, the ankh, or the eye
        private void Paint(UrnParts urn, Urn prize, float alpha)
        {
            urn.icon.enabled = prize.Prize == UrnPrize.Eye || prize.Prize == UrnPrize.Shield;
            urn.icon.sprite = prize.Prize == UrnPrize.Eye ? eye : ankh;
            urn.icon.color = prize.Prize == UrnPrize.Eye ? new Color(EyeRed.r, EyeRed.g, EyeRed.b, alpha) : new Color(1f, 1f, 1f, alpha);
            urn.label.alpha = alpha;
            switch (prize.Prize)
            {
                case UrnPrize.Credits:
                    urn.label.text = NumberFormat.Credits(prize.TotalBets * totalBet);
                    break;
                case UrnPrize.Multiplier:
                    urn.label.text = "+1x\n<size=60%>MULTIPLIER</size>";
                    break;
                default:
                    urn.label.text = "";
                    break;
            }
        }

        private void ShowProgress(TreasuryRound round, int picks)
        {
            collected.Set(round.CreditsAfter(picks), 0.45f);
            int column = round.MultiplierAfter(picks);
            if (multiplier.text != "x" + column)
            {
                multiplier.text = "x" + column;
                Tween.Scale(multiplier.transform, 1.5f, 1f, 0.4f, Ease.OutBack);
            }

            shield.enabled = round.ShieldsAfter(picks) > 0;
        }

        // What the closed urns held, faded, so the player sees the whole board
        private void ShowUnopened(TreasuryRound round)
        {
            int next = round.Picks;
            for (int index = 0; index < urns.Length && next < round.Order.Length; index++)
            {
                if (opened[index])
                {
                    continue;
                }

                pulses[index].Stop();
                urns[index].glow.color = Color.clear;
                urns[index].body.color = new Color(1f, 1f, 1f, 0.25f);
                Paint(urns[index], round.Order[next], 0.45f);
                next++;
            }
        }

        // The credits times the multiplier
        private IEnumerator Total(TreasuryRound round)
        {
            prompt.color = Color.white;
            int column = round.MultiplierAfter(round.Picks);
            if (column > 1)
            {
                prompt.text = words.treasuryMultiplied + " x" + column;
                yield return Waits.Seconds(0.6f);
            }

            prompt.text = words.treasuryTotal;
            collected.Set(round.Amount, 1.2f);
            Tween.Scale(collected.transform, 1f, 1.25f, 0.3f, Ease.OutCubic, cycles: 2, cycleMode: CycleMode.Yoyo);
            Totalled?.Invoke(round.Amount);
            yield return Waits.Seconds(1.2f);
        }

        private IEnumerator Hold(float seconds)
        {
            skipped = false;
            tapArea.gameObject.SetActive(true);
            for (float elapsed = 0f; elapsed < seconds && !skipped; elapsed += Time.deltaTime)
            {
                yield return null;
            }

            tapArea.gameObject.SetActive(false);
        }

        protected override void OnClosed()
        {
            StopPulses();
        }

        private void StopPulses()
        {
            for (int pulseIndex = 0; pulseIndex < pulses.Length; pulseIndex++)
            {
                pulses[pulseIndex].Stop();
            }
        }
    }
}
