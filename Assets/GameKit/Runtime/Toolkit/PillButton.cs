using System;
using UnityEngine.UIElements;

namespace GameKit
{
    // A pill with a label and an optional icon beside it
    [UxmlElement]
    public partial class PillButton : VisualElement
    {
        public const string UssClass = "gk-pill-button";
        public const string LabelClass = UssClass + "__label";
        public const string IconClass = UssClass + "__icon";

        private readonly Label label = new Label();
        private readonly VisualElement icon = new VisualElement();

        public event Action Clicked;

        public PillButton()
        {
            AddToClassList(UssClass);
            label.AddToClassList(LabelClass);
            icon.AddToClassList(IconClass);
            label.pickingMode = PickingMode.Ignore;
            icon.pickingMode = PickingMode.Ignore;
            Add(icon);
            Add(label);
            ToolkitPress.MakePressable(this, Press);
        }

        [UxmlAttribute]
        public string Text
        {
            get
            {
                return label.text;
            }
            set
            {
                label.text = value;
            }
        }

        public VisualElement Icon
        {
            get
            {
                return icon;
            }
        }

        private void Press()
        {
            Clicked?.Invoke();
        }
    }
}
