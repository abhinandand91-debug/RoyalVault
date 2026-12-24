using System.Collections.Generic;
using GameKit;
using UnityEngine.UIElements;

namespace RoyalVault.Unity
{
    // The three jackpot plaques: centre, left, right. Each look's stylesheet lays them out and gives them their art.
    [UxmlElement]
    public partial class RoyalVaultJackpots : VisualElement
    {
        public const string UssClass = "rv-jackpots";

        private static readonly string[] SlotClasses = { "rv-jackpot-top", "rv-jackpot-second", "rv-jackpot-third" };

        private readonly JackpotPlaque[] plaques = new JackpotPlaque[SlotClasses.Length];

        public RoyalVaultJackpots()
        {
            AddToClassList("gk-skin");
            AddToClassList(UssClass);
            pickingMode = PickingMode.Ignore;
            VisualElement band = Layer(this, "rv-band");
            VisualElement origin = Layer(band, "rv-origin");
            for (int slot = 0; slot < plaques.Length; slot++)
            {
                var plaque = new JackpotPlaque();
                plaque.AddToClassList(SlotClasses[slot]);
                origin.Add(plaque);
                plaques[slot] = plaque;
            }
        }

        // Centre, left, right
        public IReadOnlyList<JackpotPlaque> Plaques => plaques;

        private static VisualElement Layer(VisualElement parent, string ussClass)
        {
            var layer = new VisualElement();
            layer.AddToClassList(ussClass);
            layer.pickingMode = PickingMode.Ignore;
            parent.Add(layer);
            return layer;
        }
    }
}
