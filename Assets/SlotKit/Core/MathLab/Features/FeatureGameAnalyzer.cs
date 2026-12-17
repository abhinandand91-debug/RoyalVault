using System.Collections.Generic;
using System.Globalization;
using System.Numerics;

namespace SlotMathLab
{
    // How hard the analysis may work before it samples instead of enumerating
    public sealed class FeatureAnalysisSettings
    {
        public readonly long EvaluationLimit;
        public readonly long Samples;
        public readonly ulong Seed;

        public FeatureAnalysisSettings(long evaluationLimit, long samples, ulong seed)
        {
            if (evaluationLimit < 0 || samples < 2)
            {
                throw new MathInputException("The evaluation limit cannot be negative and sampling needs at least two samples.");
            }

            EvaluationLimit = evaluationLimit;
            Samples = samples;
            Seed = seed;
        }
    }

    // The whole game per paid spin: every credit is attributed to exactly one contribution, so they add up to the RTP
    public sealed class FeatureGameAnalysis
    {
        public readonly string MachineName;
        public readonly IReadOnlyList<string> StateModel;
        public readonly BaseGameRtpResult BaseGame;
        public readonly RandomWildAnalysis RandomWilds;
        public readonly TreasuryAnalysis Treasury;
        public readonly MathResult<Rational> TreasuryTriggerBeforeWilds;
        public readonly MathResult<Rational> TreasuryTrigger;
        public readonly FreeSpinAnalysis FreeSpins;
        public readonly JackpotAnalysis Jackpots;
        public readonly bool FairGamble;
        public readonly IReadOnlyList<int> LineBets;
        // Every contribution except jackpots, which depend on the bet
        public readonly IReadOnlyList<RtpContribution> Contributions;
        public readonly MathResult<Rational> TotalWithoutJackpots;
        // Null when TotalWithoutJackpots is exact
        public readonly ConfidenceInterval TotalWithoutJackpotsInterval;
        public readonly IReadOnlyList<string> NotExact;

        public FeatureGameAnalysis(string machineName, IReadOnlyList<string> stateModel, BaseGameRtpResult baseGame, RandomWildAnalysis randomWilds, TreasuryAnalysis treasury, MathResult<Rational> treasuryTriggerBeforeWilds, MathResult<Rational> treasuryTrigger, FreeSpinAnalysis freeSpins, JackpotAnalysis jackpots, bool fairGamble, IReadOnlyList<int> lineBets, IReadOnlyList<RtpContribution> contributions, MathResult<Rational> totalWithoutJackpots, ConfidenceInterval totalWithoutJackpotsInterval, IReadOnlyList<string> notExact)
        {
            MachineName = machineName;
            StateModel = ReadOnly.Copy(stateModel);
            BaseGame = baseGame;
            RandomWilds = randomWilds;
            Treasury = treasury;
            TreasuryTriggerBeforeWilds = treasuryTriggerBeforeWilds;
            TreasuryTrigger = treasuryTrigger;
            FreeSpins = freeSpins;
            Jackpots = jackpots;
            FairGamble = fairGamble;
            LineBets = ReadOnly.Copy(lineBets);
            Contributions = ReadOnly.Copy(contributions);
            TotalWithoutJackpots = totalWithoutJackpots;
            TotalWithoutJackpotsInterval = totalWithoutJackpotsInterval;
            NotExact = ReadOnly.Copy(notExact);
        }
    }

    // Builds the feature state model of one paid spin and its expected value, feature by feature:
    // paid spin -> base grid -> random wilds (eligible losing spin only) -> Treasury (final grid) -> free spin round
    // (relic, retriggers) -> back to idle, with jackpots judged on every spin and fed by every paid spin.
    public static class FeatureGameAnalyzer
    {
        private const string ExactPrecision = "Exact fraction; no rounding.";

        public static FeatureGameAnalysis Analyze(MachineModel machine, FeatureRules features, FeatureAnalysisSettings settings)
        {
            BaseGameRtpResult baseGame = BaseGameRtp.Analyze(machine);
            TreasuryAnalysis treasury = features.Treasury != null ? TreasuryAnalyzer.Analyze(features.Treasury, machine.Symbols[features.Treasury.KeySymbol].Id) : null;
            Rational treasuryPay = treasury != null ? treasury.ExpectedPayout.Value : Rational.Zero;
            RandomWildAnalysis wilds = RandomWildAnalyzer.Analyze(machine, features, treasuryPay, settings.EvaluationLimit, settings.Samples, settings.Seed);
            FreeSpinAnalysis freeSpins = FreeSpinAnalyzer.Analyze(machine, features, baseGame);
            JackpotAnalysis jackpots = JackpotAnalyzer.Analyze(machine, features, freeSpins);
            MathResult<Rational> before = treasury != null ? TreasuryBeforeWilds(machine, features.Treasury) : null;
            MathResult<Rational> after = TreasuryAfterWilds(before, wilds);
            List<RtpContribution> contributions = Contributions(baseGame, wilds, treasury, before, freeSpins, features.FairGamble);
            MathResult<Rational> total = Total(machine, contributions);
            return new FeatureGameAnalysis(
                machine.Name,
                StateModel(features),
                baseGame,
                wilds,
                treasury,
                before,
                after,
                freeSpins,
                jackpots,
                features.FairGamble,
                features.LineBets,
                contributions,
                total,
                TotalInterval(contributions, wilds),
                NotExact(machine, wilds, jackpots));
        }

        // Reels are independent, so P(every key reel shows a key) is the product of each reel's chance
        private static MathResult<Rational> TreasuryBeforeWilds(MachineModel machine, TreasuryRules rules)
        {
            var distinct = new HashSet<int>(rules.KeyReels);
            if (distinct.Count != rules.KeyReels.Count)
            {
                throw new MathInputException("Treasury key reels must be distinct.");
            }

            SymbolSet key = SymbolSet.Single(machine, rules.KeySymbol);
            var reels = new List<MathResult<Rational>>();
            foreach (int reel in rules.KeyReels)
            {
                reels.Add(MultiReelAnalyzer.Anywhere(machine, key, reel));
            }

            return ProbabilityMath.AllOf("every key reel shows the key on the stopped reels", reels.ToArray());
        }

        private static MathResult<Rational> TreasuryAfterWilds(MathResult<Rational> before, RandomWildAnalysis wilds)
        {
            if (before == null || wilds == null)
            {
                return before;
            }

            Provenance provenance = Provenance.Combine("P(Treasury) = P(keys on the stopped reels) - P(random wilds then burn every key on a key reel)", "Treasury and random wild rules", ExactPrecision, ResultKind.Exact, new[] { before.Provenance, wilds.TreasuryCancelled.Provenance });
            return new MathResult<Rational>(before.Value - wilds.TreasuryCancelled.Value, provenance);
        }

        private static List<RtpContribution> Contributions(BaseGameRtpResult baseGame, RandomWildAnalysis wilds, TreasuryAnalysis treasury, MathResult<Rational> before, FreeSpinAnalysis freeSpins, bool fairGamble)
        {
            var contributions = new List<RtpContribution>(baseGame.Contributions);
            if (wilds != null)
            {
                contributions.Add(new RtpContribution("Random wilds: added line pays", wilds.Method, wilds.Rtp));
            }

            if (treasury != null)
            {
                contributions.Add(new RtpContribution("Treasury: keys on the stopped reels x E[round]", CalculationMethod.ExactAnalytical, ExpectedValues.FeatureReward(before, treasury.ExpectedPayout, "Treasury")));
            }

            if (treasury != null && wilds != null)
            {
                Rational lost = -(wilds.TreasuryCancelled.Value * treasury.ExpectedPayout.Value);
                Provenance provenance = Provenance.Combine("-P(random wilds cancel a Treasury) x E[round]", "Treasury and random wild rules", ExactPrecision, ResultKind.Exact, new[] { wilds.TreasuryCancelled.Provenance, treasury.ExpectedPayout.Provenance });
                contributions.Add(new RtpContribution("Treasury rounds cancelled by random wilds", wilds.Method, new MathResult<Rational>(lost, provenance)));
            }

            if (freeSpins != null)
            {
                contributions.Add(new RtpContribution("Free spins: line, scatter and relic pays", CalculationMethod.ExactAnalytical, freeSpins.Rtp));
            }

            if (fairGamble)
            {
                var provenance = new Provenance("E[gamble change] = stake x (multiplier x P(right call) - 1) = 0 for every call: x2 at 1/2, x4 at 1/4", "gamble rules", "each optional call on a uniformly drawn card", ExactPrecision, ResultKind.Exact, new[] { "Each call is an independent fair bet, so no stopping strategy changes the expected return." });
                contributions.Add(new RtpContribution("Gamble (optional, fair)", CalculationMethod.ExactAnalytical, new MathResult<Rational>(Rational.Zero, provenance)));
            }

            return contributions;
        }

        private static MathResult<Rational> Total(MachineModel machine, List<RtpContribution> contributions)
        {
            var parts = new MathResult<Rational>[contributions.Count];
            for (int part = 0; part < parts.Length; part++)
            {
                parts[part] = contributions[part].Rtp;
            }

            return ExpectedValues.Sum($"RTP of {machine.Name} without jackpots", parts);
        }

        // Only the random wild parts are sampled; the rest are exact and shift the interval
        private static ConfidenceInterval TotalInterval(List<RtpContribution> contributions, RandomWildAnalysis wilds)
        {
            if (wilds == null || wilds.NetRtpInterval == null)
            {
                return null;
            }

            Rational exact = Rational.Zero;
            foreach (RtpContribution contribution in contributions)
            {
                if (contribution.Method != CalculationMethod.MonteCarloEstimate)
                {
                    exact += contribution.Rtp.Value;
                }
            }

            return wilds.NetRtpInterval.Shifted(exact.ToDouble(), "plus the exact contributions");
        }

        private static List<string> StateModel(FeatureRules features)
        {
            var states = new List<string>
            {
                "Paid spin: the total bet is taken and every progressive pool grows by its share.",
                "Base grid: each reel stops uniformly and independently; lines, scatter and jackpot symbols are judged.",
            };
            if (features.RandomWilds != null)
            {
                states.Add("Random wilds: only if the base grid pays nothing and awards no free spins; the lines are judged again on the changed grid.");
            }

            if (features.Treasury != null)
            {
                states.Add("Treasury: judged on the final base grid (after random wilds); its round is paid on its own.");
            }

            states.Add("Jackpot: the highest tier reached is paid and its pool reset, on base and free spins alike.");
            states.Add("Free spin round: if the base grid awards free spins, a relic is drawn (if the machine has one) and spins play until none are left; scatters during the round add spins.");
            if (features.FairGamble)
            {
                states.Add("Gamble: an optional fair double-or-nothing on a base-game win.");
            }

            states.Add("No state carries over between paid spins except the jackpot pools, so paid spins are independent apart from the pools.");
            return states;
        }

        private static List<string> NotExact(MachineModel machine, RandomWildAnalysis wilds, JackpotAnalysis jackpots)
        {
            var notes = new List<string>();
            if (wilds != null && wilds.Method == CalculationMethod.MonteCarloEstimate)
            {
                BigInteger grids = StopEnumerator.CombinationCount(machine, FullOutcomeEnumerator.AllReels(machine));
                notes.Add($"Random wilds (added pays and cancelled Treasury rounds): they change the whole grid after the stop, so lines cannot be split by reel or by line. Exact needs every one of the {grids.ToString("N0", CultureInfo.InvariantCulture)} stop combinations times every wild placement, beyond the evaluation limit, so they are sampled with a stated interval.");
            }

            if (jackpots != null)
            {
                notes.Add("Progressive jackpot RTP: rate + hits x seed / bet is a long-run average at a constant bet, and the game drops a part credit at each win, so it is given as a range. A player who changes bet shares one pool across bets, which no single figure covers.");
                notes.Add("Outstanding pool liability: depends on P(at least one hit in a paid spin and its free spins), which is only bounded (between the one-spin odds and the expected hits), so it is given as a range.");
                foreach (JackpotTierAnalysis tier in jackpots.Tiers)
                {
                    if (tier.NotAnalysed != null)
                    {
                        notes.Add($"{tier.Rules.Name}: {tier.NotAnalysed}");
                    }
                }
            }

            notes.Add("The whole game's payout variance is not derived here: free spin rounds have a random length and correlated spins, which needs a separate compound-distribution model.");
            return notes;
        }
    }
}
