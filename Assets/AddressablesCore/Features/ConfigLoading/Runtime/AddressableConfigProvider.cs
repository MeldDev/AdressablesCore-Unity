using System;
using System.Threading.Tasks;
using MeldDev.AddressablesCore.Configs;
using UnityEngine;

namespace MeldDev.AddressablesCore
{
    public sealed class AddressableConfigProvider : IAddressableConfigProvider
    {
        private readonly AddressableConfigsCatalog _catalog;
        private readonly IAddressableAssetProvider _assetProvider;
        private readonly IAddressablesCoreLogger _logger;

        public AddressableConfigProvider(
            AddressableConfigsCatalog catalog,
            IAddressableAssetProvider assetProvider,
            IAddressablesCoreLogger logger = null)
        {
            _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
            _assetProvider = assetProvider ?? throw new ArgumentNullException(nameof(assetProvider));
            _logger = logger ?? NullAddressablesCoreLogger.Instance;
        }

        public Task<T> LoadAsync<T>() where T : ScriptableObject
        {
            _logger.Log($"Loading config '{typeof(T).Name}'.");
            return _assetProvider.LoadAsync<T>(_catalog.GetReferenceFor<T>());
        }

        public T GetLoaded<T>() where T : ScriptableObject
        {
            return _assetProvider.GetLoaded<T>(_catalog.GetReferenceFor<T>());
        }

        public bool IsLoaded<T>() where T : ScriptableObject
        {
            return _assetProvider.IsLoaded(_catalog.GetReferenceFor<T>());
        }
    }
}
