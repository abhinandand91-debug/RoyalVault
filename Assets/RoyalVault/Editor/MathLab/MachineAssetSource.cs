using System.Collections.Generic;
using RoyalVault.Unity;
using SlotKit;
using SlotMathLab;
using UnityEditor;

namespace RoyalVault.EditorTools.MathLab
{
    // A machine asset as the dashboard reads it: a snapshot taken on the main thread, then described by the SlotKit
    // adapters on any thread. The game's own Validate runs first, so a broken asset reports its problems.
    public sealed class MachineAssetSource : IMachineMathSource, IFeatureRulesSource
    {
        private readonly MachineDefinition definition;
        private readonly List<string> problems;

        private MachineAssetSource(MachineDefinition definition, List<string> problems)
        {
            this.definition = definition;
            this.problems = problems;
        }

        public MachineModel Describe()
        {
            ThrowIfInvalid();
            return new SlotKitMachineSource(definition).Describe();
        }

        public FeatureRules DescribeFeatures()
        {
            ThrowIfInvalid();
            return new SlotKitFeatureSource(definition).DescribeFeatures();
        }

        private void ThrowIfInvalid()
        {
            if (problems.Count > 0)
            {
                throw new MathInputException(problems);
            }
        }

        public static MachineEntry Entry(MachineDefinitionAsset asset, string path)
        {
            MachineDefinition definition = asset.ToDefinition();
            var source = new MachineAssetSource(definition, definition.Validate());
            return new MachineEntry($"{asset.machineName} ({System.IO.Path.GetFileNameWithoutExtension(path)})", source, source);
        }

        // Every machine asset in the project, in path order
        public static List<MachineEntry> FindAll()
        {
            var entries = new List<MachineEntry>();
            var paths = new List<string>();
            foreach (string guid in AssetDatabase.FindAssets("t:" + nameof(MachineDefinitionAsset)))
            {
                paths.Add(AssetDatabase.GUIDToAssetPath(guid));
            }

            paths.Sort(System.StringComparer.Ordinal);
            MoveGameMachineFirst(paths);
            foreach (string path in paths)
            {
                var asset = AssetDatabase.LoadAssetAtPath<MachineDefinitionAsset>(path);
                if (asset != null)
                {
                    entries.Add(Entry(asset, path));
                }
            }

            return entries;
        }

        // The machine the game prefab (in the game folder) actually plays goes first, so the dashboard opens on it
        private static void MoveGameMachineFirst(List<string> paths)
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/RoyalVault" }))
            {
                var prefab = AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(AssetDatabase.GUIDToAssetPath(guid));
                GameBootstrap game = prefab != null ? prefab.GetComponentInChildren<GameBootstrap>(true) : null;
                if (game == null || game.MachineAsset == null)
                {
                    continue;
                }

                string path = AssetDatabase.GetAssetPath(game.MachineAsset);
                if (paths.Remove(path))
                {
                    paths.Insert(0, path);
                }

                return;
            }
        }
    }
}
