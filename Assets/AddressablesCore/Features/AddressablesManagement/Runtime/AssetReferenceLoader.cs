using System;
using System.Threading;
using System.Threading.Tasks;
using MeldDev.AddressablesCore.Internal;
using UnityEngine;
using UnityEngine.AddressableAssets;
using Object = UnityEngine.Object;

namespace MeldDev.AddressablesCore
{
    public sealed class AssetReferenceLoader<TObject> : IDisposable where TObject : Object
    {
        private readonly IAddressableAssetProvider _assetProvider;
        private readonly AsyncRequestGuard _requestGuard = new();
        private readonly Action<TObject> _onLoadCompleted;
        private readonly Action _onLoadStarted;
        private readonly Action<Exception> _onLoadFailed;

        private CancellationToken _lifetimeToken;
        private AssetReferenceT<TObject> _currentReference;
        private TObject _loadedObject;
        private bool _disposed;

        public AssetReferenceLoader(
            IAddressableAssetProvider assetProvider,
            Action<TObject> onLoadCompleted,
            Action onLoadStarted = null,
            Action<Exception> onLoadFailed = null,
            CancellationToken lifetimeToken = default)
        {
            _assetProvider = assetProvider ?? throw new ArgumentNullException(nameof(assetProvider));
            _onLoadCompleted = onLoadCompleted;
            _onLoadStarted = onLoadStarted;
            _onLoadFailed = onLoadFailed;
            _lifetimeToken = lifetimeToken;
        }

        public bool IsLoading { get; private set; }

        public void SetLifetimeToken(CancellationToken lifetimeToken)
        {
            ThrowIfDisposed();
            _lifetimeToken = lifetimeToken;
        }

        public void SetReference(AssetReferenceT<TObject> assetReference, bool forceReload = false)
        {
            ThrowIfDisposed();

            var sameReference = AreSameReference(_currentReference, assetReference);
            var isLoaded = sameReference && _loadedObject != null;

            if (!forceReload && sameReference && (isLoaded || IsLoading))
                return;

            _requestGuard.CancelCurrent();
            ClearLoadedAsset();
            _currentReference = assetReference;

            if (!HasValidReference(assetReference))
            {
                IsLoading = false;
                _onLoadCompleted?.Invoke(null);
                return;
            }

            var requestScope = _requestGuard.Begin(_lifetimeToken);
            _ = StartLoadAsync(assetReference, requestScope);
        }

        public void Clear()
        {
            ThrowIfDisposed();

            _requestGuard.CancelCurrent();
            ClearLoadedAsset();
            _currentReference = null;
            IsLoading = false;
            _onLoadCompleted?.Invoke(null);
        }

        public void Dispose()
        {
            if (_disposed)
                return;

            _disposed = true;
            _requestGuard.Dispose();
            ClearLoadedAsset();
            _currentReference = null;
            IsLoading = false;
        }

        private async Task StartLoadAsync(
            AssetReferenceT<TObject> referenceSnapshot,
            AsyncRequestGuard.RequestScope requestScope)
        {
            var shouldResetLoadingState = false;

            try
            {
                IsLoading = true;
                shouldResetLoadingState = true;
                _onLoadStarted?.Invoke();

                requestScope.Token.ThrowIfCancellationRequested();
                var loadedObject = await _assetProvider.LoadAsync<TObject>(referenceSnapshot);
                requestScope.Token.ThrowIfCancellationRequested();

                if (!_requestGuard.IsCurrent(requestScope))
                    return;

                if (!AreSameReference(_currentReference, referenceSnapshot))
                    return;

                _loadedObject = loadedObject;
                IsLoading = false;
                shouldResetLoadingState = false;
                _onLoadCompleted?.Invoke(loadedObject);
            }
            catch (OperationCanceledException)
            {
                if (_requestGuard.IsCurrent(requestScope))
                {
                    IsLoading = false;
                    shouldResetLoadingState = false;
                }
            }
            catch (Exception exception)
            {
                if (_requestGuard.IsCurrent(requestScope))
                {
                    IsLoading = false;
                    shouldResetLoadingState = false;
                    _onLoadFailed?.Invoke(exception);
                }
            }
            finally
            {
                if (shouldResetLoadingState && _requestGuard.IsCurrent(requestScope))
                    IsLoading = false;
            }
        }

        private void ClearLoadedAsset()
        {
            _loadedObject = null;
        }

        private void ThrowIfDisposed()
        {
            if (_disposed)
                throw new ObjectDisposedException(nameof(AssetReferenceLoader<TObject>));
        }

        private static bool HasValidReference(AssetReference assetReference)
        {
            return assetReference != null && assetReference.RuntimeKeyIsValid();
        }

        private static bool AreSameReference(AssetReference left, AssetReference right)
        {
            if (ReferenceEquals(left, right))
                return true;

            if (left == null || right == null)
                return false;

            return string.Equals(left.AssetGUID, right.AssetGUID, StringComparison.Ordinal) &&
                   string.Equals(left.SubObjectName, right.SubObjectName, StringComparison.Ordinal);
        }
    }
}
