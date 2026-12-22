# Changelog

All notable changes to the Sklo package are documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/). The project is in early development, so minor versions may contain breaking changes.

## [Unreleased]

## [0.5.2] - 2026-12-22

### Added

- `BaseScreen.Status`, a `ScreenStatus` that describes where a screen is in its lifetime: `Created`, `Showing`, `Shown`, `Hiding`, `InHistory` (hidden and kept in a slot's history, so `Back` can show it again) or `Discarded` (hidden for good, or never shown because its show was aborted). Statuses are set in every flavour, and an aborted operation still moves each of its screens out of `Showing` and `Hiding`.
- `BaseScreen.StatusChanged` event and `OnStatusChanged` virtual method, called with a `ScreenStatusChange` (screen, previous and current status, with `Deconstruct` overloads for positional patterns). `Showing` and `Hiding` are notified when the operation begins, before the group's "before" events; a handler that throws aborts the operation. The final statuses are notified once the operation has ended, all of them set before the first one is notified. Exceptions of handlers are rethrown to the caller of the operation.
- `BaseScreen.IsActive`: the screen is showing, shown or hiding.

### Changed

- `AfterScreenShow` and `AfterScreenHide` (groups and managers) are raised once the operation has ended, after the status notifications, so their handlers can start the next operation in the same group. The layer "after" events are raised where they were.
- `Screen.Hide()`, `AsyncScreen.Hide(...)` and set groups' `Hide(screen)` throw `InvalidOperationException` unless the screen is `Shown`. Set groups' `HideAll` throws if any of their screens is still showing, instead of hiding it while its show is running.

### Removed

- `BaseScreen.Displayed`. Use `Status == ScreenStatus.Shown`, or `IsActive`.
- `BaseScreen.Destroyed`, which was never set. Use `Status == ScreenStatus.Discarded`.

## [0.5.1] - 2026-12-11

### Added

- Awaitable flavour (`Rayleigh.Sklo.Async.Awaitables` assembly) built on Unity's `Awaitable`, with the same API as the Task and UniTask flavours. It compiles only in Unity 6 and newer; in older versions the assembly is skipped.
- `ScreenCallbackFailed` and `LayerCallbackFailed` events on groups (`IScreenGroup`) and managers, raised for each `OnShow`, `OnHide` or `OnTransition` that threw, with a `ScreenCallbackFailure` or `LayerCallbackFailure` (in the new `Rayleigh.Sklo.Callbacks` namespace) describing it (`CallbackKind`, group, screen or layer, exception). They are raised once the operation has ended, before queues and blocked groups are notified. Cancellations requested through the callback's token are not reported. The caller of the operation still gets the first exception.

### Changed

- When every screen and layer callback of an operation is canceled, the Task flavour rethrows the `OperationCanceledException` of the first callback instead of a new `TaskCanceledException`. If a callback fails and another is canceled, the failure is rethrown in every flavour.

### Fixed

- Sync groups: a callback that threw skipped the remaining callbacks of the operation, so the shown screen or its layers could miss `OnShow` or `OnTransition`. Every callback is now called.
- Async groups: a callback that threw before returning its task stopped the remaining callbacks from starting, and the operation ended without awaiting the ones already running. Such an exception is now treated like any other callback failure.
- Exceptions of "after" event subscribers no longer replace the exception of a failed callback. The caller gets the callback's exception, and a subscriber's exception only if no callback failed (or only cancellations).
- UniTask flavour: an operation ended as soon as one callback threw, while the other callbacks were still running, so their layers could be released and their containers destroyed mid-animation. Operations now wait for every callback, as in the Task flavour.

## [0.5.0] - 2026-12-08

### Added

- Screen groups that replace the fixed main, modal and overlay display types. A manager can have any number of them, each with its own z-order (`GroupOrderingOptions`), blocking (`blocks:`), screen type and layer view provider:
  - `SlotGroup` (`AddSlot`): at most one screen, plus history. `SwitchTo`, `Back`, `Hide`.
  - `StackGroup` (`AddStack`): several screens displayed at once, only the top one can be hidden. `Push`, `Pop`, `Replace`, `HideAll`.
  - `SetGroup` (`AddSet`): independent screens ordered by a comparer. `Show`, `Hide`, `HideAll`.
  - Async counterparts `AsyncSlotGroup`, `AsyncStackGroup` and `AsyncSetGroup` in both async assemblies.
- `AddDefaultGroups` extension that creates the main slot, the modal stack and the overlay set of 0.4.
- `ScreenQueue` (`AddQueue`): shows screens in a group one at a time, by priority, and reports errors through `ShowFailed`.
- `IScreenGroup`, `ISlotGroup`, `IStackGroup` and `ISetGroup` read-only interfaces with `IsEmpty`, `IsBusy`, `IsIdle`, `IsBlocked` and the show/hide events of a single group.
- `Screen.Hide()` and `AsyncScreen.Hide(cancellationToken)` that hide a screen from its group.
- `BaseScreenLayer.Screen`, the screen a layer currently belongs to, and its typed versions in `ScreenLayer` and `AsyncScreenLayer`.
- `AfterLayerShow` and `AfterLayerHide` events.
- Groups can be destroyed with `Destroy` / `DestroyAsync`. Disposing the manager destroys all its groups.
- PlayMode tests of the package (`Rayleigh.Sklo.Tests` assembly).

### Changed

- **Breaking:** screens are shown and hidden through screen groups instead of the screen manager. See the migration table below.
- **Breaking:** screen manager events pass the `IScreenGroup` instead of the `DisplayType`.
- **Breaking:** `BaseScreen.SameAs` also compares the arguments of screens with arguments, so a slot shows a screen of the same type with different arguments, and keeps both in history.
- **Breaking:** async groups accept only async screens. The async managers no longer show synchronous screens.
- The order in which a screen's compositor adds layers is their z-order, including transitional layers reused from the previous screen.
- While a screen replaces another one, each outgoing layer stays right above the layer it was placed above, and above the incoming layers that take its place, so it can animate out on top of them. With no transitional layers, the new screen is placed below the old one.
- `BaseScreen.Layers` lists the layers back to front.
- Adding a second layer of the same type to a screen throws an `InvalidOperationException` from the compositor, before a view is created for it.
- Each group has its own layers. The global operation id is replaced by layers owned by each operation.

### Removed

- **Breaking:** `DisplayType`, `BaseScreen.DisplayType` and `BaseScreenLayer.DisplayType`. Use `BaseScreen.Group`.
- **Breaking:** `BaseScreen.ExcludeFromHistory`. Use the `excludeFromHistory` parameter of `SlotGroup.SwitchTo`.
- **Breaking:** `BaseScreen.OverlayPriority`. Use the comparer of `AddSet`.
- **Breaking:** `ToggleMain`, `ToggleBack`, `HideMain`, `ShowModal`, `HideModal`, `ShowOverlay`, `HideOverlay`, `HideAllOverlay`, `MainScreen`, `MainDisplayed`, `ModalScreen`, `ModalDisplayed` and `OverlayScreens` of the screen managers.

### Fixed

- An exception while showing or hiding a screen synchronously, or while composing a screen, no longer leaves the manager unable to start another operation.

### Migration

| 0.4 | 0.5 |
|---|---|
| — | `var (main, modals, overlays) = manager.AddDefaultGroups();` |
| `ToggleMain<T>()` | `main.SwitchTo<T>()` |
| `ToggleBack()` | `main.Back()` |
| `HideMain()` | `main.Hide()` |
| `MainScreen`, `MainDisplayed` | `main.Current`, `!main.IsEmpty` |
| `ShowModal<T>()` | `modals.Push<T>()` |
| `HideModal()` | `modals.Pop()` |
| `ModalScreen`, `ModalDisplayed` | `modals.Top`, `!modals.IsEmpty` |
| `ShowOverlay<T>()` | `overlays.Show<T>()` |
| `HideOverlay(screen)` | `overlays.Hide(screen)` or `screen.Hide()` |
| `HideAllOverlay()` | `overlays.HideAll()` |
| `OverlayScreens` | `overlays.Screens` |
| `BaseScreen.DisplayType` | `BaseScreen.Group` |
| `override ExcludeFromHistory` | `main.SwitchTo<T>(excludeFromHistory: true)` |
| `override OverlayPriority` | A property on a project overlay base class, sorted by `AddSet<TScreen>(comparer)` |
| `event Action<…, DisplayType>` | `event Action<…, IScreenGroup>` |

## [0.4.0] - 2026-11-11

### Added

- Typed arguments for screens: `Screen<TArgs>` / `AsyncScreen<TArgs>` and screen manager overloads that accept arguments. A screen keeps its arguments when shown again from the history.
- Typed arguments for layers: `ILayerWithArgs<TArgs>` and `ScreenCompositor.AddLayer<T, TArgs>(args)`.
- Optional [UniTask](https://github.com/Cysharp/UniTask) support (`Rayleigh.Sklo.Async.UniTasks`), enabled automatically when the UniTask package is installed.
- `CancellationToken` support in async screen manager methods and in the `On*` callbacks of async screens and layers, so animations and transitions can be skipped.
- `ILayerViewProvider` for custom sources of layer views (Addressables, pooling, etc.), with `DefaultLayerViewProvider` that instantiates views from a list of prefabs.
- Optional key for layers, used to request a matching view from the provider.
- `ScreenManagerHost` component that creates the screen manager in a scene.
- `BaseScreen.TryGetLayer` method.

### Changed

- **Breaking:** screen managers are now plain C# classes instead of `MonoBehaviour`s. Use `ScreenManagerHost` or construct them with a layer view provider and a parent for views.
- **Breaking:** namespaces and folders are rearranged (`Rayleigh.Sklo.Screens`, `.Layers`, `.LayerViews`, `.ScreenManagers`); task-based async classes moved to `Rayleigh.Sklo.Async.Tasks`.
- **Breaking:** `Notify*` methods of async screens and layers are now internal.
- Async support is split into separate assemblies.
- Minimum tested Unity version is 2022.3.62.

### Removed

- **Breaking:** "init" callbacks of the methods that display screens. Use screen arguments instead.

### Fixed

- Operation id was not incremented correctly for nested operations.
- Releasing unused layers could skip some of them.
- Layer views were not released correctly.
- Hiding a modal screen in async screen managers.
- A synchronous cancellation in an async callback could leave an operation unfinished.

## [0.3.1] - 2026-04-27

### Added

- Show, hide and toggle operations can be started from within callbacks of another operation (recursive operations).

### Fixed

- Display type was not set correctly on layers, including when a screen is being hidden.
- Parent object of an overlay screen was not destroyed after the screen was hidden.

## [0.3.0] - 2025-02-26

### Added

- Overlay screens: several can be displayed at once on top of the main and modal screens, in both sync and task-based async screen managers.
- `AfterScreenShow` and `AfterScreenHide` events of the screen manager.
- `DisplayedScreens` property of the screen manager.
- `Layers` property of the screen.

## [0.2.0] - 2025-02-17

First tagged release.

### Added

- Screens composed from layers, with layer transitions when switching between main screens.
- History of main screens with `ToggleBack`, and methods to hide the main screen.
- Task-based async screens, layers and screen manager.
- Modal screens, in both sync and async screen managers.
- `BeforeLayerShow`, `BeforeLayerHide`, `BeforeScreenShow` and `BeforeScreenHide` events of the screen manager.
- Optional "init" callbacks for the methods that display screens.
- `DisplayType` property of screens and layers.
- `ParentContainer` property of the screen.
- Access to the layer directly from its view.
- Framework code is distributed as a separate package, under the MIT license.

### Fixed

- Screen container could have an undesired offset or not fill the canvas.
- Layers were not hidden and their views were not destroyed correctly.
- `ToggleBack` behaviour.
- A leak in the async screen manager.

[Unreleased]: https://github.com/s-rayleigh/Sklo/compare/v0.5.2...HEAD
[0.5.2]: https://github.com/s-rayleigh/Sklo/compare/v0.5.1...v0.5.2
[0.5.1]: https://github.com/s-rayleigh/Sklo/compare/v0.5.0...v0.5.1
[0.5.0]: https://github.com/s-rayleigh/Sklo/compare/v0.4.0...v0.5.0
[0.4.0]: https://github.com/s-rayleigh/Sklo/compare/v0.3.1...v0.4.0
[0.3.1]: https://github.com/s-rayleigh/Sklo/compare/v0.3.0...v0.3.1
[0.3.0]: https://github.com/s-rayleigh/Sklo/compare/v0.2.0...v0.3.0
[0.2.0]: https://github.com/s-rayleigh/Sklo/releases/tag/v0.2.0
