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
using Object = UnityEngine.Object;

namespace RoyalVault.Tests
{
    // GameKit's UI Toolkit controls on their own, then the console HUD in the game: it draws in its panel, spin sits
    // over its slot, clicks reach it, and an open dialog covers it
    public sealed class ToolkitHudTests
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
        public IEnumerator CreditReadoutShowsCreditsAndRollsToItsTarget()
        {
            var readout = new CreditReadout();
            readout.Caption = "BALANCE";
            Document().rootVisualElement.Add(readout);

            readout.Set(1234567);
            Assert.That(readout.Text, Is.EqualTo(NumberFormat.Credits(1234567)), "at once");

            readout.Roll(0, 1000, 0.3f);
            Assert.That(readout.Text, Is.EqualTo(NumberFormat.Credits(0)), "a roll starts from its first number");
            Assert.That(readout.Target, Is.EqualTo(1000));
            yield return new WaitForSeconds(0.12f);
            Assert.That(readout.Text, Is.Not.EqualTo(NumberFormat.Credits(0)).And.Not.EqualTo(NumberFormat.Credits(1000)), "part way");
            yield return new WaitForSeconds(0.3f);
            Assert.That(readout.Text, Is.EqualTo(NumberFormat.Credits(1000)), "lands on its target");
        }

        [UnityTest]
        public IEnumerator BetStepperAsksForStepsOnlyWhereTheBetCanGo()
        {
            var stepper = new BetStepper();
            Size(stepper.MinusButton, 48f);
            Size(stepper.PlusButton, 48f);
            stepper.PlusButton.style.left = 100f;
            Document().rootVisualElement.Add(stepper);
            int down = 0;
            int up = 0;
            stepper.DownPressed += () => down++;
            stepper.UpPressed += () => up++;
            yield return null;

            Click(stepper.MinusButton);
            Click(stepper.PlusButton);
            Assert.That((down, up), Is.EqualTo((1, 1)), "both ways open");

            stepper.SetLimits(false, true);
            Click(stepper.MinusButton);
            Click(stepper.PlusButton);
            Assert.That((down, up), Is.EqualTo((1, 2)), "at the minimum only up");
            Assert.That(stepper.MinusButton.enabledSelf, Is.False);

            stepper.SetLimits(true, true, false);
            Click(stepper.MinusButton);
            Click(stepper.PlusButton);
            Assert.That((down, up), Is.EqualTo((1, 2)), "no betting, no steps");
        }

        [UnityTest]
        public IEnumerator PillAndIconButtonsClickUnlessDisabled()
        {
            var pill = new PillButton();
            var icon = new IconButton();
            Size(pill, 120f);
            Size(icon, 56f);
            icon.style.left = 200f;
            VisualElement root = Document().rootVisualElement;
            root.Add(pill);
            root.Add(icon);
            int pills = 0;
            int icons = 0;
            pill.Clicked += () => pills++;
            icon.Clicked += () => icons++;
            yield return null;

            Click(pill);
            Click(icon);
            icon.SetEnabled(false);
            Click(icon);
            icon.Dimmed = true;

            Assert.That((pills, icons), Is.EqualTo((1, 1)));
            Assert.That(icon.ClassListContains(IconButton.DimmedClass), Is.True);
        }

        [UnityTest]
        public IEnumerator TheConsoleHudDrawsInItsPanelWithTheUguiPartsOverItsSlots()
        {
            yield return LoadGame();
            ConsoleView console = Object.FindFirstObjectByType<ConsoleView>();
            RoyalVaultHud hud = console.Hud;

            Assert.That(hud.panel, Is.Not.Null, "the HUD joined its panel");
            AssertCovers((RectTransform)console.SpinButtonRect.parent, hud.SpinSlot);
            SealMeterView seal = Object.FindFirstObjectByType<SealMeterView>();
            AssertCovers((RectTransform)seal.transform, hud.SealSlot);
            Assert.That(hud.Balance.Text, Is.Not.Empty, "the game set the balance");
            Assert.That(hud.Bet.Value, Is.Not.Empty, "the game set the bet");

            console.SetAuto(true, 25);
            Assert.That(hud.Auto.Text, Is.EqualTo("STOP  25"));
            console.SetAuto(false, 0);
            Assert.That(hud.Auto.Text, Is.EqualTo("AUTO"));
            console.SetSoundOn(false);
            Assert.That(hud.Sound.Dimmed, Is.True);
            console.SetSoundOn(true);
        }

        [UnityTest]
        public IEnumerator ClicksReachTheHudAndAnOpenDialogCoversIt()
        {
            yield return LoadGame();
            ConsoleView console = Object.FindFirstObjectByType<ConsoleView>();
            RoyalVaultHud hud = console.Hud;
            UIDocument document = DocumentOf(hud);
            Vector2 menuPoint = ScreenPoint(hud.Menu);
            Vector2 spinPoint = ScreenPoint(hud.SpinSlot);

            Assert.That(TopHit(menuPoint).name, Is.EqualTo(document.panelSettings.name), "menu: the HUD panel");
            Assert.That(TopHit(spinPoint).transform.IsChildOf(console.transform), Is.True, "spin: the console's uGUI over the panel");

            PaytableView paytable = Object.FindFirstObjectByType<PaytableView>(FindObjectsInactive.Include);
            paytable.Open();
            yield return WaitFor(() => paytable.IsOpen);
            yield return new WaitForSeconds(0.5f);

            Assert.That(TopHit(menuPoint).name, Is.Not.EqualTo(document.panelSettings.name), "an open dialog takes the click");
            Assert.That(paytable.SortingOrder, Is.GreaterThanOrEqualTo(UiLayers.Modal));
        }

        [UnityTest]
        public IEnumerator JackpotPlaquePulsesAndSettlesAtItsOwnSize()
        {
            var plaque = new JackpotPlaque();
            plaque.Title = "GRAND";
            plaque.Value.Set(5000);
            Document().rootVisualElement.Add(plaque);

            plaque.Pulse();
            yield return new WaitForSeconds(0.15f);
            Assert.That(plaque.style.scale.value.value.x, Is.GreaterThan(1.01f), "swells");
            yield return new WaitForSeconds(1.6f);
            Assert.That(plaque.style.scale.value.value.x, Is.EqualTo(1f).Within(0.001f), "settles");
            plaque.Pulse();
            yield return new WaitForSeconds(0.1f);
            plaque.Finish();
            yield return null;
            Assert.That(plaque.style.scale.value.value.x, Is.EqualTo(1f), "finished at once");
        }

        [UnityTest]
        public IEnumerator JackpotPanelPutsTheLargestTierInTheCentreAndHidesSparePlaques()
        {
            var holder = new GameObject("Jackpots");
            created.Add(holder);
            var view = holder.AddComponent<JackpotPanelView>();
            var pool = new JackpotPool(new[] { new JackpotTierDefinition("MINOR", 3, 100, 1), new JackpotTierDefinition("GRAND", 5, 10000, 1) });
            view.Bind(pool);

            IReadOnlyList<JackpotPlaque> plaques = view.Layer.Plaques;
            Assert.That(plaques[0].Title, Is.EqualTo("GRAND"));
            Assert.That(plaques[1].Title, Is.EqualTo("MINOR"));
            Assert.That(plaques[2].style.display.value, Is.EqualTo(DisplayStyle.None), "two tiers, two plaques");

            pool.Contribute(1000);
            yield return new WaitForSeconds(0.8f);
            Assert.That(pool.Value(1), Is.GreaterThan(10000), "the bet fed the pool");
            Assert.That(plaques[0].Value.Text, Is.EqualTo(NumberFormat.Credits(pool.Value(1))), "follows the pool");
        }

        [UnityTest]
        public IEnumerator TheJackpotsDrawInTheHudPanelWithTheCoachTargetOverTheTopPlaque()
        {
            yield return LoadGame();
            JackpotPanelView view = Object.FindFirstObjectByType<JackpotPanelView>();
            JackpotPool pool = Object.FindFirstObjectByType<GameBootstrap>().Session.Jackpots;

            Assert.That(view.Layer.panel, Is.SameAs(Object.FindFirstObjectByType<ConsoleView>().Hud.panel), "one panel for the HUD");
            AssertCovers(view.TopPlaque, view.Layer.Plaques[0]);
            Assert.That(view.Layer.Plaques[0].Title, Is.EqualTo(pool.Tier(pool.Count - 1).Name));
            Assert.That(view.Layer.Plaques[0].Value.Text, Is.EqualTo(NumberFormat.Credits(pool.Value(pool.Count - 1))));
        }

        private static IEnumerator LoadGame()
        {
            PlayerPrefs.DeleteAll();
            yield return SceneManager.LoadSceneAsync("Game");
            yield return null;
            Object.FindFirstObjectByType<GameBootstrap>().Story.Mute();
            yield return new WaitForSeconds(0.5f);
        }

        private static IEnumerator WaitFor(System.Func<bool> condition, float timeout = 10f)
        {
            float time = 0f;
            while (!condition() && time < timeout)
            {
                time += Time.deltaTime;
                yield return null;
            }

            Assert.That(condition(), Is.True, "timed out");
        }

        private UIDocument Document()
        {
            var settings = ScriptableObject.CreateInstance<PanelSettings>();
            settings.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            settings.referenceResolution = new Vector2Int(1920, 1080);
            settings.screenMatchMode = PanelScreenMatchMode.Expand;
            settings.sortingOrder = UiLayers.Hud;
            created.Add(settings);
            var holder = new GameObject("Toolkit Test Document");
            created.Add(holder);
            var document = holder.AddComponent<UIDocument>();
            document.panelSettings = settings;
            return document;
        }

        private static void Size(VisualElement element, float size)
        {
            element.style.position = Position.Absolute;
            element.style.width = size;
            element.style.height = size;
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

        private static void AssertCovers(RectTransform element, VisualElement slot)
        {
            var corners = new Vector3[4];
            element.GetWorldCorners(corners);
            Vector2 bottomLeft = RuntimePanelUtils.ScreenToPanel(slot.panel, new Vector2(corners[0].x, Screen.height - corners[0].y));
            Vector2 topRight = RuntimePanelUtils.ScreenToPanel(slot.panel, new Vector2(corners[2].x, Screen.height - corners[2].y));
            Rect bounds = slot.worldBound;
            Assert.That(bottomLeft.x, Is.EqualTo(bounds.xMin).Within(PanelTolerance), element.name + " left");
            Assert.That(topRight.x, Is.EqualTo(bounds.xMax).Within(PanelTolerance), element.name + " right");
            Assert.That(topRight.y, Is.EqualTo(bounds.yMin).Within(PanelTolerance), element.name + " top");
            Assert.That(bottomLeft.y, Is.EqualTo(bounds.yMax).Within(PanelTolerance), element.name + " bottom");
        }

        // The document whose panel draws the element
        private static UIDocument DocumentOf(VisualElement element)
        {
            foreach (UIDocument document in Object.FindObjectsByType<UIDocument>(FindObjectsSortMode.None))
            {
                if (document.rootVisualElement.panel == element.panel)
                {
                    return document;
                }
            }

            Assert.Fail("no document draws the element");
            return null;
        }

        private static Vector2 ScreenPoint(VisualElement element)
        {
            Rect bounds = element.worldBound;
            float scale = Screen.width / element.panel.visualTree.layout.width;
            return new Vector2(bounds.center.x * scale, Screen.height - bounds.center.y * scale);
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
    }
}
