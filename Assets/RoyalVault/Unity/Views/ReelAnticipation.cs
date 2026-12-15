using System;
using System.Collections.Generic;
using GameKit;
using SlotKit;
using UnityEngine;
using UnityEngine.UI;

namespace RoyalVault.Unity
{
    // Reel anticipation for MachineView: when the landed reels are one seal short of free spins (or one crown short
    // of a jackpot), the remaining reels spin longer, one by one, each in a column of light with rising sparks.
    // It only reacts to what has already landed.
    public sealed class ReelAnticipation
    {
        private readonly MachineDefinition machine;
        private readonly List<int> anticipated = new List<int>();
        private CanvasGroup[] columns = new CanvasGroup[0];
        private UiParticleEmitter[] columnSparks = new UiParticleEmitter[0];
        private int[] landingOrder = new int[0];
        private bool[] anticipating = new bool[0];
        private bool[] landedThisSpin = new bool[0];
        private int awaited = -1;
        private float awaitedSince;

        public ReelAnticipation(MachineDefinition machine)
        {
            this.machine = machine;
        }

        // Anticipation began (or moved on) and this reel is the one being waited for
        public event Action<int> Started;
        // The last anticipating reel has landed
        public event Action Ended;

        // The reels the last spin anticipated, in the order they landed
        public IReadOnlyList<int> AnticipatedReels
        {
            get
            {
                return anticipated;
            }
        }

        // Light frame, glow and sparks over every reel, hidden until that reel is anticipated.
        // Sparks rise from sparkDrop below each column's centre, spread across sparkWidth.
        public void Build(RectTransform layer, ThemeDefinition theme, Vector2[] columnCentres, Vector2 columnSize, float sparkDrop, float sparkWidth)
        {
            int count = columnCentres.Length;
            columns = new CanvasGroup[count];
            columnSparks = new UiParticleEmitter[count];
            for (int r = 0; r < count; r++)
            {
                Vector2 centre = columnCentres[r];
                columns[r] = Column(layer, theme, r, centre, columnSize);
                columnSparks[r] = Sparks(layer, theme, r, centre - new Vector2(0f, sparkDrop), sparkWidth);
            }
        }

        // Plans one spin: the extra seconds each reel spins before it lands.
        // stopRanks gives each reel's place in the landing order; nothing is added when disabled.
        public float[] Plan(SpinOutcome outcome, int[] stopRanks, bool enabled, float secondsPerReel)
        {
            int n = machine.Reels;
            var extra = new float[n];
            anticipating = new bool[n];
            landedThisSpin = new bool[n];
            anticipated.Clear();
            awaited = -1;
            landingOrder = new int[n];
            for (int r = 0; r < n; r++)
            {
                landingOrder[r] = r;
            }

            Array.Sort(landingOrder, (a, b) => stopRanks[a] != stopRanks[b] ? stopRanks[a].CompareTo(stopRanks[b]) : a.CompareTo(b));
            if (!enabled)
            {
                return extra;
            }

            int scatter = machine.FirstIndexOfKind(SymbolKind.Scatter);
            int crown = machine.FirstIndexOfKind(SymbolKind.Jackpot);
            int scatterNeed = ScattersForFreeSpins();
            int crownNeed = machine.JackpotTiers.Length > 0 ? machine.JackpotTiers[0].SymbolCount : int.MaxValue;

            int seals = 0;
            int crowns = 0;
            bool on = false;
            float added = 0f;
            foreach (int r in landingOrder)
            {
                if (on)
                {
                    added += secondsPerReel;
                    anticipating[r] = true;
                }

                extra[r] = added;
                for (int row = 0; row < machine.Rows; row++)
                {
                    int symbol = outcome.Grid[r, row];
                    if (symbol == scatter)
                    {
                        seals++;
                    }

                    if (symbol == crown)
                    {
                        crowns++;
                    }
                }

                if (OneShort(scatter, scatterNeed, seals) || OneShort(crown, crownNeed, crowns))
                {
                    on = true;
                }
            }

            return extra;
        }

        // After a landing: the light leaves that reel and moves to the next reel still being waited for
        public void ReelLanded(int landedReel)
        {
            if (landedThisSpin.Length != machine.Reels)
            {
                return;
            }

            landedThisSpin[landedReel] = true;
            if (anticipating[landedReel])
            {
                anticipated.Add(landedReel);
            }

            int next = NextToLand();
            bool wasOn = awaited >= 0;
            if (next >= 0 && anticipating[next])
            {
                awaited = next;
                awaitedSince = Time.time;
                for (int r = 0; r < columnSparks.Length; r++)
                {
                    columnSparks[r].Intensity = r == next ? 1f : 0f;
                }

                Started?.Invoke(next);
                return;
            }

            awaited = -1;
            foreach (UiParticleEmitter sparks in columnSparks)
            {
                sparks.Intensity = 0f;
            }

            if (wasOn)
            {
                Ended?.Invoke();
            }
        }

        // Lights a reel's column at full strength at once (the Sealed Relic sweep); it fades out on its own
        public void Flash(int reel)
        {
            columns[reel].alpha = 1f;
        }

        // The awaited reel's frame of light swells in and throbs; the others fade out
        public void Tick(float deltaTime)
        {
            for (int r = 0; r < columns.Length; r++)
            {
                float target = 0f;
                if (r == awaited)
                {
                    float t = Time.time - awaitedSince;
                    target = Mathf.Min(1f, t * 5f) * (0.75f + 0.25f * Mathf.Sin(t * 9f));
                }

                columns[r].alpha = Mathf.MoveTowards(columns[r].alpha, target, deltaTime * 4f);
            }
        }

        // The fewest scatters that award free spins; int.MaxValue when none do
        private int ScattersForFreeSpins()
        {
            int need = int.MaxValue;
            foreach (ScatterAward award in machine.ScatterAwards)
            {
                if (award.FreeSpins > 0)
                {
                    need = Mathf.Min(need, award.Count);
                }
            }

            return need;
        }

        // True when one more of the symbol would trigger its feature
        private static bool OneShort(int symbol, int need, int landed)
        {
            return symbol >= 0 && need != int.MaxValue && need > 1 && landed >= need - 1;
        }

        private int NextToLand()
        {
            foreach (int r in landingOrder)
            {
                if (!landedThisSpin[r])
                {
                    return r;
                }
            }

            return -1;
        }

        private static CanvasGroup Column(RectTransform layer, ThemeDefinition theme, int reel, Vector2 centre, Vector2 size)
        {
            RectTransform holder = UiFactory.Rect("Anticipation " + (reel + 1), layer, centre, size);
            var group = holder.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.blocksRaycasts = false;
            UiFactory.NestedCanvas(holder.gameObject, false, group);
            Image wash = UiFactory.Image("Glow", holder, theme.glow, Vector2.zero, new Vector2(size.x * 1.5f, size.y * 1.15f));
            wash.material = theme.additive;
            wash.color = new Color(1f, 0.82f, 0.45f, 0.45f);
            LightFrame(holder, theme, size);
            return group;
        }

        // Four bars of light with soft halos
        private static void LightFrame(RectTransform holder, ThemeDefinition theme, Vector2 size)
        {
            const float bar = 6f;
            Vector2[] at = { new Vector2(-size.x * 0.5f, 0f), new Vector2(size.x * 0.5f, 0f), new Vector2(0f, size.y * 0.5f), new Vector2(0f, -size.y * 0.5f) };
            Vector2[] dims = { new Vector2(bar, size.y + bar), new Vector2(bar, size.y + bar), new Vector2(size.x + bar, bar), new Vector2(size.x + bar, bar) };
            for (int k = 0; k < 4; k++)
            {
                Image halo = UiFactory.Image("Halo", holder, theme.glow, at[k], dims[k] + Vector2.one * 46f);
                halo.material = theme.additive;
                halo.color = new Color(1f, 0.82f, 0.45f, 0.55f);
                halo.type = Image.Type.Simple;
                Image line = UiFactory.Image("Edge", holder, theme.white, at[k], dims[k]);
                line.material = theme.additive;
                line.color = new Color(1f, 0.93f, 0.7f, 0.95f);
            }
        }

        private static UiParticleEmitter Sparks(RectTransform layer, ThemeDefinition theme, int reel, Vector2 bottom, float width)
        {
            RectTransform rect = UiFactory.Rect("Anticipation Sparks " + (reel + 1), layer, bottom, Vector2.one * 10f);
            var sparks = rect.gameObject.AddComponent<UiParticleEmitter>();
            sparks.Sprite = theme.sparkle;
            sparks.Material = theme.additive;
            sparks.Rate = 26f;
            sparks.LifeRange = new Vector2(0.8f, 1.5f);
            sparks.SizeRange = new Vector2(10f, 22f);
            sparks.EndSize = 0.2f;
            sparks.Area = new Vector2(width, 10f);
            sparks.VelocityMin = new Vector2(-15f, 220f);
            sparks.VelocityMax = new Vector2(15f, 420f);
            sparks.Swirl = 20f;
            sparks.SwirlFrequency = 3f;
            sparks.MaxParticles = 60;
            sparks.StartColor = new Color(1f, 0.9f, 0.6f, 1f);
            sparks.EndColor = new Color(1f, 0.6f, 0.2f, 0f);
            sparks.Intensity = 0f;
            return sparks;
        }
    }
}
