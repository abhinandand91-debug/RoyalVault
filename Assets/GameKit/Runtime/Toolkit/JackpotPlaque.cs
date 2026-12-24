using PrimeTween;
using UnityEngine;
using UnityEngine.UIElements;

namespace GameKit
{
    // A plaque with an optional edge and icon, a prize's name and its live value; it pulses when the prize is won
    [UxmlElement]
    public partial class JackpotPlaque : VisualElement
    {
        public const string UssClass = "gk-jackpot-plaque";
        public const string EdgeClass = UssClass + "__edge";
        public const string IconClass = UssClass + "__icon";
        public const string ReadoutClass = UssClass + "__readout";

        private const float PulseScale = 1.08f;
        private const float PulseSeconds = 0.18f;
        private const int PulseCycles = 8;

        private readonly VisualElement edge = new VisualElement();
        private readonly VisualElement icon = new VisualElement();
        private readonly CreditReadout readout = new CreditReadout();
        private Tween pulse;

        public JackpotPlaque()
        {
            AddToClassList(UssClass);
            edge.AddToClassList(EdgeClass);
            icon.AddToClassList(IconClass);
            readout.AddToClassList(ReadoutClass);
            pickingMode = PickingMode.Ignore;
            edge.pickingMode = PickingMode.Ignore;
            icon.pickingMode = PickingMode.Ignore;
            Add(edge);
            Add(icon);
            Add(readout);
        }

        [UxmlAttribute]
        public string Title
        {
            get
            {
                return readout.Caption;
            }
            set
            {
                readout.Caption = value;
            }
        }

        public CreditReadout Value
        {
            get
            {
                return readout;
            }
        }

        // Swells and settles a few times, ending at its own size
        public void Pulse()
        {
            pulse.Stop();
            var settings = new TweenSettings<float>(1f, PulseScale, PulseSeconds, Ease.OutCubic, PulseCycles, CycleMode.Yoyo);
            pulse = Tween.Custom(this, settings, SetScale);
        }

        // Stops the pulse at rest and shows the final value, for when the plaque leaves the screen
        public void Finish()
        {
            pulse.Stop();
            SetScale(this, 1f);
            readout.Set(readout.Target);
        }

        private static void SetScale(JackpotPlaque plaque, float size)
        {
            plaque.style.scale = new Scale(new Vector2(size, size));
        }
    }
}
