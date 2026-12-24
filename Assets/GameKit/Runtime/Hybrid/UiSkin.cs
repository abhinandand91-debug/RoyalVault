using TMPro;
using UnityEngine;
using UnityEngine.UIElements;

namespace GameKit
{
    // One look's shared styling for both UI systems: the palette, the TextMeshPro fonts for uGUI, and the stylesheet
    // that gives UI Toolkit the same palette (--gk-* variables on .gk-skin) and typefaces (.gk-font-* classes)
    [CreateAssetMenu(menuName = "GameKit/UI Skin")]
    public sealed class UiSkin : ScriptableObject
    {
        [Header("Palette")]
        [Tooltip("Frames, titles and borders")]
        public Color primary = new Color32(232, 199, 122, 255);
        [Tooltip("Values and highlighted text")]
        public Color highlight = new Color32(255, 231, 166, 255);
        [Tooltip("Body text")]
        public Color text = new Color32(243, 233, 210, 255);
        [Tooltip("Captions and inactive text")]
        public Color mutedText = new Color32(179, 154, 102, 255);
        [Tooltip("The darkest backdrop")]
        public Color background = new Color32(10, 9, 13, 255);
        [Tooltip("Panels and the control deck")]
        public Color surface = new Color32(11, 38, 28, 255);
        [Tooltip("Magic and active states")]
        public Color accent = new Color32(53, 216, 232, 255);

        [Header("TextMeshPro fonts (uGUI)")]
        public TMP_FontAsset displayFont;
        public TMP_FontAsset headingFont;
        public TMP_FontAsset labelFont;
        public TMP_FontAsset bodyFont;

        [Header("UI Toolkit")]
        [Tooltip("Sets the --gk-* colour variables to the palette above and the .gk-font-* classes to the same typefaces")]
        public StyleSheet styleSheet;
    }
}
