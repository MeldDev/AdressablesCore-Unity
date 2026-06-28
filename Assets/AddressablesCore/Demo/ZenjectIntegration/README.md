# Zenject Integration Demo

This demo is compiled only when the consuming project has Zenject and the `ZENJECT` scripting define symbol.

Scene location:

`Assets/AddressablesCore/Demo/ZenjectIntegration/Scenes/ZenjectAddressablesDemo.unity`

Expected setup:

1. Add Zenject/Extenject to the project.
2. Add `ZENJECT` to scripting define symbols.
3. Add a Zenject context to the scene.
4. Install `AddressablesCoreInstaller` and assign the config catalog.
5. Toggle `_showConsoleLogs` on `AddressablesCoreInstaller` if Unity Console diagnostics are needed.
6. Install `ZenjectDemoInstaller` to bind the demo consumer.

The core feature does not depend on Zenject. This folder only demonstrates an optional adapter.

The demo consumer creates a demo-only Canvas at runtime and displays Addressables initialization time separately from each config load time.
