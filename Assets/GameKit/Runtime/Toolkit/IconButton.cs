using System;
using UnityEngine.UIElements;

namespace GameKit
{
    // A round button with an icon; Dimmed fades the icon (sound off, for example)
    [UxmlElement]
    public partial class IconButton : VisualElement
    {
        public const string UssClass = "gk-icon-button";
        public const string IconClass = UssClass + "__icon";
        public const string DimmedClass = UssClass + "--dimmed";

        private readonly VisualElement icon = new VisualElement();

        public event Action Clicked;

        public IconButton()
        {
            AddToClassList(UssClass);
            icon.AddToClassList(IconClass);
            icon.pickingMode = PickingMode.Ignore;
            Add(icon);
            ToolkitPress.MakePressable(this, Press);
        }

        public VisualElement Icon
        {
            get
            {
                return icon;
            }
        }

        public bool Dimmed
        {
            get
            {
                return ClassListContains(DimmedClass);
            }
            set
            {
                EnableInClassList(DimmedClass, value);
            }
        }

        private void Press()
        {
            Clicked?.Invoke();
        }
    }
}
