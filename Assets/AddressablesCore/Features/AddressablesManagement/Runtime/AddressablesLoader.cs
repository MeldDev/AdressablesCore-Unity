using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.ResourceManagement.ResourceProviders;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace MeldDev.AddressablesCore
{
    public sealed class AddressablesLoader : IAddressablesLoader
    {
        private readonly Dictionary<Scene, SceneInstance> _loadedScenes = new();
        private readonly IAddressablesCoreLogger _logger;
        private readonly object _initializationLock = new();
        private Task _initializationTask;
        private bool _isInitialized;

        public AddressablesLoader(IAddressablesCoreLogger logger = null)
        {
            _logger = logger ?? NullAddressablesCoreLogger.Instance;
        }

        public Task InitializeAsync()
        {
            if (_isInitialized)
                return Task.CompletedTask;

            lock (_initializationLock)
            {
                if (_isInitialized)
                    return Task.CompletedTask;

                _initializationTask ??= InitializeInternalAsync();
                return _initializationTask;
            }
        }

        public async Task<AddressableAssetLoadHandle<T>> LoadAssetHandleAsync<T>(AssetReference assetReference) where T : Object
        {
            ValidateAssetReference<T>(assetReference);
            await InitializeAsync();

            _logger.Log($"Loading asset '{assetReference.RuntimeKey}' as '{typeof(T).Name}'.");
            var handle = UnityEngine.AddressableAssets.Addressables.LoadAssetAsync<T>(assetReference);
            await handle.Task;

            EnsureAssetLoadedSuccessfully(assetReference, handle);
            _logger.Log($"Loaded asset '{assetReference.RuntimeKey}' as '{typeof(T).Name}'.");
            return new AddressableAssetLoadHandle<T>(handle.Result, handle);
        }

        public async Task<T> LoadAssetAsync<T>(AssetReference assetReference) where T : Object
        {
            var loadedAsset = await LoadAssetHandleAsync<T>(assetReference);
            return loadedAsset.Asset;
        }

        public Task<GameObject> LoadGameObjectAsync(AssetReferenceGameObject assetReference)
        {
            return LoadAssetAsync<GameObject>(assetReference);
        }

        public async Task<Scene> LoadSceneAsync(AssetReference sceneReference, IProgress<float> progress = null)
        {
            if (sceneReference == null || sceneReference.RuntimeKeyIsValid() == false)
                throw new InvalidOperationException("Unable to load scene. Addressable reference is null or invalid.");

            await InitializeAsync();

            var loadHandle = UnityEngine.AddressableAssets.Addressables.LoadSceneAsync(sceneReference, LoadSceneMode.Additive, false);

            while (!loadHandle.IsDone)
            {
                progress?.Report(loadHandle.PercentComplete * 0.9f);
                await Task.Yield();
            }

            if (loadHandle.Status != AsyncOperationStatus.Succeeded)
            {
                var message = $"Unable to load scene. Key='{sceneReference.RuntimeKey}'. Status='{loadHandle.Status}'. Exception: {loadHandle.OperationException}";
                _logger.Error(message);

                if (loadHandle.IsValid())
                    UnityEngine.AddressableAssets.Addressables.Release(loadHandle);

                throw new InvalidOperationException(message, loadHandle.OperationException);
            }

            var sceneInstance = loadHandle.Result;
            var activateOperation = sceneInstance.ActivateAsync();

            while (!activateOperation.isDone)
            {
                progress?.Report(0.9f + 0.1f * activateOperation.progress);
                await Task.Yield();
            }

            progress?.Report(1f);
            _loadedScenes.Add(sceneInstance.Scene, sceneInstance);
            _logger.Log($"Loaded scene '{sceneInstance.Scene.name}'.");
            return sceneInstance.Scene;
        }

        public async Task UnloadSceneAsync(Scene scene)
        {
            if (!_loadedScenes.Remove(scene, out var sceneInstance))
                return;

            if (scene.IsValid())
                await UnityEngine.AddressableAssets.Addressables.UnloadSceneAsync(sceneInstance).Task;

            _logger.Log($"Unloaded scene '{scene.name}'.");
        }

        public void Release(AsyncOperationHandle handle)
        {
            if (handle.IsValid())
                UnityEngine.AddressableAssets.Addressables.Release(handle);
        }

        private async Task InitializeInternalAsync()
        {
            _logger.Log("Initializing Addressables.");
            var handle = UnityEngine.AddressableAssets.Addressables.InitializeAsync(false);

            try
            {
                await handle.Task;

                if (handle.Status != AsyncOperationStatus.Succeeded)
                {
                    var message = $"Unable to initialize Addressables. Status='{handle.Status}'. Exception: {handle.OperationException}";
                    _logger.Error(message);
                    throw new InvalidOperationException(message, handle.OperationException);
                }

                _isInitialized = true;
                _logger.Log("Addressables initialized.");
            }
            finally
            {
                if (handle.IsValid())
                    UnityEngine.AddressableAssets.Addressables.Release(handle);
            }
        }

        private static void ValidateAssetReference<T>(AssetReference assetReference) where T : Object
        {
            if (assetReference != null && assetReference.RuntimeKeyIsValid())
                return;

            throw new InvalidOperationException(
                $"Unable to load asset of type '{typeof(T).Name}'. Addressable reference is null or invalid.");
        }

        private void EnsureAssetLoadedSuccessfully<T>(AssetReference assetReference, AsyncOperationHandle<T> handle) where T : Object
        {
            if (handle.Status == AsyncOperationStatus.Succeeded)
                return;

            var message =
                $"Unable to load asset of type '{typeof(T).Name}'. Key='{assetReference.RuntimeKey}'. Status='{handle.Status}'. Exception: {handle.OperationException}";

            _logger.Error(message);

            if (handle.IsValid())
                UnityEngine.AddressableAssets.Addressables.Release(handle);

            throw new InvalidOperationException(message, handle.OperationException);
        }
    }
}
