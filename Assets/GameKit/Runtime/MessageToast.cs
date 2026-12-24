using System.Collections;
using UnityEngine;
using UnityEngine.UIElements;

namespace GameKit
{
    // A short message above the console (not enough credits, and so on) that shows for a while and fades away; a newer
    // message replaces it. It draws in its own UI Toolkit panel, above every dialog.
    public sealed class MessageToast : ToolkitDialogView
    {
        private ToolkitToast toast;
        private float seconds = 2f;

        // The message's element, for tests and tools
        public ToolkitToast Toast
        {
            get
            {
                if (toast == null)
                {
                    toast = new ToolkitToast();
                    toast.AddToClassList("gk-skin");
                }

                return toast;
            }
        }

        protected override VisualElement Element => Toast;

        public void Show(string message, float showSeconds = 2f)
        {
            Toast.Text = message;
            seconds = showSeconds;
            Present();
        }

        // Stays up for its time unless a newer message takes its place
        protected override IEnumerator Content()
        {
            for (float elapsed = 0f; elapsed < seconds && !CloseRequested; elapsed += Time.deltaTime)
            {
                yield return null;
            }
        }
    }
}
