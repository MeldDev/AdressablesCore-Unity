using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.AddressableAssets;
using Object = UnityEngine.Object;

namespace MeldDev.AddressablesCore
{
    public sealed class AddressableAssetProvider : IAddressableAssetProvider
    {
        private readonly IAddressablesLoader _addressablesLoader;
        private readonly IAddressablesCoreLogger _logger;
        private readonly Dictionary<string, Object> _loadedAssetsByUntypedKey = new();
        private readonly Dictionary<string, UnityEngine.ResourceManagement.AsyncOperations.AsyncOperationHandle> _assetHandlesByUntypedKey = new();
        private readonly Dictionary<string, Object> _typedAssets = new();
        private readonly Dictionary<string, Component> _loadedComponents = new();
        private readonly Dictionary<string, Task<Object>> _loadingTasksByUntypedKey = new();
        private readonly Dictionary<string, int> _manualRefCountsByUntypedKey = new();

        public AddressableAssetProvider(IAddressablesLoader addressablesLoader, IAddressablesCoreLogger logger = null)
        {
            _addressablesLoader = addressablesLoader ?? throw new ArgumentNullException(nameof(addressablesLoader));
            _logger = logger ?? NullAddressablesCoreLogger.Instance;
        }

        public async Task<T> LoadAsync<T>(AssetReference assetReference) where T : Object
        {
            var untypedKey = GetUntypedCacheKey(assetReference);
            var typedKey = GetTypedCacheKey<T>(untypedKey);

            if (_typedAssets.TryGetValue(typedKey, out var typedAsset))
            {
                _logger.Log($"Cache hit for '{typedKey}'.");
                return typedAsset as T;
            }

            if (_loadedAssetsByUntypedKey.TryGetValue(untypedKey, out var loadedAsset))
            {
                _logger.Log($"Untyped cache hit for '{untypedKey}'.");
                return CacheTypedAsset<T>(loadedAsset, typedKey, untypedKey);
            }

            if (_loadingTasksByUntypedKey.TryGetValue(untypedKey, out var loadingTask))
            {
                _logger.Log($"Awaiting already running load for '{untypedKey}'.");
                return await AwaitAndCacheTypedResult<T>(loadingTask, typedKey, untypedKey);
            }

            var loadTask = LoadAndCacheAsync<T>(assetReference, untypedKey);
            _loadingTasksByUntypedKey[untypedKey] = loadTask;

            try
            {
                return await AwaitAndCacheTypedResult<T>(loadTask, typedKey, untypedKey);
            }
            finally
            {
                _loadingTasksByUntypedKey.Remove(untypedKey);
            }
        }

        public async Task<T> AcquireAsync<T>(AssetReference assetReference) where T : Object
        {
            var loadedAsset = await LoadAsync<T>(assetReference);
            Retain(assetReference);
            return loadedAsset;
        }

        public async Task<T> LoadComponentAsync<T>(AssetReference assetReference) where T : Component
        {
            var cacheKey = GetComponentCacheKey<T>(assetReference);
            if (_loadedComponents.TryGetValue(cacheKey, out var loadedComponent))
                return loadedComponent as T;

            var prefab = await LoadAsync<GameObject>(assetReference);
            var component = ExtractComponent<T>(prefab, cacheKey);
            _loadedComponents[cacheKey] = component;
            return component;
        }

        public async Task<T> AcquireComponentAsync<T>(AssetReference assetReference) where T : Component
        {
            var loadedComponent = await LoadComponentAsync<T>(assetReference);
            Retain(assetReference);
            return loadedComponent;
        }

        public T GetLoaded<T>(AssetReference assetReference) where T : Object
        {
            var untypedKey = GetUntypedCacheKey(assetReference);
            var typedKey = GetTypedCacheKey<T>(untypedKey);

            if (_typedAssets.TryGetValue(typedKey, out var typedAsset))
                return typedAsset as T;

            if (_loadedAssetsByUntypedKey.TryGetValue(untypedKey, out var loadedAsset))
                return CacheTypedAsset<T>(loadedAsset, typedKey, untypedKey);

            throw new InvalidOperationException(
                $"Asset '{typedKey}' was requested before preload. Load it asynchronously before synchronous access.");
        }

        public T GetLoadedComponent<T>(AssetReference assetReference) where T : Component
        {
            var cacheKey = GetComponentCacheKey<T>(assetReference);
            if (_loadedComponents.TryGetValue(cacheKey, out var loadedComponent))
                return loadedComponent as T;

            var prefab = GetLoaded<GameObject>(assetReference);
            var component = ExtractComponent<T>(prefab, cacheKey);
            _loadedComponents[cacheKey] = component;
            return component;
        }

        public bool IsLoaded(AssetReference assetReference)
        {
            return _loadedAssetsByUntypedKey.ContainsKey(GetUntypedCacheKey(assetReference));
        }

        public void Release(AssetReference assetReference)
        {
            var untypedKey = GetUntypedCacheKey(assetReference);
            if (!_manualRefCountsByUntypedKey.TryGetValue(untypedKey, out var refCount))
            {
                _logger.Warning($"Release ignored for '{untypedKey}'. Asset was not acquired manually.");
                return;
            }

            if (refCount > 1)
            {
                _manualRefCountsByUntypedKey[untypedKey] = refCount - 1;
                return;
            }

            _manualRefCountsByUntypedKey.Remove(untypedKey);
            ReleaseInternal(untypedKey);
        }

        private async Task<Object> LoadAndCacheAsync<T>(AssetReference assetReference, string untypedKey) where T : Object
        {
            var loadedAssetHandle = await _addressablesLoader.LoadAssetHandleAsync<T>(assetReference);
            _assetHandlesByUntypedKey[untypedKey] = loadedAssetHandle.OperationHandle;
            _loadedAssetsByUntypedKey[untypedKey] = loadedAssetHandle.Asset;
            _logger.Log($"Cached addressable asset '{untypedKey}'.");
            return loadedAssetHandle.Asset;
        }

        private async Task<T> AwaitAndCacheTypedResult<T>(Task<Object> loadingTask, string typedKey, string untypedKey) where T : Object
        {
            var loadedAsset = await loadingTask;
            return CacheTypedAsset<T>(loadedAsset, typedKey, untypedKey);
        }

        private T CacheTypedAsset<T>(Object loadedAsset, string typedKey, string untypedKey) where T : Object
        {
            if (loadedAsset is T typedAsset)
            {
                _typedAssets[typedKey] = typedAsset;
                return typedAsset;
            }

            throw new InvalidOperationException(
                $"Asset '{untypedKey}' was loaded as incompatible type. Requested '{typeof(T).Name}', actual '{loadedAsset?.GetType().Name ?? "null"}'.");
        }

        private void Retain(AssetReference assetReference)
        {
            var untypedKey = GetUntypedCacheKey(assetReference);
            _manualRefCountsByUntypedKey.TryGetValue(untypedKey, out var refCount);
            _manualRefCountsByUntypedKey[untypedKey] = refCount + 1;
            _logger.Log($"Retained '{untypedKey}'. RefCount={refCount + 1}.");
        }

        private static string GetTypedCacheKey<T>(string untypedKey) where T : Object
        {
            return $"{untypedKey}::{typeof(T).FullName}";
        }

        private static string GetUntypedCacheKey(AssetReference assetReference)
        {
            if (assetReference == null || assetReference.RuntimeKeyIsValid() == false)
                throw new InvalidOperationException("Addressable reference is null or invalid.");

            var runtimeKey = assetReference.RuntimeKey.ToString();
            var subObjectName = assetReference.SubObjectName;

            return string.IsNullOrEmpty(subObjectName)
                ? runtimeKey
                : $"{runtimeKey}[{subObjectName}]";
        }

        private static string GetComponentCacheKey<T>(AssetReference assetReference) where T : Component
        {
            return $"{GetUntypedCacheKey(assetReference)}::{typeof(T).FullName}";
        }

        private void ReleaseInternal(string untypedKey)
        {
            if (_assetHandlesByUntypedKey.Remove(untypedKey, out var handle))
                _addressablesLoader.Release(handle);

            _loadedAssetsByUntypedKey.Remove(untypedKey);
            RemoveCachedEntriesByPrefix(_typedAssets, untypedKey);
            RemoveCachedEntriesByPrefix(_loadedComponents, untypedKey);
            _logger.Log($"Released '{untypedKey}' from cache.");
        }

        private static void RemoveCachedEntriesByPrefix<TValue>(Dictionary<string, TValue> dictionary, string untypedKey)
        {
            var keysToRemove = new List<string>();

            foreach (var key in dictionary.Keys)
            {
                if (key.StartsWith(untypedKey + "::", StringComparison.Ordinal))
                    keysToRemove.Add(key);
            }

            foreach (var key in keysToRemove)
                dictionary.Remove(key);
        }

        private static T ExtractComponent<T>(GameObject prefab, string cacheKey) where T : Component
        {
            if (prefab == null)
                throw new InvalidOperationException($"Prefab '{cacheKey}' is null.");

            var component = prefab.GetComponent<T>();
            if (component != null)
                return component;

            throw new InvalidOperationException(
                $"Prefab '{cacheKey}' does not contain required root component '{typeof(T).Name}'.");
        }
    }
}
