# Sklo

[![openupm](https://img.shields.io/npm/v/com.rayleigh.sklo?label=openupm&registry_uri=https://package.openupm.com)](https://openupm.com/packages/com.rayleigh.sklo/)

A lightweight UI framework for Unity that simplifies composing screens out of reusable layers and switching between them.

A *screen* is a plain C# class that declares which *layers* it consists of. Each layer is a piece of UI logic paired with a prefab view. Screens are shown in *screen groups* created by the screen manager, which reuse the layers that neighbouring screens share.

## Features

- Screens composed from reusable layers, declared in code
- Configurable screen groups: **slot** (one screen at a time, with history), **stack** (e.g. modals over modals) and **set** (independent screens, e.g. overlays), with any z-order and blocking between them
- Screen queues that show screens one after another, by priority
- Shared transitional layers stay on screen during a switch and get a transition callback instead of being recreated
- Back navigation through the history of a slot
- Typed arguments for screens and layers
- Events reporting exceptions thrown by screen and layer callbacks
- Sync API plus async variants for [Task](https://learn.microsoft.com/en-us/dotnet/api/system.threading.tasks.task?view=netstandard-2.1), [UniTask](https://github.com/Cysharp/UniTask), and [Awaitables](https://docs.unity.com/en-us/engine/6000.0/script-reference/unityengine/awaitable), with cancellation support
- Pluggable layer view source (plain prefabs by default; Addressables, pooling, etc. via a custom provider)

## Purpose

UI screens in a typical project share a lot: backgrounds, headers, currency bars, and so on. This usually leads to duplicated prefabs or hand-written code that decides what to show, hide or keep on every screen change.

Sklo takes over that part. You describe what each screen consists of, and the framework works out which layers to create, keep, transition or release, while keeping the logic (layer) separate from the presentation (view).

## Installation

Requires Unity 2022.3 or newer.

### From OpenUPM (recommended)

With the [OpenUPM CLI](https://openupm.com/docs/getting-started-cli.html), run this in the project folder:

```
openupm add com.rayleigh.sklo
```

Without the CLI, add the registry and the package to `Packages/manifest.json`:

```json
{
  "scopedRegistries": [
    {
      "name": "package.openupm.com",
      "url": "https://package.openupm.com",
      "scopes": [
        "com.rayleigh.sklo"
      ]
    }
  ],
  "dependencies": {
    "com.rayleigh.sklo": "0.5.2"
  }
}
```

If the manifest already has the OpenUPM registry, add `com.rayleigh.sklo` to its `scopes` instead of declaring the registry again. To update, select the new version in the Package Manager.

### From a tarball

Each [release](https://github.com/s-rayleigh/Sklo/releases) has the package attached as a `.tgz` file, signed with Unity's package signing (Unity 6.3 and newer show the signature in the Package Manager).

1. Download `com.rayleigh.sklo-<version>.tgz` from the release you need.
2. Put it inside your project, for example in a `LocalPackages` folder next to `Assets`, so it can be committed and is available to everyone working on the project.
3. In Unity, open *Package Manager → + → Install package from tarball…* and select the file.

Unity references the tarball by its path. You can also add it to `Packages/manifest.json` yourself (the path is relative to the `Packages` folder):

```json
"com.rayleigh.sklo": "file:../LocalPackages/com.rayleigh.sklo-0.5.2.tgz"
```

To update, download the newer tarball and point the reference at it.

### From a git URL

Open *Package Manager → + → Install package from git URL…* and enter:

```
https://github.com/s-rayleigh/Sklo.git?path=Packages/com.rayleigh.sklo#v0.5.2
```

The part after `#` is the release tag. Without it, the package follows the `main` branch, which may contain unreleased changes. To update, change the tag in `Packages/manifest.json`.

### UniTask and Awaitable support

The UniTask variant of the async API becomes available automatically when the [`com.cysharp.unitask`](https://github.com/Cysharp/UniTask) package is installed, and the Awaitable variant in Unity 6 or newer.

## Main components

| Component | Role |
|---|---|
| `Screen` / `Screen<TArgs>` | Declares the layers of a screen in `OnCompose`. |
| `ScreenLayer<TLayer, TView>` | Logic of one layer, with `OnShow`, `OnTransition` and `OnHide` callbacks. |
| `ScreenLayerView<TView, TLayer>` | `MonoBehaviour` on the layer prefab: the visual part. |
| `ScreenManager` | Creates screen groups and queues: `AddSlot`, `AddStack`, `AddSet`, `AddQueue`, `AddDefaultGroups`. |
| `SlotGroup`, `StackGroup`, `SetGroup` | Show and hide screens: `SwitchTo`/`Back`/`Hide`, `Push`/`Pop`/`Replace`, `Show`/`Hide`. |
| `ScreenQueue` | Shows queued screens in a group one at a time, when it is empty and not blocked. |
| `ScreenManagerHost` | Scene component that creates the manager and holds the parent for views. |
| `ILayerViewProvider` | Supplies and releases view instances. `DefaultLayerViewProvider` instantiates from a list of prefabs. |
| `AsyncScreen`, `AsyncScreenLayer`, `AsyncScreenManager`, `Async*Group` | Awaitable counterparts in `Rayleigh.Sklo.Async.Tasks`, `Rayleigh.Sklo.Async.UniTasks`, and `Rayleigh.Sklo.Async.Awaitables`. |

## Getting Started

Define a layer and its view, then put the view on a prefab:

```csharp
public sealed class SettingsLayer : ScreenLayer<SettingsLayer, SettingsLayerView>
{
    protected override void OnShow() { /* ... */ }
}

public sealed class SettingsLayerView : ScreenLayerView<SettingsLayerView, SettingsLayer>
{
}
```

Compose a screen from layers:

```csharp
public sealed class SettingsScreen : Screen
{
    protected override void OnCompose(ScreenCompositor<ScreenLayer> compositor)
    {
        compositor.AddLayer<BackgroundLayer>();
        compositor.AddLayer<SettingsLayer>();
    }
}
```

Add a `ScreenManagerHost` to a UI object in the scene, register the layer prefabs in its `DefaultLayerViewProvider`, create screen groups and show screens in them:

```csharp
var manager = screenManagerHost.Manager;

// A main slot, a modal stack that blocks it, and an overlay set, drawn in this order.
var (main, modals, overlays) = manager.AddDefaultGroups();

main.SwitchTo<MainScreen>();
main.SwitchTo<SettingsScreen>(); // BackgroundLayer is kept and transitioned
main.Back();                 // back to MainScreen

modals.Push<MessageScreen, MessageData>(new MessageData { Text = "Hello" });
modals.Pop();

var overlay = overlays.Show<DebugScreen>();
overlay.Hide();
```

Groups can also be created one by one, with their own z-order, blocking, screen type and layer view provider:

```csharp
var main = manager.AddSlot();
var modals = manager.AddStack(blocks: new[] { main });
var hud = manager.AddSet<HudScreen>(
    Comparer<HudScreen>.Create((a, b) => a.Priority.CompareTo(b.Priority)),
    GroupOrderingOptions.Before(modals));

// Shows rewards one at a time, whenever the modal stack is empty and not blocked.
var rewards = manager.AddQueue(modals);
rewards.Enqueue<RewardScreen>(priority: 10);
```

More examples are in [Assets/Scripts/Examples](Assets/Scripts/Examples).

## Planned features

- UI events propagation
- Typeless (anonymous) screens
- Screen nesting
- UI Toolkit support

## Name

"Sklo" comes from the Ukrainian word "скло", meaning "glass": the material screens are made of, and one that can be stacked in sheets just like layers in the framework.

## Changelog

See [CHANGELOG.md](Packages/com.rayleigh.sklo/CHANGELOG.md).

## License

Distributed under the [MIT License](LICENSE.md).
