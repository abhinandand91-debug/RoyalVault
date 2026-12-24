using System;
using UnityEngine.UIElements;

namespace GameKit
{
    // Minus and plus around a caption and a value. It only asks for a step; the owner changes the bet and shows it.
    [UxmlElement]
    public partial class BetStepper : VisualElement
    {
        public const string UssClass = "gk-bet-stepper";
        public const string ButtonClass = UssClass + "__button";
        public const string MinusClass = UssClass + "__minus";
        public const string PlusClass = UssClass + "__plus";
        public const string GlyphClass = UssClass + "__glyph";
        public const string GlyphVerticalClass = UssClass + "__glyph--vertical";
        public const string CaptionClass = UssClass + "__caption";
        public const string ValueClass = UssClass + "__value";

        private readonly VisualElement minus = new VisualElement();
        private readonly VisualElement plus = new VisualElement();
        private readonly Label caption = new Label();
        private readonly Label value = new Label();
        private bool canStepDown = true;
        private bool canStepUp = true;

        public event Action DownPressed;
        public event Action UpPressed;

        public BetStepper()
        {
            AddToClassList(UssClass);
            pickingMode = PickingMode.Ignore;
            Round(minus, MinusClass, false);
            Round(plus, PlusClass, true);
            ToolkitPress.MakePressable(minus, PressDown);
            ToolkitPress.MakePressable(plus, PressUp);
            caption.AddToClassList(CaptionClass);
            value.AddToClassList(ValueClass);
            caption.pickingMode = PickingMode.Ignore;
            value.pickingMode = PickingMode.Ignore;
            Add(minus);
            Add(caption);
            Add(value);
            Add(plus);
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

        public string Value
        {
            get
            {
                return value.text;
            }
            set
            {
                this.value.text = value;
            }
        }

        public VisualElement MinusButton
        {
            get
            {
                return minus;
            }
        }

        public VisualElement PlusButton
        {
            get
            {
                return plus;
            }
        }

        // Which way the bet can still go; enabled says whether betting is allowed at all right now
        public void SetLimits(bool down, bool up, bool enabled = true)
        {
            canStepDown = down;
            canStepUp = up;
            minus.SetEnabled(enabled && down);
            plus.SetEnabled(enabled && up);
        }

        private void PressDown()
        {
            if (canStepDown)
            {
                DownPressed?.Invoke();
            }
        }

        private void PressUp()
        {
            if (canStepUp)
            {
                UpPressed?.Invoke();
            }
        }

        private static void Round(VisualElement button, string sideClass, bool withVertical)
        {
            button.AddToClassList(ButtonClass);
            button.AddToClassList(sideClass);
            var horizontal = new VisualElement();
            horizontal.AddToClassList(GlyphClass);
            horizontal.pickingMode = PickingMode.Ignore;
            button.Add(horizontal);
            if (withVertical)
            {
                var vertical = new VisualElement();
                vertical.AddToClassList(GlyphClass);
                vertical.AddToClassList(GlyphVerticalClass);
                vertical.pickingMode = PickingMode.Ignore;
                button.Add(vertical);
            }
        }
    }
}
