using System;
using System.Threading.Tasks;
using NUnit.Framework;
using MeldDev.AddressablesCore.Tests.Editor.TestDoubles;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace MeldDev.AddressablesCore.Tests.Editor
{
    public sealed class AddressableAssetProviderTests
    {
        [Test]
        public async Task LoadAsync_WhenCalledConcurrently_UsesSingleUnderlyingLoad()
        {
            var loader = new FakeAddressablesLoader();
            var provider = new AddressableAssetProvider(loader);
            var assetReference = TestAssetReferences.WithLabel("concurrent-load");
            var prefab = new GameObject("ConcurrentPrefab");

            try
            {
                var firstLoad = provider.LoadAsync<GameObject>(assetReference);
                var secondLoad = provider.LoadAsync<GameObject>(assetReference);

                await Task.Yield();

                Assert.That(loader.AsyncLoadCalls, Is.EqualTo(1));

                loader.CompleteAsyncLoad(prefab);
                var results = await Task.WhenAll(firstLoad, secondLoad);

                Assert.That(results[0], Is.SameAs(prefab));
                Assert.That(results[1], Is.SameAs(prefab));
            }
            finally
            {
                Object.DestroyImmediate(prefab);
            }
        }

        [Test]
        public async Task AcquireAndRelease_WhenSameAssetAcquiredTwice_ReleasesHandleOnlyAfterLastRelease()
        {
            var loader = new FakeAddressablesLoader();
            var provider = new AddressableAssetProvider(loader);
            var assetReference = TestAssetReferences.WithLabel("manual-release");
            var prefab = new GameObject("ManualReleasePrefab");

            try
            {
                var firstAcquireTask = provider.AcquireAsync<GameObject>(assetReference);
                var secondAcquireTask = provider.AcquireAsync<GameObject>(assetReference);

                await Task.Yield();
                loader.CompleteAsyncLoad(prefab);

                await Task.WhenAll(firstAcquireTask, secondAcquireTask);

                provider.Release(assetReference);

                Assert.That(loader.ReleaseCalls, Is.EqualTo(0));
                Assert.That(provider.IsLoaded(assetReference), Is.True);

                provider.Release(assetReference);

                Assert.That(loader.ReleaseCalls, Is.EqualTo(1));
                Assert.That(provider.IsLoaded(assetReference), Is.False);
            }
            finally
            {
                Object.DestroyImmediate(prefab);
            }
        }

        private sealed class FakeAddressablesLoader : IAddressablesLoader
        {
            private TaskCompletionSource<Object> _asyncLoadCompletionSource = CreateCompletionSource();

            public int AsyncLoadCalls { get; private set; }
            public int ReleaseCalls { get; private set; }

            public Task InitializeAsync()
            {
                return Task.CompletedTask;
            }

            public async Task<AddressableAssetLoadHandle<T>> LoadAssetHandleAsync<T>(AssetReference assetReference) where T : Object
            {
                AsyncLoadCalls++;
                var loadedAsset = await _asyncLoadCompletionSource.Task;
                return new AddressableAssetLoadHandle<T>(loadedAsset as T, default);
            }

            public async Task<T> LoadAssetAsync<T>(AssetReference assetReference) where T : Object
            {
                var loadedAsset = await LoadAssetHandleAsync<T>(assetReference);
                return loadedAsset.Asset;
            }

            public Task<GameObject> LoadGameObjectAsync(AssetReferenceGameObject assetReference)
            {
                throw new NotSupportedException();
            }

            public Task<Scene> LoadSceneAsync(AssetReference sceneReference, IProgress<float> progress = null)
            {
                throw new NotSupportedException();
            }

            public Task UnloadSceneAsync(Scene scene)
            {
                throw new NotSupportedException();
            }

            public void Release(AsyncOperationHandle handle)
            {
                ReleaseCalls++;
            }

            public void CompleteAsyncLoad(Object asset)
            {
                _asyncLoadCompletionSource.TrySetResult(asset);
                _asyncLoadCompletionSource = CreateCompletionSource();
            }

            private static TaskCompletionSource<Object> CreateCompletionSource()
            {
                return new TaskCompletionSource<Object>(TaskCreationOptions.RunContinuationsAsynchronously);
            }
        }
    }
}
