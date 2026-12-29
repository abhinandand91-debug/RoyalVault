using System;
using GameKit;
using TMPro;
using UnityEngine;

namespace RoyalVault.Unity
{
    // How a symbol celebrates: which light and particles surround it when it wins
    public enum SymbolStyle
    {
        // Card royals: a light sweep and a warm glow
        Card,
        // Gems: a coloured glow, a sway and twinkling stars
        Gem,
        // Treasures (gold, keys, relics): a light sweep and rising gold dust
        Treasure,
        // The wild: a big pop and flash, rotating rays, stars
        Wild,
        // The scatter: rays and sparks in the vault's blue magic
        Scatter,
        // The jackpot symbol: golden rays and jewel-coloured glints
        Jackpot,
    }

    // The overall look a theme is built for
    public enum ThemeLook
    {
        // Black lacquer and gold, the original look
        ArtDeco,
        // The Emerald Sanctum: emerald, obsidian and antique gold
        Emerald,
        // Noir Riviera: a Monte Carlo casino at night in midnight blue, burgundy velvet and rose gold
        Noir,
    }

    // Art, fonts and colours for a machine
    [CreateAssetMenu(menuName = "Royal Vault/Theme", fileName = "Theme")]
    public sealed class ThemeDefinition : ScriptableObject
    {
        [Serializable]
        public sealed class SymbolArt
        {
            [Tooltip("Matches the symbol id in the machine definition")]
            public string id;
            [Tooltip("What the player reads; empty uses the id")]
            public string displayName;
            public Sprite sprite;
            [Tooltip("Shown while the reel spins fast")]
            public Sprite blur;
            [Tooltip("How it celebrates a win")]
            public SymbolStyle style;
            [Tooltip("Colour of its glow and light")]
            public Color tint = new Color(1f, 0.85f, 0.45f, 1f);
            [Tooltip("Optional baked win animation (for example exported from an animation tool); plays instead of the pulse")]
            public CharacterAnimation winAnimation;
        }

        [Tooltip("Which layout and styling the builder uses with this theme")]
        public ThemeLook look;

        [Tooltip("The setting's own words: titles, prompts and rules")]
        public ThemeWords words = new ThemeWords();

        [Header("Symbols")]
        public SymbolArt[] symbols = new SymbolArt[0];

        [Header("Machine")]
        public Sprite background;
        public Sprite vignette;
        public Sprite reelFrame;
        public Sprite reelCell;
        public Sprite logo;
        public Sprite niche;
        [Tooltip("Stone housing with an open window, drawn over the edges of the reels (9-sliced around the window)")]
        public Sprite reelHousing;
        [Tooltip("How large the housing's 9-slice borders draw (1 = the art's own pixels)")]
        public float housingBorderScale = 1f;
        [Tooltip("How far the housing reaches over the edge of the reels, in canvas pixels, so they sit inside it")]
        public float housingOverlap = 8f;
        [Tooltip("Soft shadow just inside the reel window (9-sliced), so the reels look set back into the housing")]
        public Sprite windowShadow;
        [Tooltip("Optional guardian character (licensed art may be missing in a public checkout)")]
        public Sprite character;
        [Tooltip("Where the character's magic burns, as a share of its art (0,0 = bottom left)")]
        public Vector2 characterEffectAnchor = new Vector2(0.89f, 0.837f);
        [Tooltip("Optional baked animation for the character; without it the still art breathes procedurally")]
        public CharacterAnimation characterAnimation;
        public Color characterMagic = new Color(0.35f, 0.75f, 1f, 1f);
        [Tooltip("Additive material for glows and particles")]
        public Material additive;
        [Tooltip("Material for reel symbols (RoyalVault/UI Symbol): the shine sweep and flash")]
        public Material symbolMaterial;
        [Tooltip("Rays drawn behind the grand symbols when they win")]
        public Sprite rays;

        [Header("Store VFX (optional particle prefabs, drawn in the UI by UIParticle)")]
        [Tooltip("Where the guardians' fireballs meet")]
        public GameObject clashImpactVfx;
        [Tooltip("A second burst with the clash, e.g. sparks")]
        public GameObject clashSparksVfx;
        [Tooltip("As the seal on the vault door shatters")]
        public GameObject sealBreakVfx;
        [Tooltip("Particle effects are made in metres for 3D scenes: canvas pixels per metre")]
        public float vfxScale = 170f;
        [Tooltip("Optional story told on the loading screen and at game moments")]
        public StoryDefinition story;
        [Tooltip("The game's sounds and music; empty cues are silent")]
        public SoundBank sounds;
        [Tooltip("Optional hero who celebrates big wins on the left (the prospector)")]
        public CharacterAnimation heroLeft;
        [Tooltip("Optional hero who celebrates big wins on the right (the sharpshooter, mirrored to face the centre)")]
        public CharacterAnimation heroRight;

        [Header("Interface")]
        public Sprite consoleBar;
        public Sprite spinButton;
        [Tooltip("Bronze rotor ring that turns around the spin button")]
        public Sprite spinRotor;
        [Tooltip("Gold wings either side of the spin button")]
        public Sprite spinWings;
        [Tooltip("Optional vault door that turns and opens as the Treasury begins")]
        public Sprite vaultDoor;
        [Tooltip("Optional guardian portrait beside the first-visit hints (licensed art may be missing in a public checkout)")]
        public Sprite guidePortrait;
        [Tooltip("Optional guardian who watches over the Treasury (licensed art may be missing in a public checkout)")]
        public Sprite guardianPose;
        [Tooltip("Optional stills in GuardianPose order: a theme with them has one guardian who changes pose")]
        public Sprite[] guardianPoses = new Sprite[0];
        [Tooltip("Optional guardian from the waist up, who keeps the gamble table")]
        public Sprite guardianBust;
        [Tooltip("Jackpot plaque, 9-sliced; tinted per tier")]
        public Sprite jackpotPlaque;
        [Tooltip("Icon on each jackpot plaque: top tier first")]
        public Sprite[] jackpotIcons = new Sprite[0];
        [Tooltip("Plaque colour per jackpot tier: top tier first")]
        public Color[] jackpotTints = new Color[0];
        public Sprite pillButton;
        public Sprite roundButton;
        public Sprite jackpotGrand;
        public Sprite jackpotMinor;
        public Sprite popupPanel;
        [Tooltip("Rounded dark card with a gold edge (pay table entries)")]
        public Sprite card;
        [Tooltip("Ruby's Last Hand: a playing card's face and back, and the suits hearts, diamonds, clubs, spades")]
        public Sprite cardFace;
        public Sprite cardBack;
        public Sprite[] suits = new Sprite[4];
        [Tooltip("A sealed urn in the Treasury")]
        public Sprite urn;
        [Tooltip("The guardian's eye that ends a Treasury round (white, tinted in game)")]
        public Sprite eye;
        public Sprite bigWinBanner;
        public Sprite coin;
        public Sprite sparkle;
        public Sprite glow;
        public Sprite line;
        public Sprite white;
        public Sprite levelBar;
        public Sprite levelFill;
        public Sprite iconMenu;
        public Sprite iconInfo;
        public Sprite iconSound;
        public Sprite iconClose;

        [Header("Shared styling")]
        [Tooltip("Palette and fonts shared by both UI systems; Build Everything makes one per look")]
        public UiSkin skin;

        // The fonts and colours below live in the skin. These names forward to it so existing code keeps
        // compiling; new code reads theme.skin.
        public TMP_FontAsset displayFont
        {
            get
            {
                return Skin.displayFont;
            }
            set
            {
                Skin.displayFont = value;
            }
        }

        public TMP_FontAsset headingFont
        {
            get
            {
                return Skin.headingFont;
            }
            set
            {
                Skin.headingFont = value;
            }
        }

        public TMP_FontAsset labelFont
        {
            get
            {
                return Skin.labelFont;
            }
            set
            {
                Skin.labelFont = value;
            }
        }

        public TMP_FontAsset bodyFont
        {
            get
            {
                return Skin.bodyFont;
            }
            set
            {
                Skin.bodyFont = value;
            }
        }

        public Color gold
        {
            get
            {
                return Skin.primary;
            }
            set
            {
                Skin.primary = value;
            }
        }

        public Color paleGold
        {
            get
            {
                return Skin.highlight;
            }
            set
            {
                Skin.highlight = value;
            }
        }

        public Color ivory
        {
            get
            {
                return Skin.text;
            }
            set
            {
                Skin.text = value;
            }
        }

        public Color dimGold
        {
            get
            {
                return Skin.mutedText;
            }
            set
            {
                Skin.mutedText = value;
            }
        }

        public Color ink
        {
            get
            {
                return Skin.background;
            }
            set
            {
                Skin.background = value;
            }
        }

        public Color surface
        {
            get
            {
                return Skin.surface;
            }
            set
            {
                Skin.surface = value;
            }
        }

        public Color accent
        {
            get
            {
                return Skin.accent;
            }
            set
            {
                Skin.accent = value;
            }
        }

        [Header("Reel window (canvas units, 1920 x 1080 design)")]
        [Tooltip("The largest area the reels may use; the machine is centred in it")]
        public Rect reelArea = new Rect(-555, -251, 1110, 541);
        [Tooltip("Width / height of one cell")]
        public float cellAspect = 1.23f;
        public float cellGap = 4f;
        [Tooltip("Symbol size as a share of the cell height")]
        public float symbolScale = 0.94f;
        [Tooltip("How large the frame's 9-slice borders draw (1 = the art's own pixels)")]
        public float frameBorderScale = 0.937f;

        [Header("Loading screen")]
        public string[] loadingTips = { "Polishing the gems", "Counting the gold", "Waking the guardians", "Opening the vault" };

        private UiSkin Skin
        {
            get
            {
                if (skin == null)
                {
                    throw new InvalidOperationException(name + " has no UiSkin: run Royal Vault > Build Everything for this look.");
                }

                return skin;
            }
        }

        // The look's name for a symbol, or the given one when the look keeps it
        public string SymbolName(string id, string fallback)
        {
            SymbolArt art = Symbol(id);
            return art == null || string.IsNullOrEmpty(art.displayName) ? fallback : art.displayName;
        }

        public SymbolArt Symbol(string id)
        {
            foreach (SymbolArt art in symbols)
            {
                if (art.id == id)
                {
                    return art;
                }
            }

            return null;
        }
    }
}
