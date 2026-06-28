using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AddressableAssets;

namespace MeldDev.AddressablesCore.Configs
{
    [CreateAssetMenu(menuName = "MeldDev/Addressables Core/Config Catalog", fileName = nameof(AddressableConfigsCatalog))]
    public sealed class AddressableConfigsCatalog : ScriptableObject
    {
        [SerializeField] private List<Entry> _entries = new();

        public AssetReferenceT<T> GetReferenceFor<T>() where T : ScriptableObject
        {
            var requestedType = typeof(T);
            var matches = _entries
                .Where(entry => entry != null && entry.HasReference && entry.ConfigType == requestedType.AssemblyQualifiedName)
                .ToArray();

            if (matches.Length == 1)
                return new AssetReferenceT<T>(matches[0].Reference.AssetGUID);

            if (matches.Length > 1)
                throw new InvalidOperationException(
                    $"Addressable config mapping for type '{requestedType.FullName}' is duplicated in {nameof(AddressableConfigsCatalog)}.");

            throw new InvalidOperationException(
                $"Addressable config mapping for type '{requestedType.FullName}' is missing in {nameof(AddressableConfigsCatalog)}.");
        }

        [Serializable]
        private sealed class Entry
        {
            [SerializeField] private string _configType;
            [SerializeField] private AssetReference _reference;

            public string ConfigType => _configType;
            public AssetReference Reference => _reference;
            public bool HasReference => _reference != null && string.IsNullOrEmpty(_reference.AssetGUID) == false;

#if UNITY_EDITOR
            public void RefreshTypeFromReference()
            {
                if (_reference == null || string.IsNullOrEmpty(_reference.AssetGUID))
                    return;

                var path = UnityEditor.AssetDatabase.GUIDToAssetPath(_reference.AssetGUID);
                var asset = UnityEditor.AssetDatabase.LoadAssetAtPath<ScriptableObject>(path);
                if (asset != null)
                    _configType = asset.GetType().AssemblyQualifiedName;
            }
#endif
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            foreach (var entry in _entries)
                entry?.RefreshTypeFromReference();

            var duplicates = _entries
                .Where(entry => entry != null && string.IsNullOrEmpty(entry.ConfigType) == false)
                .GroupBy(entry => entry.ConfigType)
                .Where(group => group.Count() > 1)
                .Select(group => group.Key)
                .ToArray();

            if (duplicates.Length > 0)
                Debug.LogWarning(
                    $"{nameof(AddressableConfigsCatalog)} contains duplicate config mappings: {string.Join(", ", duplicates)}",
                    this);
        }
#endif
    }
}
