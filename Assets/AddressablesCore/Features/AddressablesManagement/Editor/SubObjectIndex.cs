using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.U2D;
using UnityEngine.U2D;

namespace MeldDev.AddressablesCore.Editor
{
    public sealed class SubObjectIndex
    {
        private readonly Dictionary<string, HashSet<string>> _namesByAssetPath = new();

        public bool Contains(string assetPath, string subObjectName)
        {
            if (string.IsNullOrEmpty(subObjectName))
                return true;

            if (!_namesByAssetPath.TryGetValue(assetPath, out var names))
            {
                names = BuildNames(assetPath);
                _namesByAssetPath[assetPath] = names;
            }

            return names.Contains(subObjectName);
        }

        private static HashSet<string> BuildNames(string assetPath)
        {
            var names = new HashSet<string>();
            AddSpriteNames(assetPath, names);

            var mainAsset = AssetDatabase.LoadMainAssetAtPath(assetPath);
            if (mainAsset is SpriteAtlas atlas)
                AddAtlasSpriteNames(atlas, names);

            return names;
        }

        private static void AddAtlasSpriteNames(SpriteAtlas atlas, HashSet<string> names)
        {
            foreach (var packable in SpriteAtlasExtensions.GetPackables(atlas))
            {
                if (packable == null)
                    continue;

                var packablePath = AssetDatabase.GetAssetPath(packable);
                if (string.IsNullOrEmpty(packablePath))
                    continue;

                if (AssetDatabase.IsValidFolder(packablePath))
                {
                    foreach (var guid in AssetDatabase.FindAssets("t:Sprite", new[] { packablePath }))
                        AddSpriteNames(AssetDatabase.GUIDToAssetPath(guid), names);
                }
                else
                {
                    AddSpriteNames(packablePath, names);
                }
            }
        }

        private static void AddSpriteNames(string spritePath, HashSet<string> names)
        {
            names.Add(Path.GetFileNameWithoutExtension(spritePath));

            foreach (var representation in AssetDatabase.LoadAllAssetRepresentationsAtPath(spritePath))
            {
                if (representation != null)
                    names.Add(representation.name);
            }
        }
    }
}
