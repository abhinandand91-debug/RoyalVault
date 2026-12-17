using System.Collections.Generic;

namespace SlotMathLab
{
    // The chance of one scatter award being the one paid (the highest reached)
    public sealed class ScatterAwardOdds
    {
        public readonly ScatterAwardModel Award;
        public readonly MathResult<Rational> Probability;

        public ScatterAwardOdds(ScatterAwardModel award, MathResult<Rational> probability)
        {
            Award = award;
            Probability = probability;
        }
    }

    public sealed class ScatterAnalysis
    {
        public readonly int Symbol;
        // Scatters in the whole window: each reel's count over its stops, convolved across reels
        public readonly DiscreteDistribution Count;
        public readonly IReadOnlyList<ScatterAwardOdds> Awards;
        // In total bets per spin
        public readonly MathResult<Rational> ExpectedPay;
        public readonly MathResult<Rational> TriggerProbability;
        // Free spins awarded per base-game spin; their value is not counted here
        public readonly MathResult<Rational> ExpectedFreeSpins;

        public ScatterAnalysis(int symbol, DiscreteDistribution count, IReadOnlyList<ScatterAwardOdds> awards, MathResult<Rational> expectedPay, MathResult<Rational> triggerProbability, MathResult<Rational> expectedFreeSpins)
        {
            Symbol = symbol;
            Count = count;
            Awards = ReadOnly.Copy(awards);
            ExpectedPay = expectedPay;
            TriggerProbability = triggerProbability;
            ExpectedFreeSpins = expectedFreeSpins;
        }

        // P(exactly this many scatters in the window)
        public Rational ProbabilityOfExactly(int scatters)
        {
            return Count.ProbabilityOf(scatters);
        }
    }

    // Exact scatter odds over the visible window: the count per reel is counted over the reel's stops (its rows are
    // adjacent, not independent), the reels are convolved, and the highest award reached is the one paid
    public static class ScatterAnalyzer
    {
        private const string ExactPrecision = "Exact fraction; no rounding.";

        // Null when the machine has no scatter or no awards
        public static ScatterAnalysis Analyze(MachineModel machine)
        {
            if (machine.Pays == null)
            {
                throw new MathInputException($"{machine.Name} has no pay rules; scatter mathematics cannot assume them.");
            }

            if (machine.Pays.ScatterSymbol < 0 || machine.Pays.ScatterAwards.Count == 0)
            {
                return null;
            }

            int symbol = machine.Pays.ScatterSymbol;
            DiscreteDistribution count = MultiReelAnalyzer.CountAnywhere(machine, SymbolSet.Single(machine, symbol));
            var paid = new Dictionary<ScatterAwardModel, Rational>();
            foreach (Outcome outcome in count.Outcomes)
            {
                ScatterAwardModel award = machine.Pays.AwardFor(WholeCount(outcome.Value));
                if (award == null)
                {
                    continue;
                }

                paid.TryGetValue(award, out Rational seen);
                paid[award] = seen + outcome.Probability;
            }

            return Summarise(machine, symbol, count, paid);
        }

        private static ScatterAnalysis Summarise(MachineModel machine, int symbol, DiscreteDistribution count, Dictionary<ScatterAwardModel, Rational> paid)
        {
            string name = $"{machine.Symbols[symbol].Id} on {machine.Name}";
            var sources = new[] { count.Origin };
            var awards = new List<ScatterAwardOdds>();
            Rational expectedPay = Rational.Zero;
            Rational trigger = Rational.Zero;
            Rational freeSpins = Rational.Zero;
            foreach (ScatterAwardModel award in machine.Pays.ScatterAwards)
            {
                paid.TryGetValue(award, out Rational probability);
                string inputs = $"{name}: {award.Count}+ scatters and no higher award, pays {award.TotalBetMultiplier} total bets and {award.FreeSpins} free spins";
                awards.Add(new ScatterAwardOdds(award, Derived(probability, "P(award paid) = sum of P(k scatters) over the counts k for which it is the highest award reached", inputs, sources)));
                expectedPay += probability * award.TotalBetMultiplier;
                trigger += probability;
                freeSpins += probability * award.FreeSpins;
            }

            return new ScatterAnalysis(
                symbol,
                count,
                awards,
                Derived(expectedPay, "E[scatter pay] = sum over awards of multiplier x P(award paid), in total bets", name, sources),
                Derived(trigger, "P(any award) = sum of P(award paid); awards exclude each other", name, sources),
                Derived(freeSpins, "E[free spins awarded] = sum over awards of spins x P(award paid)", name, sources));
        }

        // A scatter count is a whole number by construction; anything else is a defect, not something to round
        private static long WholeCount(Rational value)
        {
            if (value.Denominator != 1 || value.Sign < 0)
            {
                throw new MathInputException($"A scatter count must be a whole number of zero or more, not {value}.");
            }

            return checked((long)value.Numerator);
        }

        private static MathResult<Rational> Derived(Rational value, string formula, string inputs, IEnumerable<Provenance> sources)
        {
            Provenance provenance = Provenance.Combine(formula, inputs, ExactPrecision, ResultKind.Exact, sources);
            return new MathResult<Rational>(value, provenance);
        }
    }
}
