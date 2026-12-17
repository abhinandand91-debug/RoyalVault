using System.Collections.Generic;

namespace SlotMathLab
{
    // Free spins as the game plays them: wins times Multiplier, retriggered by scatter awards. With a relic, one symbol
    // drawn uniformly from RelicPool when the round starts pays RelicPays[i][k] line bets on every payline when it shows
    // anywhere on k reels (wilds do not count), on top of the normal line and scatter wins
    public sealed class FreeSpinRules
    {
        public readonly int Multiplier;
        public readonly bool ExpandingRelic;
        // Symbol indices the relic is drawn from, equally likely
        public readonly IReadOnlyList<int> RelicPool;
        // For each pool symbol, its pay in line bets by the number of reels showing it
        public readonly IReadOnlyList<IReadOnlyList<int>> RelicPays;

        public FreeSpinRules(int multiplier, bool expandingRelic, IReadOnlyList<int> relicPool, IReadOnlyList<IReadOnlyList<int>> relicPays)
        {
            MathInputException.ThrowIfAny(Check(multiplier, expandingRelic, relicPool, relicPays));
            Multiplier = multiplier;
            ExpandingRelic = expandingRelic;
            RelicPool = ReadOnly.Copy(relicPool);
            var pays = new List<IReadOnlyList<int>>();
            if (relicPays != null)
            {
                foreach (IReadOnlyList<int> symbolPays in relicPays)
                {
                    pays.Add(ReadOnly.Copy(symbolPays));
                }
            }

            RelicPays = ReadOnly.Copy(pays);
        }

        // The pay in line bets of pool symbol poolIndex on k reels; 0 beyond the table
        public int RelicPay(int poolIndex, int reels)
        {
            IReadOnlyList<int> pays = RelicPays[poolIndex];
            if (reels < 0 || reels >= pays.Count)
            {
                return 0;
            }

            return pays[reels];
        }

        private static List<string> Check(int multiplier, bool expandingRelic, IReadOnlyList<int> relicPool, IReadOnlyList<IReadOnlyList<int>> relicPays)
        {
            var problems = new List<string>();
            if (multiplier < 1)
            {
                problems.Add($"The free spin multiplier must be at least 1, not {multiplier}.");
            }

            if (!expandingRelic)
            {
                return problems;
            }

            if (relicPool == null || relicPool.Count == 0 || relicPays == null || relicPays.Count != relicPool.Count)
            {
                problems.Add("An expanding relic needs at least one pool symbol and one pay table per pool symbol.");
                return problems;
            }

            foreach (IReadOnlyList<int> pays in relicPays)
            {
                if (pays == null)
                {
                    problems.Add("A relic pay table is missing.");
                    continue;
                }

                foreach (int pay in pays)
                {
                    if (pay < 0)
                    {
                        problems.Add($"A relic pay cannot be negative ({pay}).");
                    }
                }
            }

            return problems;
        }
    }

    // On a base-game spin that wins nothing and awards no free spins, with chance ChancePerMille / 1000, a count drawn
    // uniformly from MinWilds..MaxWilds of the regular cells (chosen uniformly without replacement) turn wild
    public sealed class RandomWildRules
    {
        public readonly int ChancePerMille;
        public readonly int MinWilds;
        public readonly int MaxWilds;

        public RandomWildRules(int chancePerMille, int minWilds, int maxWilds)
        {
            bool valid = chancePerMille >= 0 && chancePerMille <= 1000 && minWilds >= 0 && maxWilds >= minWilds;
            if (!valid)
            {
                throw new MathInputException($"Random wilds need a chance of 0 to 1000 per mille and 0 <= min <= max wilds, not {chancePerMille}, {minWilds}, {maxWilds}.");
            }

            ChancePerMille = chancePerMille;
            MinWilds = minWilds;
            MaxWilds = maxWilds;
        }
    }

    // The Treasury pick round, opened on a base-game spin showing the key symbol on every key reel
    public sealed class TreasuryRules
    {
        public readonly int KeySymbol;
        public readonly IReadOnlyList<int> KeyReels;
        public readonly int Urns;
        public readonly int Eyes;
        public readonly int Shields;
        public readonly int Multipliers;
        // Each remaining urn holds CreditValues[i] total bets with weight CreditWeights[i]
        public readonly IReadOnlyList<int> CreditValues;
        public readonly IReadOnlyList<int> CreditWeights;

        public TreasuryRules(int keySymbol, IReadOnlyList<int> keyReels, int urns, int eyes, int shields, int multipliers, IReadOnlyList<int> creditValues, IReadOnlyList<int> creditWeights)
        {
            MathInputException.ThrowIfAny(Check(keyReels, urns, eyes, shields, multipliers, creditValues, creditWeights));
            KeySymbol = keySymbol;
            KeyReels = ReadOnly.Copy(keyReels);
            Urns = urns;
            Eyes = eyes;
            Shields = shields;
            Multipliers = multipliers;
            CreditValues = ReadOnly.Copy(creditValues);
            CreditWeights = ReadOnly.Copy(creditWeights);
        }

        public int CreditUrns
        {
            get
            {
                return Urns - Eyes - Shields - Multipliers;
            }
        }

        private static List<string> Check(IReadOnlyList<int> keyReels, int urns, int eyes, int shields, int multipliers, IReadOnlyList<int> values, IReadOnlyList<int> weights)
        {
            var problems = new List<string>();
            if (keyReels == null || keyReels.Count == 0)
            {
                problems.Add("The Treasury needs at least one key reel.");
            }

            if (eyes < 0 || shields < 0 || multipliers < 0 || urns - eyes - shields - multipliers < 1)
            {
                problems.Add($"{urns} urns cannot hold {eyes} eyes, {shields} shields, {multipliers} multipliers and at least one credit urn.");
            }

            if (values == null || weights == null || values.Count == 0 || values.Count != weights.Count)
            {
                problems.Add("Treasury credit values need one weight each.");
                return problems;
            }

            int total = 0;
            for (int index = 0; index < values.Count; index++)
            {
                if (values[index] < 0 || weights[index] < 0)
                {
                    problems.Add($"Treasury credit value {values[index]} with weight {weights[index]} cannot be negative.");
                }

                total += weights[index];
            }

            if (total <= 0)
            {
                problems.Add("Treasury credit weights must add up to more than zero.");
            }

            return problems;
        }
    }

    // Local: one player's own pool. Shared: one pool fed by many players. Fixed: a set amount with no pool
    public enum JackpotKind
    {
        Local,
        Shared,
        Fixed,
    }

    // A jackpot tier won by SymbolCount or more jackpot symbols anywhere (the highest tier reached pays)
    public sealed class JackpotTierRules
    {
        public readonly string Name;
        public readonly int SymbolCount;
        // Credits the pool starts and resets at (the fixed prize for a fixed jackpot)
        public readonly long Seed;
        // Fraction of every paid bet added to the pool, as an exact fraction (0.5% = 1/200)
        public readonly Rational Contribution;
        public readonly JackpotKind Kind;

        public JackpotTierRules(string name, int symbolCount, long seed, Rational contribution, JackpotKind kind)
        {
            bool valid = symbolCount >= 1 && seed >= 0 && contribution.Sign >= 0 && contribution < Rational.One;
            if (!valid || string.IsNullOrWhiteSpace(name))
            {
                throw new MathInputException($"Jackpot tier {name} needs a name, at least one symbol, a seed of zero or more and a contribution from 0 up to 1.");
            }

            if (kind == JackpotKind.Fixed && contribution.Sign > 0)
            {
                throw new MathInputException($"Fixed jackpot {name} cannot take a contribution.");
            }

            Name = name;
            SymbolCount = symbolCount;
            Seed = seed;
            Contribution = contribution;
            Kind = kind;
        }
    }

    // Describes a machine's feature rules to the analysis
    public interface IFeatureRulesSource
    {
        FeatureRules DescribeFeatures();
    }

    // Every feature rule a machine has; null parts are features the machine does not have
    public sealed class FeatureRules
    {
        public readonly FreeSpinRules FreeSpins;
        public readonly RandomWildRules RandomWilds;
        public readonly TreasuryRules Treasury;
        // Smallest first; the jackpot symbol index is JackpotSymbol
        public readonly IReadOnlyList<JackpotTierRules> Jackpots;
        public readonly int JackpotSymbol;
        // A fair gamble on base-game wins (expected value unchanged); recorded, not analysed further
        public readonly bool FairGamble;
        // The total bet is line bet x paylines; these are the line bets a player can choose
        public readonly IReadOnlyList<int> LineBets;
        // Pools are kept in 1/PoolUnitsPerCredit of a credit; a win pays whole credits and the remainder is lost on reset
        public readonly int PoolUnitsPerCredit;

        public FeatureRules(FreeSpinRules freeSpins, RandomWildRules randomWilds, TreasuryRules treasury, IReadOnlyList<JackpotTierRules> jackpots, int jackpotSymbol, bool fairGamble, IReadOnlyList<int> lineBets, int poolUnitsPerCredit)
        {
            if (freeSpins == null || lineBets == null || lineBets.Count == 0 || poolUnitsPerCredit < 1)
            {
                throw new MathInputException("Feature rules need free spin rules, at least one line bet and a pool resolution of at least 1.");
            }

            foreach (int lineBet in lineBets)
            {
                if (lineBet <= 0)
                {
                    throw new MathInputException($"A line bet must be positive, not {lineBet}.");
                }
            }

            if (jackpots != null && jackpots.Count > 0 && jackpotSymbol < 0)
            {
                throw new MathInputException("Jackpot tiers need a jackpot symbol.");
            }

            PoolUnitsPerCredit = poolUnitsPerCredit;
            FreeSpins = freeSpins;
            RandomWilds = randomWilds;
            Treasury = treasury;
            Jackpots = ReadOnly.Copy(jackpots);
            JackpotSymbol = jackpotSymbol;
            FairGamble = fairGamble;
            LineBets = ReadOnly.Copy(lineBets);
        }
    }
}
