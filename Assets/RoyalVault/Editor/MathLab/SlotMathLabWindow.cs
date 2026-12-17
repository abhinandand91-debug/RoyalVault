using System;
using System.Collections.Generic;
using SlotMathLab;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;
using SimulationMode = SlotMathLab.SimulationMode;

namespace RoyalVault.EditorTools.MathLab
{
    // The Slot Math Lab dashboard. State lives in DashboardViewModel; this window lays it out, forwards commands and
    // keeps what must survive a domain reload in serialized fields.
    public sealed class SlotMathLabWindow : EditorWindow
    {
        [Serializable]
        private sealed class SavedRun
        {
            public int number;
            public string machine;
            public SimulationMode mode;
            public long spins;
            public string seed;
            public int lineBet;
            public double rtp;
            public double lower;
            public double upper;
            public double hitFrequency;
            public double standardDeviation;
            public double seconds;
            public string note;
        }

        private static readonly string[] SectionNames =
        {
            "Overview", "Machine Inspector", "Reel Analyzer", "Paytable Analyzer", "Theoretical RTP",
            "Simulation", "Volatility", "Bonus Features", "Jackpot Analysis", "Reports",
        };

        [SerializeField]

        private string selectedMachine;
        [SerializeField]
        private DashboardSection section;
        [SerializeField]
        private int lineBetIndex;
        [SerializeField]
        private long spins = 1000000;
        [SerializeField]
        private string seed = "1";
        [SerializeField]
        private SimulationMode mode;
        [SerializeField]
        private List<SavedRun> savedRuns = new List<SavedRun>();

        private DashboardViewModel model;
        private VisualElement content;
        private VisualElement sectionList;
        private Label status;
        private PopupField<string> machinePicker;
        private PopupField<int> lineBetPicker;
        private VisualElement lineBetHost;
        private bool polling;
        private DashboardSection builtSection = (DashboardSection)(-1);
        private float scrollOffset;

        [MenuItem("Royal Vault/Slot Math Lab", priority = 100)]
        public static void Open()
        {
            var window = GetWindow<SlotMathLabWindow>();
            window.titleContent = new GUIContent("Slot Math Lab");
            window.minSize = new Vector2(760, 480);
        }

        //--------- Unity Methods ------
        private void OnEnable()
        {
            AssemblyReloadEvents.beforeAssemblyReload += BeforeReload;
        }

        private void OnDisable()
        {
            AssemblyReloadEvents.beforeAssemblyReload -= BeforeReload;
            StopPolling();
            if (model != null)
            {
                model.Changed -= Refresh;
                model.Shutdown();
                SaveState();
            }
        }

        private void CreateGUI()
        {
            CreateModel();
            BuildLayout();
            LoadMachines();
        }
        //--------- Unity Methods ------

        private void CreateModel()
        {
            model = new DashboardViewModel(TheorySettings.Default());
            model.SetSimulationSpins(spins);
            model.SetSimulationSeed(ParseSeed(seed));
            model.SetSimulationMode(mode);
            model.SelectSection(section);
            foreach (SavedRun saved in savedRuns)
            {
                model.RestoreRun(SimulationRun.Restore(saved.number, saved.machine, saved.mode, saved.spins, ParseSeed(saved.seed), saved.lineBet, saved.rtp, saved.lower, saved.upper, saved.hitFrequency, saved.standardDeviation, saved.seconds, saved.note));
            }

            model.Changed += Refresh;
        }

        // Unity does not serialize ulong reliably across versions, so seeds are kept as text
        private static ulong ParseSeed(string text)
        {
            ulong.TryParse(text, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out ulong value);
            return value;
        }

        private void BuildLayout()
        {
            StyleSheet sheet = LoadStyleSheet();
            if (sheet != null)
            {
                rootVisualElement.styleSheets.Add(sheet);
            }

            rootVisualElement.AddToClassList("ml-root");
            var split = new TwoPaneSplitView(0, 210, TwoPaneSplitViewOrientation.Horizontal);
            split.Add(BuildSidebar());
            split.Add(BuildMain());
            rootVisualElement.Add(split);
        }

        private StyleSheet LoadStyleSheet()
        {
            string script = AssetDatabase.GetAssetPath(MonoScript.FromScriptableObject(this));
            string folder = System.IO.Path.GetDirectoryName(script);
            return AssetDatabase.LoadAssetAtPath<StyleSheet>(folder + "/SlotMathLab.uss");
        }

        private VisualElement BuildSidebar()
        {
            var sidebar = new VisualElement();
            sidebar.AddToClassList("ml-sidebar");
            var title = new Label("SLOT MATH LAB");
            title.AddToClassList("ml-title");
            sidebar.Add(title);
            machinePicker = new PopupField<string>("Machine", new List<string> { "(none)" }, 0);
            machinePicker.AddToClassList("ml-picker");
            machinePicker.RegisterValueChangedCallback(change => OnMachinePicked(change.newValue));
            sidebar.Add(machinePicker);
            lineBetHost = new VisualElement();
            sidebar.Add(lineBetHost);
            sidebar.Add(new Button(LoadMachines) { text = "Reload machines" });
            sectionList = new VisualElement();
            for (int index = 0; index < SectionNames.Length; index++)
            {
                var target = (DashboardSection)index;
                var button = new Button(() => model.SelectSection(target)) { text = SectionNames[index] };
                button.AddToClassList("ml-nav");
                sectionList.Add(button);
            }

            sidebar.Add(sectionList);
            return sidebar;
        }

        private VisualElement BuildMain()
        {
            var main = new VisualElement();
            main.AddToClassList("ml-main");
            status = new Label();
            status.AddToClassList("ml-status");
            main.Add(status);
            var scroll = new ScrollView(ScrollViewMode.Vertical);
            scroll.AddToClassList("ml-scroll");
            content = scroll;
            main.Add(scroll);
            return main;
        }

        private void LoadMachines()
        {
            List<MachineEntry> entries = MachineAssetSource.FindAll();
            model.SetMachines(entries);
            var names = new List<string>();
            foreach (MachineEntry entry in entries)
            {
                names.Add(entry.Name);
            }

            if (names.Count == 0)
            {
                names.Add("(no machine assets found)");
            }

            machinePicker.choices = names;
            int index = Math.Max(0, names.IndexOf(selectedMachine));
            machinePicker.SetValueWithoutNotify(names[index]);
            if (entries.Count > 0)
            {
                model.SelectMachine(index);
                StartPolling();
            }
        }

        private void OnMachinePicked(string name)
        {
            for (int index = 0; index < model.Machines.Count; index++)
            {
                if (model.Machines[index].Name == name)
                {
                    selectedMachine = name;
                    lineBetIndex = 0;
                    model.SelectMachine(index);
                    StartPolling();
                    return;
                }
            }
        }

        private void StartPolling()
        {
            if (!polling)
            {
                EditorApplication.update += Poll;
                polling = true;
            }
        }

        private void StopPolling()
        {
            if (polling)
            {
                EditorApplication.update -= Poll;
                polling = false;
            }
        }

        private void Poll()
        {
            if (model == null)
            {
                StopPolling();
                return;
            }

            bool busy = model.Poll();
            UpdateProgress();
            if (!busy)
            {
                StopPolling();
            }
        }

        private void UpdateProgress()
        {
            var bar = rootVisualElement.Q<ProgressBar>("ml-progress");
            if (bar == null || model.ActiveRun == null)
            {
                return;
            }

            bar.value = (float)(model.SimulationProgress * 100);
            bar.title = $"Run #{model.ActiveRun.Number}: {DashboardData.Whole((long)(model.SimulationProgress * model.ActiveRun.Spins))} of {DashboardData.Whole(model.ActiveRun.Spins)} spins";
        }

        private void Refresh()
        {
            if (content == null)
            {
                return;
            }

            CopyState();
            RefreshSidebar();
            RefreshStatus();
            RebuildContent();
            if (model.Simulating || model.Status == TheoryStatus.Loading)
            {
                StartPolling();
            }
        }

        private void CopyState()
        {
            section = model.Section;
            spins = model.SimulationSpins;
            seed = model.SimulationSeed.ToString(System.Globalization.CultureInfo.InvariantCulture);
            mode = model.SimulationMode;
            if (model.Status == TheoryStatus.Ready && model.LineBetIndex != lineBetIndex)
            {
                if (lineBetIndex < model.Theory.Rules.LineBets.Count)
                {
                    model.SelectLineBet(lineBetIndex);
                }
            }
        }

        private void RefreshSidebar()
        {
            for (int index = 0; index < sectionList.childCount; index++)
            {
                sectionList[index].EnableInClassList("ml-nav-selected", index == (int)model.Section);
            }

            lineBetHost.Clear();
            if (model.Status != TheoryStatus.Ready)
            {
                return;
            }

            var bets = new List<int>();
            for (int index = 0; index < model.Theory.Rules.LineBets.Count; index++)
            {
                bets.Add(index);
            }

            IReadOnlyList<int> values = model.Theory.Rules.LineBets;
            lineBetPicker = new PopupField<int>("Line bet", bets, model.LineBetIndex, index => values[index].ToString(), index => values[index].ToString());
            lineBetPicker.tooltip = "Jackpot RTP and full-game simulations depend on the line bet.";
            lineBetPicker.RegisterValueChangedCallback(change => SelectLineBet(change.newValue));
            lineBetHost.Add(lineBetPicker);
        }

        private void SelectLineBet(int index)
        {
            lineBetIndex = index;
            model.SelectLineBet(index);
        }

        private void RefreshStatus()
        {
            string text = model.SelectedName ?? "No machine";
            if (model.Status == TheoryStatus.Loading)
            {
                text += "  -  analysing...";
            }

            if (model.Simulating)
            {
                text += $"  -  simulating run #{model.ActiveRun.Number}";
            }

            if (!string.IsNullOrEmpty(model.Message))
            {
                text += "  -  " + model.Message;
            }

            status.text = text;
        }

        private void RebuildContent()
        {
            var scroll = (ScrollView)content;
            if (builtSection == model.Section)
            {
                scrollOffset = scroll.scrollOffset.y;
            }
            else
            {
                scrollOffset = 0;
            }

            builtSection = model.Section;
            scroll.Clear();
            scroll.Add(MathLabViews.Heading(SectionNames[(int)model.Section]));
            scroll.Add(SectionBody());
            scroll.schedule.Execute(() => scroll.scrollOffset = new Vector2(0, scrollOffset));
        }

        private VisualElement SectionBody()
        {
            if (model.Machines.Count == 0)
            {
                return MathLabViews.Note("No MachineDefinitionAsset found. Create one with Assets > Create > Royal Vault > Machine Definition.");
            }

            if (model.Status == TheoryStatus.Loading || model.Status == TheoryStatus.None)
            {
                return MathLabViews.Note("Analysing the machine on a background thread...");
            }

            if (model.Status == TheoryStatus.Failed)
            {
                return Problems();
            }

            return MathLabViews.Build(model);
        }

        private VisualElement Problems()
        {
            var rows = new List<ValueRow>();
            if (model.Theory != null)
            {
                foreach (string problem in model.Theory.Problems)
                {
                    rows.Add(new ValueRow("Problem", problem));
                }
            }
            else
            {
                rows.Add(new ValueRow("Problem", model.Message ?? "The analysis failed."));
            }

            VisualElement table = MathLabViews.Table("This machine configuration cannot be analysed", rows);
            table.AddToClassList("ml-error");
            return table;
        }

        private void BeforeReload()
        {
            if (model != null)
            {
                model.Shutdown();
                SaveState();
            }
        }

        // Keeps run summaries; charts and full results are rebuilt only by running again
        private void SaveState()
        {
            savedRuns.Clear();
            foreach (SimulationRun run in model.Runs)
            {
                bool finished = run.Status == SimulationStatus.Completed || run.Status == SimulationStatus.Restored;
                if (finished)
                {
                    savedRuns.Add(Save(run));
                }
            }
        }

        private static SavedRun Save(SimulationRun run)
        {
            return new SavedRun
            {
                number = run.Number,
                machine = run.Machine,
                mode = run.Mode,
                spins = run.Spins,
                seed = run.Seed.ToString(System.Globalization.CultureInfo.InvariantCulture),
                lineBet = run.LineBet,
                rtp = run.Rtp,
                lower = run.Lower,
                upper = run.Upper,
                hitFrequency = run.HitFrequency,
                standardDeviation = run.StandardDeviation,
                seconds = run.Duration.TotalSeconds,
                note = "Restored after a script reload; charts need a new run.",
            };
        }
    }
}
