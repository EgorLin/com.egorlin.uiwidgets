# UI Widgets (`com.egorlin.uiwidgets` v2.0.0)

DI-friendly, `UniTask`-native, TMP-only UI framework for Unity `6000.3+` (WebGL, Mobile, Desktop).

## Key Principles

- **Zero static singletons:** All windowing goes through an injectable `IWindowService` (`WindowService`), `IWindowPool` (`ComponentPool`), and `IResourceLoader`.
- **`UniTask`-native with `CancellationToken`:** `ShowAsync`, `HideAsync`, `ShowForResultAsync`, `SetSpriteAsync`, `SetItemsAsync`, and `RemoveAsync` support single-flight cancellation and deterministic cleanup.
- **Unified `[SerializeReference] IWidgetModule` / `IScreenModule`:** Both screens and widgets share the same lightweight, non-MonoBehaviour module pipeline with DI service resolution (`IWidgetServiceProvider`).
- **Pluggable transitions & audio:** Zero built-in animation/tweener system. Implement `IWidgetTransition` (or use the optional `PrimeTween` adapter) and `IUISoundPlayer`.
- **TMP-only & zero unsafe code:** Legacy `UnityEngine.UI.Text` / `InputField` / `Font` removed; `allowUnsafeCode: false` across every assembly; zero `Resources/` folders in the package.

## Prerequisites

- Unity `6000.3+`
- `com.unity.ugui` (`2.0.0`, includes TextMeshPro)
- `com.cysharp.unitask` (installed via UPM/Git URL in your project)

## Optional Auto-Enabled Integrations (`versionDefines`)

Each adapter compiles **only** when the corresponding package is installed in your project:

| Assembly | Activated When Installed | Provides |
|---|---|---|
| `com.egorlin.uiwidgets.Addressables` | `com.unity.addressables` | `AddressablesResourceLoader` (dedup + refcount + cancel-safe) |
| `com.egorlin.uiwidgets.URP` | `com.unity.render-pipelines.universal` | `UrpCameraStackAdapter` |
| `com.egorlin.uiwidgets.DIsolated` | `com.egorlin.disolated` | `DiWidgetServiceProvider`, `container.BindUIWidgets(...)` |
| `com.egorlin.uiwidgets.ControllersTree` | `com.egorlin.controllerstree` | `ScreenControllerBase<TScreen>`, `ScreenControllerBase<TScreen, TArgs>` |
| `com.egorlin.uiwidgets.EventBus` | `com.egorlin.eventbus` | `WindowEventBusObserver`, `UIWidgetsEvents`, `EventBus*Module` |
| `com.egorlin.uiwidgets.PrimeTween` | `com.kyrylokuzyk.primetween` | `PrimeTweenTransitionModule`, `PrimeTweenButtonPressModule` |

## Quick Start

### 1. Creating & Binding `IWindowService`

```csharp
var catalog = new InMemoryWindowCatalog()
    .Register(myScreenPrefab);

// Direct C# construction:
using var windowService = new WindowService(catalog);

// Or with DIsolated:
container.BindUIWidgets(catalogAsset, configAsset);
```

### 2. Showing, Passing Args & Awaiting Results

```csharp
// Simple show & hide
var handle = await windowService.ShowAsync<ScreenStore>(ct: cancellationToken);
await handle.HideAsync(ct: cancellationToken);

// Passing typed args (IWindowArgs<TArgs>)
await windowService.ShowAsync<ScreenConfirm, ConfirmArgs>(new ConfirmArgs("Delete?"), ct: ct);

// Awaiting a modal result (UIScreen<TResult>)
bool confirmed = await windowService.ShowForResultAsync<ScreenConfirm, bool>(ct: ct);
```

### 3. Direct `UIScreen` vs `LayoutScreen`

- Inherit **`UIScreen`** for single-prefab screens (`Canvas` + direct serialized widget fields).
- Inherit **`LayoutScreen`** for 3-prefab `Screen → UILayout → UIWidget` composition (`TryGetSlot<T>()` by type, `int slotId`, or `string slotName`, with optional `ILayoutSelector` target filtering).

### 4. Ergonomic List & KeyedList Flow

```csharp
// Working prewarm (instantiates `count` distinct pooled items)
listWidget.Prewarm(16);

// O(1) keyed view over any ListWidget<TItem> (zero external key package dependency)
var popUps = listWidget.AsKeyed<int>();

var item = popUps.Add(tileId);
popUps.Update(tileId, amount, static (view, value) => view.SetAmount(value));

// Race-safe animated removal: detaches `tileId` immediately, awaits HideAsync, despawns exact instance
await popUps.RemoveAsync(tileId, cancellationToken);
```

## Editor Tooling (UI Toolkit)

- **`Project Settings > UIWidgets`:** Configure `UIWidgetsProjectProfile` (default Config/Catalog/LayoutPreferences, split `ScriptsRoot` / `PrefabsRoot` / `FlowRoot`, naming templates, hierarchy badges).
- **`Tools/UIWidgets/Creation Wizard`:** Generates compiling v2 C# scripts + prefabs (`Screen*`, `Layout*`, `Component*`, optional `ScreenControllerBase`) and registers screens in `WindowCatalogConfig`.
- **`Tools/UIWidgets/Catalog & Validator`:** Browse registered screens by layer and validate missing `[RequiredReference]`s, legacy `UI.Text`, broken `AssetRef<>`s, and `UILayoutSlot` issues.
- **`Tools/UIWidgets/Runtime Debugger`:** PlayMode inspector for live `WindowService` instances, layer ordering, focus state, and quick Hide/HideAll controls.
