using PrimeTween;
using UnityEngine;
using UnityEngine.UIElements;

namespace GameKit
{
    // A dialog drawn with UI Toolkit in its own panel; the manager opens, orders and closes it like any other dialog
    public abstract class ToolkitDialogView : DialogView
    {
        [Tooltip("The dialog's own panel")]
        [SerializeField]
        private UIDocument document;
        [Tooltip("On: opens above the dialogs already open. Off: always draws at its panel's own sort order")]
        [SerializeField]
        private bool raisesToTop;

        // The dialog's copy of the panel settings, so ordering it never edits the asset
        private PanelSettings ownSettings;

        // What the dialog draws; its motions play on it
        protected abstract VisualElement Element { get; }
        public override bool SortsByOrder => ownSettings != null;
        public override int SortingOrder
        {
            get
            {
                return (int)ownSettings.sortingOrder;
            }
            set
            {
                ownSettings.sortingOrder = value;
            }
        }

        //--------- Unity Methods ------
        protected override void Awake()
        {
            if (raisesToTop && document != null)
            {
                PanelSettings shared = document.panelSettings;
                ownSettings = Instantiate(shared);
                ownSettings.name = shared.name;
                document.panelSettings = ownSettings;
            }

            base.Awake();
        }

        protected virtual void OnEnable()
        {
            ToolkitPanel.Attach(document, Element);
        }

        protected virtual void Start()
        {
            ToolkitPanel.Attach(document, Element);
        }

        protected virtual void OnDestroy()
        {
            if (ownSettings != null)
            {
                Destroy(ownSettings);
            }
        }

        //--------- Unity Methods ------
        public void SetupDocument(UIDocument dialogDocument, bool opensAboveOthers)
        {
            document = dialogDocument;
            raisesToTop = opensAboveOthers;
        }

        protected override void OnOpening()
        {
            Element.style.display = DisplayStyle.Flex;
        }

        protected override Sequence Animate(MotionPreset preset)
        {
            return ToolkitMotion.Play(preset, Element);
        }

        // Out of the layout too: an element that is only transparent would still take clicks
        protected override void Conceal()
        {
            Element.style.opacity = 0f;
            Element.style.display = DisplayStyle.None;
        }
    }
}
