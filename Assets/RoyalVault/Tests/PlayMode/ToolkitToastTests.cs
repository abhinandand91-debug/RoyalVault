using System.Collections;
using System.Collections.Generic;
using GameKit;
using NUnit.Framework;
using PrimeTween;
using RoyalVault.Unity;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace RoyalVault.Tests
{
    // Motion presets on UI Toolkit elements, then the game's message toast: it opens through the dialog manager, a newer
    // message replaces it, and it draws over an open dialog without taking clicks
    public sealed class ToolkitToastTests
    {
        [UnityTest]
        public IEnumerator APresetMovesAnElementTheWayItMovesARect()
        {
            var element = new VisualElement();
            MotionPreset preset = MotionPreset.Create(
                MotionPreset.StepOf(MotionChannel.Fade, 0f, 0.5f, 0.1f, Ease.Linear),
                MotionPreset.StepOf(MotionChannel.Scale, 1f, 1.5f, 0.1f, Ease.Linear),
                MotionPreset.StepOf(MotionChannel.MoveX, 0f, 12f, 0.1f, Ease.Linear),
                MotionPreset.StepOf(MotionChannel.MoveY, 0f, 30f, 0.1f, Ease.Linear),
                MotionPreset.StepOf(MotionChannel.Rotate, 0f, 45f, 0.1f, Ease.Linear));
            yield return ToolkitMotion.Play(preset, element).ToYieldInstruction();

            Assert.That(element.style.opacity.value, Is.EqualTo(0.5f).Within(0.001f));
            Assert.That(element.style.scale.value.value.x, Is.EqualTo(1.5f).Within(0.001f));
            Assert.That(element.style.translate.value.x.value, Is.EqualTo(12f).Within(0.001f), "right, kept while moving up");
            Assert.That(element.style.translate.value.y.value, Is.EqualTo(-30f).Within(0.001f), "up is negative in UI Toolkit");
            Assert.That(element.style.rotate.value.angle.ToDegrees(), Is.EqualTo(-45f).Within(0.001f), "counter-clockwise");
            Object.Destroy(preset);
        }

        [UnityTest]
        public IEnumerator TheToastShowsForItsTimeAndANewerMessageReplacesIt()
        {
            yield return LoadGame();
            MessageToast toast = Object.FindFirstObjectByType<MessageToast>();
            var log = new List<string>();
            toast.Manager.Opened += definition => Record(log, "open", definition, toast);
            toast.Manager.Closed += definition => Record(log, "close", definition, toast);
            Assert.That(toast.Toast.panel, Is.Not.Null, "the toast joined its panel");
            Assert.That(toast.Toast.resolvedStyle.opacity, Is.EqualTo(0f), "hidden until asked for");

            toast.Show("FIRST", 10f);
            yield return new WaitForSeconds(0.5f);
            Assert.That(toast.IsOpen, Is.True);
            Assert.That(toast.Toast.resolvedStyle.opacity, Is.EqualTo(1f).Within(0.01f), "faded in");
            Assert.That(toast.Toast.style.translate.value.y.value, Is.EqualTo(0f).Within(0.01f), "risen to its place");

            toast.Show("SECOND", 0.3f);
            yield return new WaitForSeconds(0.8f);
            Assert.That(toast.Toast.Text, Is.EqualTo("SECOND"));
            Assert.That(log, Is.EqualTo(new[] { "open", "close", "open" }), "one after the other");
            yield return new WaitForSeconds(1.2f);
            Assert.That(toast.IsOpen, Is.False, "its time is up");
            Assert.That(toast.Toast.resolvedStyle.opacity, Is.EqualTo(0f));
        }

        [UnityTest]
        public IEnumerator TheToastDrawsOverAnOpenDialogAndLetsClicksThrough()
        {
            yield return LoadGame();
            MessageToast toast = Object.FindFirstObjectByType<MessageToast>();
            PanelSettings settings = toast.GetComponent<UIDocument>().panelSettings;
            PaytableView paytable = Object.FindFirstObjectByType<PaytableView>(FindObjectsInactive.Include);
            paytable.Open();
            toast.Show("NOT ENOUGH CREDITS", 5f);
            yield return new WaitForSeconds(0.6f);

            Assert.That(paytable.IsOpen && toast.IsOpen, Is.True, "both at once, on their own layers");
            Assert.That(settings.sortingOrder, Is.GreaterThan(paytable.SortingOrder), "over the dialog");
            Rect bounds = toast.Toast.worldBound;
            float scale = Screen.width / toast.Toast.panel.visualTree.layout.width;
            var point = new Vector2(bounds.center.x * scale, Screen.height - bounds.center.y * scale);
            Assert.That(bounds.width, Is.GreaterThan(100f), "laid out by the look's stylesheet");
            string paytablePanel = paytable.GetComponent<UIDocument>().panelSettings.name;
            Assert.That(TopHit(point).name, Is.EqualTo(paytablePanel), "the click reaches the pay table beneath");
        }

        // The game's other dialogs use the same manager: keep only the toast's events
        private static void Record(List<string> log, string moment, DialogDefinition definition, MessageToast toast)
        {
            if (definition == toast.Definition)
            {
                log.Add(moment);
            }
        }

        private static IEnumerator LoadGame()
        {
            PlayerPrefs.DeleteAll();
            yield return SceneManager.LoadSceneAsync("Game");
            yield return null;
            Object.FindFirstObjectByType<GameBootstrap>().Story.Mute();
            yield return new WaitForSeconds(0.5f);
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
