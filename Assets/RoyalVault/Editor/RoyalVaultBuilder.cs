using System.IO;
using System.Linq;
using GameKit;
using RoyalVault.Core;
using RoyalVault.Unity;
using SlotKit;
using TMPro;
using UnityEditor;
using UnityEngine.TextCore.LowLevel;
using UnityEngine;

namespace RoyalVault.EditorTools
{
    // One-click setup: fonts, textures, presets, theme, prefab and scenes
    public static partial class RoyalVaultBuilder
    {
        private const string Root = "Assets/RoyalVault/";
        private const string ArtPath = Root + "Art/";
        private const string Generated = ArtPath + "Generated/";
        private const string FontPath = Root + "Fonts/";
        private const string DataPath = Root + "Data/";
        private const string UiPath = Root + "UI/";
        private const string TmpEssentials = "Packages/com.unity.ugui/Package Resources/TMP Essential Resources.unitypackage";

        // The look the next build makes
        private static ThemeLook look = ThemeLook.Noir;

        [MenuItem("Royal Vault/Build Everything", priority = 1)]
        public static void BuildAll()
        {
            BuildLook(ThemeLook.Noir);
        }

        [MenuItem("Royal Vault/Build Everything (Emerald look)", priority = 2)]
        public static void BuildEmerald()
        {
            BuildLook(ThemeLook.Emerald);
        }

        // The original black lacquer and gold look
        [MenuItem("Royal Vault/Build Everything (Art Deco look)", priority = 3)]
        public static void BuildArtDeco()
        {
            BuildLook(ThemeLook.ArtDeco);
        }

        private static void BuildLook(ThemeLook chosen)
        {
            look = chosen;
            if (!AssetDatabase.IsValidFolder("Assets/TextMesh Pro"))
            {
                Debug.Log("Royal Vault: importing the TextMesh Pro essentials first; run Build Everything again when it finishes.");
                AssetDatabase.ImportPackage(TmpEssentials, false);
                return;
            }
            GenerateTextures();
            TextureBudget.Apply();
            SpriteAtlases.Pack();
            ThemeDefinition theme = CreateTheme(CreateFonts());
            MachineDefinitionAsset main = CreateMachine("RoyalVault_5x3", MachinePresets.RoyalVault5x3());
            MachineDefinitionAsset classic = CreateMachine("Classic_3x3", MachinePresets.Classic3x3());
            GameObject prefab = BuildGamePrefab(main, theme);
            BuildScenes(prefab, theme, classic);
            AssetDatabase.SaveAssets();
            Debug.Log("Royal Vault: build complete (" + look + " look: Boot and Game scenes, RoyalVaultGame prefab, presets, theme).");
        }

        // Entry point for batch builds
        public static void BuildAllBatch()
        {
            BuildAll();
        }

        public static void BuildEmeraldBatch()
        {
            BuildEmerald();
        }

        public static void BuildArtDecoBatch()
        {
            BuildArtDeco();
        }

        // Batch mode, first run only: imports the TextMesh Pro essentials (shaders and settings)
        public static void ImportTmpEssentialsBatch()
        {
            if (!AssetDatabase.IsValidFolder("Assets/TextMesh Pro"))
            {
                AssetDatabase.ImportPackage(TmpEssentials, false);
            }
        }

        // A look's own data asset: RoyalVault_Skin for Art Deco, RoyalVault_Emerald_Skin and RoyalVault_Noir_Skin for the others
        private static string LookAsset(ThemeLook themeLook, string name)
        {
            string prefix = themeLook == ThemeLook.ArtDeco ? "RoyalVault_" : "RoyalVault_" + themeLook + "_";
            return DataPath + prefix + name + ".asset";
        }

        #region machines and theme
        private static MachineDefinitionAsset CreateMachine(string name, MachineDefinition preset)
        {
            EnsureFolder(DataPath);
            string path = DataPath + name + ".asset";
            var asset = AssetDatabase.LoadAssetAtPath<MachineDefinitionAsset>(path);
            if (asset != null)
            {
                // keep Inspector edits, but bring in settings added since the asset was made
                if (asset.presetVersion < MachineDefinitionAsset.CurrentPresetVersion)
                {
                    asset.ApplyPresetChanges(preset);
                    EditorUtility.SetDirty(asset);
                }

                return asset;
            }

            asset = ScriptableObject.CreateInstance<MachineDefinitionAsset>();
            asset.CopyFrom(preset);
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        private struct Fonts
        {
            public TMP_FontAsset Display, Heading, Label, Body;
        }

        private static Fonts CreateFonts()
        {
            if (look == ThemeLook.Noir)
            {
                return new Fonts
                {
                    Display = FontAsset("RivieraDisplay-ExtraBoldItalic"),
                    Heading = FontAsset("RivieraDisplay-Bold"),
                    Label = FontAsset("Cinzel-Regular"),
                    Body = FontAsset("CormorantGaramond-SemiBold"),
                };
            }

            return new Fonts
            {
                Display = FontAsset("Cinzel-Black"),
                Heading = FontAsset("Cinzel-Bold"),
                Label = FontAsset("Cinzel-Regular"),
                Body = FontAsset("CormorantGaramond-SemiBold"),
            };
        }

        // A dynamic SDF font asset for a TTF in the Fonts folder (glyphs are added as text needs them)
        private static TMP_FontAsset FontAsset(string name)
        {
            string path = FontPath + name + " SDF.asset";
            var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
            if (existing != null)
            {
                return existing;
            }

            var font = AssetDatabase.LoadAssetAtPath<Font>(FontPath + name + ".ttf");
            TMP_FontAsset asset = TMP_FontAsset.CreateFontAsset(font, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true);
            asset.name = name + " SDF";
            AssetDatabase.CreateAsset(asset, path);
            asset.atlasTextures[0].name = name + " Atlas";
            AssetDatabase.AddObjectToAsset(asset.atlasTextures[0], asset);
            asset.material.name = name + " Material";
            AssetDatabase.AddObjectToAsset(asset.material, asset);
            // the common characters up front, so the first frame does not stall on glyph generation
            asset.TryAddCharacters("ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789 .,:;%+-x×/…!?'()&", out _);
            EditorUtility.SetDirty(asset);
            return asset;
        }

        private static ThemeDefinition CreateTheme(Fonts fonts)
        {
            EnsureFolder(DataPath);
            string path = LookAsset(look, "Theme");
            var theme = AssetDatabase.LoadAssetAtPath<ThemeDefinition>(path);
            bool created = theme == null;
            if (created)
            {
                theme = ScriptableObject.CreateInstance<ThemeDefinition>();
            }

            theme.look = look;
            theme.skin = CreateSkin();
            theme.symbols = SymbolArts(look == ThemeLook.ArtDeco ? "Symbols/" : look + "/Symbols/");
            SetInterfaceArt(theme);
            if (look == ThemeLook.Emerald)
            {
                SetEmeraldArt(theme);
            }
            else if (look == ThemeLook.Noir)
            {
                SetNoirArt(theme);
            }
            else
            {
                SetArtDecoLayout(theme);
            }

            SetCharacters(theme);
            SetEffects(theme);
            theme.displayFont = fonts.Display;
            theme.headingFont = fonts.Heading;
            theme.labelFont = fonts.Label;
            theme.bodyFont = fonts.Body;
            if (created)
            {
                AssetDatabase.CreateAsset(theme, path);
            }

            EditorUtility.SetDirty(theme);
            return theme;
        }

        // The look's shared palette, fonts and UI Toolkit stylesheet; the theme's colour and font setters below fill it
        private static UiSkin CreateSkin()
        {
            string path = LookAsset(look, "Skin");
            var skin = AssetDatabase.LoadAssetAtPath<UiSkin>(path);
            if (skin == null)
            {
                skin = ScriptableObject.CreateInstance<UiSkin>();
                AssetDatabase.CreateAsset(skin, path);
            }

            skin.styleSheet = AssetDatabase.LoadAssetAtPath<UnityEngine.UIElements.StyleSheet>(UiPath + look + ".uss");
            EditorUtility.SetDirty(skin);
            return skin;
        }

        private static ThemeDefinition.SymbolArt[] SymbolArts(string folder)
        {
            string[] ids = { "card_10", "card_J", "card_Q", "card_K", "card_A", "emerald", "sapphire", "ruby", "ankh", "gold_bars", "vault_key", "wild", "vault_seal", "crown" };
            return ids.Select(id =>
            {
                (SymbolStyle style, Color tint) = SymbolLook(id);
                return new ThemeDefinition.SymbolArt
                {
                    id = id,
                    sprite = Sprite(folder + id),
                    blur = Sprite(folder + "Blur/" + id),
                    style = style,
                    tint = tint,
                    // the baked win frames are Art Deco art; the other looks' symbols keep the built-in celebration
                    winAnimation = look == ThemeLook.ArtDeco ? SymbolWinAnimation(id) : null,
                };
            }).ToArray();
        }

        private static void SetInterfaceArt(ThemeDefinition theme)
        {
            theme.background = Sprite("Machine/bg", ".jpg");
            theme.vignette = Sprite("Generated/vignette");
            theme.reelFrame = Sprite("Machine/reel_frame");
            theme.reelCell = Sprite("Machine/reel_cell");
            theme.logo = Sprite("Machine/logo");
            theme.niche = Sprite("Machine/niche");
            theme.consoleBar = Sprite("Generated/bar");
            theme.spinButton = Sprite("UI/spin_medallion");
            theme.pillButton = Sprite("Generated/pill");
            theme.card = Sprite("Generated/card");
            theme.cardFace = Sprite("Generated/card_face");
            theme.cardBack = Sprite("Generated/card_back");
            theme.suits = new[] { Sprite("Generated/suit_hearts"), Sprite("Generated/suit_diamonds"), Sprite("Generated/suit_clubs"), Sprite("Generated/suit_spades") };
            theme.roundButton = Sprite("Generated/ring");
            theme.urn = Sprite("Generated/urn");
            theme.eye = Sprite("Generated/eye");
            theme.jackpotGrand = Sprite("UI/jackpot_grand");
            theme.jackpotMinor = Sprite("UI/jackpot_minor");
            theme.popupPanel = Sprite("UI/popup_panel");
            theme.bigWinBanner = Sprite("UI/bigwin_banner");
            theme.coin = Sprite("UI/coin");
            theme.sparkle = Sprite("UI/sparkle");
            theme.glow = Sprite("Generated/glow");
            theme.line = Sprite("Generated/line");
            theme.white = Sprite("Generated/white");
            theme.levelBar = Sprite("UI/level_bar");
            theme.levelFill = Sprite("UI/level_fill");
            theme.iconMenu = Sprite("UI/Icons/icon_menu");
            theme.iconInfo = Sprite("UI/Icons/icon_info");
            theme.iconSound = Sprite("UI/Icons/icon_sound");
            theme.iconClose = Sprite("UI/Icons/icon_close");
            theme.rays = Sprite("Generated/rays");
        }

        private static void SetCharacters(ThemeDefinition theme)
        {
            theme.sounds = CreateSounds();
            if (theme.look == ThemeLook.Noir)
            {
                theme.story = CreateNoirStory();
                return;
            }

            theme.story = CreateStory();
            if (theme.look == ThemeLook.Emerald)
            {
                SetEmeraldGuardian(theme);
                return;
            }

            theme.guardianPoses = new Sprite[0];
            theme.guardianBust = null;
            theme.characterEffectAnchor = new Vector2(0.89f, 0.837f);
            theme.character = AssetDatabase.LoadAssetAtPath<Sprite>(Root + "Art.Private/Characters/anubis.png");
            theme.characterAnimation = CreateCharacterAnimation(Root + "Art.Private/Characters/Anubis");
            theme.heroLeft = CreateCharacterAnimation(Root + "Art.Private/Characters/Cole");
            theme.heroRight = CreateCharacterAnimation(Root + "Art.Private/Characters/Ruby");
        }

        private static void SetEffects(ThemeDefinition theme)
        {
            theme.additive = AdditiveMaterial();
            theme.symbolMaterial = SymbolMaterial();
            RestSymbolMaterial(theme.symbolMaterial);
            // Hovl Studio's Magic Effects FREE, when imported (git-ignored: its licence allows no redistribution)
            theme.clashImpactVfx = StorePrefab("Assets/Hovl Studio", "Electro hit");
            theme.clashSparksVfx = StorePrefab("Assets/Hovl Studio", "Sparks explode blue");
            theme.sealBreakVfx = StorePrefab("Assets/Hovl Studio", "Holy hit");
            theme.vfxScale = 170f;
        }

        // A prefab by exact name anywhere under folder, or null when the pack is absent
        private static GameObject StorePrefab(string folder, string name)
        {
            if (!AssetDatabase.IsValidFolder(folder))
            {
                return null;
            }

            foreach (string guid in AssetDatabase.FindAssets(name + " t:Prefab", new[] { folder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (Path.GetFileNameWithoutExtension(path) == name)
                {
                    return AssetDatabase.LoadAssetAtPath<GameObject>(path);
                }
            }
            Debug.LogWarning("Royal Vault: store effect not found: " + folder + " / " + name);
            return null;
        }

        // How each symbol celebrates, and the colour of its light
        private static (SymbolStyle, Color) SymbolLook(string id)
        {
            switch (id)
            {
                case "emerald":
                    return (SymbolStyle.Gem, new Color(0.35f, 1f, 0.55f, 1f));
                case "sapphire":
                    return (SymbolStyle.Gem, new Color(0.4f, 0.6f, 1f, 1f));
                case "ruby":
                    return (SymbolStyle.Gem, new Color(1f, 0.3f, 0.35f, 1f));
                case "ankh":
                case "gold_bars":
                case "vault_key":
                    return (SymbolStyle.Treasure, new Color(1f, 0.8f, 0.4f, 1f));
                case "wild":
                    return (SymbolStyle.Wild, new Color(0.85f, 0.95f, 1f, 1f));
                case "vault_seal":
                    return (SymbolStyle.Scatter, new Color(0.4f, 0.75f, 1f, 1f));
                case "crown":
                    return (SymbolStyle.Jackpot, new Color(1f, 0.82f, 0.4f, 1f));
                default:
                    return (SymbolStyle.Card, new Color(1f, 0.85f, 0.5f, 1f));
            }
        }

        // The reel symbols' material: the shine sweep and the flash (created once)
        private static Material SymbolMaterial()
        {
            string path = Generated + "UISymbol.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null)
            {
                return material;
            }

            material = new Material(Shader.Find("RoyalVault/UI Symbol")) { name = "UISymbol" };
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        // Resting state shared by every reel symbol: no shine band, no flash
        private static void RestSymbolMaterial(Material material)
        {
            material.SetFloat("_ShinePos", -1f);
            material.SetFloat("_ShineWidth", 0.16f);
            material.SetFloat("_Flash", 0f);
            EditorUtility.SetDirty(material);
        }

        // The additive UI material glows and particles use (created once)
        private static Material AdditiveMaterial()
        {
            string path = Generated + "UIAdditive.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null)
            {
                return material;
            }

            material = new Material(Shader.Find("RoyalVault/UI Additive")) { name = "UIAdditive" };
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static Sprite Sprite(string relative, string extension = ".png")
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(ArtPath + relative + extension);
            if (sprite == null)
            {
                Debug.LogWarning("Royal Vault: missing art " + ArtPath + relative + extension);
            }

            return sprite;
        }
        #endregion machines and theme

        #region generated textures
        // Soft shapes drawn in code: glow, payline, vignette, light rays, the console's pill and ring buttons
        private static void GenerateTextures()
        {
            EnsureFolder(Generated);
            Write("white", 4, 4, (column, row) => Color.white);
            Write("glow", 256, 256, GlowPixel);
            Write("line", 64, 24, LinePixel);
            Write("vignette", 512, 288, VignettePixel);
            Write("rays", 1024, 1024, RaysPixel);
            for (int stage = 1; stage <= 3; stage++)
            {
                WriteCrack(stage);
            }
            // dark at the foot of the screen, clear from 70% up: lays text over a painting
            Write("fade", 4, 256, (column, row) => new Color(0f, 0f, 0f, Mathf.Pow(Mathf.Clamp01(1f - row / 180f), 1.4f)));
            Write("bar", 4, 256, (column, row) => Color.Lerp(new Color32(6, 6, 8, 255), new Color32(23, 21, 28, 255), row / 255f));
            Write("rule", 1024, 8, RulePixel);
            Write("socket", 320, 320, SocketPixel);
            Color fill = new Color32(18, 17, 24, 255), stroke = new Color32(184, 135, 59, 255);
            Write("pill", 256, 128, (column, row) => RoundedRect(column, row, 256, 128, 63.5f, fill, stroke, 3f));
            Write("ring", 128, 128, (column, row) => RoundedRect(column, row, 128, 128, 63.5f, new Color32(28, 24, 32, 255), new Color32(232, 199, 122, 255), 3f));
            Write("card", 128, 128, (column, row) => RoundedRect(column, row, 128, 128, 18f, new Color32(14, 12, 18, 235), new Color32(150, 112, 52, 255), 2f));
            WriteCardTextures();
            WriteTreasuryTextures();
            WriteEmeraldTextures();
            AssetDatabase.Refresh();
        }

        private static Color GlowPixel(int column, int row)
        {
            float distance = Vector2.Distance(new Vector2(column, row), new Vector2(127.5f, 127.5f)) / 128f;
            return new Color(1f, 1f, 1f, Mathf.Pow(Mathf.Clamp01(1f - distance), 2.2f));
        }

        // A bright core with a warm halo, for paylines
        private static Color LinePixel(int column, int row)
        {
            float distance = Mathf.Abs(row - 11.5f) / 12f;
            float core = Mathf.Clamp01(1f - distance * 4f);
            float halo = Mathf.Pow(Mathf.Clamp01(1f - distance), 2f) * 0.55f;
            return new Color(1f, 1f - 0.15f * (1f - core), 1f - 0.4f * (1f - core), Mathf.Max(core, halo));
        }

        private static Color VignettePixel(int column, int row)
        {
            float dx = (column - 255.5f) / 256f, dy = (row - 143.5f) / 144f;
            float distance = Mathf.Sqrt(dx * dx + dy * dy) / 1.41f;
            return new Color(0.01f, 0.01f, 0.015f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.45f, 1f, distance)) * 0.82f);
        }

        private static Color RaysPixel(int column, int row)
        {
            var position = new Vector2(column - 511.5f, row - 511.5f);
            float radialDistance = position.magnitude / 512f;
            float ray = Mathf.Pow(Mathf.Abs(Mathf.Sin(Mathf.Atan2(position.y, position.x) * 9f)), 6f);
            return new Color(1f, 0.86f, 0.52f, ray * Mathf.Clamp01(1f - radialDistance) * Mathf.Clamp01(radialDistance * 6f) * 0.55f);
        }

        // A gold rule, brightest in the middle, fading at its ends
        private static Color RulePixel(int column, int row)
        {
            float horizontal = column / 1023f;
            float ends = Mathf.SmoothStep(0f, 1f, Mathf.Min(horizontal, 1f - horizontal) * 8f);
            float centre = Mathf.Lerp(0.72f, 1f, 1f - Mathf.Abs(horizontal - 0.5f) * 2f);
            Color gold = Color.Lerp(new Color32(184, 135, 59, 255), new Color32(255, 241, 193, 255), centre - 0.72f);
            gold.a = ends * Mathf.Clamp01(1f - Mathf.Abs(row - 3.5f) / 4f);
            return gold;
        }

        // A dark disc in a gold ring that fades towards the bottom, with a soft glow around
        private static Color SocketPixel(int column, int row)
        {
            const float radius = 122f;
            float distance = Vector2.Distance(new Vector2(column + 0.5f, row + 0.5f), new Vector2(160f, 160f));
            if (distance > radius + 1f)
            {
                return distance < radius + 36f ? new Color(0.91f, 0.78f, 0.48f, Mathf.Pow(Mathf.Clamp01(1f - (distance - radius) / 36f), 2f) * 0.28f) : Color.clear;
            }

            float top = Mathf.Clamp01((row - 40f) / 240f);
            Color ring = Color.Lerp(new Color(0.48f, 0.33f, 0.09f, 0.25f), new Color(1f, 0.945f, 0.757f, 1f), top);
            Color color = distance > radius - 2.5f ? ring : (Color)new Color32(10, 9, 13, 255);
            color.a *= Mathf.Clamp01(radius + 1f - distance);
            return color;
        }

        // A rounded rectangle with a stroke, antialiased
        private static Color RoundedRect(int column, int row, int rectWidth, int rectHeight, float radius, Color fill, Color stroke, float strokeWidth)
        {
            float px = column + 0.5f, py = row + 0.5f;
            float cx = Mathf.Clamp(px, radius, rectWidth - radius), cy = Mathf.Clamp(py, radius, rectHeight - radius);
            float distance = radius - Vector2.Distance(new Vector2(px, py), new Vector2(cx, cy)); // distance inside the edge
            if (distance < 0f)
            {
                return Color.clear;
            }

            float edge = Mathf.Clamp01(distance);
            Color color = distance < strokeWidth ? stroke : Color.Lerp(stroke, fill, Mathf.Clamp01(distance - strokeWidth));
            color.a *= edge;
            return color;
        }

        // Jagged glowing fractures running out from near the centre of a 128 x 128 seal
        private static void WriteCrack(int stage)
        {
            var random = new System.Random(stage * 7919);
            var segments = new System.Collections.Generic.List<(Vector2 from, Vector2 to)>();
            float[][] angles = { new[] { 25f, 150f, 268f }, new[] { 92f, 205f, 330f }, new[] { 55f, 120f, 238f, 300f } };
            var centre = new Vector2(64f, 64f);
            foreach (float degrees in angles[stage - 1])
            {
                float angle = degrees * Mathf.Deg2Rad;
                float start = stage == 3 ? 22f : 5f;
                float length = stage == 3 ? 30f : 54f;
                Vector2 branchFrom = centre + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * start;
                for (int index = 1; index <= 5; index++)
                {
                    float branchAngle = angle + (float)(random.NextDouble() - 0.5) * 0.9f;
                    float branchRadius = start + length * index / 5f;
                    Vector2 branchTo = centre + new Vector2(Mathf.Cos(branchAngle), Mathf.Sin(branchAngle)) * branchRadius;
                    segments.Add((branchFrom, branchTo));
                    branchFrom = branchTo;
                }
            }
            Write("crack_" + stage, 128, 128, (column, row) =>
            {
                var point = new Vector2(column + 0.5f, row + 0.5f);
                float distance = float.MaxValue;
                foreach (var (segmentStart, segmentEnd) in segments)
                {
                    Vector2 ab = segmentEnd - segmentStart;
                    float time = Mathf.Clamp01(Vector2.Dot(point - segmentStart, ab) / ab.sqrMagnitude);
                    distance = Mathf.Min(distance, Vector2.Distance(point, segmentStart + ab * time));
                }
                float core = Mathf.Clamp01(1.4f - distance * 0.8f);
                float halo = Mathf.Exp(-distance / 2.5f) * 0.45f;
                return new Color(1f, 1f, 1f, Mathf.Max(core, halo));
            });
        }

        private static void Write(string name, int width, int height, System.Func<int, int, Color> pixel)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            for (int row = 0; row < height; row++)
            {
                for (int column = 0; column < width; column++)
                {
                    texture.SetPixel(column, row, pixel(column, row));
                }
            }

            texture.Apply();
            File.WriteAllBytes(Generated + name + ".png", texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
        }
        #endregion generated textures

        private static void EnsureFolder(string path)
        {
            path = path.TrimEnd('/');
            if (AssetDatabase.IsValidFolder(path))
            {
                return;
            }

            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
