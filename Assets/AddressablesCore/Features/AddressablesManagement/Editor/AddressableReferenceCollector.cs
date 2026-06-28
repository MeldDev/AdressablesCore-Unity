using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using UnityEngine;

namespace MeldDev.AddressablesCore.Editor
{
    public readonly struct AssetReferenceUsage
    {
        public AssetReferenceUsage(string ownerPath, string assetGuid, string subObjectName)
        {
            OwnerPath = ownerPath;
            AssetGuid = assetGuid;
            SubObjectName = subObjectName;
        }

        public string OwnerPath { get; }
        public string AssetGuid { get; }
        public string SubObjectName { get; }
    }

    public static class AddressableReferenceCollector
    {
        private static readonly Regex AssetGuidRegex = new(@"m_AssetGUID:\s*([0-9a-f]{32})", RegexOptions.Compiled);
        private static readonly Regex SubObjectNameRegex = new(@"m_SubObjectName:\s*(.*)$", RegexOptions.Compiled);
        private static readonly string[] Extensions = { "*.asset", "*.prefab", "*.unity" };
        private static readonly string[] ExcludedPathFragments = { "/Plugins/", "/Tests/" };

        public static List<AssetReferenceUsage> CollectAll()
        {
            var usages = new List<AssetReferenceUsage>();
            var assetsRoot = Application.dataPath;

            foreach (var extension in Extensions)
            {
                foreach (var file in Directory.EnumerateFiles(assetsRoot, extension, SearchOption.AllDirectories))
                {
                    var normalized = file.Replace('\\', '/');
                    if (IsExcluded(normalized))
                        continue;

                    ParseFile(normalized, assetsRoot, usages);
                }
            }

            return usages;
        }

        private static bool IsExcluded(string path)
        {
            foreach (var fragment in ExcludedPathFragments)
            {
                if (path.Contains(fragment))
                    return true;
            }

            return false;
        }

        private static void ParseFile(string fullPath, string assetsRoot, List<AssetReferenceUsage> usages)
        {
            var ownerPath = "Assets" + fullPath.Substring(assetsRoot.Length);
            string pendingGuid = null;

            foreach (var line in File.ReadLines(fullPath))
            {
                if (pendingGuid != null)
                {
                    var subMatch = SubObjectNameRegex.Match(line);
                    var subName = subMatch.Success ? NormalizeSubName(subMatch.Groups[1].Value) : string.Empty;
                    usages.Add(new AssetReferenceUsage(ownerPath, pendingGuid, subName));
                    pendingGuid = null;
                }

                var guidMatch = AssetGuidRegex.Match(line);
                if (guidMatch.Success)
                    pendingGuid = guidMatch.Groups[1].Value;
            }

            if (pendingGuid != null)
                usages.Add(new AssetReferenceUsage(ownerPath, pendingGuid, string.Empty));
        }

        private static string NormalizeSubName(string raw)
        {
            var trimmed = raw.Trim();
            return trimmed == "''" || trimmed == "\"\"" ? string.Empty : trimmed;
        }
    }
}
