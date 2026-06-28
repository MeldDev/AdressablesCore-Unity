# Addressables Core

MeldDev Addressables Core is a reusable Unity feature extracted from a production-style Addressables pipeline.

The code lives under `Assets` on purpose. Once the public API and demos are stable, the `Assets/AddressablesCore` folder can be moved into a UPM package with minimal changes.

## Folder layout

- `Features/AddressablesManagement` contains raw Addressables loading, cache ownership, release logic, asset reference loading, and editor integrity utilities.
- `Features/ConfigLoading` contains config catalog, typed config access, and async preload.
- `Integrations/Zenject` contains the optional Zenject adapter only.
- `Demo/PlainIntegration` contains the no-DI demo scene and bootstrap.
- `Demo/ZenjectIntegration` contains the Zenject demo scene and bindings.
- `Demo/Shared` contains 1-2 neutral config types and demo-only UI helpers used by both demos.

## What it demonstrates

- Typed wrapper over Unity Addressables.
- Explicit Addressables initialization warm-up.
- Shared loading through `LoadAsync`.
- Owned loading through `AcquireAsync` plus deterministic `Release`.
- Cached component extraction from addressable prefabs.
- Async config preload before synchronous `IConfig<T>.Value` access.
- Optional console logging through `IAddressablesCoreLogger`.
- Duplicate config mapping detection in the config catalog.
- Editor validation for broken addressable references and sub-assets.
- Optional Zenject integration without making Zenject required.

## Plain C# setup

```csharp
using MeldDev.AddressablesCore;
using MeldDev.AddressablesCore.Configs;

var logger = new UnityConsoleAddressablesCoreLogger(isEnabled: true);
var loader = new AddressablesLoader(logger);
var assetProvider = new AddressableAssetProvider(loader, logger);
var configProvider = new AddressableConfigProvider(catalog, assetProvider, logger);

await loader.InitializeAsync();

var preloader = new ConfigPreloader(
    configProvider,
    new[] { typeof(DemoEconomyConfig), typeof(DemoBalanceConfig) });

await preloader.PreloadAsync();

IConfig<DemoEconomyConfig> economy = new ConfigRef<DemoEconomyConfig>(configProvider);
Debug.Log(economy.Value.StartingCoins);
```

Use `NullAddressablesCoreLogger.Instance` or omit the logger arguments when production code should stay silent. A project can also implement `IAddressablesCoreLogger` and route messages to its own diagnostics layer.

## Zenject setup

Runtime does not reference Zenject. The optional installer lives in `Integrations/Zenject` and is compiled only when the project defines `ZENJECT`.

Recommended flow:

1. Add Zenject or Extenject to the consuming Unity project.
2. Add `ZENJECT` to scripting define symbols.
3. Add `AddressablesCoreInstaller` to a context.
4. Assign an `AddressableConfigsCatalog`.
5. Register the config types that should be preloaded and exposed as `IConfig<T>`.

Projects without Zenject use the plain C# setup above. UniRx is not required by this package.

Detailed initialization guide: `Documentation/ADR-001-Initialization.md`.

## Config catalog

`AddressableConfigsCatalog` is intentionally generic. The original game catalog had many game-specific fields; this package uses a list of addressable ScriptableObject references instead. The catalog records each referenced config type in editor validation and resolves `GetReferenceFor<T>()` at runtime.

This keeps the package reusable while still showing the production pattern: configs are loaded asynchronously first, then consumed synchronously through `IConfig<T>`.

If the same config type is added more than once, the catalog reports it in `OnValidate` and `GetReferenceFor<T>()` fails fast at runtime. This avoids ambiguous "first match wins" behavior.

## Demo isolation

Everything under `Assets/AddressablesCore/Demo` is optional. Runtime features and Zenject integration do not reference demo assemblies, so the whole `Demo` folder can be deleted before embedding the feature into production.

The demo UI is intentionally created by demo scripts only. It shows Addressables initialization time separately from each config load time, so the first config does not absorb the cold-start cost in the report.

## Tests

EditMode tests cover:

- concurrent loads sharing one underlying Addressables request;
- manual ownership through `AcquireAsync` and `Release`;
- stale async reference loads not overwriting newer references;
- broken addressable references and missing sub-assets through editor integrity tests.
