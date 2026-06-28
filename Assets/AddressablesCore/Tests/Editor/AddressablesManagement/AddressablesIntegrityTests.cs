using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using MeldDev.AddressablesCore.Editor;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;

namespace MeldDev.AddressablesCore.Tests.Editor
{
    public sealed class AddressablesIntegrityTests
    {
        [Test]
        public void AllEntries_ResolveToExistingAssets()
        {
            var settings = AddressableAssetSettingsDefaultObject.Settings;
            if (settings == null)
                Assert.Ignore("Addressables settings are not created in this project yet.");

            var errors = new List<string>();

            foreach (var group in settings.groups)
            {
                if (group == null)
                    continue;

                foreach (var entry in group.entries)
                {
                    var path = AssetDatabase.GUIDToAssetPath(entry.guid);
                    if (string.IsNullOrEmpty(path))
                        errors.Add($"[{group.Name}] address '{entry.address}' GUID {entry.guid} -> missing asset.");
                }
            }

            Assert.That(errors, Is.Empty, string.Join("\n", errors));
        }

        [Test]
        public void Addresses_AreUnique()
        {
            var settings = AddressableAssetSettingsDefaultObject.Settings;
            if (settings == null)
                Assert.Ignore("Addressables settings are not created in this project yet.");

            var byAddress = new Dictionary<string, List<string>>();

            foreach (var group in settings.groups)
            {
                if (group == null)
                    continue;

                foreach (var entry in group.entries)
                {
                    if (!byAddress.TryGetValue(entry.address, out var owners))
                    {
                        owners = new List<string>();
                        byAddress[entry.address] = owners;
                    }

                    owners.Add(AssetDatabase.GUIDToAssetPath(entry.guid));
                }
            }

            var duplicates = byAddress
                .Where(pair => pair.Value.Count > 1)
                .Select(pair => $"address '{pair.Key}' shared by:\n  {string.Join("\n  ", pair.Value)}")
                .ToList();

            Assert.That(duplicates, Is.Empty, string.Join("\n", duplicates));
        }

        [Test]
        public void AllAssetReferences_ResolveToExistingAssets()
        {
            var usages = AddressableReferenceCollector.CollectAll();
            var errors = new List<string>();

            foreach (var usage in usages)
            {
                var path = AssetDatabase.GUIDToAssetPath(usage.AssetGuid);
                if (string.IsNullOrEmpty(path))
                    errors.Add($"{usage.OwnerPath} -> dead GUID {usage.AssetGuid}.");
            }

            Assert.That(errors, Is.Empty, string.Join("\n", errors));
        }

        [Test]
        public void AllNamedSubObjects_Resolve()
        {
            var usages = AddressableReferenceCollector.CollectAll();
            var subObjectIndex = new SubObjectIndex();
            var errors = new List<string>();

            foreach (var usage in usages)
            {
                if (string.IsNullOrEmpty(usage.SubObjectName))
                    continue;

                var path = AssetDatabase.GUIDToAssetPath(usage.AssetGuid);
                if (string.IsNullOrEmpty(path))
                    continue;

                if (!subObjectIndex.Contains(path, usage.SubObjectName))
                    errors.Add($"{usage.OwnerPath} -> sub '{usage.SubObjectName}' not found in {path}.");
            }

            Assert.That(errors, Is.Empty, string.Join("\n", errors));
        }
    }
}
