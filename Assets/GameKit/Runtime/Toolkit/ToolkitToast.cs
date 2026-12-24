using UnityEngine.UIElements;

namespace GameKit
{
    // A short message on a pill; it never takes a click
    [UxmlElement]
    public partial class ToolkitToast : VisualElement
    {
        public const string UssClass = "gk-toast";
        public const string LabelClass = UssClass + "__label";

        private readonly Label label = new Label();

        public ToolkitToast()
        {
            AddToClassList(UssClass);
            label.AddToClassList(LabelClass);
            pickingMode = PickingMode.Ignore;
            label.pickingMode = PickingMode.Ignore;
            Add(label);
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
    }
}
