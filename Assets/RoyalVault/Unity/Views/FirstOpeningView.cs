using System;
using System.Collections;
using GameKit;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RoyalVault.Unity
{
    // The very first launch: a sealed vault covers the reels, its wheel turns, the doors part and the reels
    // spin onto a rich screen. Only show: nothing is staked or paid. A tap skips ahead.
    public sealed class FirstOpeningView : MonoBehaviour
    {
        private const string SeenKey = "royalvault.story.opening";
        private const float HoldSeconds = 0.6f;
        private const float TurnSeconds = 1.4f;
        private const float PartSeconds = 0.9f;
        private const float WheelTurn = -150f;

        private MachineView machine;
        private int[] stops;
        private RectTransform leftDoor;
        private RectTransform rightDoor;
        private RectTransform wheel;
        private CanvasGroup lockGroup;
        private CanvasGroup glowGroup;
        private TextMeshProUGUI hint;
        private float doorWidth;
        private bool skipped;
        private bool closed;
        private bool landed;

        // The wheel starts to turn
        public event Action Unsealing;

        // True until this player has watched (or skipped) the opening
        public static bool Wanted
        {
            get
            {
                return PlayerPrefs.GetInt(SeenKey, 0) == 0;
            }
        }

        public void Build(ThemeDefinition theme, MachineView machineView, int[] openingStops)
        {
            machine = machineView;
            stops = openingStops;
            var cover = (RectTransform)transform;
            Vector2 size = cover.sizeDelta;
            doorWidth = size.x * 0.5f;
            gameObject.AddComponent<RectMask2D>();

            leftDoor = Door(theme, "Left Door", -1f, size.y);
            rightDoor = Door(theme, "Right Door", 1f, size.y);
            BuildLock(theme, size.y);

            hint = UiFactory.Text("Hint", cover, theme.labelFont, "TAP TO SKIP", 18, theme.dimGold,
                                  new Vector2(doorWidth - 190f, 52f - size.y * 0.5f), new Vector2(200f, 28f));

            Image catcher = UiFactory.Image("Skip", cover, theme.white, Vector2.zero, size, true);
            catcher.color = Color.clear;
            UiFactory.Button(catcher).onClick.AddListener(Skip);
        }

        // One half of the vault: dark lacquer, a gold inner frame and a bright seam where the halves meet
        private RectTransform Door(ThemeDefinition theme, string doorName, float side, float height)
        {
            RectTransform door = UiFactory.Rect(doorName, transform, new Vector2(side * doorWidth * 0.5f, 0f), new Vector2(doorWidth, height));
            Image rim = UiFactory.Image("Rim", door, theme.white, Vector2.zero, new Vector2(doorWidth, height));
            rim.color = theme.dimGold;
            Image panel = UiFactory.Image("Panel", door, theme.white, Vector2.zero, new Vector2(doorWidth - 8f, height - 8f));
            panel.color = theme.surface;
            Image inset = UiFactory.Image("Inset", door, theme.white, Vector2.zero, new Vector2(doorWidth - 56f, height - 56f));
            inset.color = theme.dimGold;
            Image field = UiFactory.Image("Field", door, theme.white, Vector2.zero, new Vector2(doorWidth - 62f, height - 62f));
            field.color = Color.Lerp(theme.surface, Color.black, 0.35f);
            Image seam = UiFactory.Image("Seam", door, theme.white, new Vector2(-side * (doorWidth * 0.5f - 3f), 0f), new Vector2(6f, height));
            seam.color = theme.paleGold;
            return door;
        }

        // The wheel that seals the doors, over a light that wakes as it turns
        private void BuildLock(ThemeDefinition theme, float height)
        {
            RectTransform holder = UiFactory.Rect("Lock", transform, Vector2.zero, Vector2.one * height);
            lockGroup = holder.gameObject.AddComponent<CanvasGroup>();

            Image glow = UiFactory.Image("Glow", holder, theme.glow, Vector2.zero, Vector2.one * height * 1.5f);
            glow.material = theme.additive;
            glow.color = theme.accent;
            glowGroup = glow.gameObject.AddComponent<CanvasGroup>();
            glowGroup.alpha = 0f;

            Image art = UiFactory.Image("Wheel", holder, theme.vaultDoor, Vector2.zero, Vector2.one * height * 0.96f);
            art.preserveAspect = true;
            wheel = art.rectTransform;
        }

        public IEnumerator Play()
        {
            for (float t = 0f; t < HoldSeconds && !skipped && !closed; t += Time.deltaTime)
            {
                yield return null;
            }

            if (closed)
            {
                yield break;
            }

            Unsealing?.Invoke();
            for (float t = 0f; t < TurnSeconds && !skipped && !closed; t += Time.deltaTime)
            {
                Turn(Mathf.SmoothStep(0f, 1f, t / TurnSeconds));
                yield return null;
            }

            if (closed)
            {
                yield break;
            }

            StartReels();
            for (float t = 0f; t < PartSeconds && !skipped && !closed; t += Time.deltaTime)
            {
                Part(Mathf.SmoothStep(0f, 1f, t / PartSeconds));
                yield return null;
            }

            if (closed)
            {
                yield break;
            }

            Part(1f);
            while (!landed && !closed)
            {
                HurryIfSkipped();
                yield return null;
            }

            Finish();
        }

        // Closes at once without marking the opening as seen
        public void CloseNow()
        {
            if (closed)
            {
                return;
            }

            closed = true;
            gameObject.SetActive(false);
        }

        private void Skip()
        {
            skipped = true;
        }

        private void Turn(float amount)
        {
            wheel.localRotation = Quaternion.Euler(0f, 0f, WheelTurn * amount);
            glowGroup.alpha = amount * 0.8f;
        }

        // The wheel swells away while the doors slide into the stone
        private void Part(float amount)
        {
            lockGroup.alpha = 1f - Mathf.Clamp01(amount * 2.5f);
            lockGroup.transform.localScale = Vector3.one * (1f + amount * 0.4f);
            leftDoor.anchoredPosition = new Vector2(-doorWidth * (0.5f + amount), 0f);
            rightDoor.anchoredPosition = new Vector2(doorWidth * (0.5f + amount), 0f);
            hint.alpha = 1f - amount;
        }

        private void StartReels()
        {
            if (stops == null)
            {
                landed = true;
                return;
            }

            machine.Present(stops, OnLanded);
        }

        private void OnLanded()
        {
            landed = true;
        }

        private void HurryIfSkipped()
        {
            if (skipped)
            {
                machine.Hurry();
            }
        }

        private void Finish()
        {
            if (closed)
            {
                return;
            }

            PlayerPrefs.SetInt(SeenKey, 1);
            PlayerPrefs.Save();
            CloseNow();
        }
    }
}
