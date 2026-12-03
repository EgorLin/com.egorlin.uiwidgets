# Changelog

## [2.0.0]

Complete architectural rewrite of `com.egorlin.uiwidgets` into a modular, DI-friendly, `UniTask`-native UI framework for Unity `6000.3+`.

### Breaking Changes

- **Static `WindowSystem` removed:** Replaced with instance-based `IWindowService` / `WindowService` (plus `WindowHandle<TScreen>`, `WindowCatalogConfig`, `InMemoryWindowCatalog`, `WindowSystemConfig`).
- **Base class hierarchy simplified:** `WindowObject` / `WindowBase` / `LayoutWindowType` replaced by `UIWidget`, `UIScreen` / `UIScreen<TResult>`, and `LayoutScreen` + `UILayout` + `UILayoutSlot`. `workCamera` is no longer required for `ScreenSpaceOverlay` canvases.
- **Unified `[SerializeReference]` modules:** `WindowComponentModule` (hidden `MonoBehaviour`s) replaced by `[SerializeReference] IWidgetModule` / `IScreenModule` (`WidgetModule`, `ScreenModule`, `ButtonModule`, `TextModule`, `ImageModule`, `ListModule`).
- **Built-in animations & tweener removed:** Deleted `Runtime/Animations/**` and `Tweener.cs`; replaced with opt-in `IWidgetTransition` (and optional `PrimeTween` adapter).
- **Legacy default text removed:** Deleted `UnityEngine.UI.Text`, `UnityEngine.UI.InputField`, `UnityEngine.Font`, `TextComponentExtensions`, `FixedString512Bytes`, and `Unity.Localization` coupling. `TextWidget` and `InputFieldWidget` are TMP-only.
- **`com.egorlin.keys` dependency removed:** Layout slots use type lookup, `int slotId`, or `string slotName` (compatible with `KeyId`'s implicit `int` conversion without package coupling).
- **Removed legacy subsystems:** `Coroutines*` / `WaitTasks` / `Closures` / `TransitionParameters`, vendored `Runtime/Pools/**` (replaced with `UnityEngine.Pool` + `ComponentPool`), `WindowSystemEvents`, `WindowSystemAudio` / `FMOD` / `Taptic`, `Runtime/Extensions/**`, `Runtime/Tools/**`, and `Essentials/{Console,Tutorial,Controllers,AssetPostProcessor,Atlases}`.
- **Unsafe code removed:** `allowUnsafeCode: false` across all assemblies; zero `Resources/` folders inside the package.

### Added

- **`UniTask` + `CancellationToken` lifecycle:** Single-flight `ShowAsync`/`HideAsync`, `HideToken`/`DeInitToken`, `ShowForResultAsync<TScreen, TResult>`, `ButtonWidget.OnClickAsync`, `ImageWidget.SetSpriteAsync`, `ListWidget.SetItemsAsync` / `RemoveAsync`.
- **Ergonomic list flow:** Typed `ListWidget<TItem>` with working `Prewarm(count)`, `KeyedList<TKey, TItem>` (`AsKeyed<TKey>()`) with O(1) lookup and race-safe `RemoveAsync`, plus O(log N) `VirtualizedListWidget<TItem>`.
- **Event-driven `SafeAreaFitter`:** Zero per-frame `LateUpdate` or `SystemInfo.deviceName` allocations, zero-screen-size `NaN` guard, and inward padding.
- **6 optional `versionDefines` integration assemblies:** `Addressables`, `URP`, `DIsolated`, `ControllersTree`, `EventBus`, `PrimeTween`.
- **UI Toolkit Editor suite:** `Project/UIWidgets` settings, `UIWidgetEditor` with `AdvancedDropdown` module picker, `AssetRefDrawer`, `Creation Wizard`, `Catalog & Validator`, and `Runtime Debugger`.
