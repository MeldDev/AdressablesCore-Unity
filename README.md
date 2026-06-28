# Addressables Core

Addressables Core is a reusable Unity foundation for projects that load assets, scenes, and ScriptableObject configuration through Unity Addressables. The code is split into small assemblies so the runtime can be used without a dependency injection container, while Zenject/Extenject support remains available as an optional adapter.

The main implementation lives in `Assets/AddressablesCore`.

## Features

- Typed loading over Unity Addressables through `IAddressablesLoader` and `IAddressableAssetProvider`.
- Explicit Addressables initialization for predictable startup timing.
- Shared cached loading with `LoadAsync<T>()`.
- Owned loading with `AcquireAsync<T>()` and deterministic `Release()`.
- Root component extraction from addressable prefabs.
- Additive addressable scene loading and unloading.
- ScriptableObject config catalog with async preload and synchronous `IConfig<T>.Value` access after preload.
- Editor checks for broken addressable references, missing sub-assets, and duplicate config mappings.
- Optional console logging through `IAddressablesCoreLogger`.
- Optional Zenject/Extenject integration behind the `ZENJECT` scripting define.

## Project Layout

- `Assets/AddressablesCore/Features/AddressablesManagement` - runtime asset/scene loading, cache ownership, release logic, asset reference helpers, and editor validation utilities.
- `Assets/AddressablesCore/Features/ConfigLoading` - addressable config catalog, typed config provider, config references, and preload workflow.
- `Assets/AddressablesCore/Integrations/Zenject` - optional Zenject installer and bindings.
- `Assets/AddressablesCore/Demo/PlainIntegration` - demo scene and bootstrap without DI.
- `Assets/AddressablesCore/Demo/ZenjectIntegration` - demo scene and setup for Zenject/Extenject projects.
- `Assets/AddressablesCore/Demo/Shared` - demo config assets and UI reporting helpers used by both demos.
- `Assets/AddressablesCore/Tests` - EditMode tests for loading, ownership, stale request handling, and editor integrity checks.
- `Assets/AddressablesCore/Documentation` - architecture notes and initialization ADR.

## Requirements

- Unity `6000.3.10f1` or newer in the same Unity 6 line is recommended for this project snapshot.
- Unity Addressables package. This project currently uses `com.unity.addressables` `2.9.1`.
- Unity Test Framework for running EditMode tests.
- Zenject or Extenject only if the optional integration assembly is enabled.

## Quick Start Without DI

Create an `AddressableConfigsCatalog` from `Create > MeldDev > Addressables Core > Config Catalog`, add addressable ScriptableObject config references to it, then initialize the services once during project bootstrap.

```csharp
using MeldDev.AddressablesCore;
using MeldDev.AddressablesCore.Configs;
using UnityEngine;

public sealed class GameBootstrap : MonoBehaviour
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

Use `NullAddressablesCoreLogger.Instance` or omit logger arguments when runtime logging should stay silent.

## Loading Assets

Use `LoadAsync<T>()` for shared assets cached for the provider lifetime.

```csharp
var prefab = await assetProvider.LoadAsync<GameObject>(prefabReference);
```

Use `AcquireAsync<T>()` when the caller owns the loaded asset and must release it.

```csharp
var icon = await assetProvider.AcquireAsync<Sprite>(iconReference);
assetProvider.Release(iconReference);
```

Use `LoadComponentAsync<T>()` or `AcquireComponentAsync<T>()` when an addressable prefab is loaded as `GameObject`, but the caller needs a root component from that prefab.

## Config Loading Flow

1. Create ScriptableObject config types.
2. Create config assets and mark them as addressable.
3. Create an `AddressableConfigsCatalog` asset.
4. Add every config asset reference to the catalog.
5. Initialize Addressables during bootstrap.
6. Preload required config types with `ConfigPreloader`.
7. Pass `IConfig<T>` to systems that need synchronous config access.

`IConfig<T>.Value` intentionally fails fast if the config was not preloaded. This makes startup order errors visible instead of hiding async race conditions.

## Zenject/Extenject Setup

The core runtime does not depend on Zenject. To enable the optional adapter:

1. Install Zenject or Extenject in the consuming project.
2. Add `ZENJECT` to `Project Settings > Player > Scripting Define Symbols`.
3. Add `AddressablesCoreInstaller` to a Zenject context.
4. Assign the `AddressableConfigsCatalog`.
5. Add config assets to the installer preload list.
6. Inject `IAddressablesLoader`, `IAddressableAssetProvider`, `IAddressableConfigProvider`, `IConfigsPreloader`, or `IConfig<T>` where needed.

## Demo Scenes

- Plain demo: `Assets/AddressablesCore/Demo/PlainIntegration/Scenes/PlainAddressablesDemo.unity`
- Zenject demo: `Assets/AddressablesCore/Demo/ZenjectIntegration/Scenes/ZenjectAddressablesDemo.unity`

The demos show Addressables initialization time separately from config load time. Demo scripts and UI helpers are isolated under `Assets/AddressablesCore/Demo`, so they can be removed from production use.

## Tests

Run the EditMode tests from Unity Test Runner. The tests cover shared loading, owned loading and release, stale async reference updates, broken references, missing sub-assets, and catalog validation behavior.

## Creating a Unity Package

There are two practical ways to reuse this code in another Unity project.

### Option A: Export a `.unitypackage`

1. Open this project in Unity.
2. In the Project window, select `Assets/AddressablesCore`.
3. Use `Assets > Export Package...`.
4. Keep `Include dependencies` enabled if the target project does not already contain required `.asmdef` references or demo assets.
5. Export the file, for example `AddressablesCore.unitypackage`.
6. In another Unity project, use `Assets > Import Package > Custom Package...` and select the exported file.

This is the fastest way to drag the feature into a project, but updates are manual.

### Option B: Convert to a UPM package

Create a package folder, move the reusable code there, and reference it from Unity Package Manager.

Recommended package layout:

```text
Packages/com.melddev.addressables-core/
  package.json
  README.md
  Runtime/
    AddressablesManagement/
    ConfigLoading/
  Editor/
    AddressablesManagement/
  Tests/
  Samples~/
    PlainIntegration/
    ZenjectIntegration/
```

Minimal `package.json`:

```json
{
  "name": "com.melddev.addressables-core",
  "version": "0.1.0",
  "displayName": "Addressables Core",
  "description": "Typed Unity Addressables loading, config preloading, editor validation, and optional Zenject integration.",
  "unity": "6000.0",
  "dependencies": {
    "com.unity.addressables": "2.9.1"
  },
  "samples": [
    {
      "displayName": "Plain Integration",
      "description": "Addressables Core setup without a DI container.",
      "path": "Samples~/PlainIntegration"
    },
    {
      "displayName": "Zenject Integration",
      "description": "Optional setup for projects that use Zenject or Extenject.",
      "path": "Samples~/ZenjectIntegration"
    }
  ]
}
```

Move folders like this:

- `Features/AddressablesManagement/Runtime` -> `Runtime/AddressablesManagement`
- `Features/AddressablesManagement/Editor` -> `Editor/AddressablesManagement`
- `Features/ConfigLoading/Runtime` -> `Runtime/ConfigLoading`
- `Integrations/Zenject` -> `Runtime/ZenjectIntegration`
- `Demo/PlainIntegration` -> `Samples~/PlainIntegration`
- `Demo/ZenjectIntegration` -> `Samples~/ZenjectIntegration`
- `Demo/Shared` -> either `Samples~/Shared` or a sample-local shared folder
- `Tests/Editor` -> `Tests/Editor`

After moving, update asmdef references only if Unity reports missing assembly names. The current assembly names can stay the same.

To install the package locally in another project, add this to the target project's `Packages/manifest.json`:

```json
"com.melddev.addressables-core": "file:../path/to/com.melddev.addressables-core"
```

For Git installation, push the package folder to a repository and add it through Package Manager with a Git URL.

## Documentation

- `Assets/AddressablesCore/README.md`
- `Assets/AddressablesCore/Documentation/Architecture.md`
- `Assets/AddressablesCore/Documentation/ADR-001-Initialization.md`

---

# Addressables Core

Addressables Core - это переиспользуемая основа для Unity-проектов, где ассеты, сцены и ScriptableObject-конфиги загружаются через Unity Addressables. Код разделен на небольшие сборки: runtime работает без DI-контейнера, а поддержка Zenject/Extenject подключается отдельно как опциональный адаптер.

Основная реализация находится в `Assets/AddressablesCore`.

## Возможности

- Типизированная загрузка Unity Addressables через `IAddressablesLoader` и `IAddressableAssetProvider`.
- Явная инициализация Addressables для предсказуемого startup flow.
- Общая кешированная загрузка через `LoadAsync<T>()`.
- Загрузка с владением через `AcquireAsync<T>()` и явный `Release()`.
- Получение root-компонента из addressable prefab.
- Additive-загрузка и выгрузка addressable-сцен.
- Каталог ScriptableObject-конфигов с async preload и синхронным доступом через `IConfig<T>.Value` после preload.
- Editor-проверки сломанных addressable references, отсутствующих sub-assets и дублей в config catalog.
- Опциональное логирование через `IAddressablesCoreLogger`.
- Опциональная интеграция Zenject/Extenject за scripting define `ZENJECT`.

## Структура проекта

- `Assets/AddressablesCore/Features/AddressablesManagement` - runtime-загрузка ассетов/сцен, кеш, владение, release logic, helpers и editor validation.
- `Assets/AddressablesCore/Features/ConfigLoading` - catalog конфигов, typed provider, config references и preload.
- `Assets/AddressablesCore/Integrations/Zenject` - опциональный Zenject installer и bindings.
- `Assets/AddressablesCore/Demo/PlainIntegration` - демо без DI.
- `Assets/AddressablesCore/Demo/ZenjectIntegration` - демо для Zenject/Extenject.
- `Assets/AddressablesCore/Demo/Shared` - демо-конфиги и UI reporting helpers.
- `Assets/AddressablesCore/Tests` - EditMode-тесты загрузки, владения, stale requests и editor integrity.
- `Assets/AddressablesCore/Documentation` - архитектурные заметки и ADR по инициализации.

## Требования

- Рекомендуется Unity `6000.3.10f1` или новее в той же линейке Unity 6.
- Unity Addressables. В этом проекте используется `com.unity.addressables` `2.9.1`.
- Unity Test Framework для запуска EditMode-тестов.
- Zenject или Extenject нужен только для опциональной интеграции.

## Быстрый старт без DI

Создайте `AddressableConfigsCatalog` через `Create > MeldDev > Addressables Core > Config Catalog`, добавьте в него addressable references на ScriptableObject-конфиги и один раз инициализируйте сервисы во время bootstrap.

```csharp
using MeldDev.AddressablesCore;
using MeldDev.AddressablesCore.Configs;
using UnityEngine;

public sealed class GameBootstrap : MonoBehaviour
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

Если логирование не нужно, используйте `NullAddressablesCoreLogger.Instance` или не передавайте logger в конструкторы.

## Загрузка ассетов

`LoadAsync<T>()` подходит для shared assets, которые кешируются на lifetime provider-а.

```csharp
var prefab = await assetProvider.LoadAsync<GameObject>(prefabReference);
```

`AcquireAsync<T>()` используйте, когда вызывающая сторона владеет ассетом и должна освободить его.

```csharp
var icon = await assetProvider.AcquireAsync<Sprite>(iconReference);
assetProvider.Release(iconReference);
```

`LoadComponentAsync<T>()` и `AcquireComponentAsync<T>()` нужны, когда addressable prefab загружается как `GameObject`, но вызывающему коду нужен root-компонент с этого prefab.

## Flow загрузки конфигов

1. Создайте ScriptableObject-типы конфигов.
2. Создайте config assets и отметьте их как addressable.
3. Создайте `AddressableConfigsCatalog`.
4. Добавьте все config asset references в catalog.
5. Инициализируйте Addressables во время bootstrap.
6. Предзагрузите нужные типы конфигов через `ConfigPreloader`.
7. Передавайте `IConfig<T>` в системы, которым нужен синхронный доступ к конфигу.

`IConfig<T>.Value` специально падает сразу, если конфиг не был предзагружен. Так ошибки порядка инициализации становятся видимыми.

## Настройка Zenject/Extenject

Core runtime не зависит от Zenject. Чтобы включить опциональный адаптер:

1. Установите Zenject или Extenject в проект.
2. Добавьте `ZENJECT` в `Project Settings > Player > Scripting Define Symbols`.
3. Добавьте `AddressablesCoreInstaller` в Zenject context.
4. Назначьте `AddressableConfigsCatalog`.
5. Добавьте config assets в preload list installer-а.
6. Инжектите `IAddressablesLoader`, `IAddressableAssetProvider`, `IAddressableConfigProvider`, `IConfigsPreloader` или `IConfig<T>` там, где они нужны.

## Демо-сцены

- Plain demo: `Assets/AddressablesCore/Demo/PlainIntegration/Scenes/PlainAddressablesDemo.unity`
- Zenject demo: `Assets/AddressablesCore/Demo/ZenjectIntegration/Scenes/ZenjectAddressablesDemo.unity`

Демо показывает время инициализации Addressables отдельно от времени загрузки конфигов. Все demo scripts и UI helpers лежат в `Assets/AddressablesCore/Demo`, поэтому их можно удалить перед использованием в production-проекте.

## Тесты

EditMode-тесты запускаются через Unity Test Runner. Они покрывают shared loading, owned loading и release, stale async reference updates, broken references, missing sub-assets и validation behavior каталога.

## Как сделать Unity package

Есть два практичных способа переиспользовать код в другом Unity-проекте.

### Вариант A: экспорт `.unitypackage`

1. Откройте этот проект в Unity.
2. В Project window выберите `Assets/AddressablesCore`.
3. Нажмите `Assets > Export Package...`.
4. Оставьте `Include dependencies` включенным, если в целевом проекте еще нет нужных `.asmdef` references или demo assets.
5. Экспортируйте файл, например `AddressablesCore.unitypackage`.
6. В другом Unity-проекте используйте `Assets > Import Package > Custom Package...` и выберите exported file.

Это самый быстрый способ перенести feature в проект, но обновления будут ручными.

### Вариант B: UPM package

Создайте package folder, перенесите туда переиспользуемый код и подключайте его через Unity Package Manager.

Рекомендуемая структура:

```text
Packages/com.melddev.addressables-core/
  package.json
  README.md
  Runtime/
    AddressablesManagement/
    ConfigLoading/
  Editor/
    AddressablesManagement/
  Tests/
  Samples~/
    PlainIntegration/
    ZenjectIntegration/
```

Минимальный `package.json`:

```json
{
  "name": "com.melddev.addressables-core",
  "version": "0.1.0",
  "displayName": "Addressables Core",
  "description": "Typed Unity Addressables loading, config preloading, editor validation, and optional Zenject integration.",
  "unity": "6000.0",
  "dependencies": {
    "com.unity.addressables": "2.9.1"
  },
  "samples": [
    {
      "displayName": "Plain Integration",
      "description": "Addressables Core setup without a DI container.",
      "path": "Samples~/PlainIntegration"
    },
    {
      "displayName": "Zenject Integration",
      "description": "Optional setup for projects that use Zenject or Extenject.",
      "path": "Samples~/ZenjectIntegration"
    }
  ]
}
```

Перенос папок:

- `Features/AddressablesManagement/Runtime` -> `Runtime/AddressablesManagement`
- `Features/AddressablesManagement/Editor` -> `Editor/AddressablesManagement`
- `Features/ConfigLoading/Runtime` -> `Runtime/ConfigLoading`
- `Integrations/Zenject` -> `Runtime/ZenjectIntegration`
- `Demo/PlainIntegration` -> `Samples~/PlainIntegration`
- `Demo/ZenjectIntegration` -> `Samples~/ZenjectIntegration`
- `Demo/Shared` -> `Samples~/Shared` или sample-local shared folder
- `Tests/Editor` -> `Tests/Editor`

После переноса меняйте asmdef references только если Unity сообщит о missing assembly names. Текущие имена сборок можно оставить.

Для локальной установки в другом проекте добавьте в `Packages/manifest.json` целевого проекта:

```json
"com.melddev.addressables-core": "file:../path/to/com.melddev.addressables-core"
```

Для установки из Git запушьте package folder в репозиторий и добавьте его через Package Manager по Git URL.

## Документация

- `Assets/AddressablesCore/README.md`
- `Assets/AddressablesCore/Documentation/Architecture.md`
- `Assets/AddressablesCore/Documentation/ADR-001-Initialization.md`
