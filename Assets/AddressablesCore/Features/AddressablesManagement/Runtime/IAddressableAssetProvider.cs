using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.AddressableAssets;

namespace MeldDev.AddressablesCore
{
    public interface IAddressableAssetProvider
    {
        Task<T> LoadAsync<T>(AssetReference assetReference) where T : Object;
        Task<T> AcquireAsync<T>(AssetReference assetReference) where T : Object;
        Task<T> LoadComponentAsync<T>(AssetReference assetReference) where T : Component;
        Task<T> AcquireComponentAsync<T>(AssetReference assetReference) where T : Component;
        T GetLoaded<T>(AssetReference assetReference) where T : Object;
        T GetLoadedComponent<T>(AssetReference assetReference) where T : Component;
        bool IsLoaded(AssetReference assetReference);
        void Release(AssetReference assetReference);
    }
}
