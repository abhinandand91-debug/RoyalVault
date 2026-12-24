using System.Collections.Generic;
using System;
using System.Collections;
using GameKit;
using SlotKit;
using UnityEngine.UI;
using UnityEngine;

namespace RoyalVault.Unity
{
    // The reels inside their frame
    public enum ReelOrder
    {
        // One after another, left to right
        Sequential,
        // One after another, in a new random order every spin
        Random,
        // Every reel together
        AllAtOnce,
    }

    public sealed class MachineView : MonoBehaviour
    {
        private const float RunSeconds = 1.25f;
        private const float FastRunSeconds = 0.55f;

        [Header("Reel timing")]
        [Tooltip("The order the reels start spinning in")]
        [SerializeField]
        private ReelOrder startOrder = ReelOrder.Sequential;
        [Tooltip("Seconds between one reel starting and the next")]
        [SerializeField, Range(0f, 0.4f)]
        private float startGap = 0.05f;
        [Tooltip("The order the reels land in")]
        [SerializeField]
        private ReelOrder stopOrder = ReelOrder.Sequential;
        [Tooltip("Seconds between one reel landing and the next")]
        [SerializeField, Range(0f, 0.6f)]
        private float stopGap = 0.24f;
        [Tooltip("Seconds between landings in quick spins (auto play, free spins)")]
        [SerializeField, Range(0f, 0.3f)]
        private float fastStopGap = 0.1f;

        [Header("Anticipation")]
        [Tooltip("When the landed reels are one seal short of free spins (or one crown short of a jackpot), the " +
                 "remaining reels spin longer, one by one, in a column of light. It only reacts to what has landed.")]
        [SerializeField]
        private bool anticipation = true;
        [Tooltip("Extra seconds each remaining reel spins while anticipating")]
        [SerializeField, Range(0.3f, 4f)]
        private float anticipationSeconds = 1.6f;
        [Tooltip("Extra seconds per reel in quick spins (auto play, free spins)")]
        [SerializeField, Range(0f, 2f)]
        private float fastAnticipationSeconds = 0.8f;

        private MachineDefinition machine;
        private ThemeDefinition theme;
        private ReelView[] reels;
        private SymbolFxLayer fx;
        private float nextGlint;
        private Vector2 cell;
        private Vector2 windowCentre;
        private float gap;
        private RectTransform paylineLayer;
        private readonly List<PaylineView> paylines = new List<PaylineView>();
        private readonly List<SymbolView> celebrating = new List<SymbolView>();
        private readonly List<SymbolView> glintCandidates = new List<SymbolView>();
        private readonly WaitForSeconds relicRowPause = new WaitForSeconds(0.07f);
        private readonly WaitForSeconds relicReelPause = new WaitForSeconds(0.14f);
        private ReelAnticipation anticipator;

        public bool IsSpinning
        {
            get
            {
                if (reels == null)
                {
                    return false;
                }

                foreach (ReelView reel in reels)
                {
                    if (reel.IsSpinning)
                    {
                        return true;
                    }
                }

                return false;
            }
        }

        public bool Anticipation { get => anticipation; set => anticipation = value; }
        public ReelOrder StartOrder { get => startOrder; set => startOrder = value; }
        public ReelOrder StopOrder { get => stopOrder; set => stopOrder = value; }

        // The window the reels occupy, in this view's local space
        public Rect Window { get; private set; }

        public void Build(MachineDefinition definition, ThemeDefinition themeDefinition)
        {
            machine = definition;
            theme = themeDefinition;
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                Destroy(transform.GetChild(i).gameObject);
            }

            Vector2 windowSize = FitWindow();
            BuildCells(windowSize);
            RectTransform fxBack = UiFactory.Rect("Symbol Light", transform, Vector2.zero, Vector2.zero);
            BuildReels(windowSize);
            RectTransform fxFrontLayer = UiFactory.Rect("Symbol Sparkle", transform, Vector2.zero, Vector2.zero);
            fx = fxFrontLayer.gameObject.AddComponent<SymbolFxLayer>();
            fx.Setup(fxBack, fxFrontLayer, theme);
            BuildAnticipation(windowSize, fxFrontLayer);
            nextGlint = Time.time + 2f;
            paylineLayer = UiFactory.Rect("Paylines", transform, Vector2.zero, ((RectTransform)transform).rect.size);
            BuildFrame(windowSize);
            BuildHousing(windowSize);
        }

        // The largest cell that fits the reel area, and the window around the cells
        private Vector2 FitWindow()
        {
            Rect area = theme.reelArea;
            gap = theme.cellGap;
            float cellHeight = Mathf.Min((area.height - (machine.Rows - 1) * gap) / machine.Rows,
                                         (area.width - (machine.Reels - 1) * gap) / machine.Reels / theme.cellAspect);
            cell = new Vector2(cellHeight * theme.cellAspect, cellHeight);
            var size = new Vector2(machine.Reels * cell.x + (machine.Reels - 1) * gap, machine.Rows * cell.y + (machine.Rows - 1) * gap);
            windowCentre = area.center;
            Window = new Rect(windowCentre - size * 0.5f, size);
            return size;
        }

        private void BuildCells(Vector2 windowSize)
        {
            RectTransform cells = UiFactory.Rect("Cells", transform, windowCentre, windowSize);
            for (int r = 0; r < machine.Reels; r++)
            {
                for (int row = 0; row < machine.Rows; row++)
                {
                    UiFactory.Image("Cell", cells, theme.reelCell, CellCentre(r, row) - windowCentre, cell);
                }
            }
        }

        private void BuildReels(Vector2 windowSize)
        {
            RectTransform reelRoot = UiFactory.Rect("Reels", transform, windowCentre, windowSize);
            reels = new ReelView[machine.Reels];
            for (int r = 0; r < machine.Reels; r++)
            {
                RectTransform column = UiFactory.Rect("Reel " + (r + 1), reelRoot, new Vector2(CellCentre(r, 0).x - windowCentre.x, 0f), cell);
                reels[r] = column.gameObject.AddComponent<ReelView>();
                int start = UnityEngine.Random.Range(0, machine.Strips[r].Length);
                reels[r].Build(machine.Strips[r], machine.Rows, cell, gap, theme.symbolScale, theme.glow, ArtFor, start, theme.symbolMaterial);
            }
        }

        // Stone housing over the edges of the reels: a soft shadow just inside its window, then the pylons, lintel and sill,
        // which keep their size and reach a little over the cells so the reels sit inside them
        private void BuildHousing(Vector2 windowSize)
        {
            if (theme.reelHousing == null)
            {
                return;
            }

            Vector2 opening = windowSize - Vector2.one * (theme.housingOverlap * 2f);
            if (theme.windowShadow != null)
            {
                Image shadow = UiFactory.Image("Window Shadow", transform, theme.windowShadow, windowCentre, opening);
                shadow.type = Image.Type.Sliced;
            }

            Image housing = UiFactory.Image("Housing", transform, theme.reelHousing, windowCentre, opening);
            housing.type = Image.Type.Sliced;
            housing.pixelsPerUnitMultiplier = 1f / theme.housingBorderScale;
            Vector4 b = theme.reelHousing.border * theme.housingBorderScale; // left, bottom, right, top
            housing.rectTransform.sizeDelta = opening + new Vector2(b.x + b.z, b.y + b.w);
            housing.rectTransform.anchoredPosition = windowCentre + new Vector2((b.z - b.x) * 0.5f, (b.w - b.y) * 0.5f);
        }

        // The frame wraps the window; its corners keep their size
        private void BuildFrame(Vector2 windowSize)
        {
            if (theme.reelFrame == null)
            {
                return;
            }

            Image frame = UiFactory.Image("Frame", transform, theme.reelFrame, windowCentre, windowSize);
            frame.type = Image.Type.Sliced;
            frame.pixelsPerUnitMultiplier = 1f / theme.frameBorderScale;
            Vector4 b = theme.reelFrame.border * theme.frameBorderScale; // left, bottom, right, top
            frame.rectTransform.sizeDelta = windowSize + new Vector2(b.x + b.z, b.y + b.w);
            frame.rectTransform.anchoredPosition = windowCentre + new Vector2((b.z - b.x) * 0.5f, (b.w - b.y) * 0.5f);
        }

        private ThemeDefinition.SymbolArt ArtFor(int symbol)
        {
            return theme.Symbol(machine.Symbols[symbol].Id);
        }

        // Centre of a cell in this view's local space
        public Vector2 CellCentre(int reel, int row)
        {
            float x = Window.xMin + cell.x * 0.5f + reel * (cell.x + gap);
            float y = Window.yMax - cell.y * 0.5f - row * (cell.y + gap);
            return new Vector2(x, y);
        }

        // A reel has landed (its index, 0 = leftmost), in the order set by StopOrder
        public event Action<int> ReelStopped;
        // The Sealed Relic sweeps over a reel
        public event Action<int> RelicExpanded;
        // The last reel of a spin has landed
        public event Action AllReelsStopped;
        // Anticipation began (or moved on) and this reel is the one being waited for
        public event Action<int> AnticipationStarted;
        // The last anticipating reel has landed
        public event Action AnticipationEnded;

        // The reels the last spin anticipated, in the order they landed
        public IReadOnlyList<int> AnticipatedReels => anticipator != null ? anticipator.AnticipatedReels : Array.Empty<int>();

        // Each reel's place in the given order: 0 for the first, 1 for the next..
        private int[] Ranks(ReelOrder order)
        {
            var ranks = new int[reels.Length];
            for (int r = 0; r < ranks.Length; r++)
            {
                ranks[r] = order == ReelOrder.AllAtOnce ? 0 : r;
            }

            if (order == ReelOrder.Random)
            {
                for (int i = ranks.Length - 1; i > 0; i--)
                {
                    int j = UnityEngine.Random.Range(0, i + 1);
                    (ranks[i], ranks[j]) = (ranks[j], ranks[i]);
                }
            }

            return ranks;
        }

        // Spins every reel to the outcome's stops and calls back when the last one lands
        public void Spin(SpinOutcome outcome, bool fast, Action onAllStopped)
        {
            ClearWins();
            int stopped = 0;
            int[] starts = Ranks(startOrder);
            int[] stops = Ranks(stopOrder);
            float baseRun = fast ? FastRunSeconds : RunSeconds;
            float gapBetweenStops = fast ? fastStopGap : stopGap;
            float lastStart = (reels.Length - 1) * startGap;
            bool anticipate = anticipation && stopOrder != ReelOrder.AllAtOnce;
            float[] extra = anticipator.Plan(outcome, stops, anticipate, fast ? fastAnticipationSeconds : anticipationSeconds);
            for (int r = 0; r < reels.Length; r++)
            {
                int reel = r;
                float delay = starts[r] * startGap;
                // landings follow the stop order, whatever the start order
                float landAt = lastStart + baseRun + stops[r] * gapBetweenStops + extra[r];
                float run = Mathf.Max(0.3f, landAt - delay);
                reels[r].Spin(outcome.Stops[r], delay, run, () =>
                {
                    LandSpecials(reel);
                    ReelStopped?.Invoke(reel);
                    stopped++;
                    anticipator.ReelLanded(reel);
                    if (stopped == reels.Length)
                    {
                        AllReelsStopped?.Invoke();
                    }

                    if (stopped == reels.Length)
                    {
                        onAllStopped?.Invoke();
                    }
                });
            }
        }

        // A spin for show only, with no outcome behind it
        public void Present(int[] stops, Action onAllStopped)
        {
            ClearWins();
            int stopped = 0;
            for (int r = 0; r < reels.Length; r++)
            {
                int reel = r;
                float delay = r * startGap;
                reels[r].Spin(stops[r], delay, RunSeconds + r * stopGap, () =>
                {
                    LandSpecials(reel);
                    ReelStopped?.Invoke(reel);
                    stopped++;
                    if (stopped == reels.Length)
                    {
                        AllReelsStopped?.Invoke();
                        onAllStopped?.Invoke();
                    }
                });
            }
        }

        // A layer the size of the reel window, over the symbols but under the frame and housing
        public RectTransform AddCover(string coverName)
        {
            RectTransform cover = UiFactory.Rect(coverName, transform, windowCentre, Window.size);
            cover.SetSiblingIndex(paylineLayer.GetSiblingIndex() + 1);
            return cover;
        }

        // Lands all reels quickly
        public void Hurry()
        {
            foreach (ReelView reel in reels)
            {
                reel.Hurry();
            }
        }

        public SymbolView SymbolAt(GridPosition position)
        {
            return reels[position.Reel].ViewAt(position.Row);
        }

        // The relic sweeps down each reel it covers: a flash of light, then every cell turns to the relic, top to bottom
        public IEnumerator ExpandRelic(ExpandingWin win)
        {
            foreach (int reel in win.Reels)
            {
                anticipator.Flash(reel);
                RelicExpanded?.Invoke(reel);
                for (int row = 0; row < machine.Rows; row++)
                {
                    Burn(new GridPosition(reel, row), win.Symbol);
                    yield return relicRowPause;
                }

                yield return relicReelPause;
            }
        }

        public Vector3 CellWorldPosition(GridPosition position)
        {
            return transform.TransformPoint(CellCentre(position.Reel, position.Row));
        }

        // A landed symbol turns into another (a burned-in wild) with a flash and a ring of light; the next spin resets it
        public void Burn(GridPosition position, int symbol)
        {
            SymbolView view = SymbolAt(position);
            view.SetSymbol(symbol, ArtFor(symbol));
            view.Land();
            if (fx != null)
            {
                fx.Land(CellCentre(position.Reel, position.Row), cell, view.Art);
            }
        }

        // Celebrates the given cells and dims the rest of the window
        public void HighlightCells(IReadOnlyList<GridPosition> positions, float seconds)
        {
            StopCelebrating();
            for (int i = 0; i < positions.Count; i++)
            {
                GridPosition position = positions[i];
                SymbolView view = SymbolAt(position);
                if (!celebrating.Contains(view))
                {
                    view.Celebrate(seconds);
                    celebrating.Add(view);
                    if (fx != null)
                    {
                        fx.Play(CellCentre(position.Reel, position.Row), cell, view.Art, seconds);
                    }
                }
            }
            for (int r = 0; r < reels.Length; r++)
            {
                for (int row = 0; row < machine.Rows; row++)
                {
                    SymbolView view = reels[r].ViewAt(row);
                    view.SetDimmed(celebrating.Count > 0 && !celebrating.Contains(view));
                }
            }
        }

        // Draws payline line across the whole window, with an amount badge
        public void ShowLine(int line, long amount, int slot)
        {
            while (paylines.Count <= slot)
            {
                paylines.Add(PaylineView.Create(paylineLayer, theme));
            }

            int[] rows = machine.Paylines[line];
            var points = new List<Vector2>(rows.Length + 2);
            Vector2 first = CellCentre(0, rows[0]);
            points.Add(first - new Vector2(cell.x * 0.5f, 0f));
            for (int r = 0; r < rows.Length; r++)
            {
                points.Add(CellCentre(r, rows[r]));
            }

            points.Add(CellCentre(rows.Length - 1, rows[rows.Length - 1]) + new Vector2(cell.x * 0.5f, 0f));
            paylines[slot].Show(points, amount, theme.paleGold);
        }

        public void HideLines()
        {
            foreach (PaylineView line in paylines)
            {
                line.Hide();
            }
        }

        public void ClearWins()
        {
            HideLines();
            StopCelebrating();
            if (reels == null)
            {
                return;
            }

            foreach (ReelView reel in reels)
            {
                for (int row = 0; row < machine.Rows; row++)
                {
                    reel.ViewAt(row).SetDimmed(false);
                }
            }
        }

        // Builds the anticipation columns over every reel and forwards their events
        private void BuildAnticipation(Vector2 windowSize, RectTransform layer)
        {
            anticipator = new ReelAnticipation(machine);
            anticipator.Started += reel => AnticipationStarted?.Invoke(reel);
            anticipator.Ended += () => AnticipationEnded?.Invoke();
            var centres = new Vector2[reels.Length];
            for (int r = 0; r < reels.Length; r++)
            {
                centres[r] = new Vector2(CellCentre(r, 0).x, windowCentre.y);
            }

            var size = new Vector2(cell.x + gap, windowSize.y + gap);
            anticipator.Build(layer, theme, centres, size, windowSize.y * 0.5f, cell.x * 0.9f);
        }

        // The grand symbols (wild, scatter, jackpot) thump and ring with light as their reel lands
        private void LandSpecials(int reel)
        {
            for (int row = 0; row < machine.Rows; row++)
            {
                SymbolView view = reels[reel].ViewAt(row);
                SymbolStyle style = view.Style;
                if (view.Art == null || (style != SymbolStyle.Wild && style != SymbolStyle.Scatter && style != SymbolStyle.Jackpot))
                {
                    continue;
                }

                view.Land();
                if (fx != null)
                {
                    fx.Land(CellCentre(reel, row), cell, view.Art);
                }
            }
        }

        // While the reels rest, a gem, crown or wild now and then catches the light
        private void Update()
        {
            FadeAnticipation(Time.deltaTime);
            GlintNow();
        }

        // The awaited reel's frame of light swells in and throbs; the others fade out
        private void FadeAnticipation(float deltaTime)
        {
            if (anticipator != null)
            {
                anticipator.Tick(deltaTime);
            }
        }

        // Every few seconds, while nothing else is happening, one resting gem or treasure catches the light
        private void GlintNow()
        {
            if (reels == null || Time.time < nextGlint)
            {
                return;
            }

            nextGlint = Time.time + UnityEngine.Random.Range(2.2f, 4.2f);
            if (IsSpinning || celebrating.Count > 0)
            {
                return;
            }

            List<SymbolView> candidates = glintCandidates;
            candidates.Clear();
            foreach (ReelView reel in reels)
            {
                for (int row = 0; row < machine.Rows; row++)
                {
                    SymbolView view = reel.ViewAt(row);
                    if (view.Art != null && view.Style != SymbolStyle.Card)
                    {
                        candidates.Add(view);
                    }
                }
            }

            if (candidates.Count > 0)
            {
                candidates[UnityEngine.Random.Range(0, candidates.Count)].Glint();
            }
        }

        private void StopCelebrating()
        {
            if (fx != null)
            {
                fx.StopAll();
            }

            foreach (SymbolView view in celebrating)
            {
                view.StopCelebrating();
            }

            celebrating.Clear();
        }
    }
}
