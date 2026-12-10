# Sklo

A lightweight UI framework for Unity that simplifies composing screens out of reusable layers and switching between them.

> [!WARNING]
> Sklo is a work in progress. The API is unstable and may change significantly between versions.

Requires Unity 2022.3 or newer.

## Assemblies

| Assembly | Contents |
|---|---|
| `Rayleigh.Sklo` | Core: screens, layers, layer views, the synchronous screen manager. |
| `Rayleigh.Sklo.Async.Tasks` | Async variants based on `Task`. |
| `Rayleigh.Sklo.Async.UniTasks` | Async variants based on [UniTask](https://github.com/Cysharp/UniTask). Compiled only when the `com.cysharp.unitask` package is installed. |
| `Rayleigh.Sklo.Async.Awaitables` | Async variants based on Unity's `Awaitable`. Compiled only in Unity 6 and newer. |

The async assemblies have the same API, differing only in the task type.
A `UniTask` or an `Awaitable` can be awaited only once, so await a task returned by Sklo only once too.

## Links

- [Documentation and examples](https://github.com/s-rayleigh/Sklo#readme)
- [Changelog](CHANGELOG.md)
- [License (MIT)](LICENSE.md)
