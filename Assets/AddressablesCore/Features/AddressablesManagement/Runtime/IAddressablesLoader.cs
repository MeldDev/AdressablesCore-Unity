using System;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace MeldDev.AddressablesCore
{
    public interface IAddressablesLoader
    {
        Task InitializeAsync();
        Task<AddressableAssetLoadHandle<T>> LoadAssetHandleAsync<T>(AssetReference assetReference) where T : Object;
        Task<T> LoadAssetAsync<T>(AssetReference assetReference) where T : Object;
        Task<GameObject> LoadGameObjectAsync(AssetReferenceGameObject assetReference);
        Task<Scene> LoadSceneAsync(AssetReference sceneReference, IProgress<float> progress = null);
        Task UnloadSceneAsync(Scene scene);
        void Release(AsyncOperationHandle handle);
    }
}
