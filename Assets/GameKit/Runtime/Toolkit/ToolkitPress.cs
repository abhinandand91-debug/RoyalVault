using System;
using UnityEngine.UIElements;

namespace GameKit
{
    // Turns a VisualElement into a button: a click raises the action unless the element is disabled
    public static class ToolkitPress
    {
        public const string PressableClass = "gk-pressable";

        public static void MakePressable(VisualElement element, Action onClick)
        {
            element.AddToClassList(PressableClass);
            element.pickingMode = PickingMode.Position;
            element.AddManipulator(new Clickable(onClick));
        }
    }
}
