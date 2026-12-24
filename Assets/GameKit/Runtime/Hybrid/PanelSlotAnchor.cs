using UnityEngine;
using UnityEngine.UIElements;

namespace GameKit
{
    // Keeps a uGUI element over a UI Toolkit slot, for example the spin button in a Toolkit HUD. It sets the
    // element's anchors and size; the panel and the canvas must cover the same screen.
    public sealed class PanelSlotAnchor : MonoBehaviour
    {
        [SerializeField]
        private RectTransform target;
        [SerializeField]
        private Canvas canvas;
        private VisualElement slot;

        //--------- Unity Methods ------
        private void LateUpdate()
        {
            Place();
        }

        //--------- Unity Methods ------
        // Adds an anchor to target, which is drawn by canvas
        public static PanelSlotAnchor Attach(RectTransform target, Canvas canvas)
        {
            var anchor = target.gameObject.AddComponent<PanelSlotAnchor>();
            anchor.target = target;
            anchor.canvas = canvas;
            return anchor;
        }

        // Starts following panelSlot (null stops following)
        public void Follow(VisualElement panelSlot)
        {
            slot = panelSlot;
            Place();
        }

        // Moves target over the slot; leaves it where it is until the slot has been laid out
        public void Place()
        {
            if (slot == null || slot.panel == null)
            {
                return;
            }

            Rect bounds = slot.worldBound;
            float panelWidth = slot.panel.visualTree.layout.width;
            if (!(bounds.width > 0f) || !(bounds.height > 0f) || !(panelWidth > 0f))
            {
                return;
            }

            // canvas.pixelRect, not Screen: in the Editor, Screen can report another size outside the player loop
            Vector2 pixels = canvas.pixelRect.size;
            float scale = pixels.x / panelWidth;
            Vector2 screenMin = new Vector2(bounds.xMin * scale, pixels.y - bounds.yMax * scale);
            Vector2 screenMax = new Vector2(bounds.xMax * scale, pixels.y - bounds.yMin * scale);
            var parent = (RectTransform)target.parent;
            Camera eventCamera = EventCamera();
            RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, screenMin, eventCamera, out Vector2 localMin);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, screenMax, eventCamera, out Vector2 localMax);
            Vector2 size = localMax - localMin;
            Vector2 position = localMin + Vector2.Scale(size, target.pivot);
            // writing the same values every frame would still rebuild the canvas
            if (target.anchorMin == parent.pivot && target.anchorMax == parent.pivot && target.sizeDelta == size && target.anchoredPosition == position)
            {
                return;
            }

            target.anchorMin = parent.pivot;
            target.anchorMax = parent.pivot;
            target.sizeDelta = size;
            target.anchoredPosition = position;
        }

        private Camera EventCamera()
        {
            if (canvas.renderMode == RenderMode.ScreenSpaceOverlay)
            {
                return null;
            }

            return canvas.worldCamera;
        }
    }
}
