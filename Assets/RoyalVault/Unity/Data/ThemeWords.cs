using System;
using UnityEngine;

namespace RoyalVault.Unity
{
    // The words that belong to a look's setting; the defaults are Royal Vault's own
    [Serializable]
    public sealed class ThemeWords
    {
        [Header("The Treasury")]
        public string treasuryTitle = "THE TREASURY";
        public string treasuryEntry = "THREE KEYS OPEN THE DOOR";
        public string treasuryPick = "PICK AN URN";
        public string treasuryEnd = "THE GUARDIAN'S EYE";
        public string treasuryShielded = "THE ANKH SHIELDS YOU";
        public string treasuryShieldFound = "AN ANKH WILL SHIELD YOU FROM ONE EYE";
        public string treasuryGrows = "THE TREASURE GROWS";
        [Tooltip("Shown before the multiplier, e.g. TREASURE x3")]
        public string treasuryMultiplied = "TREASURE";
        public string treasuryTotal = "TREASURY WIN";

        [Header("Free spins and the gamble")]
        [Tooltip("Under the free spins title; a fixed gap because the heading font's kerning swallows a space after the D")]
        public string relicAwaits = "A SEALED<space=0.4em>RELIC AWAITS";
        public string relicTitle = "SEALED<space=0.4em>RELIC";
        public string gambleTitle = "RUBY'S LAST HAND";

        [Header("Pay table")]
        [TextArea(1, 3)]
        public string wildRule = "Stands in for every symbol except the Vault Seal and the Crown, completing the best win on each line.";
        public string scatterHeading = "VAULT SEAL";
        public string scatterPlural = "seals";
        public string scatterRule = "Seals pay anywhere.";
        public string relicName = "Sealed Relic";
        public string jackpotHeading = "CROWN JACKPOTS";
        public string jackpotPlural = "crowns";
        public string jackpotRule = "Crowns count anywhere on the reels.";
        [TextArea(1, 3)]
        public string treasuryRule = "A Vault Key on reels 1, 3 and 5 opens the Treasury: pick urns for credits, a multiplier or an ankh's shield, "
                                     + "until the guardian's eye is found.";
        [Tooltip("Follows 'After a win, gamble it on'")]
        public string gambleName = "Ruby's Last Hand";
    }
}
