using System.Collections;
using System.Collections.Generic;
using GameKit;
using NUnit.Framework;
using RoyalVault.Unity;
using SlotKit;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace RoyalVault.Tests
{
    // The UI Toolkit pay table in the game: written from the machine at the current bet, its tabs and buttons work by
    // click, it stacks with the uGUI dialogs, and a closed window takes no clicks
    public sealed class ToolkitPaytableTests
    {
        private sealed class PlainDialog : DialogView
        {
        }

        private GameBootstrap game;
        private PaytableView paytable;

        [UnityTest]
        public IEnumerator ThePaysFollowTheMachineAndTheBetWhenItOpens()
        {
            yield return LoadGame();
            long top = TopPay(game.Machine);
            yield return OpenPaytable();
            string first = paytable.Pays[0].Values[0].text;
            Assert.That(first, Is.EqualTo(NumberFormat.Credits(top * game.Session.Bet.LineBet)), "best symbol, best count");
            Assert.That(paytable.Window.Paylines.Q(className: "rv-lines").childCount, Is.EqualTo(game.Machine.Paylines.Length), "a diagram per line");
            yield return ClosePaytable();

            game.Session.Bet.Increase();
            yield return OpenPaytable();
            Assert.That(paytable.Pays[0].Values[0].text, Is.EqualTo(NumberFormat.Credits(top * game.Session.Bet.LineBet)), "written again for the new bet");
            Assert.That(paytable.Pays[0].Values[0].text, Is.Not.EqualTo(first), "the bet did change");
        }

        [UnityTest]
        public IEnumerator TabsAndTheCloseButtonWorkByClick()
        {
            yield return LoadGame();
            yield return OpenPaytable();
            RoyalVaultPaytable window = paytable.Window;
            for (int index = window.PageCount - 1; index >= 0; index--)
            {
                Click(window.TabButton(index));
                yield return new WaitForSeconds(0.3f);
                Assert.That(window.PageIndex, Is.EqualTo(index));
                Assert.That(window.TabButton(index).ClassListContains(RoyalVaultPaytable.ActiveTabClass), Is.True, "its tab lights up");
                for (int page = 0; page < window.PageCount; page++)
                {
                    DisplayStyle expected = page == index ? DisplayStyle.Flex : DisplayStyle.None;
                    Assert.That(window.Page(page).resolvedStyle.display, Is.EqualTo(expected), "page " + page + " on tab " + index);
                }

                Assert.That(window.Page(index).resolvedStyle.opacity, Is.EqualTo(1f).Within(0.01f), "faded in");
            }

            Click(window.CloseButton);
            yield return new WaitForSeconds(0.5f);
            Assert.That(paytable.IsOpen, Is.False);
        }

        [UnityTest]
        public IEnumerator ItTakesClicksOnlyWhileOpenAndTheBackdropAroundItClosesIt()
        {
            yield return LoadGame();
            string panelName = paytable.GetComponent<UIDocument>().panelSettings.name;
            var middle = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            Assert.That(paytable.Window.panel, Is.Not.Null, "the window joined its panel");
            Assert.That(Hits(middle), Has.No.Member(panelName), "closed: no clicks");

            yield return OpenPaytable();
            Assert.That(Hits(middle)[0], Is.EqualTo(panelName), "open: the window is on top");
            var corner = new Vector2(Screen.width * 0.02f, Screen.height * 0.5f);
            List<RaycastResult> around = Raycast(corner);
            Assert.That(around[0].gameObject.name, Is.EqualTo("Dialog Backdrop"), "around it: the shared backdrop");
            ExecuteEvents.Execute(around[0].gameObject, new PointerEventData(EventSystem.current), ExecuteEvents.pointerClickHandler);
            yield return new WaitForSeconds(0.5f);
            Assert.That(paytable.IsOpen, Is.False, "a tap on the backdrop closes it");
            Assert.That(Hits(middle), Has.No.Member(panelName), "closed again: no clicks");
        }

        [UnityTest]
        public IEnumerator ItStacksWithTheUguiDialogsInTheOrderTheyOpen()
        {
            yield return LoadGame();
            Canvas backdrop = GameObject.Find("Dialog Backdrop").GetComponent<Canvas>();
            PlainDialog plain = UguiDialog();
            yield return OpenPaytable();
            Assert.That(paytable.SortingOrder, Is.EqualTo(UiLayers.Modal), "the first dialog open");
            Assert.That(backdrop.sortingOrder, Is.EqualTo(paytable.SortingOrder - 1), "the backdrop just beneath");

            plain.Present();
            yield return null;
            Assert.That(plain.SortingOrder, Is.GreaterThan(paytable.SortingOrder), "opened later: over the pay table");
            yield return ClosePaytable();

            yield return OpenPaytable();
            Assert.That(paytable.SortingOrder, Is.GreaterThan(plain.SortingOrder), "opened again: over the other dialog");
            Assert.That(backdrop.sortingOrder, Is.EqualTo(paytable.SortingOrder - 1), "and the backdrop follows");
#if UNITY_EDITOR
            string path = "Assets/RoyalVault/Data/" + paytable.GetComponent<UIDocument>().panelSettings.name + ".asset";
            var asset = UnityEditor.AssetDatabase.LoadAssetAtPath<PanelSettings>(path);
            Assert.That(asset.sortingOrder, Is.EqualTo((float)UiLayers.Modal), "the asset is never edited");
#endif
        }

        // A bare uGUI dialog on the game's own manager
        private PlainDialog UguiDialog()
        {
            var holder = new GameObject("Plain Dialog", typeof(RectTransform), typeof(Canvas), typeof(CanvasGroup));
            holder.transform.SetParent(paytable.transform.parent, false);
            var canvas = holder.GetComponent<Canvas>();
            canvas.overrideSorting = true;
            DialogDefinition definition = DialogDefinition.Create("Plain", DialogLayer.Overlay, DialogPolicy.Queue);
            definition.backdropAlpha = 0f;
            var dialog = holder.AddComponent<PlainDialog>();
            dialog.SetupDialog(definition, (RectTransform)holder.transform, paytable.Manager, holder.GetComponent<CanvasGroup>());
            dialog.SetupSorting(canvas);
            return dialog;
        }

        private IEnumerator OpenPaytable()
        {
            paytable.Open();
            yield return new WaitForSeconds(0.5f);
            Assert.That(paytable.IsOpen, Is.True);
        }

        private IEnumerator ClosePaytable()
        {
            paytable.Close();
            yield return new WaitForSeconds(0.5f);
            Assert.That(paytable.IsOpen, Is.False);
        }

        private IEnumerator LoadGame()
        {
            PlayerPrefs.DeleteAll();
            yield return SceneManager.LoadSceneAsync("Game");
            yield return null;
            game = Object.FindFirstObjectByType<GameBootstrap>();
            paytable = Object.FindFirstObjectByType<PaytableView>();
            game.Story.Mute();
            yield return new WaitForSeconds(0.5f);
            // a first visit's chapter card may already be up: let it finish, so the pay table is the first dialog open
            for (float waited = 0f; paytable.Manager.AnyOpen && waited < 15f; waited += Time.deltaTime)
            {
                yield return null;
            }

            Assert.That(paytable.Manager.AnyOpen, Is.False, "the game's own dialogs have closed");
        }

        // The most any wild or regular symbol pays
        private static long TopPay(MachineDefinition machine)
        {
            long best = 0;
            foreach (SymbolDefinition symbol in machine.Symbols)
            {
                bool pays = symbol.Kind == SymbolKind.Regular || symbol.Kind == SymbolKind.Wild;
                if (pays && symbol.Pays[symbol.Pays.Length - 1] > best)
                {
                    best = symbol.Pays[symbol.Pays.Length - 1];
                }
            }

            return best;
        }

        // A press and release in the middle of the element, as the panel's own pointer events
        private static void Click(VisualElement element)
        {
            Vector2 centre = element.worldBound.center;
            var press = new Event { type = EventType.MouseDown, mousePosition = centre, button = 0, clickCount = 1 };
            using (PointerDownEvent down = PointerDownEvent.GetPooled(press))
            {
                element.SendEvent(down);
            }

            var release = new Event { type = EventType.MouseUp, mousePosition = centre, button = 0, clickCount = 1 };
            using (PointerUpEvent up = PointerUpEvent.GetPooled(release))
            {
                element.SendEvent(up);
            }
        }

        private static List<RaycastResult> Raycast(Vector2 point)
        {
            var pointer = new PointerEventData(EventSystem.current);
            pointer.position = point;
            var results = new List<RaycastResult>();
            EventSystem.current.RaycastAll(pointer, results);
            return results;
        }

        private static List<string> Hits(Vector2 point)
        {
            var names = new List<string>();
            foreach (RaycastResult result in Raycast(point))
            {
                names.Add(result.gameObject.name);
            }

            return names;
        }
    }
}
