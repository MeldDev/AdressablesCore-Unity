# Architecture Notes

## Loading ownership

`LoadAsync` is shared access. It caches the asset for the provider lifetime and does not require the caller to release it.

`AcquireAsync` is owned access. It increments a manual reference count and the caller must call `Release`. The underlying Addressables handle is released only after the final matching release.

## Config lifecycle

The intended startup order is:

1. create `IAddressablesLoader`;
2. create `IAddressableAssetProvider`;
3. create `IAddressableConfigProvider` with an `AddressableConfigsCatalog`;
4. initialize Addressables through `IAddressablesLoader.InitializeAsync()`;
5. preload required config types with `IConfigsPreloader`;
6. inject or pass `IConfig<T>` to systems that need synchronous config access.

Calling `IConfig<T>.Value` before preload fails fast through `GetLoaded<T>()`.

## Dependency injection

The core package uses constructors and explicit initialization. DI containers are adapters around the same API, not a requirement.

The Zenject integration is intentionally isolated in a separate assembly with a `ZENJECT` define constraint. This avoids forcing projects without Zenject to install it just to compile the package.
