using System;
using GameKit;
using UnityEngine.UIElements;

namespace RoyalVault.Unity
{
    // The pay table window: its title, close button, tabs and one page per tab. PaytableView fills the pages from the
    // machine; the look stylesheets place everything and give it art.
    [UxmlElement]
    public partial class RoyalVaultPaytable : VisualElement
    {
        public const string UssClass = "rv-paytable";
        public const string TabClass = "rv-tab";
        public const string ActiveTabClass = TabClass + "--active";

        private static readonly string[] TabNames = { "SYMBOLS", "FEATURES", "PAYLINES" };

        private readonly PillButton[] tabs = new PillButton[TabNames.Length];
        private readonly VisualElement[] pages = new VisualElement[TabNames.Length];
        private readonly IconButton close = new IconButton();

        public event Action<int> TabPressed;

        public RoyalVaultPaytable()
        {
            AddToClassList("gk-skin");
            AddToClassList(UssClass);
            Text(this, "PAY TABLE", "gk-font-heading", UssClass + "__title");
            VisualElement bar = Box(this, UssClass + "__tabs");
            for (int tabIndex = 0; tabIndex < TabNames.Length; tabIndex++)
            {
                tabs[tabIndex] = Tab(bar, tabIndex);
                pages[tabIndex] = Box(this, UssClass + "__page");
            }

            close.AddToClassList(UssClass + "__close");
            Add(close);
            ShowPage(0);
        }

        public IconButton CloseButton => close;
        public VisualElement Symbols => pages[0];
        public VisualElement Features => pages[1];
        public VisualElement Paylines => pages[2];
        public int PageCount => pages.Length;
        // The page on show
        public int PageIndex { get; private set; }

        public PillButton TabButton(int index)
        {
            return tabs[index];
        }

        public VisualElement Page(int index)
        {
            return pages[index];
        }

        public void ShowPage(int index)
        {
            PageIndex = index;
            for (int pageIndex = 0; pageIndex < pages.Length; pageIndex++)
            {
                bool shown = pageIndex == index;
                pages[pageIndex].style.display = shown ? DisplayStyle.Flex : DisplayStyle.None;
                tabs[pageIndex].EnableInClassList(ActiveTabClass, shown);
            }
        }

        // An empty element that takes no clicks, for the window and its pages
        public static VisualElement Box(VisualElement parent, params string[] ussClasses)
        {
            var box = new VisualElement();
            Dress(box, parent, ussClasses);
            return box;
        }

        public static Label Text(VisualElement parent, string text, params string[] ussClasses)
        {
            var label = new Label(text);
            Dress(label, parent, ussClasses);
            return label;
        }

        private static void Dress(VisualElement element, VisualElement parent, string[] ussClasses)
        {
            foreach (string ussClass in ussClasses)
            {
                element.AddToClassList(ussClass);
            }

            element.pickingMode = PickingMode.Ignore;
            parent.Add(element);
        }

        private PillButton Tab(VisualElement bar, int index)
        {
            var tab = new PillButton();
            tab.Text = TabNames[index];
            tab.AddToClassList(TabClass);
            tab.Clicked += () => TabPressed?.Invoke(index);
            bar.Add(tab);
            return tab;
        }
    }
}
