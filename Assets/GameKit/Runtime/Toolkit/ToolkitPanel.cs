using UnityEngine.UIElements;

namespace GameKit
{
    // Puts a view's elements into a UIDocument
    public static class ToolkitPanel
    {
        // Safe to call from OnEnable and again from Start: the document may not have made its root by the first call
        public static void Attach(UIDocument document, VisualElement element)
        {
            if (document == null)
            {
                return;
            }

            VisualElement root = document.rootVisualElement;
            if (root == null || element.parent == root)
            {
                return;
            }

            root.Add(element);
        }
    }
}
