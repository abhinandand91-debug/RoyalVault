using PrimeTween;
using UnityEngine.UIElements;

namespace GameKit
{
    // A caption over a credit value that can roll to a new value (the UI Toolkit twin of CountingText)
    [UxmlElement]
    public partial class CreditReadout : VisualElement
    {
        public const string UssClass = "gk-credit-readout";
        public const string CaptionClass = UssClass + "__caption";
        public const string ValueClass = UssClass + "__value";

        private readonly Label caption = new Label();
        private readonly Label value = new Label();
        private Tween roll;
        private double shown;
        private double rollFrom;
        private long target;
        private long written = long.MinValue;

        public CreditReadout()
        {
            AddToClassList(UssClass);
            caption.AddToClassList(CaptionClass);
            value.AddToClassList(ValueClass);
            caption.pickingMode = PickingMode.Ignore;
            value.pickingMode = PickingMode.Ignore;
            pickingMode = PickingMode.Ignore;
            Add(caption);
            Add(value);
            Write();
        }

        [UxmlAttribute]
        public string Caption
        {
            get
            {
                return caption.text;
            }
            set
            {
                caption.text = value;
            }
        }

        // The number the readout is showing or rolling to
        public long Target
        {
            get
            {
                return target;
            }
        }

        // The number on screen right now
        public string Text
        {
            get
            {
                return value.text;
            }
        }

        // Rolls from what is shown to amount over seconds (0 = at once)
        public void Set(long amount, float seconds = 0f)
        {
            Roll(shown, amount, seconds);
        }

        // Starts from from and rolls to to
        public void Roll(double from, long to, float seconds)
        {
            roll.Stop();
            target = to;
            if (seconds <= 0f)
            {
                Show(to);
                return;
            }

            rollFrom = from;
            Show(from);
            roll = Tween.Custom(this, new TweenSettings<float>(0f, 1f, seconds, Ease.Linear), AdvanceRoll);
        }

        private static void AdvanceRoll(CreditReadout readout, float progress)
        {
            readout.Show(readout.rollFrom + (readout.target - readout.rollFrom) * progress);
        }

        private void Show(double amount)
        {
            shown = amount;
            Write();
        }

        // Only touches the label when the whole number changes
        private void Write()
        {
            long whole = (long)System.Math.Round(shown);
            if (whole == written)
            {
                return;
            }

            written = whole;
            value.text = NumberFormat.Credits(whole);
        }
    }
}
