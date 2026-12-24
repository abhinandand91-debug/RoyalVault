using System.Collections;
using PrimeTween;
using UnityEngine;

namespace GameKit
{
    // A dialog on screen: plays its definition's motions, runs its content, and closes when asked or when its content
    // ends; each dialog inherits this and keeps only what makes it different
    [RequireComponent(typeof(CanvasGroup))]
    public abstract class DialogView : MonoBehaviour
    {
        [SerializeField]
        private DialogDefinition definition;
        [Tooltip("The part that moves; the backdrop stays put")]
        [SerializeField]
        private RectTransform panel;
        [SerializeField]
        private DialogManager manager;
        [SerializeField]
        private CanvasGroup group;
        [Tooltip("Optional: the dialog's own canvas, when dialogs draw by sort order (UI Toolkit panels share the stack)")]
        [SerializeField]
        private Canvas sortingCanvas;

        private readonly TweenGroup tweens = new TweenGroup(4);
        private bool closeRequested;

        public DialogDefinition Definition => definition;
        // The group that fades the whole dialog
        protected CanvasGroup Group => group;
        public DialogManager Manager => manager;
        // Whether the manager orders this dialog among the open ones, and its place in that order
        public virtual bool SortsByOrder => sortingCanvas != null;
        public virtual int SortingOrder
        {
            get
            {
                return sortingCanvas.sortingOrder;
            }
            set
            {
                sortingCanvas.sortingOrder = value;
            }
        }
        public bool IsOpen { get; private set; }
        // Closing has been asked for
        protected bool CloseRequested => closeRequested;

        //--------- Unity Methods ------
        protected virtual void Awake()
        {
            if (group != null)
            {
                Hide();
            }
        }

        protected virtual void OnDisable()
        {
            tweens.StopAll();
        }

        //--------- Unity Methods ------
        public void SetupDialog(DialogDefinition dialogDefinition, RectTransform movingPanel, DialogManager dialogManager, CanvasGroup canvasGroup)
        {
            definition = dialogDefinition;
            panel = movingPanel;
            manager = dialogManager;
            group = canvasGroup;
            // set up while playing (tests, tools), Awake has already run without a group
            if (Application.isPlaying)
            {
                Hide();
            }
        }

        // Draws the dialog by canvas's sort order; the manager raises it above the open dialogs when it opens
        public void SetupSorting(Canvas canvas)
        {
            sortingCanvas = canvas;
        }

        // Asks the manager to show this dialog, in its turn
        public DialogHandle Present()
        {
            return manager.Show(this);
        }

        public void RequestClose()
        {
            closeRequested = true;
        }

        // Run by the manager: the entry motion, the content, then the exit motion
        public IEnumerator Run()
        {
            closeRequested = false;
            IsOpen = true;
            group.blocksRaycasts = definition.blocksInput;
            OnOpening();
            yield return PlayMotion(definition.entry);
            OnOpened();
            yield return Content();
            OnClosing();
            group.blocksRaycasts = false;
            yield return PlayMotion(definition.exit);
            Hide();
            OnClosed();
        }

        // A dialog's own content; by default it waits until something asks it to close
        protected virtual IEnumerator Content()
        {
            while (!closeRequested)
            {
                yield return null;
            }
        }

        protected virtual void OnOpening()
        {
        }

        protected virtual void OnOpened()
        {
        }

        protected virtual void OnClosing()
        {
        }

        protected virtual void OnClosed()
        {
        }

        // Without a preset the dialog animates itself in its content
        private IEnumerator PlayMotion(MotionPreset preset)
        {
            tweens.StopAll();
            if (preset == null || preset.steps.Length == 0)
            {
                yield break;
            }

            yield return tweens.Add(Animate(preset)).ToYieldInstruction();
        }

        // Plays a motion on what the dialog draws; a dialog drawn with UI Toolkit overrides this and Conceal
        protected virtual Sequence Animate(MotionPreset preset)
        {
            RectTransform moving = panel != null ? panel : (RectTransform)transform;
            return UiMotion.Play(preset, new MotionTarget(moving, group));
        }

        // Makes what the dialog draws invisible at once
        protected virtual void Conceal()
        {
            group.alpha = 0f;
        }

        private void Hide()
        {
            tweens.StopAll();
            IsOpen = false;
            Conceal();
            group.blocksRaycasts = false;
        }
    }
}
