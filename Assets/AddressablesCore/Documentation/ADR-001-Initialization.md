# ADR-001: Addressables Core Initialization

## Status

Accepted.

## Context

MeldDev Addressables Core is split into two runtime features:

- `AddressablesManagement`: typed asset loading, shared cache, owned acquisition, release, scene loading, and asset reference loaders.
- `ConfigLoading`: typed ScriptableObject config catalog, async preload, and synchronous `IConfig<T>` access after preload.

The core runtime must work without a dependency injection container. Zenject support is an optional adapter and must not be required for projects that do not use Zenject.

## Decision

Initialization is explicit and happens in this order:

1. Create an `IAddressablesCoreLogger` or omit it to keep the runtime silent.
2. Create `IAddressablesLoader`.
3. Create `IAddressableAssetProvider`.
4. Create `IAddressableConfigProvider` with an `AddressableConfigsCatalog`.
5. Call `IAddressablesLoader.InitializeAsync()` once during bootstrap.
6. Preload all config types required at startup through `IConfigsPreloader`.
7. Pass or inject `IConfig<T>` into gameplay/services only after preload.

`IConfig<T>.Value` is intentionally synchronous. If a config was not preloaded, `Value` fails fast through `GetLoaded<T>()` instead of hiding a race condition.

## Asset Setup

1. Install Unity Addressables in the project.
2. Create the config ScriptableObject assets.
3. Mark each config asset as addressable.
4. Create `AddressableConfigsCatalog` from `Create > MeldDev > Addressables Core > Config Catalog`.
5. Add every config asset reference to the catalog entries list.
6. Let Unity run validation on the catalog. It records each config type from the assigned reference.

The catalog stores addressable references and a serialized type name. Runtime code resolves a config with `GetReferenceFor<T>()`.

Duplicate config type entries are invalid. The catalog warns in editor validation and throws at runtime if `GetReferenceFor<T>()` finds more than one matching entry.

## Plain C# Initialization

Use this when the project does not use Zenject.

```csharp
using System;
using MeldDev.AddressablesCore;
using MeldDev.AddressablesCore.Configs;
using UnityEngine;

public sealed class PlainBootstrapExample : MonoBehaviour
{
    [SerializeField] private AddressableConfigsCatalog _catalog;

    private async void Start()
    {
        var logger = new UnityConsoleAddressablesCoreLogger(isEnabled: true);
        var loader = new AddressablesLoader(logger);
        var assetProvider = new AddressableAssetProvider(loader, logger);
        var configProvider = new AddressableConfigProvider(_catalog, assetProvider, logger);

        await loader.InitializeAsync();

        var preloader = new ConfigPreloader(
            configProvider,
            new[] { typeof(GameBalanceConfig), typeof(EconomyConfig) });

        await preloader.PreloadAsync();

        IConfig<GameBalanceConfig> balance = new ConfigRef<GameBalanceConfig>(configProvider);
        Debug.Log(balance.Value.name);
    }
}
```

For production code, create the loader/provider once during project bootstrap and pass the interfaces to systems that need them. Asset and scene load calls also initialize Addressables lazily, but calling `InitializeAsync()` explicitly makes startup timing and failure handling clearer.

To disable console output, either omit the logger arguments or pass `NullAddressablesCoreLogger.Instance`. To integrate with an existing logger, implement `IAddressablesCoreLogger`.

## Zenject Initialization

Use this only in projects that already use Zenject or Extenject.

1. Add Zenject/Extenject to the project.
2. Add `ZENJECT` to scripting define symbols.
3. Add `AddressablesCoreInstaller` to a Zenject context.
4. Assign the `AddressableConfigsCatalog`.
5. Add the config assets to `_preloadedConfigTypes` in the installer. The installer records their concrete types in `OnValidate`.
6. Toggle `_showConsoleLogs` if Unity Console diagnostics are needed.
7. Bind project-specific consumers in your own installer.

Example consumer:

```csharp
using MeldDev.AddressablesCore;
using UnityEngine;
using Zenject;

public sealed class EconomyService : IInitializable
{
    private readonly IConfigsPreloader _preloader;
    private readonly IConfig<EconomyConfig> _economyConfig;

    public EconomyService(IConfigsPreloader preloader, IConfig<EconomyConfig> economyConfig)
    {
        _preloader = preloader;
        _economyConfig = economyConfig;
    }

    public async void Initialize()
    {
        await _preloader.PreloadAsync();
        Debug.Log(_economyConfig.Value.name);
    }
}
```

`AddressablesCoreInstaller` binds:

- `IAddressablesLoader`
- `IAddressableAssetProvider`
- `AddressableConfigsCatalog`
- `IAddressableConfigProvider`
- `IConfigsPreloader`
- `IConfig<T>` for every config type listed in `_preloadedConfigTypes`
- `IAddressablesCoreLogger`

## Loading Assets

Use `LoadAsync<T>` for shared assets that live for the provider lifetime:

```csharp
var prefab = await assetProvider.LoadAsync<GameObject>(prefabReference);
```

Use `AcquireAsync<T>` when the caller owns the loaded asset and must release it:

```csharp
var icon = await assetProvider.AcquireAsync<Sprite>(spriteReference);
assetProvider.Release(spriteReference);
```

The provider releases the underlying Addressables handle only after the last matching owned release.

## Demo Scenes

Plain demo:

`Assets/AddressablesCore/Demo/PlainIntegration/Scenes/PlainAddressablesDemo.unity`

Zenject demo:

`Assets/AddressablesCore/Demo/ZenjectIntegration/Scenes/ZenjectAddressablesDemo.unity`

The demo scenes contain bootstrap objects, but catalog references still need to be assigned after creating addressable demo config assets in the project.

The demos create a runtime Canvas that displays:

- Addressables initialization time;
- config type name;
- measured load time in milliseconds.

This UI is demo-only and lives under `Assets/AddressablesCore/Demo`. Deleting the whole `Demo` folder does not affect runtime assemblies, config loading, addressables management, or the Zenject adapter.

## Consequences

- Core runtime is usable without Zenject.
- Zenject integration is opt-in and isolated behind the `ZENJECT` define.
- Config access after bootstrap is simple and synchronous.
- Startup order is explicit and testable.
- Missing catalog entries or skipped preload fail early.
- Duplicate catalog entries fail early instead of loading an arbitrary matching config.
- Logging is injected and can be fully disabled.

## Common Errors

`IConfig<T>.Value` throws before gameplay starts:

The config type was not preloaded or is missing from the catalog.

`GetReferenceFor<T>()` throws:

The catalog has no entry for that exact ScriptableObject type. Reassign the asset in the catalog and let `OnValidate` refresh the serialized type.

`GetReferenceFor<T>()` says the mapping is duplicated:

The same ScriptableObject config type is listed more than once in `AddressableConfigsCatalog`. Remove the duplicate entry or split it into a different config type.

Addressables namespaces are missing in tests:

The assembly definition must reference `Unity.Addressables` and `Unity.ResourceManager`. Editor validation tests also need `Unity.Addressables.Editor`.

Zenject demo does not compile:

The project does not have Zenject/Extenject installed or does not define `ZENJECT`. This is expected for non-Zenject projects.
