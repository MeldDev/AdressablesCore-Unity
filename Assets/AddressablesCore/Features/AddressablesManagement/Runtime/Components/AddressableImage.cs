using System;
using System.Threading;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.UI;

namespace MeldDev.AddressablesCore.Components
{
    public class AddressableImage : Image
    {
        [SerializeField] private bool _doNotDisableOnLoad;

        private bool _wasEnabled;
        private bool _disabledForLoad;
        private bool _isWaitingForLoadCompletion;
        private IAddressablesCoreLogger _logger;
        private AssetReferenceLoader<Sprite> _spriteLoader;
        private AssetReferenceLoader<Material> _materialLoader;
        private CancellationTokenSource _destroyCancellation;

        public bool IsLoading => _spriteLoader?.IsLoading ?? false;
        public Action OnLoadCompletedEvent { get; set; }

        public void Initialize(IAddressableAssetProvider assetProvider, IAddressablesCoreLogger logger = null)
        {
            _logger = logger ?? NullAddressablesCoreLogger.Instance;
            _destroyCancellation ??= new CancellationTokenSource();

            _spriteLoader?.Dispose();
            _materialLoader?.Dispose();

            _spriteLoader = new AssetReferenceLoader<Sprite>(
                assetProvider,
                SetSpriteInternal,
                OnLoadStarted,
                OnLoadFailed,
                _destroyCancellation.Token);

            _materialLoader = new AssetReferenceLoader<Material>(
                assetProvider,
                SetMaterialInternal,
                OnLoadStarted,
                OnLoadFailed,
                _destroyCancellation.Token);
        }

        public void SetReference(AssetReferenceT<Sprite> assetReference)
        {
            EnsureInitialized();
            _spriteLoader.SetReference(assetReference);
        }

        public void SetReferenceMaterial(AssetReferenceT<Material> assetReference)
        {
            EnsureInitialized();
            _materialLoader.SetReference(assetReference);
        }

        public void ClearReference()
        {
            _spriteLoader?.Clear();
            _materialLoader?.Clear();
            sprite = null;
            material = null;
            _isWaitingForLoadCompletion = false;
            RestoreEnabled();
        }

        private void EnsureInitialized()
        {
            if (_spriteLoader == null || _materialLoader == null)
                throw new InvalidOperationException($"{nameof(AddressableImage)} must be initialized before use.");
        }

        private void OnLoadStarted()
        {
            if (_isWaitingForLoadCompletion)
                return;

            _isWaitingForLoadCompletion = true;

            if (_doNotDisableOnLoad || !enabled)
                return;

            _wasEnabled = enabled;
            enabled = false;
            _disabledForLoad = true;
        }

        private void RestoreEnabled()
        {
            if (!_disabledForLoad)
                return;

            enabled = _wasEnabled;
            _disabledForLoad = false;
        }

        private void OnLoadFailed(Exception exception)
        {
            _logger.Error(exception.ToString());
            TryFinishLoading();
        }

        private void SetSpriteInternal(Sprite loadedSprite)
        {
            if (this == null || gameObject == null)
                return;

            sprite = loadedSprite;
            TryFinishLoading();
        }

        private void SetMaterialInternal(Material loadedMaterial)
        {
            if (this == null || gameObject == null)
                return;

            material = loadedMaterial;
            TryFinishLoading();
        }

        private void TryFinishLoading()
        {
            if (_spriteLoader?.IsLoading == true)
                return;

            if (_materialLoader?.IsLoading == true)
                return;

            _isWaitingForLoadCompletion = false;
            RestoreEnabled();
            OnLoadCompletedEvent?.Invoke();
        }

        protected override void OnDestroy()
        {
            _destroyCancellation?.Cancel();
            _destroyCancellation?.Dispose();
            _spriteLoader?.Dispose();
            _materialLoader?.Dispose();
            base.OnDestroy();
        }
    }
}
