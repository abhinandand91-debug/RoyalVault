using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace SlotMathLab
{
    // A Markdown report of every feature's expected value, how each was obtained, how the features interact, what could
    // not be derived exactly and why, and (optionally) a seeded whole-game run to compare against
    public static class FeatureReport
    {
        private const int LongestFraction = 40;

        // simulation may be null
        public static string Write(MachineModel machine, FeatureGameAnalysis analysis, FeatureSimulation simulation)
        {
            var text = new StringBuilder();
            text.AppendLine($"# Feature expected values: {analysis.MachineName}");
            text.AppendLine();
            text.AppendLine("All figures are per paid spin and in total bets unless stated. RTP = expected pay / total bet.");
            text.AppendLine();
            WriteList(text, "Feature state model", analysis.StateModel);
            WriteSummary(text, analysis);
            WriteJackpotTotals(text, analysis);
            WriteFreeSpins(text, analysis.FreeSpins);
            WriteRelics(text, machine, analysis.FreeSpins);
            WriteTreasury(text, analysis);
            WriteRandomWilds(text, analysis.RandomWilds);
            WriteJackpots(text, analysis.Jackpots);
            WriteSimulation(text, analysis, simulation);
            WriteList(text, "What is not exact, and why", analysis.NotExact);
            return text.ToString();
        }

        private static void WriteSummary(StringBuilder text, FeatureGameAnalysis analysis)
        {
            text.AppendLine("## Feature-by-feature expected value (jackpots apart)");
            text.AppendLine();
            text.AppendLine("| Contribution | Method | Kind | RTP (exact fraction) | RTP |");
            text.AppendLine("|---|---|---|---:|---:|");
            foreach (RtpContribution contribution in analysis.Contributions)
            {
                text.AppendLine($"| {contribution.Name} | {CalculationMethodText.Label(contribution.Method)} | {contribution.Rtp.Kind} | {Fraction(contribution.Rtp.Value)} | {Percent(contribution.Rtp.Value)} |");
            }

            MathResult<Rational> total = analysis.TotalWithoutJackpots;
            text.AppendLine($"| **Total without jackpots** | sum by linearity | {total.Kind} | {Fraction(total.Value)} | **{Percent(total.Value)}** |");
            text.AppendLine();
            if (analysis.TotalWithoutJackpotsInterval != null)
            {
                ConfidenceInterval interval = analysis.TotalWithoutJackpotsInterval;
                text.AppendLine($"95% interval for the total without jackpots: {Percent(interval.Lower)} to {Percent(interval.Upper)} ({interval.Method}). Only the random wild rows are sampled.");
                text.AppendLine();
            }

            text.AppendLine("No double counting (for the features this machine has): the base rows pay the grid as it stopped; the random wild row adds only what the changed grid pays (a spin is eligible only when it paid nothing); the Treasury row counts keys on the stopped reels and the next row takes back the rounds random wilds cancel; free spin rows hold every free spin's line, scatter and relic pay; jackpots are kept apart below because they depend on the bet.");
            text.AppendLine();
        }

        private static void WriteJackpotTotals(StringBuilder text, FeatureGameAnalysis analysis)
        {
            if (analysis.Jackpots == null)
            {
                return;
            }

            text.AppendLine("## Total RTP by line bet (constant bet, long run)");
            text.AppendLine();
            text.AppendLine("| Line bet | Total bet | Jackpot RTP | Total RTP |");
            text.AppendLine("|---:|---:|---:|---:|");
            Rational baseTotal = analysis.TotalWithoutJackpots.Value;
            for (int betIndex = 0; betIndex < analysis.LineBets.Count; betIndex++)
            {
                Rational lower = analysis.Jackpots.TotalRtp(betIndex, false);
                Rational upper = analysis.Jackpots.TotalRtp(betIndex, true);
                long totalBet = analysis.Jackpots.Tiers[0].ByLineBet.Count > 0 ? analysis.Jackpots.Tiers[0].ByLineBet[betIndex].TotalBet : 0;
                text.AppendLine($"| {analysis.LineBets[betIndex]} | {totalBet} | {Range(lower, upper)} | {Range(baseTotal + lower, baseTotal + upper)} |");
            }

            text.AppendLine();
            text.AppendLine("Jackpot seeds are fixed credits, so a smaller bet gets more of its RTP from them. The total's kind is the least certain of its parts.");
            text.AppendLine();
        }

        private static void WriteFreeSpins(StringBuilder text, FreeSpinAnalysis freeSpins)
        {
            if (freeSpins == null)
            {
                return;
            }

            text.AppendLine("## Free spins (exact analytical)");
            text.AppendLine();
            WriteList(text, "Rules modelled", freeSpins.Rule, "###");
            text.AppendLine("| Measure | Value |");
            text.AppendLine("|---|---:|");
            text.AppendLine($"| Trigger probability per spin | {Percent(freeSpins.TriggerProbability.Value)} (1 in {OneIn(freeSpins.TriggerProbability.Value)}) |");
            text.AppendLine($"| Free spins awarded per spin (retrigger mean mu) | {Number(freeSpins.SpinsAwardedPerSpin.Value.ToDouble())} |");
            text.AppendLine($"| Average free spins per round | {Number(freeSpins.ExpectedSpinsPerRound.Value.ToDouble())} |");
            text.AppendLine($"| P(a round retriggers at least once) | {Percent(freeSpins.RetriggerProbability.Value)} |");
            text.AppendLine($"| Free spins played per paid spin | {Number(freeSpins.FreeSpinsPerPaidSpin.Value.ToDouble())} |");
            text.AppendLine($"| Average free spin pay (lines / scatter / relic), line bets | {Number(freeSpins.LinePayPerSpin.Value.ToDouble())} / {Number(freeSpins.ScatterPayPerSpin.Value.ToDouble())} / {Number(freeSpins.RelicPayPerSpin.Value.ToDouble())} |");
            text.AppendLine($"| Average free spin pay, total bets | {Number((freeSpins.ExpectedRoundPayout.Value / freeSpins.ExpectedSpinsPerRound.Value).ToDouble())} |");
            text.AppendLine($"| Expected round pay, total bets | {Number(freeSpins.ExpectedRoundPayout.Value.ToDouble())} |");
            text.AppendLine($"| RTP contribution | {Percent(freeSpins.Rtp.Value)} |");
            text.AppendLine();
            text.AppendLine("| Award | P per spin | 1 in | Average spins | P(retrigger) | Expected round pay (total bets) |");
            text.AppendLine("|---|---:|---:|---:|---:|---:|");
            foreach (FreeSpinAwardAnalysis award in freeSpins.Awards)
            {
                text.AppendLine($"| {award.Award.Count}+ scatters, {award.Award.FreeSpins} spins | {Percent(award.Probability.Value)} | {OneIn(award.Probability.Value)} | {Number(award.ExpectedSpins.Value.ToDouble())} | {Percent(award.RetriggerProbability.Value)} | {Number(award.ExpectedPayout.Value.ToDouble())} |");
            }

            text.AppendLine();
            text.AppendLine("Method: a round started with N spins plays N / (1 - mu) spins on average; Wald's identity gives its pay as that count times one free spin's expected pay. P(no retrigger) = (1 - P(trigger))^N because a round without one is exactly its first N spins.");
            text.AppendLine();
        }

        private static void WriteRelics(StringBuilder text, MachineModel machine, FreeSpinAnalysis freeSpins)
        {
            if (freeSpins == null || freeSpins.Relics.Count == 0)
            {
                return;
            }

            text.AppendLine("## Expanding relic (exact analytical)");
            text.AppendLine();
            text.AppendLine("| Symbol | P(drawn) | P(reel shows it), reels 1..n | P(relic pays) | E[relic pay] line bets | If wilds counted | P(k reels) for k = 0..n |");
            text.AppendLine("|---:|---:|---|---:|---:|---:|---|");
            foreach (RelicAnalysis relic in freeSpins.Relics)
            {
                string ifWilds = relic.ExpectedPayIfWildsCounted == null ? "no wild" : Number(relic.ExpectedPayIfWildsCounted.Value.ToDouble());
                text.AppendLine($"| {machine.Symbols[relic.Symbol].Id} | {Percent(relic.SelectionProbability.Value)} | {ReelList(relic.ReelProbabilities)} | {Percent(relic.PayProbability.Value)} | {Number(relic.ExpectedPay.Value.ToDouble())} | {ifWilds} | {CountList(relic.ReelsShowing)} |");
            }

            text.AppendLine();
            text.AppendLine("Interaction with paylines: the relic pays on top of the normal line wins of the same grid, so a relic run that is also a line run pays twice; its expected value adds by linearity. Interaction with wilds: a wild never counts as the relic, though it still substitutes in the normal line wins; the 'if wilds counted' column shows what that rule is worth.");
            text.AppendLine();
        }

        private static void WriteTreasury(StringBuilder text, FeatureGameAnalysis analysis)
        {
            TreasuryAnalysis treasury = analysis.Treasury;
            if (treasury == null)
            {
                return;
            }

            text.AppendLine("## Treasury (exact pick-by-pick walk)");
            text.AppendLine();
            WriteList(text, "Rules modelled", treasury.Rule, "###");
            text.AppendLine("| Measure | Value |");
            text.AppendLine("|---|---:|");
            text.AppendLine($"| Urns (credit / eye / shield / multiplier) | {treasury.Rules.CreditUrns} / {treasury.Rules.Eyes} / {treasury.Rules.Shields} / {treasury.Rules.Multipliers} |");
            text.AppendLine($"| Credit urn values (total bets: probability) | {OutcomeList(treasury.CreditValue)} |");
            text.AppendLine($"| Expected credit urn value | {Number(DistributionStatistics.Mean(treasury.CreditValue).Value.ToDouble())} |");
            text.AppendLine($"| Trigger on the stopped reels | {Percent(analysis.TreasuryTriggerBeforeWilds.Value)} (1 in {OneIn(analysis.TreasuryTriggerBeforeWilds.Value)}) |");
            text.AppendLine($"| Trigger after random wilds ({analysis.TreasuryTrigger.Kind}) | {Percent(analysis.TreasuryTrigger.Value)} |");
            text.AppendLine($"| Expected round pay | {Number(treasury.ExpectedPayout.Value.ToDouble())} ({Fraction(treasury.ExpectedPayout.Value)}) |");
            text.AppendLine($"| Round pay standard deviation | {Number(treasury.PayoutStandardDeviation.Value)} |");
            text.AppendLine($"| Maximum possible pay | {Fraction(treasury.MaximumPayout)} |");
            text.AppendLine($"| P(round ends on the first eye revealed) | {Percent(treasury.EndsOnFirstEye.Value)} |");
            text.AppendLine($"| P(round ends before every urn is open) | {Percent(treasury.EndsEarly.Value)} |");
            text.AppendLine($"| P(multiplier found) / P(shield found) | {Percent(treasury.MultiplierFound.Value)} / {Percent(treasury.ShieldFound.Value)} |");
            text.AppendLine($"| Expected credit urns opened | {Number(treasury.ExpectedCreditUrnsOpened.Value.ToDouble())} |");
            text.AppendLine($"| Urns opened (count: probability) | {OutcomeList(treasury.Picks)} |");
            text.AppendLine();
            text.AppendLine("| Round pay at least (total bets) | Probability |");
            text.AppendLine("|---:|---:|");
            foreach (int threshold in new[] { 5, 10, 20, 50, 100, 200 })
            {
                Rational probability = treasury.Payout.ProbabilityWhere(value => value >= threshold);
                text.AppendLine($"| {threshold} | {Percent(probability)} |");
            }

            text.AppendLine();
        }

        private static void WriteRandomWilds(StringBuilder text, RandomWildAnalysis wilds)
        {
            if (wilds == null)
            {
                return;
            }

            text.AppendLine($"## Random wilds ({CalculationMethodText.Label(wilds.Method)})");
            text.AppendLine();
            WriteList(text, "Rules modelled", wilds.Rule, "###");
            text.AppendLine("| Measure | Value |");
            text.AppendLine("|---|---:|");
            text.AppendLine($"| P(eligible: the spin pays nothing) | {Percent(wilds.Eligible.Value)} |");
            text.AppendLine($"| Trigger probability per paid spin | {Percent(wilds.TriggerProbability.Value)} (1 in {OneIn(wilds.TriggerProbability.Value)}) |");
            text.AppendLine($"| Wilds placed (count: probability) | {OutcomeList(wilds.WildsPlaced)} |");
            text.AppendLine($"| Expected wilds per reel when triggered | {ReelList(wilds.WildsPerReel, false)} |");
            text.AppendLine($"| P(triggered spin then pays) | {Percent(wilds.WinWhenTriggered.Value)} |");
            text.AppendLine($"| Expected added pay when triggered, line bets | {Number(wilds.ExtraPayWhenTriggered.Value.ToDouble())} |");
            text.AppendLine($"| RTP contribution (added line pays) | {Percent(wilds.Rtp.Value)}{IntervalText(wilds.RtpInterval)} |");
            text.AppendLine($"| P(per paid spin) wilds cancel a Treasury | {Scientific(wilds.TreasuryCancelled.Value.ToDouble())}{ProportionText(wilds.TreasuryCancelledInterval)} |");
            text.AppendLine($"| Net RTP change (added pays minus cancelled Treasury value) | {Percent(wilds.NetRtp.Value)}{IntervalText(wilds.NetRtpInterval)} |");
            text.AppendLine($"| Evaluations | {wilds.Evaluations.ToString("N0", CultureInfo.InvariantCulture)} |");
            text.AppendLine();
        }

        private static void WriteJackpots(StringBuilder text, JackpotAnalysis jackpots)
        {
            if (jackpots == null)
            {
                return;
            }

            text.AppendLine("## Progressive jackpots");
            text.AppendLine();
            WriteList(text, "Rules modelled", jackpots.Rule, "###");
            text.AppendLine("Kinds: a local progressive is one player's own pool (SlotKit keeps one per game session, so Royal Vault's are local); a shared progressive is one pool fed and won by many players; a fixed jackpot pays a set prize with no pool.");
            text.AppendLine();
            text.AppendLine("| Tier | Kind | Award condition | Seed | Contribution | P per spin (exact) | 1 in | Hits per paid spin (exact) |");
            text.AppendLine("|---|---|---|---:|---:|---:|---:|---:|");
            foreach (JackpotTierAnalysis tier in jackpots.Tiers)
            {
                text.AppendLine($"| {tier.Rules.Name} | {tier.Rules.Kind} | {tier.Rules.SymbolCount}+ symbols, highest tier only | {tier.Rules.Seed} | {Percent(tier.Rules.Contribution)} | {Scientific(tier.HitProbability.Value.ToDouble())} | {OneIn(tier.HitProbability.Value)} | {Scientific(tier.HitsPerPaidSpin.Value.ToDouble())} |");
            }

            text.AppendLine();
            foreach (JackpotTierAnalysis tier in jackpots.Tiers)
            {
                WriteTierBets(text, tier);
            }

            text.AppendLine("Pool growth is the rounded contribution per paid spin. Liability is the expected pool above its seed at a random moment of steady play at that bet; the seed itself is funded by the operator at every reset.");
            text.AppendLine();
        }

        private static void WriteTierBets(StringBuilder text, JackpotTierAnalysis tier)
        {
            text.AppendLine($"### {tier.Rules.Name}");
            text.AppendLine();
            if (tier.NotAnalysed != null)
            {
                text.AppendLine(tier.NotAnalysed);
                text.AppendLine();
                return;
            }

            text.AppendLine("| Line bet | Growth per paid spin (credits) | RTP (long run) | Average award (credits) | Outstanding liability (credits) |");
            text.AppendLine("|---:|---:|---:|---:|---:|");
            foreach (JackpotBetAnalysis bet in tier.ByLineBet)
            {
                string award = bet.AverageAward == null ? "never won" : Number(bet.AverageAward.Value.ToDouble());
                string liability = bet.LiabilityLower == null ? "unbounded" : $"{Number(bet.LiabilityLower.Value.ToDouble())} to {Number(bet.LiabilityUpper.Value.ToDouble())}";
                text.AppendLine($"| {bet.LineBet} | {Number(bet.GrowthPerPaidSpin.ToDouble())} | {Range(bet.RtpLower.Value, bet.RtpUpper.Value)} | {award} | {liability} |");
            }

            text.AppendLine();
        }

        private static void WriteSimulation(StringBuilder text, FeatureGameAnalysis analysis, FeatureSimulation simulation)
        {
            if (simulation == null)
            {
                return;
            }

            text.AppendLine("## Seeded whole-game run of the state model (Monte Carlo)");
            text.AppendLine();
            text.AppendLine(simulation.Sample + ".");
            text.AppendLine();
            text.AppendLine("| Measure | Simulated | Analysis |");
            text.AppendLine("|---|---:|---:|");
            ConfidenceInterval interval = simulation.RtpWithoutJackpotsInterval;
            text.AppendLine($"| RTP without jackpots | {Percent(simulation.RtpWithoutJackpots.Value)} (95%: {Percent(interval.Lower)} to {Percent(interval.Upper)}) | {Percent(analysis.TotalWithoutJackpots.Value)} |");
            text.AppendLine($"| Base game share | {Percent(simulation.Share(simulation.BasePay))} | {Percent(analysis.BaseGame.Total.Value)} |");
            if (analysis.RandomWilds != null)
            {
                text.AppendLine($"| Random wild share | {Percent(simulation.Share(simulation.RandomWildPay))} | {Percent(analysis.RandomWilds.Rtp.Value)} |");
                text.AppendLine($"| Random wild triggers per paid spin | {Percent(Rate(simulation.RandomWildTriggers, simulation.PaidSpins))} | {Percent(analysis.RandomWilds.TriggerProbability.Value)} |");
            }

            if (analysis.Treasury != null)
            {
                text.AppendLine($"| Treasury share | {Percent(simulation.Share(simulation.TreasuryPay))} | {Percent(analysis.TreasuryTrigger.Value * analysis.Treasury.ExpectedPayout.Value)} |");
                text.AppendLine($"| Treasury rounds per paid spin | {Percent(Rate(simulation.TreasuryRounds, simulation.PaidSpins))} | {Percent(analysis.TreasuryTrigger.Value)} |");
                text.AppendLine($"| Treasuries cancelled by wilds | {simulation.TreasuriesCancelled} | {Number(analysis.RandomWilds == null ? 0 : analysis.RandomWilds.TreasuryCancelled.Value.ToDouble() * simulation.PaidSpins)} expected |");
            }

            WriteFreeSpinRows(text, analysis, simulation);
            WriteJackpotRows(text, analysis, simulation);
            text.AppendLine();
            text.AppendLine("Jackpot pay in a finite run is not compared with the long-run RTP: the pools start at their seeds and the large tiers are too rare for a run this size. Their hit counts are compared instead.");
            text.AppendLine();
            WriteWholeGame(text, simulation);
        }

        // Simulated whole-game spread per paid spin; there is no exact counterpart to compare with
        private static void WriteWholeGame(StringBuilder text, FeatureSimulation simulation)
        {
            text.AppendLine("### Whole-game statistics per paid spin (Simulated)");
            text.AppendLine();
            text.AppendLine("Each paid spin's return includes its random wilds, its Treasury round and its whole free spin round. These figures are sampled, not exact; whole-game variance is not calculated analytically.");
            text.AppendLine();
            FullGameStatistics without = simulation.WithoutJackpots;
            FullGameStatistics with = simulation.WithJackpots;
            text.AppendLine(with == null ? "| Measure | Excluding jackpots |" : "| Measure | Excluding jackpots | Including jackpots |");
            text.AppendLine(with == null ? "|---|---:|" : "|---|---:|---:|");
            WholeGameRow(text, "RTP", Percent(without.Rtp.Value), with == null ? null : Percent(with.Rtp.Value));
            WholeGameRow(text, "95% interval", $"{Percent(without.RtpInterval.Lower)} to {Percent(without.RtpInterval.Upper)}", with == null ? null : $"{Percent(with.RtpInterval.Lower)} to {Percent(with.RtpInterval.Upper)}");
            WholeGameRow(text, "Average payout (credits)", Number(without.AveragePayout.Value.ToDouble()), with == null ? null : Number(with.AveragePayout.Value.ToDouble()));
            WholeGameRow(text, "Hit frequency", Percent(without.HitFrequency.Value), with == null ? null : Percent(with.HitFrequency.Value));
            WholeGameRow(text, "Average win (total bets)", Number(without.AverageWin), with == null ? null : Number(with.AverageWin));
            WholeGameRow(text, "Sample variance (total bets^2)", Number(without.Variance.Value.ToDouble()), with == null ? null : Number(with.Variance.Value.ToDouble()));
            WholeGameRow(text, "Standard deviation (total bets)", Number(without.StandardDeviation.Value), with == null ? null : Number(with.StandardDeviation.Value));
            WholeGameRow(text, "Maximum observed payout (total bets)", Number(without.MaximumPayout), with == null ? null : Number(with.MaximumPayout));
            text.AppendLine();
            if (simulation.JackpotsNotSimulated != null)
            {
                text.AppendLine(simulation.JackpotsNotSimulated);
                text.AppendLine();
            }
        }

        private static void WholeGameRow(StringBuilder text, string label, string without, string with)
        {
            if (with == null)
            {
                text.AppendLine($"| {label} | {without} |");
                return;
            }

            text.AppendLine($"| {label} | {without} | {with} |");
        }

        private static void WriteFreeSpinRows(StringBuilder text, FeatureGameAnalysis analysis, FeatureSimulation simulation)
        {
            if (analysis.FreeSpins == null)
            {
                return;
            }

            FreeSpinAnalysis freeSpins = analysis.FreeSpins;
            text.AppendLine($"| Free spin share | {Percent(simulation.Share(simulation.FreeSpinPay))} | {Percent(freeSpins.Rtp.Value)} |");
            text.AppendLine($"| Free spin rounds per paid spin | {Percent(Rate(simulation.FreeSpinRounds, simulation.PaidSpins))} | {Percent(freeSpins.TriggerProbability.Value)} |");
            text.AppendLine($"| Average spins per round | {Number(Rate(simulation.FreeSpinsPlayed, simulation.FreeSpinRounds))} | {Number(freeSpins.ExpectedSpinsPerRound.Value.ToDouble())} |");
            text.AppendLine($"| Rounds that retrigger | {Percent(Rate(simulation.RetriggeredRounds, simulation.FreeSpinRounds))} | {Percent(freeSpins.RetriggerProbability.Value)} |");
        }

        private static void WriteJackpotRows(StringBuilder text, FeatureGameAnalysis analysis, FeatureSimulation simulation)
        {
            if (analysis.Jackpots == null)
            {
                return;
            }

            for (int tier = 0; tier < analysis.Jackpots.Tiers.Count; tier++)
            {
                JackpotTierAnalysis jackpot = analysis.Jackpots.Tiers[tier];
                double expected = jackpot.HitsPerPaidSpin.Value.ToDouble() * simulation.PaidSpins;
                text.AppendLine($"| {jackpot.Rules.Name} hits | {simulation.JackpotHits[tier]} | {Number(expected)} expected |");
            }
        }

        private static void WriteList(StringBuilder text, string title, IReadOnlyList<string> items, string heading = "##")
        {
            text.AppendLine($"{heading} {title}");
            text.AppendLine();
            foreach (string item in items)
            {
                text.AppendLine($"- {item}");
            }

            text.AppendLine();
        }

        private static string IntervalText(ConfidenceInterval interval)
        {
            if (interval == null)
            {
                return string.Empty;
            }

            return $" (95%: {Percent(interval.Lower)} to {Percent(interval.Upper)})";
        }

        private static string ProportionText(ConfidenceInterval interval)
        {
            if (interval == null)
            {
                return string.Empty;
            }

            return $" (95%: {Scientific(interval.Lower)} to {Scientific(interval.Upper)})";
        }

        private static string ReelList(IReadOnlyList<MathResult<Rational>> reels, bool asPercent = true)
        {
            var parts = new List<string>();
            foreach (MathResult<Rational> reel in reels)
            {
                parts.Add(asPercent ? Percent(reel.Value) : Number(reel.Value.ToDouble()));
            }

            return string.Join(", ", parts);
        }

        private static string CountList(DiscreteDistribution distribution)
        {
            var parts = new List<string>();
            foreach (Outcome outcome in distribution.Outcomes)
            {
                parts.Add(Percent(outcome.Probability));
            }

            return string.Join(", ", parts);
        }

        private static string OutcomeList(DiscreteDistribution distribution)
        {
            var parts = new List<string>();
            foreach (Outcome outcome in distribution.Outcomes)
            {
                parts.Add($"{outcome.Value}: {Percent(outcome.Probability)}");
            }

            return string.Join(", ", parts);
        }

        private static string Range(Rational lower, Rational upper)
        {
            if (Percent(lower) == Percent(upper))
            {
                return Percent(lower);
            }

            return $"{Percent(lower)} to {Percent(upper)}";
        }

        private static double Rate(long count, long total)
        {
            return total == 0 ? 0 : (double)count / total;
        }

        private static string Fraction(Rational value)
        {
            string text = value.ToString();
            if (text.Length <= LongestFraction)
            {
                return text;
            }

            return $"exact ({value.Denominator.ToString().Length}-digit denominator)";
        }

        private static string Number(double value)
        {
            return value.ToString("#,0.######", CultureInfo.InvariantCulture);
        }

        private static string Scientific(double value)
        {
            return value.ToString("0.####E+0", CultureInfo.InvariantCulture);
        }

        private static string Percent(Rational value)
        {
            return Percent(value.ToDouble());
        }

        private static string Percent(double value)
        {
            return (value * 100.0).ToString("0.####", CultureInfo.InvariantCulture) + "%";
        }

        private static string OneIn(Rational probability)
        {
            if (probability.IsZero)
            {
                return "never";
            }

            return (1.0 / probability.ToDouble()).ToString("#,0.#", CultureInfo.InvariantCulture);
        }
    }
}
