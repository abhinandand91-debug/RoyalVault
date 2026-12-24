using PrimeTween;
using UnityEngine;
using UnityEngine.UIElements;

namespace GameKit
{
    // Plays the same motion presets as UiMotion on a UI Toolkit element. Moves are measured from where its styles place
    // it; up and counter-clockwise are positive, as in uGUI.
    public static class ToolkitMotion
    {
        // Plays every step of a preset together
        public static Sequence Play(MotionPreset preset, VisualElement target)
        {
            Sequence sequence = Sequence.Create();
            foreach (MotionPreset.Step step in preset.steps)
            {
                sequence.Group(StepTween(step, target));
            }

            return sequence;
        }

        public static Tween Fade(VisualElement target, float from, float to, float seconds, Ease ease)
        {
            return Tween.Custom(target, new TweenSettings<float>(from, to, seconds, ease), SetOpacity);
        }

        private static Tween StepTween(MotionPreset.Step step, VisualElement target)
        {
            var settings = new TweenSettings<float>(step.from, step.to, step.duration, step.ease, startDelay: step.delay);
            switch (step.channel)
            {
                case MotionChannel.Fade:
                    return Tween.Custom(target, settings, SetOpacity);
                case MotionChannel.Scale:
                    return Tween.Custom(target, settings, SetScale);
                case MotionChannel.MoveX:
                    return Tween.Custom(target, settings, SetX);
                case MotionChannel.MoveY:
                    return Tween.Custom(target, settings, SetY);
                default:
                    return Tween.Custom(target, settings, SetAngle);
            }
        }

        private static void SetOpacity(VisualElement target, float opacity)
        {
            target.style.opacity = opacity;
        }

        private static void SetScale(VisualElement target, float size)
        {
            target.style.scale = new Scale(new Vector2(size, size));
        }

        private static void SetX(VisualElement target, float right)
        {
            Translate current = target.style.translate.value;
            target.style.translate = new Translate(right, current.y);
        }

        private static void SetY(VisualElement target, float up)
        {
            Translate current = target.style.translate.value;
            target.style.translate = new Translate(current.x, -up);
        }

        private static void SetAngle(VisualElement target, float degrees)
        {
            target.style.rotate = new Rotate(-degrees);
        }
    }
}
