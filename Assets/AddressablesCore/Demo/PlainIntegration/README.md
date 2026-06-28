# Plain Integration Demo

This demo uses no DI container.

Scene location:

`Assets/AddressablesCore/Demo/PlainIntegration/Scenes/PlainAddressablesDemo.unity`

Expected setup:

1. Create `DemoEconomyConfig` and `DemoBalanceConfig` assets from the Create menu.
2. Mark both assets as addressable.
3. Create an `AddressableConfigsCatalog` asset and assign both config references.
4. Add `PlainBootstrapExample` to a scene object and assign the catalog.

The bootstrap builds `AddressablesLoader`, `AddressableAssetProvider`, and `AddressableConfigProvider` manually. It also creates a demo-only Canvas at runtime and displays Addressables initialization time separately from each config load time.

Use `_showConsoleLogs` on `PlainBootstrapExample` to enable or disable Unity Console diagnostics.
