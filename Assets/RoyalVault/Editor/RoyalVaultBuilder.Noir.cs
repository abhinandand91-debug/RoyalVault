using GameKit;
using RoyalVault.Unity;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace RoyalVault.EditorTools
{
    // The Noir Riviera look: a Monte Carlo casino at night. Its art is drawn by Tools/NoirArt; symbol ids, reels and
    // rules are the same as in the other looks, only what the player sees and reads changes
    public static partial class RoyalVaultBuilder
    {
        private const string NoirArt = "Noir/";
        private const string NoirUi = NoirArt + "UI/";
        private const string NoirRoom = NoirArt + "Environment/";
        private static readonly Color NoirInk = new Color32(4, 6, 15, 255);
        private static readonly Color Champagne = new Color32(255, 200, 136, 255);

        private static void SetNoirArt(ThemeDefinition theme)
        {
            SetNoirBorders();
            SetNoirMachine(theme);
            SetNoirInterface(theme);
            SetNoirColours(theme);
            SetNoirWords(theme);
            NameNoirSymbols(theme);
        }

        private static void SetNoirBorders()
        {
            EnsureSpriteBorder(ArtPath + NoirRoom + "reel_housing.png", Vector4.one * 42f);
            EnsureSpriteBorder(ArtPath + NoirUi + "window_shadow.png", Vector4.one * 40f);
            EnsureSpriteBorder(ArtPath + NoirUi + "panel.png", Vector4.one * 48f);
            EnsureSpriteBorder(ArtPath + NoirUi + "card.png", Vector4.one * 24f);
            EnsureSpriteBorder(ArtPath + NoirUi + "pill.png", Vector4.one * 62f);
            EnsureSpriteBorder(ArtPath + NoirUi + "pill_wine.png", Vector4.one * 62f);
            EnsureSpriteBorder(ArtPath + NoirUi + "plaque.png", Vector4.one * 24f);
            EnsureSpriteBorder(ArtPath + NoirUi + "plaque_edge.png", Vector4.one * 24f);
        }

        // The reels stand centred in front of the velvet booth
        private static void SetNoirMachine(ThemeDefinition theme)
        {
            theme.background = Sprite(NoirRoom + "bg", ".jpg");
            theme.logo = Sprite(NoirRoom + "logo");
            theme.niche = null;
            theme.reelFrame = null;
            theme.reelHousing = Sprite(NoirRoom + "reel_housing");
            theme.housingBorderScale = 0.62f;
            theme.housingOverlap = 5f;
            theme.windowShadow = Sprite(NoirUi + "window_shadow");
            theme.reelCell = Sprite(NoirUi + "cell");
            theme.reelArea = new Rect(-509, -302, 1018, 562);
            // the cells touch: the dark gap between them is drawn into their edges
            theme.cellAspect = 1.087f;
            theme.cellGap = 0f;
            theme.symbolScale = 0.88f;
        }

        private static void SetNoirInterface(ThemeDefinition theme)
        {
            theme.pillButton = Sprite(NoirUi + "pill");
            theme.roundButton = Sprite(NoirUi + "ring");
            theme.spinButton = Sprite(NoirUi + "spin_face");
            theme.spinRotor = Sprite(NoirRoom + "rotor");
            theme.spinWings = null;
            theme.jackpotPlaque = Sprite(NoirUi + "plaque");
            Sprite coin = Sprite(NoirUi + "coin");
            theme.jackpotIcons = new[] { Sprite(NoirArt + "Symbols/crown"), coin, coin };
            theme.popupPanel = Sprite(NoirUi + "panel");
            theme.card = Sprite(NoirUi + "card");
            theme.cardBack = Sprite(NoirUi + "card_back");
            theme.coin = coin;
            theme.levelBar = Sprite(NoirUi + "pill");
            theme.levelFill = Sprite(NoirUi + "bar_fill");
            // no banner art: a plain big win is spelled out over the roulette ring
            theme.bigWinBanner = null;
            theme.vaultDoor = Sprite(NoirRoom + "safe_door");
            theme.urn = Sprite(NoirUi + "safe");
            theme.eye = Sprite(NoirUi + "detective");
        }

        private static void SetNoirColours(ThemeDefinition theme)
        {
            theme.gold = new Color32(233, 201, 166, 255);
            theme.paleGold = new Color32(246, 224, 198, 255);
            theme.ivory = new Color32(242, 230, 216, 255);
            theme.dimGold = new Color32(201, 163, 131, 255);
            theme.ink = NoirInk;
            theme.surface = new Color32(12, 16, 36, 255);
            theme.accent = Champagne;
            theme.characterMagic = Champagne;
        }

        private static void SetNoirWords(ThemeDefinition theme)
        {
            theme.loadingTips = new[] { "Chilling the champagne", "Shuffling the cards", "Polishing the chips", "Opening the safe room" };
            theme.words = new ThemeWords
            {
                treasuryTitle = "THE SAFE ROOM",
                treasuryEntry = "THREE KEYS OPEN THE DOOR",
                treasuryPick = "PICK A SAFE",
                treasuryEnd = "THE HOUSE DETECTIVE",
                treasuryShielded = "THE HORSESHOE SAVES YOU",
                treasuryShieldFound = "A HORSESHOE WILL SAVE YOU FROM ONE DETECTIVE",
                treasuryGrows = "THE HAUL GROWS",
                treasuryMultiplied = "HAUL",
                treasuryTotal = "SAFE ROOM WIN",
                relicAwaits = "A LUCKY<space=0.4em>SYMBOL AWAITS",
                relicTitle = "LUCKY<space=0.4em>SYMBOL",
                gambleTitle = "THE LAST HAND",
                wildRule = "Stands in for every symbol except the Roulette Wheel and the Tiara, completing the best win on each line.",
                scatterHeading = "ROULETTE WHEEL",
                scatterPlural = "wheels",
                scatterRule = "Wheels pay anywhere.",
                relicName = "Lucky Symbol",
                jackpotHeading = "TIARA JACKPOTS",
                jackpotPlural = "tiaras",
                jackpotRule = "Tiaras count anywhere on the reels.",
                treasuryRule = "A Suite Key on reels 1, 3 and 5 opens the Safe Room: pick safes for credits, a multiplier or a horseshoe's luck, "
                               + "until the house detective is found.",
                gambleName = "the Last Hand",
            };
        }

        // What the player reads for each machine symbol, and the light it wins in
        private static void NameNoirSymbols(ThemeDefinition theme)
        {
            foreach (ThemeDefinition.SymbolArt art in theme.symbols)
            {
                art.displayName = NoirSymbolName(art.id);
                art.tint = NoirSymbolLight(art.id);
            }
        }

        private static string NoirSymbolName(string id)
        {
            switch (id)
            {
                case "card_10":
                    return "CLUB";
                case "card_J":
                    return "DIAMOND";
                case "card_Q":
                    return "HEART";
                case "card_K":
                    return "SPADE";
                case "card_A":
                    return "PAIR OF ACES";
                case "emerald":
                    return "CASINO CHIP";
                case "sapphire":
                    return "CHAMPAGNE";
                case "ruby":
                    return "DIAMOND RING";
                case "ankh":
                    return "HORSESHOE";
                case "gold_bars":
                    return "LUCKY 7";
                case "vault_key":
                    return "SUITE KEY";
                case "vault_seal":
                    return "ROULETTE WHEEL";
                case "crown":
                    return "TIARA";
                default:
                    return "";
            }
        }

        private static Color NoirSymbolLight(string id)
        {
            switch (id)
            {
                case "emerald":
                case "gold_bars":
                case "vault_seal":
                    return new Color(1f, 0.42f, 0.45f, 1f);
                case "ruby":
                case "wild":
                    return new Color(0.78f, 0.88f, 1f, 1f);
                default:
                    return Champagne;
            }
        }

        // No heroes and no chapters in this setting, only the first-visit hints
        private static StoryDefinition CreateNoirStory()
        {
            string path = LookAsset(ThemeLook.Noir, "Story");
            var story = AssetDatabase.LoadAssetAtPath<StoryDefinition>(path);
            if (story == null)
            {
                story = ScriptableObject.CreateInstance<StoryDefinition>();
                AssetDatabase.CreateAsset(story, path);
            }

            story.scenes = new StoryDefinition.Scene[0];
            story.controlHints = new[]
            {
                "Good evening. Spin the reels whenever you are ready.",
                "Every Roulette Wheel lights this medallion. Land three in one spin to win free spins and a Lucky Symbol.",
                "Tiaras win these jackpots. The more you land, the greater the prize.",
            };
            EditorUtility.SetDirty(story);
            return story;
        }

        // The arch behind the reels is its own picture, so it keeps its place when the room is cropped to other screens
        private static void NoirBooth(Transform parent)
        {
            UiFactory.Image("Booth", parent, Sprite(NoirRoom + "booth"), new Vector2(0, 76), new Vector2(1272, 904));
        }

        private static void NoirLogo(Transform parent, ThemeDefinition theme)
        {
            Image logo = UiFactory.Image("Logo", parent, theme.logo, new Vector2(0, 372), new Vector2(600, 150));
            logo.preserveAspect = true;
        }
    }
}
