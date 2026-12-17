using System;
using System.Collections.Generic;
using System.Numerics;
using SlotKit;

namespace SlotMathLab
{
    // Describes a SlotKit machine's feature rules (free spins, relic, random wilds, Treasury, jackpots, gamble) to the
    // analysis, as SlotKit's StandardFeatures play them. Jackpot pools are local: SlotKit keeps one per game session.
    public sealed class SlotKitFeatureSource : IFeatureRulesSource
    {
        // SlotKit's JackpotPool keeps hundredths of a credit
        private const int PoolUnitsPerCredit = 100;
        private readonly MachineDefinition machine;

        public SlotKitFeatureSource(MachineDefinition machine)
        {
            this.machine = machine ?? throw new MathInputException("A machine definition is needed.");
        }

        public FeatureRules DescribeFeatures()
        {
            return new FeatureRules(
                FreeSpins(),
                RandomWilds(),
                Treasury(),
                Jackpots(),
                machine.FirstIndexOfKind(SymbolKind.Jackpot),
                machine.Gamble != null && machine.Gamble.Enabled,
                machine.LineBets,
                PoolUnitsPerCredit);
        }

        private FreeSpinRules FreeSpins()
        {
            var pool = new List<int>();
            var pays = new List<IReadOnlyList<int>>();
            if (machine.ExpandingFreeSpinSymbol)
            {
                for (int symbol = 0; symbol < machine.Symbols.Length; symbol++)
                {
                    if (machine.Symbols[symbol].Kind == SymbolKind.Regular && InRelicPool(machine.Symbols[symbol].Id))
                    {
                        pool.Add(symbol);
                        pays.Add(machine.Symbols[symbol].Pays);
                    }
                }
            }

            return new FreeSpinRules(machine.FreeSpinMultiplier, machine.ExpandingFreeSpinSymbol, pool, pays);
        }

        // Same pool as ExpandingSymbolFeature: every regular symbol, or only those listed
        private bool InRelicPool(string id)
        {
            return machine.ExpandingSymbolPool.Length == 0 || Array.IndexOf(machine.ExpandingSymbolPool, id) >= 0;
        }

        private RandomWildRules RandomWilds()
        {
            RandomWildSettings settings = machine.RandomWilds;
            bool active = settings != null && settings.ChancePerMille > 0 && machine.FirstIndexOfKind(SymbolKind.Wild) >= 0;
            if (!active)
            {
                return null;
            }

            return new RandomWildRules(settings.ChancePerMille, settings.MinWilds, settings.MaxWilds);
        }

        private TreasuryRules Treasury()
        {
            TreasurySettings settings = machine.Treasury;
            if (settings == null || !settings.Enabled)
            {
                return null;
            }

            int key = machine.SymbolIndex(settings.KeySymbol);
            if (key < 0)
            {
                throw new MathInputException($"The Treasury key symbol {settings.KeySymbol} is not on {machine.Name}.");
            }

            return new TreasuryRules(key, settings.KeyReels, settings.Urns, settings.Eyes, settings.Shields, settings.Multipliers, settings.CreditValues, settings.CreditWeights);
        }

        private List<JackpotTierRules> Jackpots()
        {
            var tiers = new List<JackpotTierRules>();
            foreach (JackpotTierDefinition tier in machine.JackpotTiers)
            {
                tiers.Add(new JackpotTierRules(tier.Name, tier.SymbolCount, tier.Seed, Rate(tier), JackpotKind.Local));
            }

            return tiers;
        }

        // The percent is read as the decimal it is written as (0.4 is 4/10, not the nearest binary double) and turned
        // into a fraction of the bet
        private static Rational Rate(JackpotTierDefinition tier)
        {
            decimal percent = (decimal)tier.ContributionPercent;
            int[] bits = decimal.GetBits(percent);
            int scale = (bits[3] >> 16) & 0xFF;
            BigInteger mantissa = new BigInteger(decimal.Truncate(percent * Pow10(scale)));
            return new Rational(mantissa, BigInteger.Pow(10, scale) * 100);
        }

        private static decimal Pow10(int scale)
        {
            decimal value = 1;
            for (int step = 0; step < scale; step++)
            {
                value *= 10;
            }

            return value;
        }
    }
}
