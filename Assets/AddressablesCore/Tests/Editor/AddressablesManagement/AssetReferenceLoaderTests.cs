using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using NUnit.Framework;
using MeldDev.AddressablesCore.Tests.Editor.TestDoubles;
using UnityEngine;
using UnityEngine.AddressableAssets;
using Object = UnityEngine.Object;

namespace MeldDev.AddressablesCore.Tests.Editor
{
    public sealed class AssetReferenceLoaderTests
    {
        [Test]
        public async Task SetReference_WhenReferenceChanges_AppliesOnlyLatestAsset()
        {
            var provider = new FakeAddressableAssetProvider();
            var appliedAssets = new List<GameObject>();
            var loader = new AssetReferenceLoader<GameObject>(provider, asset => appliedAssets.Add(asset));
            var firstReference = TestAssetReferences.GameObjectWithLabel("first");
            var secondReference = TestAssetReferences.GameObjectWithLabel("second");
            var firstAsset = new GameObject("First");
            var secondAsset = new GameObject("Second");

            try
            {
                loader.SetReference(firstReference);
                loader.SetReference(secondReference);

                provider.CompleteLoad(firstReference, firstAsset);
                await Task.Yield();

                provider.CompleteLoad(secondReference, secondAsset);
                await Task.Yield();

                Assert.That(appliedAssets, Has.Count.EqualTo(1));
                Assert.That(appliedAssets[0], Is.SameAs(secondAsset));
            }
            finally
            {
                loader.Dispose();
                Object.DestroyImmediate(firstAsset);
                Object.DestroyImmediate(secondAsset);
            }
        }

        [Test]
        public async Task Clear_AfterSuccessfulLoad_ResetsTargetWithoutReleasingSharedAsset()
        {
            var provider = new FakeAddressableAssetProvider();
            var loader = new AssetReferenceLoader<GameObject>(provider, _ => { });
            var assetReference = TestAssetReferences.GameObjectWithLabel("loaded");
            var loadedAsset = new GameObject("Loaded");

            try
            {
                loader.SetReference(assetReference);
                provider.CompleteLoad(assetReference, loadedAsset);
                await Task.Yield();

                loader.Clear();

                Assert.That(provider.LoadedKeys, Has.Member(assetReference.AssetGUID));
                Assert.That(provider.ReleasedKeys, Is.Empty);
            }
            finally
            {
                loader.Dispose();
                Object.DestroyImmediate(loadedAsset);
            }
        }

        private sealed class FakeAddressableAssetProvider : IAddressableAssetProvider
        {
            private readonly Dictionary<string, TaskCompletionSource<Object>> _loads = new();

            public List<string> LoadedKeys { get; } = new();
            public List<string> ReleasedKeys { get; } = new();

            public async Task<T> LoadAsync<T>(AssetReference assetReference) where T : Object
            {
                var key = assetReference.AssetGUID;
                if (!_loads.TryGetValue(key, out var completionSource))
                {
                    completionSource = CreateCompletionSource();
                    _loads[key] = completionSource;
                }

                var loadedAsset = await completionSource.Task;
                LoadedKeys.Add(key);
                return loadedAsset as T;
            }

            public Task<T> AcquireAsync<T>(AssetReference assetReference) where T : Object
            {
                return LoadAsync<T>(assetReference);
            }

            public Task<T> LoadComponentAsync<T>(AssetReference assetReference) where T : Component
            {
                throw new NotSupportedException();
            }

            public Task<T> AcquireComponentAsync<T>(AssetReference assetReference) where T : Component
            {
                throw new NotSupportedException();
            }

            public T GetLoaded<T>(AssetReference assetReference) where T : Object
            {
                throw new NotSupportedException();
            }

            public T GetLoadedComponent<T>(AssetReference assetReference) where T : Component
            {
                throw new NotSupportedException();
            }

            public bool IsLoaded(AssetReference assetReference)
            {
                throw new NotSupportedException();
            }

            public void Release(AssetReference assetReference)
            {
                ReleasedKeys.Add(assetReference.AssetGUID);
            }

            public void CompleteLoad(AssetReference assetReference, Object loadedAsset)
            {
                var key = assetReference.AssetGUID;
                if (!_loads.TryGetValue(key, out var completionSource))
                {
                    completionSource = CreateCompletionSource();
                    _loads[key] = completionSource;
                }

                completionSource.TrySetResult(loadedAsset);
            }

            private static TaskCompletionSource<Object> CreateCompletionSource()
            {
                return new TaskCompletionSource<Object>(TaskCreationOptions.RunContinuationsAsynchronously);
            }
        }
    }
}
