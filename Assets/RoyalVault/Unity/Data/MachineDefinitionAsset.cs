using System.Collections.Generic;
using System;
using SlotKit;
using UnityEngine;

namespace RoyalVault.Unity
{
    // A slot machine as an editable asset
    [CreateAssetMenu(menuName = "Royal Vault/Machine Definition", fileName = "Machine")]
    public sealed class MachineDefinitionAsset : ScriptableObject
    {
        [Serializable]
        public sealed class SymbolEntry
        {
            [Tooltip("Stable id; the theme finds the symbol's art by it")]
            public string id;
            public SymbolKind kind;
            [Tooltip("Line pay by count: pays[3] is three of a kind, as a multiple of the line bet")]
            public int[] pays = new int[0];
        }

        [Serializable]
        public sealed class IntRow
        {
            public int[] values = new int[0];
        }

        [Serializable]
        public sealed class ScatterEntry
        {
            public int count = 3;
            [Tooltip("Pays the total bet times this")]
            public int totalBetMultiplier = 1;
            public int freeSpins;
        }

        [Serializable]
        public sealed class JackpotEntry
        {
            public string name = "MINOR";
            [Tooltip("Jackpot symbols anywhere needed to win this tier")]
            public int symbolCount = 3;
            public long seed = 500;
            [Tooltip("Percent of every paid bet added to this tier")]
            public double contributionPercent = 0.5;
        }

        [Header("Machine")]
        public string machineName = "Machine";
        [Min(1)]
        public int reels = 5;
        [Min(1)]
        public int rows = 3;

        [Header("Symbols and reels")]
        public SymbolEntry[] symbols = new SymbolEntry[0];
        [Tooltip("One strip of symbol indices per reel")]
        public IntRow[] strips = new IntRow[0];
        [Tooltip("For each payline, the row (0 = top) it crosses on each reel")]
        public IntRow[] paylines = new IntRow[0];

        [Header("Awards")]
        public ScatterEntry[] scatterAwards = new ScatterEntry[0];
        public JackpotEntry[] jackpotTiers = new JackpotEntry[0];
        [Min(1)]
        public int freeSpinMultiplier = 2;
        [Tooltip("Win tiers as multiples of the total bet: Big, Mega, Epic")]
        public int[] winTierMultipliers = { 10, 25, 50 };

        [Header("Random wilds (Guardian's Fire)")]
        [Tooltip("Losing base-game spins rescued with extra wilds, per thousand; 0 turns the feature off")]
        [Range(0, 1000)]
        public int randomWildChancePerMille;
        [Min(1)]
        public int randomWildMin = 2;
        [Min(1)]
        public int randomWildMax = 3;
        [Header("Sealed Relic")]
        [Tooltip("Free spin rounds pick a relic symbol that expands over whole reels and pays on every line")]
        public bool expandingFreeSpinSymbol;
        [Tooltip("Symbol ids the relic is picked from; empty means any regular symbol")]
        public string[] expandingSymbolPool = new string[0];

        [Header("Gamble (Ruby's Last Hand)")]
        [Tooltip("Offer double-or-nothing on base-game wins; turn off where gambles are not allowed")]
        public bool gambleEnabled;
        [Min(1)]
        public int gambleMaxRounds = 5;
        [Tooltip("The gamble may not grow a win past this many total bets")]
        [Min(2)]
        public int gambleMaxWinTotalBets = 50;

        [Header("Treasury (pick bonus)")]
        [Tooltip("A key symbol on every key reel of a base-game spin opens a pick-and-reveal round")]
        public bool treasuryEnabled;
        public string treasuryKeySymbol = "vault_key";
        [Tooltip("Reels (0 = leftmost) that must each show a key")]
        public int[] treasuryKeyReels = { 0, 2, 4 };
        [Min(2)]
        public int treasuryUrns = 12;
        [Tooltip("Urns that end the round")]
        [Min(1)]
        public int treasuryEyes = 2;
        [Tooltip("Urns that block the next eye")]
        [Min(0)]
        public int treasuryShields = 1;
        [Tooltip("Urns that add one to the round's multiplier")]
        [Min(0)]
        public int treasuryMultipliers = 1;
        [Tooltip("What the other urns hold, in total bets")]
        public int[] treasuryCreditValues = { 1, 2, 3, 5, 10, 20 };
        [Tooltip("How likely each credit value is, matching the list above")]
        public int[] treasuryCreditWeights = { 30, 25, 20, 14, 8, 3 };

        [Tooltip("Version of the presets this asset was last brought up to; the builder adds new settings once")]
        [HideInInspector]
        public int presetVersion;

        [Header("Betting")]
        public int[] lineBets = { 1 };
        public int defaultLineBetIndex;
        public long startBalance = 50000;

        // The Core definition this asset describes
        public MachineDefinition ToDefinition()
        {
            var definition = new MachineDefinition
            {
                Name = machineName,
                Reels = reels,
                Rows = rows,
                Symbols = new SymbolDefinition[symbols.Length],
                Strips = Rows(strips),
                Paylines = Rows(paylines),
                ScatterAwards = new ScatterAward[scatterAwards.Length],
                JackpotTiers = new JackpotTierDefinition[jackpotTiers.Length],
                LineBets = (int[])lineBets.Clone(),
                DefaultLineBetIndex = defaultLineBetIndex,
                StartBalance = startBalance,
                FreeSpinMultiplier = freeSpinMultiplier,
                WinTierMultipliers = (int[])winTierMultipliers.Clone(),
                RandomWilds = new RandomWildSettings { ChancePerMille = randomWildChancePerMille, MinWilds = randomWildMin, MaxWilds = randomWildMax },
                ExpandingFreeSpinSymbol = expandingFreeSpinSymbol,
                ExpandingSymbolPool = (string[])expandingSymbolPool.Clone(),
                Gamble = new GambleSettings { Enabled = gambleEnabled, MaxRounds = gambleMaxRounds, MaxWinTotalBets = gambleMaxWinTotalBets },
                Treasury = new TreasurySettings
                {
                    Enabled = treasuryEnabled,
                    KeySymbol = treasuryKeySymbol,
                    KeyReels = (int[])treasuryKeyReels.Clone(),
                    Urns = treasuryUrns,
                    Eyes = treasuryEyes,
                    Shields = treasuryShields,
                    Multipliers = treasuryMultipliers,
                    CreditValues = (int[])treasuryCreditValues.Clone(),
                    CreditWeights = (int[])treasuryCreditWeights.Clone(),
                },
            };
            for (int symbolIndex = 0; symbolIndex < symbols.Length; symbolIndex++)
            {
                definition.Symbols[symbolIndex] = new SymbolDefinition(symbols[symbolIndex].id, symbols[symbolIndex].kind, (int[])symbols[symbolIndex].pays.Clone());
            }

            for (int scatterAwardIndex = 0; scatterAwardIndex < scatterAwards.Length; scatterAwardIndex++)
            {
                definition.ScatterAwards[scatterAwardIndex] = new ScatterAward(scatterAwards[scatterAwardIndex].count, scatterAwards[scatterAwardIndex].totalBetMultiplier, scatterAwards[scatterAwardIndex].freeSpins);
            }

            for (int jackpotTierIndex = 0; jackpotTierIndex < jackpotTiers.Length; jackpotTierIndex++)
            {
                JackpotEntry jackpotTier = jackpotTiers[jackpotTierIndex];
                definition.JackpotTiers[jackpotTierIndex] = new JackpotTierDefinition(jackpotTier.name, jackpotTier.symbolCount, jackpotTier.seed, jackpotTier.contributionPercent);
            }
            return definition;
        }

        // Fills this asset from a Core definition (used to create the shipped presets)
        public void CopyFrom(MachineDefinition definition)
        {
            machineName = definition.Name;
            reels = definition.Reels;
            rows = definition.Rows;
            symbols = new SymbolEntry[definition.Symbols.Length];
            for (int symbolIndex = 0; symbolIndex < symbols.Length; symbolIndex++)
            {
                SymbolDefinition symbol = definition.Symbols[symbolIndex];
                symbols[symbolIndex] = new SymbolEntry { id = symbol.Id, kind = symbol.Kind, pays = (int[])symbol.Pays.Clone() };
            }
            strips = Entries(definition.Strips);
            paylines = Entries(definition.Paylines);
            scatterAwards = new ScatterEntry[definition.ScatterAwards.Length];
            for (int scatterAwardIndex = 0; scatterAwardIndex < scatterAwards.Length; scatterAwardIndex++)
            {
                ScatterAward scatterAward = definition.ScatterAwards[scatterAwardIndex];
                scatterAwards[scatterAwardIndex] = new ScatterEntry { count = scatterAward.Count, totalBetMultiplier = scatterAward.TotalBetMultiplier, freeSpins = scatterAward.FreeSpins };
            }
            jackpotTiers = new JackpotEntry[definition.JackpotTiers.Length];
            for (int jackpotTierIndex = 0; jackpotTierIndex < jackpotTiers.Length; jackpotTierIndex++)
            {
                JackpotTierDefinition jackpotTier = definition.JackpotTiers[jackpotTierIndex];
                jackpotTiers[jackpotTierIndex] = new JackpotEntry { name = jackpotTier.Name, symbolCount = jackpotTier.SymbolCount, seed = jackpotTier.Seed, contributionPercent = jackpotTier.ContributionPercent };
            }
            lineBets = (int[])definition.LineBets.Clone();
            defaultLineBetIndex = definition.DefaultLineBetIndex;
            startBalance = definition.StartBalance;
            freeSpinMultiplier = definition.FreeSpinMultiplier;
            winTierMultipliers = (int[])definition.WinTierMultipliers.Clone();
            ApplyPresetChanges(definition);
        }

        // Brings an asset made from an older preset up to date once: 1 added random wilds, 2 rebalanced line pays for them,
        // 3 added the Sealed Relic (which replaces the free spin multiplier) and rebalanced again, 4 added the gamble, 5 added the
        // Treasury and trimmed line pays for it
        public void ApplyPresetChanges(MachineDefinition definition)
        {
            TreasurySettings treasury = definition.Treasury;
            treasuryEnabled = treasury.Enabled;
            treasuryKeySymbol = treasury.KeySymbol;
            treasuryKeyReels = (int[])treasury.KeyReels.Clone();
            treasuryUrns = treasury.Urns;
            treasuryEyes = treasury.Eyes;
            treasuryShields = treasury.Shields;
            treasuryMultipliers = treasury.Multipliers;
            treasuryCreditValues = (int[])treasury.CreditValues.Clone();
            treasuryCreditWeights = (int[])treasury.CreditWeights.Clone();
            gambleEnabled = definition.Gamble.Enabled;
            gambleMaxRounds = definition.Gamble.MaxRounds;
            gambleMaxWinTotalBets = definition.Gamble.MaxWinTotalBets;
            freeSpinMultiplier = definition.FreeSpinMultiplier;
            expandingFreeSpinSymbol = definition.ExpandingFreeSpinSymbol;
            expandingSymbolPool = (string[])definition.ExpandingSymbolPool.Clone();
            randomWildChancePerMille = definition.RandomWilds.ChancePerMille;
            randomWildMin = definition.RandomWilds.MinWilds;
            randomWildMax = definition.RandomWilds.MaxWilds;
            for (int index = 0; index < symbols.Length && index < definition.Symbols.Length; index++)
            {
                if (symbols[index].id == definition.Symbols[index].Id)
                {
                    symbols[index].pays = (int[])definition.Symbols[index].Pays.Clone();
                }
            }

            presetVersion = CurrentPresetVersion;
        }

        public const int CurrentPresetVersion = 5;

        // Problems with this machine; empty when it is ready to play
        public List<string> Validate()
        {
            return ToDefinition().Validate();
        }

        private static int[][] Rows(IntRow[] rowsIn)
        {
            var result = new int[rowsIn.Length][];
            for (int rowsInIndex = 0; rowsInIndex < rowsIn.Length; rowsInIndex++)
            {
                result[rowsInIndex] = (int[])(rowsIn[rowsInIndex]?.values ?? new int[0]).Clone();
            }

            return result;
        }

        private static IntRow[] Entries(int[][] rowsIn)
        {
            var result = new IntRow[rowsIn.Length];
            for (int rowsInIndex = 0; rowsInIndex < rowsIn.Length; rowsInIndex++)
            {
                result[rowsInIndex] = new IntRow { values = (int[])rowsIn[rowsInIndex].Clone() };
            }

            return result;
        }
    }
}
