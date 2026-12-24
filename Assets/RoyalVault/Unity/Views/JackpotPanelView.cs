using System.Collections.Generic;
using GameKit;
using SlotKit;
using UnityEngine;
using UnityEngine.UIElements;

namespace RoyalVault.Unity
{
    // The jackpot plaques: the top tier in the centre, the next ones left and right, values counting live.
    // They are UI Toolkit (RoyalVaultJackpots), in the same panel as the console HUD.
    public sealed class JackpotPanelView : MonoBehaviour
    {
        [Tooltip("The panel the plaques draw in")]
        [SerializeField]
        private UIDocument document;
        [Tooltip("An empty uGUI rect kept over the top plaque, for the coach mark that points at it")]
        [SerializeField]
        private PanelSlotAnchor topAnchor;

        private RoyalVaultJackpots layer;
        private JackpotPool pool;
        // plaque slot for each tier, -1 when the tier has no plaque
        private int[] slotOfTier = new int[0];

        public RectTransform TopPlaque => topAnchor != null ? (RectTransform)topAnchor.transform : null;
        // The plaques' elements, for tests and tools
        public RoyalVaultJackpots Layer
        {
            get
            {
                if (layer == null)
                {
                    layer = new RoyalVaultJackpots();
                }

                return layer;
            }
        }

        //--------- Unity Methods ------
        private void Awake()
        {
            if (topAnchor != null)
            {
                topAnchor.Follow(Layer.Plaques[0]);
            }
        }

        private void OnEnable()
        {
            ToolkitPanel.Attach(document, Layer);
        }

        private void Start()
        {
            ToolkitPanel.Attach(document, Layer);
        }

        private void OnDisable()
        {
            FinishPlaques();
        }

        private void OnDestroy()
        {
            if (pool != null)
            {
                pool.Changed -= OnChanged;
            }
        }

        //--------- Unity Methods ------
        public void Setup(UIDocument hudDocument, PanelSlotAnchor topPlaqueAnchor)
        {
            document = hudDocument;
            topAnchor = topPlaqueAnchor;
        }

        public void Bind(JackpotPool jackpots)
        {
            pool = jackpots;
            IReadOnlyList<JackpotPlaque> plaques = Layer.Plaques;
            slotOfTier = new int[pool.Count];
            for (int slot = 0; slot < plaques.Count; slot++)
            {
                int tier = pool.Count - 1 - slot; // the largest tier goes in the centre
                bool used = tier >= 0;
                plaques[slot].style.display = used ? DisplayStyle.Flex : DisplayStyle.None;
                if (!used)
                {
                    continue;
                }

                slotOfTier[tier] = slot;
                plaques[slot].Title = pool.Tier(tier).Name;
                plaques[slot].Value.Set(pool.Value(tier));
            }

            for (int tier = 0; tier < pool.Count; tier++)
            {
                if (pool.Count - 1 - tier >= plaques.Count)
                {
                    slotOfTier[tier] = -1;
                }
            }

            pool.Changed += OnChanged;
        }

        // Flashes the plaque of a tier that was just won
        public void Celebrate(int tier)
        {
            if (tier < 0 || tier >= slotOfTier.Length || slotOfTier[tier] < 0)
            {
                return;
            }

            Layer.Plaques[slotOfTier[tier]].Pulse();
        }

        private void OnChanged(int tier)
        {
            int slot = slotOfTier[tier];
            if (slot >= 0)
            {
                Layer.Plaques[slot].Value.Set(pool.Value(tier), 0.6f);
            }
        }

        private void FinishPlaques()
        {
            foreach (JackpotPlaque plaque in Layer.Plaques)
            {
                plaque.Finish();
            }
        }
    }
}
