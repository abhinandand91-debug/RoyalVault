using System;
using System.Collections.Generic;
using System.Globalization;
using SlotMathLab;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;
using SimulationMode = SlotMathLab.SimulationMode;

namespace RoyalVault.EditorTools.MathLab
{
    // Builds each dashboard section from rows the analysis already produced. Layout only: no figures are computed here.
    public static class MathLabViews
    {
        public static VisualElement Build(DashboardViewModel model)
        {
            MachineTheory theory = model.Theory;
            switch (model.Section)
            {
                case DashboardSection.Overview:
                    return Overview(model, theory);
                case DashboardSection.MachineInspector:
                    return Groups(DashboardData.Inspector(theory));
                case DashboardSection.ReelAnalyzer:
                    return Reels(theory);
                case DashboardSection.PaytableAnalyzer:
                    return Paytable(theory);
                case DashboardSection.TheoreticalRtp:
                    return Rtp(model, theory);
                case DashboardSection.Simulation:
                    return Simulation(model, theory);
                case DashboardSection.Volatility:
                    return Volatility(model, theory);
                case DashboardSection.BonusFeatures:
                    return Bonus(theory);
                case DashboardSection.JackpotAnalysis:
                    return Groups(DashboardData.Jackpots(theory, model.LineBetIndex));
                default:
                    return Reports(model, theory);
            }
        }

        private static VisualElement Overview(DashboardViewModel model, MachineTheory theory)
        {
            VisualElement root = Column();
            root.Add(Note("Exact and Analytical figures come from the game's configuration by calculation. Estimated figures sample a sub-model; Simulated figures come from spin simulations and carry a 95% interval."));
            root.Add(Table("Summary", DashboardData.Overview(theory, model.LastRun, model.LineBetIndex)));
            var bars = new BarChart("RTP contribution by feature", "feature group", true);
            bars.SetData(DashboardData.ContributionBars(DashboardData.Rtp(theory, model.LineBetIndex)));
            root.Add(bars);
            root.Add(Note($"Analysed in {theory.Duration.TotalSeconds.ToString("0.0", CultureInfo.InvariantCulture)} s."));
            return root;
        }

        private static VisualElement Groups(IReadOnlyList<RowGroup> groups)
        {
            VisualElement root = Column();
            foreach (RowGroup group in groups)
            {
                root.Add(Table(group.Title, group.Rows));
            }

            return root;
        }

        private static VisualElement Reels(MachineTheory theory)
        {
            VisualElement root = Column();
            IReadOnlyList<ReelColumn> columns = DashboardData.Reels(theory);
            root.Add(WindowExamples(theory));
            var strips = new ScrollView(ScrollViewMode.Horizontal);
            strips.AddToClassList("ml-reel-strip");
            foreach (ReelColumn column in columns)
            {
                strips.Add(ReelColumnView(column));
            }

            root.Add(Heading("Reel strips and symbol frequencies"));
            root.Add(Note("Probability: chance a given row shows the symbol. Visible: chance the window shows it at least once. Both exact over every stop."));
            root.Add(strips);
            return root;
        }

        private static VisualElement ReelColumnView(ReelColumn column)
        {
            VisualElement box = Column();
            box.AddToClassList("ml-reel");
            box.Add(Heading($"Reel {column.Reel + 1} ({column.Sequence.Count} stops)"));
            var sequence = new ScrollView(ScrollViewMode.Vertical);
            sequence.AddToClassList("ml-reel-sequence");
            for (int stop = 0; stop < column.Sequence.Count; stop++)
            {
                sequence.Add(Cell($"{stop,3}  {column.Sequence[stop]}", "ml-mono"));
            }

            box.Add(sequence);
            VisualElement header = Row();
            header.AddToClassList("ml-header-row");
            header.Add(Cell("Symbol", "ml-cell-small"));
            header.Add(Cell("Count", "ml-cell-count"));
            header.Add(Cell("Probability", "ml-cell-small"));
            header.Add(Cell("Visible", "ml-cell-small"));
            box.Add(header);
            foreach (SymbolFrequency frequency in column.Frequencies)
            {
                VisualElement row = Row();
                row.Add(Cell(frequency.Symbol, "ml-cell-small"));
                row.Add(Cell(frequency.Occurrences.ToString(CultureInfo.InvariantCulture), "ml-cell-count"));
                row.Add(Cell(DashboardData.Percent(frequency.Probability), "ml-cell-small"));
                row.Add(Cell(DashboardData.Percent(frequency.Visible), "ml-cell-small"));
                box.Add(row);
            }

            return box;
        }

        private static VisualElement WindowExamples(MachineTheory theory)
        {
            VisualElement root = Column();
            root.Add(Heading("Visible window"));
            int longest = 1;
            for (int reel = 0; reel < theory.Model.Reels; reel++)
            {
                longest = Math.Max(longest, theory.Model.StripLength(reel));
            }

            var stop = new SliderInt("Stop on every reel", 0, longest - 1);
            stop.showInputField = true;
            VisualElement grid = Row();
            grid.AddToClassList("ml-window");
            root.Add(stop);
            root.Add(grid);
            FillWindow(theory, grid, 0);
            stop.RegisterValueChangedCallback(change => FillWindow(theory, grid, change.newValue));
            return root;
        }

        private static void FillWindow(MachineTheory theory, VisualElement grid, int stop)
        {
            grid.Clear();
            for (int reel = 0; reel < theory.Model.Reels; reel++)
            {
                VisualElement column = Column();
                column.AddToClassList("ml-window-reel");
                foreach (string symbol in DashboardData.Window(theory, reel, stop))
                {
                    column.Add(Cell(symbol, "ml-window-cell"));
                }

                grid.Add(column);
            }
        }

        private static VisualElement Paytable(MachineTheory theory)
        {
            VisualElement root = Column();
            IReadOnlyList<PaytableRow> rows = DashboardData.Paytable(theory);
            List<int> lengths = PayingLengths(rows);
            VisualElement header = Row();
            header.AddToClassList("ml-header-row");
            header.Add(Cell("Symbol", "ml-cell-name"));
            header.Add(Cell("Role", "ml-cell-small"));
            foreach (int length in lengths)
            {
                header.Add(Cell($"{length} of a kind", "ml-cell-small"));
            }

            header.Add(Cell("RTP share (exact)", "ml-cell"));
            root.Add(Heading("Line pays (line bets) and expected contribution to RTP"));
            root.Add(header);
            foreach (PaytableRow row in rows)
            {
                root.Add(PaytableLine(row, lengths));
            }

            var bars = new List<ChartBar>();
            foreach (PaytableRow row in rows)
            {
                bars.Add(new ChartBar(row.Symbol, row.Contribution));
            }

            var chart = new BarChart("Line RTP by symbol", "symbol", true);
            chart.SetData(bars);
            root.Add(chart);
            root.Add(Note("Contributions come from the exact payline analysis, which uses the game's own line evaluator; the pay columns are the configured table."));
            return root;
        }

        private static VisualElement PaytableLine(PaytableRow row, List<int> lengths)
        {
            VisualElement line = Row();
            line.Add(Cell(row.Symbol, "ml-cell-name"));
            line.Add(Cell(row.Role, "ml-cell-small"));
            foreach (int length in lengths)
            {
                int pay = row.PayFor(length);
                line.Add(Cell(pay > 0 ? pay.ToString(CultureInfo.InvariantCulture) : "-", "ml-cell-small"));
            }

            line.Add(Cell(DashboardData.Percent(row.Contribution), "ml-cell"));
            return line;
        }

        private static List<int> PayingLengths(IReadOnlyList<PaytableRow> rows)
        {
            var lengths = new SortedSet<int>();
            foreach (PaytableRow row in rows)
            {
                for (int length = 1; length < row.Pays.Count; length++)
                {
                    if (row.Pays[length] > 0)
                    {
                        lengths.Add(length);
                    }
                }
            }

            return new List<int>(lengths);
        }

        private static VisualElement Rtp(DashboardViewModel model, MachineTheory theory)
        {
            VisualElement root = Column();
            IReadOnlyList<RtpRow> rows = DashboardData.Rtp(theory, model.LineBetIndex);
            VisualElement header = Row();
            header.AddToClassList("ml-header-row");
            header.Add(Cell("Group", "ml-cell-small"));
            header.Add(Cell("Contribution", "ml-cell-name"));
            header.Add(Cell("RTP", "ml-cell"));
            header.Add(Cell("Kind", "ml-cell-small"));
            header.Add(Cell("Method", "ml-cell"));
            root.Add(Heading($"RTP by feature at line bet {theory.Rules.LineBets[model.LineBetIndex]}"));
            root.Add(header);
            foreach (RtpRow row in rows)
            {
                VisualElement line = Row();
                if (row.IsTotal)
                {
                    line.AddToClassList("ml-total-row");
                }

                line.Add(Cell(row.Group, "ml-cell-small"));
                line.Add(Cell(row.Name, "ml-cell-name"));
                line.Add(Cell(DashboardData.Range(row.Lower, row.Upper), "ml-cell"));
                line.Add(KindBadge(row.Kind));
                line.Add(Cell(row.Method, "ml-cell"));
                root.Add(line);
            }

            var bars = new BarChart("RTP by feature group", "feature group", true);
            bars.SetData(DashboardData.ContributionBars(rows));
            root.Add(bars);
            root.Add(Table("Not exact, and why", ToRows(theory.Features.NotExact)));
            return root;
        }

        private static VisualElement Simulation(DashboardViewModel model, MachineTheory theory)
        {
            VisualElement root = Column();
            root.Add(SimulationControls(model));
            root.Add(RunTable(theory, model.Runs));
            SimulationRun shown = LatestBaseRun(model);
            if (shown != null)
            {
                var chart = new LineChart($"RTP convergence, run #{shown.Number} (gold: exact base-game RTP)", "log10 spins", true);
                chart.SetData(DashboardData.Convergence(shown), theory.Features.BaseGame.Total.Value.ToDouble());
                root.Add(chart);
            }
            else
            {
                root.Add(Note("Run a base-game simulation to see RTP convergence."));
            }

            return root;
        }

        private static SimulationRun LatestBaseRun(DashboardViewModel model)
        {
            for (int index = model.Runs.Count - 1; index >= 0; index--)
            {
                SimulationRun run = model.Runs[index];
                if (run.Machine == model.SelectedName && run.BaseStatistics != null)
                {
                    return run;
                }
            }

            return null;
        }

        private static VisualElement SimulationControls(DashboardViewModel model)
        {
            VisualElement root = Column();
            root.AddToClassList("ml-card");
            var mode = new EnumField("Mode", model.SimulationMode);
            mode.RegisterValueChangedCallback(change => model.SetSimulationMode((SimulationMode)change.newValue));
            var spins = new LongField("Paid spins") { value = model.SimulationSpins, isDelayed = true };
            var seed = new TextField("Seed") { value = model.SimulationSeed.ToString(CultureInfo.InvariantCulture), isDelayed = true };
            var problem = Note("");
            spins.RegisterValueChangedCallback(change => problem.text = model.SetSimulationSpins(change.newValue) ?? "");
            seed.RegisterValueChangedCallback(change => SetSeed(model, change.newValue, problem));
            root.Add(mode);
            root.Add(spins);
            root.Add(seed);
            root.Add(problem);
            root.Add(Note("Base game: line and scatter pays only, with convergence and volatility. Full game: every feature at the selected line bet, jackpots excluded."));
            VisualElement buttons = Row();
            var start = new Button(model.StartSimulation) { text = "Start" };
            start.SetEnabled(model.CanStartSimulation);
            var cancel = new Button(model.CancelSimulation) { text = "Cancel" };
            cancel.SetEnabled(model.Simulating);
            var clear = new Button(model.ClearRuns) { text = "Clear finished runs" };
            buttons.Add(start);
            buttons.Add(cancel);
            buttons.Add(clear);
            root.Add(buttons);
            var progress = new ProgressBar { name = "ml-progress" };
            progress.style.display = model.Simulating ? DisplayStyle.Flex : DisplayStyle.None;
            root.Add(progress);
            return root;
        }

        private static void SetSeed(DashboardViewModel model, string text, Label problem)
        {
            if (ulong.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out ulong seed))
            {
                model.SetSimulationSeed(seed);
                problem.text = "";
                return;
            }

            problem.text = "The seed must be a whole number from 0 to 18446744073709551615.";
        }

        private static VisualElement RunTable(MachineTheory theory, IReadOnlyList<SimulationRun> runs)
        {
            VisualElement root = Column();
            root.Add(Heading("Runs (compare)"));
            if (runs.Count == 0)
            {
                root.Add(Note("No runs yet."));
                return root;
            }

            string[] titles = { "#", "Machine", "Mode", "Spins", "Seed", "Line bet", "RTP", "95% interval", "Expected", "Inside", "Hit freq", "SD", "Time", "Status" };
            VisualElement header = Row();
            header.AddToClassList("ml-header-row");
            foreach (string title in titles)
            {
                header.Add(Cell(title, "ml-cell-run"));
            }

            // A horizontal scroll view lays its children in a row, so the table rows go in one column inside it
            var scroll = new ScrollView(ScrollViewMode.Horizontal);
            VisualElement table = Column();
            table.Add(header);
            foreach (RunRow row in DashboardData.Runs(theory, runs))
            {
                table.Add(RunLine(row));
            }

            scroll.Add(table);
            root.Add(scroll);
            return root;
        }

        private static VisualElement RunLine(RunRow row)
        {
            SimulationRun run = row.Run;
            bool hasResult = run.Status == SimulationStatus.Completed || run.Status == SimulationStatus.Restored;
            string[] values =
            {
                run.Number.ToString(CultureInfo.InvariantCulture),
                run.Machine,
                DashboardData.ModeText(run.Mode),
                DashboardData.Whole(run.Spins),
                run.Seed.ToString(CultureInfo.InvariantCulture),
                run.LineBet.ToString(CultureInfo.InvariantCulture),
                hasResult ? DashboardData.Percent(run.Rtp) : "-",
                hasResult ? $"{DashboardData.Percent(run.Lower)} to {DashboardData.Percent(run.Upper)}" : "-",
                double.IsNaN(row.Expected) ? "-" : DashboardData.Percent(row.Expected),
                InsideText(row.ExpectedInsideInterval),
                double.IsNaN(run.HitFrequency) ? "-" : DashboardData.Percent(run.HitFrequency),
                double.IsNaN(run.StandardDeviation) ? "-" : DashboardData.Number(run.StandardDeviation),
                run.Duration.TotalSeconds.ToString("0.0", CultureInfo.InvariantCulture) + " s",
                run.Error == null ? run.Status.ToString() : $"{run.Status}: {run.Error}",
            };
            VisualElement line = Row();
            foreach (string value in values)
            {
                line.Add(Cell(value, "ml-cell-run"));
            }

            return line;
        }

        private static string InsideText(bool? inside)
        {
            if (!inside.HasValue)
            {
                return "-";
            }

            return inside.Value ? "yes" : "NO";
        }

        private static VisualElement Volatility(DashboardViewModel model, MachineTheory theory)
        {
            VisualElement root = Column();
            VolatilityProfile profile = theory.ExactVolatility;
            string source = "Exact: every base-game stop combination enumerated";
            SimulationRun run = LatestBaseRun(model);
            if (profile == null && run != null)
            {
                profile = run.Volatility;
                source = $"Simulated: run #{run.Number}, {DashboardData.Whole(run.Spins)} spins, seed {run.Seed}";
            }

            if (profile == null)
            {
                root.Add(Note("This base game is too large to enumerate. Run a base-game simulation in the Simulation section to see its volatility."));
                root.Add(WholeGame(model));
                return root;
            }

            root.Add(Note("Base game only (line and scatter pays), in total bets per spin. Features are in Bonus Features; the whole game is below."));
            root.Add(Table("Volatility", DashboardData.Volatility(profile, source)));
            var histogram = new BarChart("Payout histogram (probability by pay band, total bets)", "pay band", true);
            histogram.SetData(DashboardData.Histogram(profile));
            root.Add(histogram);
            var tiers = new BarChart("Payout distribution by tier", "tier", true);
            tiers.SetData(DashboardData.PayoutDistribution(profile));
            root.Add(tiers);
            var hits = new LineChart("Hit frequency: P(pay >= x)", "log10 pay (total bets)", true);
            hits.SetData(new[] { new ChartSeries("P(pay >= x)", DashboardData.HitFrequency(profile)) }, null);
            root.Add(hits);
            root.Add(WholeGame(model));
            return root;
        }

        // Whole-game volatility exists only as a simulation: shown from the latest full-game run of this machine
        private static VisualElement WholeGame(DashboardViewModel model)
        {
            VisualElement root = Column();
            root.Add(Heading("Whole game (simulated)"));
            SimulationRun run = LatestFullGameRun(model);
            if (run == null)
            {
                root.Add(Note("Run a full-game simulation in the Simulation section. Whole-game variance is not calculated exactly."));
                return root;
            }

            root.Add(Note($"Run #{run.Number}: each paid spin's return includes its random wilds, Treasury round and whole free spin round. Line bet {run.FullGame.LineBet}, seed {run.Seed}."));
            root.Add(Groups(DashboardData.FullGame(run.FullGame)));
            var histogram = new BarChart("Whole-game payout histogram, jackpots excluded (total bets)", "pay band", true);
            histogram.SetData(DashboardData.Histogram(run.FullGame.WithoutJackpots));
            root.Add(histogram);
            return root;
        }

        private static SimulationRun LatestFullGameRun(DashboardViewModel model)
        {
            for (int index = model.Runs.Count - 1; index >= 0; index--)
            {
                SimulationRun run = model.Runs[index];
                if (run.Machine == model.SelectedName && run.FullGame != null)
                {
                    return run;
                }
            }

            return null;
        }

        private static VisualElement Bonus(MachineTheory theory)
        {
            VisualElement root = Groups(DashboardData.Bonus(theory));
            IReadOnlyList<ValueRow> relics = DashboardData.Relics(theory);
            if (relics.Count > 0)
            {
                root.Add(Table("Expanding relic symbol", relics));
            }

            return root;
        }

        private static VisualElement Reports(DashboardViewModel model, MachineTheory theory)
        {
            VisualElement root = Column();
            var output = new TextField { multiline = true, isReadOnly = true };
            output.AddToClassList("ml-report");
            VisualElement buttons = Row();
            buttons.Add(new Button(() => output.value = ReelReport.Write(theory.Model)) { text = "Reel report" });
            buttons.Add(new Button(() => output.value = BaseGameRtpReport.Write(theory.Model, theory.Features.BaseGame, theory.ExactStatistics)) { text = "Base-game RTP report" });
            buttons.Add(new Button(() => output.value = FeatureReport.Write(theory.Model, theory.Features, LatestFullGame(model))) { text = "Feature report" });
            buttons.Add(new Button(() => EditorGUIUtility.systemCopyBuffer = output.value) { text = "Copy" });
            buttons.Add(new Button(() => Save(output.value)) { text = "Save as..." });
            root.Add(Note("Markdown reports from the same analysis. The feature report includes the latest full-game run of this machine, if any."));
            root.Add(buttons);
            root.Add(output);
            return root;
        }

        private static FeatureSimulation LatestFullGame(DashboardViewModel model)
        {
            for (int index = model.Runs.Count - 1; index >= 0; index--)
            {
                SimulationRun run = model.Runs[index];
                if (run.Machine == model.SelectedName && run.FullGame != null && run.FullGame.LineBet == model.Theory.Rules.LineBets[model.LineBetIndex])
                {
                    return run.FullGame;
                }
            }

            return null;
        }

        private static void Save(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return;
            }

            string path = EditorUtility.SaveFilePanel("Save Slot Math Lab report", "", "SlotMathLab-Report.md", "md");
            if (!string.IsNullOrEmpty(path))
            {
                System.IO.File.WriteAllText(path, text);
            }
        }

        public static VisualElement Table(string title, IReadOnlyList<ValueRow> rows)
        {
            VisualElement root = Column();
            root.AddToClassList("ml-card");
            root.Add(Heading(title));
            foreach (ValueRow row in rows)
            {
                root.Add(TableLine(row));
            }

            return root;
        }

        // Label, then the value with its note underneath, then the kind badge
        private static VisualElement TableLine(ValueRow row)
        {
            VisualElement line = Row();
            bool bullet = row.Label == "•";
            line.Add(Cell(row.Label, bullet ? "ml-cell-bullet" : "ml-cell-name"));
            VisualElement value = Column();
            value.AddToClassList("ml-value-box");
            value.Add(Cell(row.Value, "ml-cell-value"));
            if (!string.IsNullOrEmpty(row.Note))
            {
                value.Add(Cell(row.Note, "ml-cell-note"));
            }

            line.Add(value);
            if (row.Kind.HasValue)
            {
                line.Add(KindBadge(row.Kind.Value));
            }
            else if (!bullet)
            {
                line.Add(Cell("", "ml-badge-empty"));
            }

            return line;
        }

        private static List<ValueRow> ToRows(IReadOnlyList<string> items)
        {
            var rows = new List<ValueRow>();
            foreach (string item in items)
            {
                rows.Add(new ValueRow("•", item));
            }

            return rows;
        }

        public static Label KindBadge(ResultKind kind)
        {
            var badge = new Label(kind.ToString());
            badge.AddToClassList("ml-badge");
            badge.AddToClassList("ml-badge-" + kind.ToString().ToLowerInvariant());
            return badge;
        }

        public static Label Heading(string text)
        {
            var label = new Label(text);
            label.AddToClassList("ml-heading");
            return label;
        }

        public static Label Note(string text)
        {
            var label = new Label(text);
            label.AddToClassList("ml-note");
            return label;
        }

        private static Label Cell(string text, string className)
        {
            var label = new Label(text);
            label.AddToClassList(className);
            label.selection.isSelectable = true;
            return label;
        }

        private static VisualElement Row()
        {
            var row = new VisualElement();
            row.AddToClassList("ml-row");
            return row;
        }

        private static VisualElement Column()
        {
            var column = new VisualElement();
            column.AddToClassList("ml-column");
            return column;
        }
    }
}
