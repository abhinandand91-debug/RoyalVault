using System;
using System.Collections;
using System.Collections.Generic;
using GameKit;
using NUnit.Framework;
using RoyalVault.Unity;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UI;
using UnityEngine.UIElements;
using Image = UnityEngine.UI.Image;
using Object = UnityEngine.Object;

namespace RoyalVault.Tests
{
    // GameKit's hybrid UI foundation: uGUI canvases and UI Toolkit panels share one sort-order stack (UiLayers),
    // a uGUI element follows a Toolkit slot (PanelSlotAnchor), and each look's skin agrees with its stylesheet
    public sealed class HybridUiTests
    {
        private const float PanelTolerance = 1f;

        private readonly List<Object> created = new List<Object>();

        [TearDown]
        public void Destroy()
        {
            foreach (Object owned in created)
            {
                if (owned != null)
                {
                    Object.Destroy(owned);
                }
            }

            created.Clear();
        }

        [UnityTest]
        public IEnumerator TheAnchorPlacesItsElementOverTheSlotOnceTheSlotIsLaidOut()
        {
            UIDocument document = Document(UiLayers.Hud);
            VisualElement slot = Box(document.rootVisualElement, 1700f, 880f, 150f, 150f);
            Canvas canvas = Canvas(UiLayers.Hud + 1);
            Image button = ImageOn(canvas, "Spin", Color.white);
            Vector2 before = button.rectTransform.anchoredPosition;
            PanelSlotAnchor anchor = PanelSlotAnchor.Attach(button.rectTransform, canvas);

            anchor.Follow(slot);
            Assert.That(button.rectTransform.anchoredPosition, Is.EqualTo(before), "nothing moves before the panel lays the slot out");

            yield return Frames();
            AssertCovers(button.rectTransform, slot);
        }

        [UnityTest]
        public IEnumerator TheAnchorFollowsTheSlotWhenTheLayoutChanges()
        {
            UIDocument document = Document(UiLayers.Hud);
            VisualElement slot = Box(document.rootVisualElement, 1700f, 880f, 150f, 150f);
            Canvas canvas = Canvas(UiLayers.Hud + 1);
            Image button = ImageOn(canvas, "Spin", Color.white);
            PanelSlotAnchor.Attach(button.rectTransform, canvas).Follow(slot);
            yield return Frames();

            slot.style.left = 200f;
            slot.style.top = 300f;
            slot.style.width = 220f;
            yield return Frames();

            AssertCovers(button.rectTransform, slot);
        }

        [UnityTest]
        public IEnumerator CanvasesAndPanelsTakeInputInUiLayersOrder()
        {
            created.Add(new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule)));
            Canvas machineCanvas = Canvas(UiLayers.Machine);
            Image machine = ImageOn(machineCanvas, "Machine", Color.blue);
            Stretch(machine.rectTransform);
            UIDocument hud = Document(UiLayers.Hud);
            VisualElement bar = Box(hud.rootVisualElement, 0f, 900f, 1920f, 180f);
            bar.pickingMode = PickingMode.Position;
            Canvas overlayCanvas = Canvas(UiLayers.Overlay);
            Image overlay = ImageOn(overlayCanvas, "Overlay", Color.red);
            yield return Frames();
            Vector2 barPoint = ScreenPoint(bar, new Vector2(0.25f, 0.5f));
            overlay.rectTransform.position = barPoint;
            overlay.rectTransform.sizeDelta = new Vector2(100f, 100f);
            yield return Frames();

            Assert.That(TopHit(new Vector2(Screen.width * 0.5f, Screen.height * 0.75f)), Is.EqualTo(machine.gameObject), "above the HUD bar: the machine");
            Assert.That(TopHit(ScreenPoint(bar, new Vector2(0.75f, 0.5f))).name, Is.EqualTo(hud.panelSettings.name), "on the bar: the HUD panel, not the machine below it");
            Assert.That(TopHit(barPoint), Is.EqualTo(overlay.gameObject), "the overlay canvas above the HUD panel");
        }

        [Test]
        public void ThemeColoursAndFontsLiveInTheSkin()
        {
            var skin = ScriptableObject.CreateInstance<UiSkin>();
            var theme = ScriptableObject.CreateInstance<ThemeDefinition>();
            created.Add(skin);
            created.Add(theme);
            theme.skin = skin;

            theme.gold = Color.green;
            theme.dimGold = Color.cyan;

            Assert.That(skin.primary, Is.EqualTo(Color.green));
            Assert.That(skin.mutedText, Is.EqualTo(Color.cyan));
            skin.highlight = Color.magenta;
            Assert.That(theme.paleGold, Is.EqualTo(Color.magenta));
        }

        [Test]
        public void AThemeWithoutASkinSaysToRunBuildEverything()
        {
            var theme = ScriptableObject.CreateInstance<ThemeDefinition>();
            created.Add(theme);

            var error = Assert.Throws<InvalidOperationException>(() =>
            {
                _ = theme.gold;
            });
            StringAssert.Contains("Build Everything", error.Message);
        }

#if UNITY_EDITOR
        // The baked win frames are drawn in the Art Deco style; in the other looks they would swap the symbol's art
        [Test]
        public void EachNewerLooksSymbolsWinWithTheirOwnArt([Values("Emerald", "Noir")] string look)
        {
            var theme = UnityEditor.AssetDatabase.LoadAssetAtPath<ThemeDefinition>("Assets/RoyalVault/Data/RoyalVault_" + look + "_Theme.asset");
            Assert.That(theme, Is.Not.Null, "made by Build Everything");
            foreach (ThemeDefinition.SymbolArt art in theme.symbols)
            {
                Assert.That(art.winAnimation == null, Is.True, art.id + " has no Art Deco win frames");
            }
        }

        // The Noir look renames every symbol but the wild; the other looks keep the names their ids give
        [Test]
        public void NoirNamesItsSymbolsAndTheOtherLooksKeepTheirs()
        {
            var noir = UnityEditor.AssetDatabase.LoadAssetAtPath<ThemeDefinition>("Assets/RoyalVault/Data/RoyalVault_Noir_Theme.asset");
            Assert.That(noir, Is.Not.Null, "made by Build Everything");
            foreach (ThemeDefinition.SymbolArt art in noir.symbols)
            {
                Assert.That(art.sprite, Is.Not.Null, art.id + " has art");
                Assert.That(art.blur, Is.Not.Null, art.id + " has a blurred copy");
                Assert.That(noir.SymbolName(art.id, "ID"), art.id == "wild" ? Is.EqualTo("ID") : Is.Not.EqualTo("ID"), art.id);
            }

            var emerald = UnityEditor.AssetDatabase.LoadAssetAtPath<ThemeDefinition>("Assets/RoyalVault/Data/RoyalVault_Emerald_Theme.asset");
            Assert.That(emerald.SymbolName("ankh", "ANKH"), Is.EqualTo("ANKH"));
            Assert.That(emerald.words.treasuryTitle, Is.EqualTo("THE TREASURY"));
        }

        [UnityTest]
        public IEnumerator EachLookStylesheetMatchesItsSkin([Values("RoyalVault_Skin", "RoyalVault_Emerald_Skin", "RoyalVault_Noir_Skin")] string skinName)
        {
            var skin = UnityEditor.AssetDatabase.LoadAssetAtPath<UiSkin>("Assets/RoyalVault/Data/" + skinName + ".asset");
            if (skin == null)
            {
                Assert.Inconclusive(skinName + " is made by Build Everything for its look; build that look first.");
            }

            Assert.That(skin.styleSheet, Is.Not.Null, "the skin points at its look's stylesheet");
            UIDocument document = Document(UiLayers.Hud);
            VisualElement root = Box(document.rootVisualElement, 0f, 0f, 400f, 400f);
            root.styleSheets.Add(skin.styleSheet);
            root.AddToClassList("gk-skin");
            var labels = new Dictionary<string, Label>();
            foreach (string role in new[] { "display", "heading", "label", "body" })
            {
                var label = new Label("ROYAL VAULT");
                label.AddToClassList("gk-font-" + role);
                root.Add(label);
                labels[role] = label;
            }

            yield return Frames();

            AssertVariable(root, "--gk-primary", skin.primary);
            AssertVariable(root, "--gk-highlight", skin.highlight);
            AssertVariable(root, "--gk-text", skin.text);
            AssertVariable(root, "--gk-muted-text", skin.mutedText);
            AssertVariable(root, "--gk-background", skin.background);
            AssertVariable(root, "--gk-surface", skin.surface);
            AssertVariable(root, "--gk-accent", skin.accent);
            Assert.That(labels["display"].resolvedStyle.unityFontDefinition.font, Is.EqualTo(skin.displayFont.sourceFontFile), "display");
            Assert.That(labels["heading"].resolvedStyle.unityFontDefinition.font, Is.EqualTo(skin.headingFont.sourceFontFile), "heading");
            Assert.That(labels["label"].resolvedStyle.unityFontDefinition.font, Is.EqualTo(skin.labelFont.sourceFontFile), "label");
            Assert.That(labels["body"].resolvedStyle.unityFontDefinition.font, Is.EqualTo(skin.bodyFont.sourceFontFile), "body");
        }
#endif

        private static void AssertVariable(VisualElement element, string variable, Color expected)
        {
            bool found = element.customStyle.TryGetValue(new CustomStyleProperty<Color>(variable), out Color actual);
            Assert.That(found, Is.True, variable + " is set");
            Assert.That(actual.r, Is.EqualTo(expected.r).Within(0.5f / 255f), variable + " red");
            Assert.That(actual.g, Is.EqualTo(expected.g).Within(0.5f / 255f), variable + " green");
            Assert.That(actual.b, Is.EqualTo(expected.b).Within(0.5f / 255f), variable + " blue");
        }

        // The element's corners, read back into panel space through UI Toolkit's own conversion, match the slot
        private static void AssertCovers(RectTransform element, VisualElement slot)
        {
            var corners = new Vector3[4];
            element.GetWorldCorners(corners);
            Vector2 bottomLeft = RuntimePanelUtils.ScreenToPanel(slot.panel, new Vector2(corners[0].x, Screen.height - corners[0].y));
            Vector2 topRight = RuntimePanelUtils.ScreenToPanel(slot.panel, new Vector2(corners[2].x, Screen.height - corners[2].y));
            Rect bounds = slot.worldBound;
            Assert.That(bottomLeft.x, Is.EqualTo(bounds.xMin).Within(PanelTolerance), "left");
            Assert.That(topRight.x, Is.EqualTo(bounds.xMax).Within(PanelTolerance), "right");
            Assert.That(topRight.y, Is.EqualTo(bounds.yMin).Within(PanelTolerance), "top");
            Assert.That(bottomLeft.y, Is.EqualTo(bounds.yMax).Within(PanelTolerance), "bottom");
        }

        private static Vector2 ScreenPoint(VisualElement element, Vector2 fraction)
        {
            Rect bounds = element.worldBound;
            float scale = Screen.width / element.panel.visualTree.layout.width;
            float panelX = bounds.xMin + bounds.width * fraction.x;
            float panelY = bounds.yMin + bounds.height * fraction.y;
            return new Vector2(panelX * scale, Screen.height - panelY * scale);
        }

        private static GameObject TopHit(Vector2 point)
        {
            var pointer = new PointerEventData(EventSystem.current);
            pointer.position = point;
            var results = new List<RaycastResult>();
            EventSystem.current.RaycastAll(pointer, results);
            Assert.That(results, Is.Not.Empty, "something at " + point);
            return results[0].gameObject;
        }

        private UIDocument Document(int sortingOrder)
        {
            var settings = ScriptableObject.CreateInstance<PanelSettings>();
            settings.name = "Test Panel " + sortingOrder;
            settings.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            settings.referenceResolution = new Vector2Int(1920, 1080);
            settings.screenMatchMode = PanelScreenMatchMode.Expand;
            settings.sortingOrder = sortingOrder;
#if UNITY_EDITOR
            settings.themeStyleSheet = UnityEditor.AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>("Assets/GameKit/UI/GameKitTheme.tss");
#endif
            created.Add(settings);
            var holder = new GameObject("Document " + sortingOrder);
            created.Add(holder);
            var document = holder.AddComponent<UIDocument>();
            document.panelSettings = settings;
            return document;
        }

        private static VisualElement Box(VisualElement parent, float left, float top, float width, float height)
        {
            var box = new VisualElement();
            box.style.position = Position.Absolute;
            box.style.left = left;
            box.style.top = top;
            box.style.width = width;
            box.style.height = height;
            box.pickingMode = PickingMode.Ignore;
            parent.Add(box);
            return box;
        }

        private Canvas Canvas(int sortingOrder)
        {
            var holder = new GameObject("Canvas " + sortingOrder, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            created.Add(holder);
            var canvas = holder.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;
            var scaler = holder.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            return canvas;
        }

        private static Image ImageOn(Canvas canvas, string imageName, Color color)
        {
            var holder = new GameObject(imageName, typeof(RectTransform), typeof(Image));
            holder.transform.SetParent(canvas.transform, false);
            var image = holder.GetComponent<Image>();
            image.color = color;
            return image;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static IEnumerator Frames(int count = 3)
        {
            for (int index = 0; index < count; index++)
            {
                yield return null;
            }
        }
    }
}
