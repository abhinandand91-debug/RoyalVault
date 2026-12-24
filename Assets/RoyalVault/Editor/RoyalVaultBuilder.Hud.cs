using GameKit;
using RoyalVault.Unity;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace RoyalVault.EditorTools
{
    // The console's UI Toolkit HUD and the draw order around it: the game's canvas (background, machine, guardians) draws
    // first, then the HUD panel with the jackpots, the console's uGUI parts, effects, dialogs, and
    // the message toast on top (UiLayers)
    public static partial class RoyalVaultBuilder
    {
        // The HUD's UIDocument on a panel scaled like the game canvas (1920 x 1080, expand)
        private static UIDocument HudDocument(Transform parent, ThemeDefinition theme)
        {
            var holder = new GameObject("Hud", typeof(RectTransform));
            holder.layer = parent.gameObject.layer;
            holder.transform.SetParent(parent, false);
            var document = holder.AddComponent<UIDocument>();
            document.panelSettings = LookPanelSettings(theme.look, "HudPanel", UiLayers.Hud);
            return document;
        }

        // The message has its own panel, above the dialogs; its CanvasGroup is only there because every DialogView has one
        private static MessageToast Toast(Transform parent, ThemeDefinition theme, DialogManager dialogs)
        {
            RectTransform holder = UiFactory.Rect("Message", parent, Vector2.zero, Vector2.zero);
            var document = holder.gameObject.AddComponent<UIDocument>();
            document.panelSettings = LookPanelSettings(theme.look, "ToastPanel", UiLayers.Toast);
            var group = holder.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            var toast = holder.gameObject.AddComponent<MessageToast>();
            toast.SetupDocument(document, false);
            toast.SetupDialog(ToastDialog(), holder, dialogs, group);
            return toast;
        }

        // The pay table has its own panel too; the shared backdrop darkens the game behind it and closes it on a tap
        private static PaytableView Paytable(Transform parent, ThemeDefinition theme, DialogManager dialogs)
        {
            RectTransform holder = UiFactory.Rect("Pay Table", parent, Vector2.zero, Vector2.zero);
            var document = holder.gameObject.AddComponent<UIDocument>();
            document.panelSettings = LookPanelSettings(theme.look, "PaytablePanel", UiLayers.Modal);
            var group = holder.gameObject.AddComponent<CanvasGroup>();
            var view = holder.gameObject.AddComponent<PaytableView>();
            view.SetupDocument(document, true);
            view.SetupDialog(PaytableDialog(), holder, dialogs, group);
            return view;
        }

        // The plaques draw in the HUD panel; the empty rect follows the top one so the coach mark can point at it
        private static JackpotPanelView Jackpots(Transform parent, UIDocument hud, Canvas canvas)
        {
            RectTransform panel = UiFactory.Stretch("Jackpots", parent);
            RectTransform top = UiFactory.Rect("Top Plaque", panel, Vector2.zero, Vector2.zero);
            var view = panel.gameObject.AddComponent<JackpotPanelView>();
            view.Setup(hud, PanelSlotAnchor.Attach(top, canvas));
            return view;
        }

        // One look's panel asset (Data/RoyalVault_HudPanel and so on), drawn at the given sort order
        private static PanelSettings LookPanelSettings(ThemeLook themeLook, string panelName, int order)
        {
            string path = DataPath + (themeLook == ThemeLook.Emerald ? "RoyalVault_Emerald_" : "RoyalVault_") + panelName + ".asset";
            var settings = AssetDatabase.LoadAssetAtPath<PanelSettings>(path);
            if (settings == null)
            {
                settings = ScriptableObject.CreateInstance<PanelSettings>();
                AssetDatabase.CreateAsset(settings, path);
            }

            settings.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(UiPath + themeLook + "Theme.tss");
            settings.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            settings.referenceResolution = new Vector2Int(1920, 1080);
            settings.screenMatchMode = PanelScreenMatchMode.Expand;
            settings.sortingOrder = order;
            settings.clearColor = false;
            EditorUtility.SetDirty(settings);
            return settings;
        }

        // A canvas inside the game canvas that draws by its own order instead of its place among its siblings
        private static void Sort(Canvas canvas, int order)
        {
            canvas.overrideSorting = true;
            canvas.sortingOrder = order;
        }

        // Effects and dialogs that used to draw over the console keep drawing over the HUD panel
        private static void SortAboveHud(GameObject root, DialogManager dialogs, DialogView[] dialogViews, Component[] effects)
        {
            foreach (Component effect in effects)
            {
                if (effect != null)
                {
                    Sort(effect.GetComponent<Canvas>(), UiLayers.Fx);
                }
            }

            foreach (DialogView view in dialogViews)
            {
                if (view != null)
                {
                    Canvas canvas = view.GetComponent<Canvas>();
                    Sort(canvas, UiLayers.Modal);
                    view.SetupSorting(canvas);
                }
            }

            // the backdrop gets its own canvas so the manager can slide it just beneath the topmost dialog
            GameObject backdrop = root.transform.Find("Dialog Backdrop").gameObject;
            var backdropCanvas = backdrop.AddComponent<Canvas>();
            backdrop.AddComponent<UnityEngine.UI.GraphicRaycaster>();
            Sort(backdropCanvas, UiLayers.Modal - 1);
            dialogs.SetupSorting(backdropCanvas, UiLayers.Modal);
        }
    }
}
