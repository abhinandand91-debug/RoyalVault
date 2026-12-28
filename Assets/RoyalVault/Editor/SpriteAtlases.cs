using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.U2D;
using UnityEngine;
using UnityEngine.U2D;

namespace RoyalVault.EditorTools
{
    // Packs sprites that are drawn one after another into shared atlases, so each group is one draw: the reel symbols (still
    // and blurred), the Emerald and Noir frame, spin wheel and win strip, and the Emerald guardian's body parts
    public static class SpriteAtlases
    {
        private const string PublicAtlases = "Assets/RoyalVault/Art/Atlases";
        private const string PrivateArt = "Assets/RoyalVault/Art.Private";
        private const string SymbolArt = "Assets/RoyalVault/Art/Symbols";
        private const string EmeraldSymbolArt = "Assets/RoyalVault/Art/Emerald/Symbols";
        private const string NoirArt = "Assets/RoyalVault/Art/Noir/";
        private const string GeneratedArt = "Assets/RoyalVault/Art/Generated/";
        private const string RigArt = PrivateArt + "/Characters/Emerald/Rig";
        private const int Padding = 8;
        private const int PageSize = 2048;

        [MenuItem("Royal Vault/Pack Sprite Atlases")]
        public static void Pack()
        {
            EditorSettings.spritePackerMode = SpritePackerMode.SpriteAtlasV2;
            SetMeshType(SymbolArt, SpriteMeshType.FullRect);
            Create(PublicAtlases, "Symbols", Sprites(SymbolArt));
            Create(PublicAtlases, "SymbolsBlur", Sprites(SymbolArt + "/Blur"));
            if (AssetDatabase.IsValidFolder(EmeraldSymbolArt))
            {
                SetMeshType(EmeraldSymbolArt, SpriteMeshType.FullRect);
                Create(PublicAtlases, "EmeraldSymbols", Sprites(EmeraldSymbolArt));
                Create(PublicAtlases, "EmeraldSymbolsBlur", Sprites(EmeraldSymbolArt + "/Blur"));
                Create(PublicAtlases, "EmeraldInterface", EmeraldInterface());
            }

            if (AssetDatabase.IsValidFolder(NoirArt + "Symbols"))
            {
                Create(PublicAtlases, "NoirSymbols", Sprites(NoirArt + "Symbols"));
                Create(PublicAtlases, "NoirSymbolsBlur", Sprites(NoirArt + "Symbols/Blur"));
                Create(PublicAtlases, "NoirInterface", NoirInterface());
            }

            // the licensed parts and their atlas both stay out of the repository
            if (AssetDatabase.IsValidFolder(RigArt))
            {
                Create(PrivateArt + "/Atlases", "EmeraldGuardian", Sprites(RigArt));
            }

            // baked animation frames stay plain rectangles: tight outlines would rebuild thousands of vertices each frame
            foreach (string folder in AnimationFolders())
            {
                SetMeshType(folder, SpriteMeshType.FullRect);
            }
        }

        // The frame, the spin wheel and the win strip. The spin button's disc stays out: its shine is placed by the
        // texture's own coordinates.
        private static Object[] EmeraldInterface()
        {
            return Textures("Assets/RoyalVault/Art/Emerald/Environment/reel_housing.png", GeneratedArt + "window_shadow.png",
                            GeneratedArt + "spin_shadow.png", GeneratedArt + "spin_rotor.png", GeneratedArt + "spin_light.png",
                            GeneratedArt + "emerald_plaque.png", GeneratedArt + "emerald_plaque_edge.png");
        }

        private static Object[] NoirInterface()
        {
            const string ui = NoirArt + "UI/";
            return Textures(NoirArt + "Environment/reel_housing.png", ui + "window_shadow.png", ui + "spin_shadow.png", ui + "spin_rotor.png",
                            ui + "spin_light.png", ui + "plaque.png", ui + "plaque_edge.png");
        }

        private static Object[] Textures(params string[] paths)
        {
            var textures = new Object[paths.Length];
            for (int index = 0; index < paths.Length; index++)
            {
                textures[index] = AssetDatabase.LoadAssetAtPath<Texture2D>(paths[index]);
            }

            return textures;
        }

        // Every folder of baked frames: the characters and the animated symbols
        private static string[] AnimationFolders()
        {
            var folders = new List<string>();
            foreach (string parent in new[] { PrivateArt + "/Characters", PrivateArt + "/Symbols" })
            {
                if (AssetDatabase.IsValidFolder(parent))
                {
                    folders.AddRange(AssetDatabase.GetSubFolders(parent));
                }
            }

            return folders.ToArray();
        }

        // Plain rectangles keep vertex counts low; 504 px symbols with 8 px padding fill a 2048 page exactly
        private static void SetMeshType(string folder, SpriteMeshType type)
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { folder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                if (settings.spriteMeshType == type)
                {
                    continue;
                }

                settings.spriteMeshType = type;
                importer.SetTextureSettings(settings);
                importer.SaveAndReimport();
            }
        }

        // Still symbols and their motion-blur copies get separate atlases: reels show one set or the other
        private static Object[] Sprites(string folder)
        {
            var sprites = new List<Object>();
            foreach (string path in Directory.GetFiles(folder, "*.png"))
            {
                sprites.Add(AssetDatabase.LoadAssetAtPath<Texture2D>(path.Replace('\\', '/')));
            }

            return sprites.ToArray();
        }

        private static void Create(string atlasFolder, string name, Object[] packables)
        {
            Directory.CreateDirectory(atlasFolder);
            AssetDatabase.Refresh();
            string path = atlasFolder + "/" + name + ".spriteatlasv2";
            if (AssetImporter.GetAtPath(path) == null)
            {
                var atlas = new SpriteAtlasAsset();
                atlas.Add(packables);
                SpriteAtlasAsset.Save(atlas, path);
                AssetDatabase.ImportAsset(path);
            }

            Configure((SpriteAtlasImporter)AssetImporter.GetAtPath(path));
        }

        private static void Configure(SpriteAtlasImporter importer)
        {
            importer.includeInBuild = true;
            importer.packingSettings = new SpriteAtlasPackingSettings
            {
                enableRotation = false,
                enableTightPacking = false,
                padding = Padding,
            };
            importer.textureSettings = new SpriteAtlasTextureSettings
            {
                generateMipMaps = false,
                readable = false,
                sRGB = true,
                filterMode = FilterMode.Bilinear,
            };
            importer.SetPlatformSettings(Platform("Standalone", TextureImporterFormat.BC7));
            importer.SetPlatformSettings(Platform("Android", TextureImporterFormat.ASTC_4x4));
            importer.SetPlatformSettings(Platform("iPhone", TextureImporterFormat.ASTC_4x4));
            importer.SaveAndReimport();
        }

        private static TextureImporterPlatformSettings Platform(string name, TextureImporterFormat format)
        {
            return new TextureImporterPlatformSettings
            {
                name = name,
                overridden = true,
                maxTextureSize = PageSize,
                format = format,
                textureCompression = TextureImporterCompression.CompressedHQ,
                compressionQuality = 100,
            };
        }
    }
}
