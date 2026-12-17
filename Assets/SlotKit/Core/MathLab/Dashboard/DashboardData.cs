using System;
using System.Collections.Generic;
using System.Globalization;
using System.Numerics;

namespace SlotMathLab
{
    // Turns analysis results into dashboard rows and chart data. No new mathematics happens here: every figure is read
    // from a result the analysis already produced, with its kind.
    public static class DashboardData
    {
        public static IReadOnlyList<ValueRow> Overview(MachineTheory theory, SimulationRun lastRun, int lineBetIndex)
        {
            MachineModel model = theory.Model;
            var rows = new List<ValueRow>
            {
                new ValueRow("Machine", theory.Name),
                new ValueRow("Reels", model.Reels.ToString(CultureInfo.InvariantCulture)),
                new ValueRow("Rows", model.Rows.ToString(CultureInfo.InvariantCulture)),
                new ValueRow("Paylines", model.PaylineCount.ToString(CultureInfo.InvariantCulture)),
                new ValueRow("Total reel positions", Whole(TotalPositions(model)), null, "Sum of the strip lengths"),
                new ValueRow("Stop combinations", Whole(theory.StopCombinations), null, "Product of the strip lengths"),
            };
            FeatureGameAnalysis features = theory.Features;
            rows.Add(new ValueRow("Base-game RTP", Percent(features.BaseGame.Total.Value), features.BaseGame.Total.Kind));
            rows.Add(new ValueRow("RTP without jackpots", TotalText(features), features.TotalWithoutJackpots.Kind));
            AddJackpotTotal(rows, features, lineBetIndex);
            AddHitFrequency(rows, theory, lastRun);
            AddVolatility(rows, theory, lastRun);
            AddLastRun(rows, lastRun);
            return rows;
        }

        private static long TotalPositions(MachineModel model)
        {
            long positions = 0;
            for (int reel = 0; reel < model.Reels; reel++)
            {
                positions += model.StripLength(reel);
            }

            return positions;
        }

        private static string TotalText(FeatureGameAnalysis features)
        {
            string value = Percent(features.TotalWithoutJackpots.Value);
            ConfidenceInterval interval = features.TotalWithoutJackpotsInterval;
            if (interval == null)
            {
                return value;
            }

            return $"{value} (95%: {Percent(interval.Lower)} to {Percent(interval.Upper)})";
        }

        private static void AddJackpotTotal(List<ValueRow> rows, FeatureGameAnalysis features, int lineBetIndex)
        {
            if (features.Jackpots == null)
            {
                return;
            }

            Rational baseTotal = features.TotalWithoutJackpots.Value;
            Rational lower = baseTotal + features.Jackpots.TotalRtp(lineBetIndex, false);
            Rational upper = baseTotal + features.Jackpots.TotalRtp(lineBetIndex, true);
            ResultKind kind = Least(features.TotalWithoutJackpots.Kind, ResultKind.Analytical);
            rows.Add(new ValueRow($"Total RTP at line bet {features.LineBets[lineBetIndex]}", Range(lower.ToDouble(), upper.ToDouble()), kind, "Long run at a constant bet; jackpots depend on the bet"));
        }

        private static void AddHitFrequency(List<ValueRow> rows, MachineTheory theory, SimulationRun lastRun)
        {
            if (theory.ExactStatistics != null)
            {
                rows.Add(new ValueRow("Base-game hit frequency", Percent(theory.ExactStatistics.HitRate.Value), theory.ExactStatistics.HitRate.Kind));
                return;
            }

            SimulationRun sampled = LastBaseRun(lastRun);
            if (sampled == null)
            {
                rows.Add(new ValueRow("Base-game hit frequency", "Run a base-game simulation", null, "Too many outcomes to enumerate exactly"));
                return;
            }

            rows.Add(new ValueRow("Base-game hit frequency", Percent(sampled.HitFrequency), ResultKind.Simulated, $"Run #{sampled.Number}"));
        }

        private static void AddVolatility(List<ValueRow> rows, MachineTheory theory, SimulationRun lastRun)
        {
            VolatilityProfile profile = theory.ExactVolatility;
            string source = "exact enumeration";
            if (profile == null && LastBaseRun(lastRun) != null)
            {
                profile = lastRun.Volatility;
                source = $"run #{lastRun.Number}";
            }

            if (profile == null)
            {
                rows.Add(new ValueRow("Volatility", "Run a base-game simulation", null, "Needs the payout distribution"));
                return;
            }

            ResultKind kind = profile.StandardDeviation.Kind;
            rows.Add(new ValueRow("Standard deviation (total bets)", Number(profile.StandardDeviation.Value), kind, source));
            rows.Add(new ValueRow("Volatility class", profile.VolatilityClass, kind, profile.Scale.Describe()));
            rows.Add(new ValueRow("Volatility index (90%)", Number(profile.VolatilityIndex90), kind));
        }

        private static void AddLastRun(List<ValueRow> rows, SimulationRun lastRun)
        {
            if (lastRun == null)
            {
                rows.Add(new ValueRow("Last simulation", "None yet"));
                return;
            }

            rows.Add(new ValueRow("Simulated RTP", $"{Percent(lastRun.Rtp)} (95%: {Percent(lastRun.Lower)} to {Percent(lastRun.Upper)})", ResultKind.Simulated, ModeText(lastRun.Mode)));
            rows.Add(new ValueRow("Last simulation", RunText(lastRun), ResultKind.Simulated));
        }

        private static SimulationRun LastBaseRun(SimulationRun run)
        {
            if (run == null || run.Mode != SimulationMode.BaseGame || run.Volatility == null)
            {
                return null;
            }

            return run;
        }

        public static string RunText(SimulationRun run)
        {
            return $"#{run.Number} {ModeText(run.Mode)}, {Whole(run.CompletedSpins)} of {Whole(run.Spins)} spins, seed {run.Seed}, {run.Status}, {run.Duration.TotalSeconds.ToString("0.0", CultureInfo.InvariantCulture)} s";
        }

        public static string ModeText(SimulationMode mode)
        {
            return mode == SimulationMode.BaseGame ? "base game" : "full game";
        }

        public static IReadOnlyList<RowGroup> Inspector(MachineTheory theory)
        {
            MachineModel model = theory.Model;
            var symbols = new List<ValueRow>();
            for (int symbol = 0; symbol < model.Symbols.Count; symbol++)
            {
                symbols.Add(new ValueRow($"{symbol}: {model.Symbols[symbol].Id}", model.Symbols[symbol].Role.ToString()));
            }

            var paylines = new List<ValueRow>();
            for (int payline = 0; payline < model.PaylineCount; payline++)
            {
                paylines.Add(new ValueRow($"Line {payline + 1}", PaylineText(model, payline)));
            }

            var scatter = new List<ValueRow>();
            foreach (ScatterAwardModel award in model.Pays.ScatterAwards)
            {
                scatter.Add(new ValueRow($"{award.Count}+ scatters", $"{award.TotalBetMultiplier} total bets, {award.FreeSpins} free spins"));
            }

            var groups = new List<RowGroup>
            {
                new RowGroup("Symbols", symbols),
                new RowGroup("Paylines (row per reel, 0 = top)", paylines),
                new RowGroup("Scatter awards", scatter),
                new RowGroup("Line rule", new[] { new ValueRow("Evaluator", model.Pays.Lines.Description) }),
                new RowGroup("Feature state model", Lines(theory.Features.StateModel)),
                new RowGroup("Not yet in the base-game model (analysed in Bonus Features)", Lines(model.UnmodelledRules)),
            };
            return groups;
        }

        private static string PaylineText(MachineModel model, int payline)
        {
            var rows = new string[model.Reels];
            for (int reel = 0; reel < model.Reels; reel++)
            {
                rows[reel] = model.PaylineRow(payline, reel).ToString(CultureInfo.InvariantCulture);
            }

            return string.Join(" ", rows);
        }

        private static List<ValueRow> Lines(IReadOnlyList<string> items)
        {
            var rows = new List<ValueRow>();
            foreach (string item in items)
            {
                rows.Add(new ValueRow("•", item));
            }

            return rows;
        }

        public static IReadOnlyList<ReelColumn> Reels(MachineTheory theory)
        {
            MachineModel model = theory.Model;
            var columns = new List<ReelColumn>();
            foreach (ReelAnalysis reel in theory.Reels)
            {
                var sequence = new List<string>();
                foreach (int symbol in reel.Sequence)
                {
                    sequence.Add(model.Symbols[symbol].Id);
                }

                var frequencies = new List<SymbolFrequency>();
                foreach (ReelSymbolStats stats in reel.Symbols)
                {
                    if (stats.Occurrences > 0)
                    {
                        frequencies.Add(new SymbolFrequency(model.Symbols[stats.Symbol].Id, stats.Occurrences, stats.Probability.Value.ToDouble(), stats.AnyVisible.Value.ToDouble()));
                    }
                }

                columns.Add(new ReelColumn(reel.ReelIndex, sequence, frequencies));
            }

            return columns;
        }

        // The symbols a reel shows in its window when it stops at this position (top row first)
        public static IReadOnlyList<string> Window(MachineTheory theory, int reel, int stop)
        {
            MachineModel model = theory.Model;
            int length = model.StripLength(reel);
            int wrapped = ((stop % length) + length) % length;
            var window = new List<string>();
            for (int row = 0; row < model.Rows; row++)
            {
                window.Add(model.Symbols[model.SymbolAt(reel, wrapped, row)].Id);
            }

            return window;
        }

        public static IReadOnlyList<PaytableRow> Paytable(MachineTheory theory)
        {
            MachineModel model = theory.Model;
            Rational paylines = model.PaylineCount;
            var byLength = new Dictionary<int, Rational[]>();
            foreach (LineAnalysis line in theory.Features.BaseGame.Lines.Lines)
            {
                foreach (WinningCombination win in line.Wins)
                {
                    Rational[] lengths = Lengths(byLength, win.Symbol, model.Reels);
                    lengths[win.Count] += win.ExpectedPay.Value / paylines;
                }
            }

            var rows = new List<PaytableRow>();
            for (int symbol = 0; symbol < model.Symbols.Count; symbol++)
            {
                rows.Add(PaytableRowFor(model, symbol, byLength));
            }

            return rows;
        }

        private static Rational[] Lengths(Dictionary<int, Rational[]> byLength, int symbol, int reels)
        {
            if (!byLength.TryGetValue(symbol, out Rational[] lengths))
            {
                lengths = new Rational[reels + 1];
                for (int length = 0; length < lengths.Length; length++)
                {
                    lengths[length] = Rational.Zero;
                }

                byLength[symbol] = lengths;
            }

            return lengths;
        }

        private static PaytableRow PaytableRowFor(MachineModel model, int symbol, Dictionary<int, Rational[]> byLength)
        {
            var pays = new List<int>();
            IReadOnlyList<IReadOnlyList<int>> table = model.Pays.LinePayTable;
            if (symbol < table.Count)
            {
                pays.AddRange(table[symbol]);
            }

            var contributions = new List<double>();
            double total = 0;
            if (byLength.TryGetValue(symbol, out Rational[] lengths))
            {
                foreach (Rational share in lengths)
                {
                    contributions.Add(share.ToDouble());
                    total += share.ToDouble();
                }
            }

            return new PaytableRow(model.Symbols[symbol].Id, model.Symbols[symbol].Role.ToString(), pays, contributions, total);
        }

        // Base game, free spins, bonus (Treasury and random wilds), jackpots at the chosen bet, total
        public static IReadOnlyList<RtpRow> Rtp(MachineTheory theory, int lineBetIndex)
        {
            FeatureGameAnalysis features = theory.Features;
            var rows = new List<RtpRow>();
            foreach (RtpContribution contribution in features.Contributions)
            {
                double value = contribution.Rtp.Value.ToDouble();
                rows.Add(new RtpRow(contribution.Name, GroupOf(contribution.Name), CalculationMethodText.Label(contribution.Method), contribution.Rtp.Kind, value, value));
            }

            AddSampledInterval(rows, features);
            AddJackpotRows(rows, features, lineBetIndex);
            AddTotal(rows, features, lineBetIndex);
            return rows;
        }

        // Rows from the base model are "Base game"; the rest are named by the feature that produced them
        private static string GroupOf(string name)
        {
            if (name.StartsWith("Free spins", StringComparison.Ordinal))
            {
                return "Free spins";
            }

            if (name.StartsWith("Treasury", StringComparison.Ordinal) || name.StartsWith("Random wilds", StringComparison.Ordinal))
            {
                return "Bonus";
            }

            if (name.StartsWith("Gamble", StringComparison.Ordinal))
            {
                return "Gamble";
            }

            return "Base game";
        }

        // A sampled row shows its own interval
        private static void AddSampledInterval(List<RtpRow> rows, FeatureGameAnalysis features)
        {
            RandomWildAnalysis wilds = features.RandomWilds;
            if (wilds == null || wilds.RtpInterval == null)
            {
                return;
            }

            for (int index = 0; index < rows.Count; index++)
            {
                RtpRow row = rows[index];
                if (row.Name.StartsWith("Random wilds", StringComparison.Ordinal))
                {
                    rows[index] = new RtpRow(row.Name, row.Group, row.Method, row.Kind, wilds.RtpInterval.Lower, wilds.RtpInterval.Upper);
                }
            }
        }

        private static void AddJackpotRows(List<RtpRow> rows, FeatureGameAnalysis features, int lineBetIndex)
        {
            if (features.Jackpots == null)
            {
                return;
            }

            foreach (JackpotTierAnalysis tier in features.Jackpots.Tiers)
            {
                if (tier.ByLineBet.Count == 0)
                {
                    continue;
                }

                JackpotBetAnalysis bet = tier.ByLineBet[lineBetIndex];
                rows.Add(new RtpRow($"Jackpot {tier.Rules.Name}", "Jackpot", "Approximate analytical (long run)", bet.RtpUpper.Kind, bet.RtpLower.Value.ToDouble(), bet.RtpUpper.Value.ToDouble()));
            }
        }

        private static void AddTotal(List<RtpRow> rows, FeatureGameAnalysis features, int lineBetIndex)
        {
            double lower = features.TotalWithoutJackpots.Value.ToDouble();
            double upper = lower;
            ResultKind kind = features.TotalWithoutJackpots.Kind;
            if (features.TotalWithoutJackpotsInterval != null)
            {
                lower = features.TotalWithoutJackpotsInterval.Lower;
                upper = features.TotalWithoutJackpotsInterval.Upper;
            }

            if (features.Jackpots != null)
            {
                lower += features.Jackpots.TotalRtp(lineBetIndex, false).ToDouble();
                upper += features.Jackpots.TotalRtp(lineBetIndex, true).ToDouble();
                kind = Least(kind, ResultKind.Analytical);
            }

            rows.Add(new RtpRow("Total RTP", "Total", "Sum by linearity", kind, lower, upper, true));
        }

        // RTP by group (base game, free spins, bonus, jackpot), middle of each range
        public static IReadOnlyList<ChartBar> ContributionBars(IReadOnlyList<RtpRow> rows)
        {
            var order = new List<string>();
            var totals = new Dictionary<string, double>();
            foreach (RtpRow row in rows)
            {
                if (row.IsTotal)
                {
                    continue;
                }

                if (!totals.ContainsKey(row.Group))
                {
                    order.Add(row.Group);
                    totals[row.Group] = 0;
                }

                totals[row.Group] += row.Middle;
            }

            var bars = new List<ChartBar>();
            foreach (string group in order)
            {
                bars.Add(new ChartBar(group, totals[group]));
            }

            return bars;
        }

        public static IReadOnlyList<RowGroup> Bonus(MachineTheory theory)
        {
            FeatureGameAnalysis features = theory.Features;
            var groups = new List<RowGroup>();
            if (features.FreeSpins != null)
            {
                groups.Add(FreeSpinGroup(features.FreeSpins));
                groups.Add(new RowGroup("Free spin rules", Lines(features.FreeSpins.Rule)));
            }

            if (features.Treasury != null)
            {
                groups.Add(TreasuryGroup(features));
            }

            if (features.RandomWilds != null)
            {
                groups.Add(WildGroup(features.RandomWilds));
            }

            if (groups.Count == 0)
            {
                groups.Add(new RowGroup("Features", new[] { new ValueRow("Bonus features", "This machine has none") }));
            }

            return groups;
        }

        private static RowGroup FreeSpinGroup(FreeSpinAnalysis freeSpins)
        {
            var rows = new List<ValueRow>
            {
                Row("Trigger probability per spin", freeSpins.TriggerProbability, OneInText(freeSpins.TriggerProbability.Value)),
                new ValueRow("Average free spins per round", Number(freeSpins.ExpectedSpinsPerRound.Value.ToDouble()), freeSpins.ExpectedSpinsPerRound.Kind),
                Row("P(a round retriggers)", freeSpins.RetriggerProbability, null),
                new ValueRow("Expected round pay (total bets)", Number(freeSpins.ExpectedRoundPayout.Value.ToDouble()), freeSpins.ExpectedRoundPayout.Kind),
                Row("RTP contribution", freeSpins.Rtp, null),
            };
            foreach (FreeSpinAwardAnalysis award in freeSpins.Awards)
            {
                rows.Add(new ValueRow($"{award.Award.Count}+ scatters ({award.Award.FreeSpins} spins)", $"{Percent(award.Probability.Value)}, {Number(award.ExpectedSpins.Value.ToDouble())} spins, pays {Number(award.ExpectedPayout.Value.ToDouble())}", award.Probability.Kind));
            }

            return new RowGroup("Free spins", rows);
        }

        // Relic rows, one per pool symbol, for the expanding symbol table
        public static IReadOnlyList<ValueRow> Relics(MachineTheory theory)
        {
            var rows = new List<ValueRow>();
            FreeSpinAnalysis freeSpins = theory.Features.FreeSpins;
            if (freeSpins == null)
            {
                return rows;
            }

            foreach (RelicAnalysis relic in freeSpins.Relics)
            {
                string id = theory.Model.Symbols[relic.Symbol].Id;
                string text = $"drawn {Percent(relic.SelectionProbability.Value)}, pays on {Percent(relic.PayProbability.Value)} of free spins, {Number(relic.ExpectedPay.Value.ToDouble())} line bets per spin";
                rows.Add(new ValueRow(id, text, relic.ExpectedPay.Kind));
            }

            return rows;
        }

        private static RowGroup TreasuryGroup(FeatureGameAnalysis features)
        {
            TreasuryAnalysis treasury = features.Treasury;
            var rows = new List<ValueRow>
            {
                Row("Trigger on the stopped reels", features.TreasuryTriggerBeforeWilds, OneInText(features.TreasuryTriggerBeforeWilds.Value)),
                Row("Trigger after random wilds", features.TreasuryTrigger, null),
                new ValueRow("Expected round pay (total bets)", Number(treasury.ExpectedPayout.Value.ToDouble()), treasury.ExpectedPayout.Kind),
                new ValueRow("Maximum possible pay (total bets)", Number(treasury.MaximumPayout.ToDouble()), ResultKind.Exact),
                Row("P(ends on the first eye)", treasury.EndsOnFirstEye, null),
                Row("P(ends before every urn is open)", treasury.EndsEarly, null),
                Row("P(multiplier found)", treasury.MultiplierFound, null),
            };
            foreach (Outcome outcome in treasury.CreditValue.Outcomes)
            {
                rows.Add(new ValueRow($"Credit urn {outcome.Value} total bets", Percent(outcome.Probability), ResultKind.Exact));
            }

            return new RowGroup("Treasury", rows);
        }

        private static RowGroup WildGroup(RandomWildAnalysis wilds)
        {
            var rows = new List<ValueRow>
            {
                Row("P(eligible: the spin pays nothing)", wilds.Eligible, null),
                Row("Trigger probability per paid spin", wilds.TriggerProbability, OneInText(wilds.TriggerProbability.Value)),
                new ValueRow("Expected added pay when triggered (line bets)", Number(wilds.ExtraPayWhenTriggered.Value.ToDouble()), wilds.ExtraPayWhenTriggered.Kind),
                Row("RTP contribution", wilds.Rtp, IntervalText(wilds.RtpInterval)),
                new ValueRow("Treasury cancelled per paid spin", Number(wilds.TreasuryCancelled.Value.ToDouble()), wilds.TreasuryCancelled.Kind),
            };
            foreach (Outcome outcome in wilds.WildsPlaced.Outcomes)
            {
                rows.Add(new ValueRow($"{outcome.Value} wilds placed", Percent(outcome.Probability), wilds.WildsPlaced.Origin.Kind));
            }

            for (int reel = 0; reel < wilds.WildsPerReel.Count; reel++)
            {
                rows.Add(new ValueRow($"Wilds on reel {reel + 1} when triggered", Number(wilds.WildsPerReel[reel].Value.ToDouble()), wilds.WildsPerReel[reel].Kind));
            }

            return new RowGroup($"Random wilds ({CalculationMethodText.Label(wilds.Method)})", rows);
        }

        public static IReadOnlyList<RowGroup> Jackpots(MachineTheory theory, int lineBetIndex)
        {
            JackpotAnalysis jackpots = theory.Features.Jackpots;
            var groups = new List<RowGroup>();
            if (jackpots == null)
            {
                groups.Add(new RowGroup("Jackpots", new[] { new ValueRow("Jackpot tiers", "This machine has none") }));
                return groups;
            }

            foreach (JackpotTierAnalysis tier in jackpots.Tiers)
            {
                groups.Add(JackpotGroup(tier, lineBetIndex));
            }

            groups.Add(new RowGroup("Rules", Lines(jackpots.Rule)));
            return groups;
        }

        private static RowGroup JackpotGroup(JackpotTierAnalysis tier, int lineBetIndex)
        {
            var rows = new List<ValueRow>
            {
                new ValueRow("Kind", JackpotAnalyzer.KindText(tier.Rules.Kind)),
                new ValueRow("Award condition", $"{tier.Rules.SymbolCount}+ jackpot symbols anywhere, highest tier only"),
                new ValueRow("Seed (credits)", Whole(tier.Rules.Seed)),
                new ValueRow("Contribution", Percent(tier.Rules.Contribution), ResultKind.Exact),
                Row("P per spin", tier.HitProbability, OneInText(tier.HitProbability.Value)),
                new ValueRow("Hits per paid spin", Scientific(tier.HitsPerPaidSpin.Value.ToDouble()), tier.HitsPerPaidSpin.Kind),
            };
            if (tier.NotAnalysed != null)
            {
                rows.Add(new ValueRow("RTP", "Not analysed", null, tier.NotAnalysed));
                return new RowGroup(tier.Rules.Name, rows);
            }

            JackpotBetAnalysis bet = tier.ByLineBet[lineBetIndex];
            rows.Add(new ValueRow($"Pool growth per paid spin at line bet {bet.LineBet}", Number(bet.GrowthPerPaidSpin.ToDouble()), ResultKind.Exact));
            rows.Add(new ValueRow("RTP contribution (long run)", Range(bet.RtpLower.Value.ToDouble(), bet.RtpUpper.Value.ToDouble()), bet.RtpUpper.Kind));
            if (bet.AverageAward != null)
            {
                rows.Add(new ValueRow("Average award (credits)", Number(bet.AverageAward.Value.ToDouble()), bet.AverageAward.Kind));
                rows.Add(new ValueRow("Outstanding liability (credits)", $"{Number(bet.LiabilityLower.Value.ToDouble())} to {Number(bet.LiabilityUpper.Value.ToDouble())}", bet.LiabilityUpper.Kind));
            }

            return new RowGroup(tier.Rules.Name, rows);
        }

        // RTP convergence of a base-game run: points and the 95% band
        public static IReadOnlyList<ChartSeries> Convergence(SimulationRun run)
        {
            var series = new List<ChartSeries>();
            if (run == null || run.BaseStatistics == null)
            {
                return series;
            }

            var middle = new List<ChartPoint>();
            var lower = new List<ChartPoint>();
            var upper = new List<ChartPoint>();
            foreach (ConvergencePoint point in run.BaseStatistics.Convergence)
            {
                double spins = Math.Log10(point.Spins);
                middle.Add(new ChartPoint(spins, point.Rtp));
                lower.Add(new ChartPoint(spins, point.Lower));
                upper.Add(new ChartPoint(spins, point.Upper));
            }

            series.Add(new ChartSeries("Simulated RTP", middle));
            series.Add(new ChartSeries("95% lower", lower));
            series.Add(new ChartSeries("95% upper", upper));
            return series;
        }

        // Each run beside the figure it estimates for its machine; runs of other machines get no expected figure
        public static IReadOnlyList<RunRow> Runs(MachineTheory theory, IReadOnlyList<SimulationRun> runs)
        {
            var rows = new List<RunRow>(runs.Count);
            foreach (SimulationRun run in runs)
            {
                rows.Add(RunRowFor(theory, run));
            }

            return rows;
        }

        private static RunRow RunRowFor(MachineTheory theory, SimulationRun run)
        {
            bool sameMachine = theory != null && !theory.Failed && theory.Name == run.Machine;
            if (!sameMachine)
            {
                return new RunRow(run, double.NaN, null);
            }

            if (run.Mode == SimulationMode.BaseGame)
            {
                return new RunRow(run, theory.Features.BaseGame.Total.Value.ToDouble(), "exact base-game RTP");
            }

            return new RunRow(run, theory.Features.TotalWithoutJackpots.Value.ToDouble(), "RTP without jackpots");
        }

        // Probability of each pay band, in total bets; bands are fixed so runs and machines compare
        public static IReadOnlyList<ChartBar> Histogram(VolatilityProfile profile)
        {
            return Histogram(profile.Payouts, 1);
        }

        // The same bands for a simulated whole-game distribution held in credits
        public static IReadOnlyList<ChartBar> Histogram(FullGameStatistics statistics)
        {
            return Histogram(statistics.PayDistribution, statistics.TotalBet);
        }

        private static IReadOnlyList<ChartBar> Histogram(DiscreteDistribution payouts, long unitsPerTotalBet)
        {
            double[] edges = { 0, 0.5, 1, 2, 3, 5, 10, 20, 50, 100 };
            var totals = new double[edges.Length + 1];
            foreach (Outcome outcome in payouts.Outcomes)
            {
                totals[Band(outcome.Value.ToDouble() / unitsPerTotalBet, edges)] += outcome.Probability.ToDouble();
            }

            var bars = new List<ChartBar> { new ChartBar("0", totals[0]) };
            for (int band = 1; band < edges.Length; band++)
            {
                bars.Add(new ChartBar($"{Short(edges[band - 1])}-{Short(edges[band])}", totals[band]));
            }

            bars.Add(new ChartBar($"{Short(edges[edges.Length - 1])}+", totals[edges.Length]));
            return bars;
        }

        // 0 for a zero pay; band k for (edges[k-1], edges[k]]; the last band for pays above the top edge
        private static int Band(double pay, double[] edges)
        {
            if (pay <= 0)
            {
                return 0;
            }

            for (int band = 1; band < edges.Length; band++)
            {
                if (pay <= edges[band])
                {
                    return band;
                }
            }

            return edges.Length;
        }

        // P(pay >= x) by pay level, for the hit frequency chart (log of the pay on x)
        public static IReadOnlyList<ChartPoint> HitFrequency(VolatilityProfile profile)
        {
            var points = new List<ChartPoint>();
            foreach (WinFrequencyPoint point in ChartData.WinFrequency(profile))
            {
                points.Add(new ChartPoint(Math.Log10(point.Payout.ToDouble()), point.ProbabilityAtLeast.ToDouble()));
            }

            return points;
        }

        public static IReadOnlyList<ChartBar> PayoutDistribution(VolatilityProfile profile)
        {
            var bars = new List<ChartBar>();
            foreach (HistogramBar bar in ChartData.TierDistribution(profile))
            {
                bars.Add(new ChartBar(bar.Label, bar.Probability.ToDouble()));
            }

            return bars;
        }

        // Whole-game statistics of a full-game run, one group per series; every figure is Simulated
        public static IReadOnlyList<RowGroup> FullGame(FeatureSimulation simulation)
        {
            var groups = new List<RowGroup> { FullGameGroup(simulation.WithoutJackpots) };
            if (simulation.WithJackpots != null)
            {
                groups.Add(FullGameGroup(simulation.WithJackpots));
            }
            else if (simulation.JackpotsNotSimulated != null)
            {
                groups.Add(new RowGroup("Including progressive jackpots", new[] { new ValueRow("Not simulated", simulation.JackpotsNotSimulated) }));
            }

            return groups;
        }

        private static RowGroup FullGameGroup(FullGameStatistics statistics)
        {
            ResultKind kind = ResultKind.Simulated;
            double totalBet = statistics.TotalBet;
            var rows = new List<ValueRow>
            {
                new ValueRow("RTP", Percent(statistics.Rtp.Value), kind, IntervalText(statistics.RtpInterval)),
                new ValueRow("Average payout per paid spin", $"{Number(statistics.AveragePayout.Value.ToDouble())} credits ({Number(statistics.AveragePayout.Value.ToDouble() / totalBet)} total bets)", kind),
                new ValueRow("Hit frequency", Percent(statistics.HitFrequency.Value), kind, IntervalText(statistics.HitFrequencyInterval)),
                new ValueRow("Average win (total bets)", Number(statistics.AverageWin), kind, "Mean return of the paid spins that returned anything."),
                new ValueRow("Sample variance (total bets^2)", Number(statistics.Variance.Value.ToDouble()), kind),
                new ValueRow("Standard deviation (total bets)", Number(statistics.StandardDeviation.Value), kind, "Per paid spin, including the feature rounds it leads to. Simulated, not exact."),
                new ValueRow("Maximum observed payout (total bets)", Number(statistics.MaximumPayout), kind),
            };
            foreach (int threshold in new[] { 10, 50, 100 })
            {
                rows.Add(new ValueRow($"P(pay >= {threshold} total bets)", Scientific(statistics.ChanceOfAtLeast(new Rational(threshold, 1))), kind));
            }

            return new RowGroup($"{statistics.Name} ({Whole(statistics.PaidSpins)} paid spins)", rows);
        }

        public static IReadOnlyList<ValueRow> Volatility(VolatilityProfile profile, string source)
        {
            ResultKind kind = profile.StandardDeviation.Kind;
            var rows = new List<ValueRow>
            {
                new ValueRow("Source", source, kind),
                Row("Hit frequency", profile.HitFrequency, null),
                new ValueRow("Expected payout (total bets)", Number(profile.ExpectedPayout.Value.ToDouble()), profile.ExpectedPayout.Kind),
                new ValueRow("Average win (total bets)", Number(profile.AverageWin.Value.ToDouble()), profile.AverageWin.Kind),
                new ValueRow("Variance", Number(profile.Variance.Value.ToDouble()), profile.Variance.Kind),
                new ValueRow("Standard deviation", Number(profile.StandardDeviation.Value), kind),
                new ValueRow("Coefficient of variation", Number(profile.CoefficientOfVariation.Value), profile.CoefficientOfVariation.Kind),
                new ValueRow("Maximum payout (total bets)", Number(profile.MaximumPayout.ToDouble()), kind),
                new ValueRow("Volatility index (90%)", Number(profile.VolatilityIndex90), kind),
                new ValueRow("Spins for +-1% RTP at 95%", Whole((long)Math.Min(long.MaxValue, Math.Ceiling(profile.SpinsForOnePointPrecision))), kind),
                new ValueRow("Volatility class", profile.VolatilityClass, kind, profile.Scale.Describe()),
            };
            foreach (LargePayoutOdds odds in profile.LargePayouts)
            {
                rows.Add(new ValueRow($"P(pay >= {odds.Threshold} total bets)", Scientific(odds.Probability.Value.ToDouble()), odds.Probability.Kind));
            }

            return rows;
        }

        private static ValueRow Row(string label, MathResult<Rational> result, string note)
        {
            return new ValueRow(label, Percent(result.Value), result.Kind, note);
        }

        private static ResultKind Least(ResultKind first, ResultKind second)
        {
            return first > second ? first : second;
        }

        private static string OneInText(Rational probability)
        {
            if (probability.IsZero)
            {
                return "never";
            }

            return "1 in " + (1.0 / probability.ToDouble()).ToString("#,0.#", CultureInfo.InvariantCulture);
        }

        private static string IntervalText(ConfidenceInterval interval)
        {
            if (interval == null)
            {
                return null;
            }

            return $"95%: {Percent(interval.Lower)} to {Percent(interval.Upper)}";
        }

        public static string Range(double lower, double upper)
        {
            if (Percent(lower) == Percent(upper))
            {
                return Percent(lower);
            }

            return $"{Percent(lower)} to {Percent(upper)}";
        }

        public static string Percent(Rational value)
        {
            return Percent(value.ToDouble());
        }

        public static string Percent(double value)
        {
            return (value * 100.0).ToString("0.####", CultureInfo.InvariantCulture) + "%";
        }

        public static string Number(double value)
        {
            return value.ToString("#,0.####", CultureInfo.InvariantCulture);
        }

        public static string Whole(long value)
        {
            return value.ToString("N0", CultureInfo.InvariantCulture);
        }

        public static string Whole(BigInteger value)
        {
            return value.ToString("N0", CultureInfo.InvariantCulture);
        }

        private static string Scientific(double value)
        {
            if (value == 0)
            {
                return "0";
            }

            return value.ToString("0.###E+0", CultureInfo.InvariantCulture);
        }

        private static string Short(double value)
        {
            return value.ToString("0.#", CultureInfo.InvariantCulture);
        }
    }
}
