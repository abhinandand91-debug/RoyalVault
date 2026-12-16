using System.Collections;
using System;
using GameKit;
using PrimeTween;
using SlotKit;
using UnityEngine.UI;
using UnityEngine;

namespace RoyalVault.Unity
{
    // One reel: a column of symbols scrolling down through a masked window
    public sealed class ReelView : MonoBehaviour
    {
        private const float Speed = 24f;          // rows per second at full speed
        private const float WindUp = 0.28f;       // rows the reel lifts before it starts
        private const float Overshoot = 0.22f;    // rows it runs past the target before settling
        private const float Acceleration = 0.14f; // share of the run spent speeding up

        private int[] strip;
        private Func<int, ThemeDefinition.SymbolArt> artFor;
        private SymbolView[] views;
        private int rows;
        private float pitch;
        private float topY;
        private float position;
        private bool hurry;
        private Coroutine spin;

        public bool IsSpinning
        {
            get
            {
                return spin != null;
            }
        }

        public void Build(int[] reelStrip, int visibleRows, Vector2 cell, float gap, float symbolScale, Sprite glow,
                          Func<int, ThemeDefinition.SymbolArt> symbolArt, int startTop, Material symbolMaterial = null)
        {
            strip = reelStrip;
            rows = visibleRows;
            artFor = symbolArt;
            pitch = cell.y + gap;
            topY = (rows - 1) * pitch * 0.5f;

            var rect = (RectTransform)transform;
            rect.sizeDelta = new Vector2(cell.x, rows * cell.y + (rows - 1) * gap);
            gameObject.AddComponent<RectMask2D>();

            // one view above and one below the window, so symbols scroll in and out smoothly
            views = new SymbolView[rows + 2];
            Vector2 symbolSize = Vector2.one * cell.y * symbolScale;
            for (int viewIndex = 0; viewIndex < views.Length; viewIndex++)
            {
                views[viewIndex] = SymbolView.Create(transform, symbolSize, glow, symbolMaterial);
            }

            position = startTop;
            Layout(false);
        }

        // The symbol view showing row (0 = top) while the reel is at rest
        public SymbolView ViewAt(int row)
        {
            return views[row + 1];
        }

        public void Spin(int targetTop, float delay, float runSeconds, Action onStopped)
        {
            if (spin != null)
            {
                StopCoroutine(spin);
            }

            Tween.StopAll(this);

            hurry = false;
            spin = StartCoroutine(SpinRoutine(targetTop, delay, runSeconds, onStopped));
        }

        // Lands the reel as soon as possible (the player pressed spin again)
        public void Hurry()
        {
            hurry = true;
        }

        private IEnumerator SpinRoutine(int target, float delay, float runSeconds, Action onStopped)
        {
            for (float elapsed = 0f; elapsed < delay && !hurry; elapsed += Time.deltaTime)
            {
                yield return null;
            }

            float start = position;
            if (!hurry)
            {
                yield return Tween.Custom(this, start, start + WindUp, 0.12f, (reel, reelPosition) => reel.MoveTo(reelPosition, false), Ease.OutCubic).ToYieldInstruction();
            }

            float end = StopBefore(target, Speed * runSeconds);
            yield return Run(end, runSeconds);
            yield return Tween.Custom(this, end, end + Overshoot, 0.2f, (reel, reelPosition) => reel.MoveTo(reelPosition, false), Ease.OutCubic).ToYieldInstruction();
            position = target;
            Layout(false);
            spin = null;
            onStopped?.Invoke();
        }

        // Where the run ends: just past the target, at least a few symbols away
        private float StopBefore(int target, float planned)
        {
            int length = strip.Length;
            float landing = target + length * Mathf.Round((position - planned - target) / length);
            if (position - (landing - Overshoot) < Mathf.Max(3f, planned * 0.25f))
            {
                landing -= length;
            }

            return landing - Overshoot;
        }

        // Exact run time; the distance left over is jumped while the reel is blurred
        private IEnumerator Run(float end, float runSeconds)
        {
            float from = position;
            float planned = Speed * runSeconds;
            float jump = from - end - planned;
            float duration = Mathf.Max(0.05f, runSeconds);
            bool jumped = false;
            for (float elapsed = 0f; elapsed < duration; elapsed += Time.deltaTime)
            {
                if (hurry && duration - elapsed > 0.15f)
                {
                    yield return FinishQuickly(end);
                    yield break;
                }
                float progress = elapsed / duration;
                bool blurred = progress > Acceleration * 0.4f && progress < 0.98f;
                jumped |= blurred;
                position = from - planned * Travelled(progress) - (jumped ? jump : 0f);
                Layout(blurred);
                yield return null;
            }
        }

        // Share of the planned distance covered at u: accelerates, then full speed
        private static float Travelled(float progress) =>
            (progress < Acceleration ? progress * progress / (2f * Acceleration) : progress - Acceleration * 0.5f) / (1f - Acceleration * 0.5f);

        private IEnumerator FinishQuickly(float end)
        {
            float remaining = Mathf.Min(1.5f, position - end);
            yield return Tween.Custom(this, end + remaining, end, 0.1f, (reel, reelPosition) => reel.MoveTo(reelPosition, true), Ease.Linear).ToYieldInstruction();
        }

        private void MoveTo(float newPosition, bool blur)
        {
            position = newPosition;
            Layout(blur);
        }

        // Places the symbol views for the current position and gives them the right art
        private void Layout(bool blur)
        {
            int top = Mathf.FloorToInt(position);
            for (int viewIndex = 0; viewIndex < views.Length; viewIndex++)
            {
                int index = top + viewIndex - 1;
                float rowFromTop = index - position;
                views[viewIndex].Rect.anchoredPosition = new Vector2(0f, topY - rowFromTop * pitch);
                int symbol = strip[Mod(index, strip.Length)];
                views[viewIndex].SetSymbol(symbol, artFor(symbol));
                views[viewIndex].SetBlur(blur);
            }
        }

        private static int Mod(int value, int length)
        {
            int wrapped = value % length;
            return wrapped < 0 ? wrapped + length : wrapped;
        }
    }
}
