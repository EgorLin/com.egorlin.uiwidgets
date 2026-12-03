# UI Widgets (`com.egorlin.uiwidgets`)

Modular, DI-friendly, `UniTask`-native UI framework for Unity `6000.3+` built on uGUI and TextMeshPro (WebGL, Mobile, Desktop).

Inspired by [**UI.Windows**](https://github.com/chromealex/UI.Windows-submodule) by Alex Silaev ([UI.Windows documentation](https://github.com/chromealex/UI.Windows-submodule/wiki/EN)).

## Core Features

- **Layer-based screen management:** Injectable `IWindowService` handles screen instantiation, pooling, sorting-order layers, focus tracking, full-coverage culling, and back-stack navigation (`WindowNavigationService`).
- **Flexible screen composition:** Use single-prefab `UIScreen` or 3-prefab `LayoutScreen` (`Screen → UILayout → UIWidget`) with slot resolution and platform/aspect layout selection (`ILayoutSelector`).
- **Modular `[SerializeReference]` extensions:** Attach reusable `WidgetModule` / `ScreenModule` behaviors to any widget or screen in the Inspector, with DI service resolution via `IWidgetServiceProvider`.
- **Async-first lifecycle:** `UniTask` + `CancellationToken` (`ShowAsync`, `HideAsync`, `ShowForResultAsync`, `SetSpriteAsync`, `SetItemsAsync`, `RemoveAsync`) with scoped `HideToken` and `DeInitToken`.
- **Ergonomic dynamic lists:** Pooled `ListWidget<TItem>` / `ListWidget`, O(1) `KeyedList<TKey, TItem>` with race-safe `RemoveAsync`, and $O(\log N)$ `VirtualizedListWidget<TItem>`.
- **Core widgets & Safe Area:** Slim TextMeshPro-based widgets (`TextWidget`, `ButtonWidget`, `ImageWidget`, `ToggleWidget`, `ProgressWidget`, `InputFieldWidget`, `DropdownWidget`) and event-driven `SafeAreaFitter`.
- **Pluggable transitions & audio:** Bring your own animation or audio system via `IWidgetTransition` and `IUISoundPlayer`, or enable optional integrations.
- **UI Toolkit editor tooling:** Project profile settings, Creation Wizard, Catalog & Prefab Validator, and Play Mode Runtime Debugger.

---

## Requirements & Installation

- **Unity:** `6000.3+`
- **Dependencies:**
  - `com.unity.ugui` (`2.0.0`, includes TextMeshPro)
  - `com.cysharp.unitask` (installed via UPM / Git URL in your project)

Add to your project's `Packages/manifest.json`:

```json
{
  "dependencies": {
    "com.cysharp.unitask": "https://github.com/Cysharp/UniTask.git?path=src/UniTask/Assets/Plugins/UniTask",
    "com.egorlin.uiwidgets": "https://github.com/egorlin/com.egorlin.uiwidgets.git#2.0.0"
  }
}
```

---

## First-Time Setup

1. **Create config & catalog assets**
   - `Assets > Create > UIWidgets > Window System Config` — configure your UI layer names (e.g. `Background`, `HUD`, `Popup`, `Overlay`), sorting order steps, and default sorting layer.
   - `Assets > Create > UIWidgets > Window Catalog` — registry of all screen prefabs in your project.
   - *(Optional)* `Assets > Create > UIWidgets > Layout Preferences` — shared `CanvasScaler` settings (reference resolution, match mode) for `LayoutScreen` layouts.
2. **Configure a Project Profile *(optional)***
   - Open `Project Settings > UIWidgets` to create a `UIWidgetsProjectProfile` asset with your default folders, naming templates, and default `Config` / `Catalog` / `LayoutPreferences`.
3. **Create and register your first screen**
   - Open `Tools > UIWidgets > Creation Wizard` to generate a screen script + prefab (and layout/component prefabs for `LayoutScreen`), or create a prefab with a `UIScreen` subclass manually.
   - Add the screen prefab to your `WindowCatalogConfig` asset (the wizard can register it automatically).
4. **Ensure an `EventSystem` is in your startup scene**
   - Add a Unity `EventSystem` (with `InputSystemUIInputModule` or `StandaloneInputModule`) to your main scene.
5. **Create `WindowService` at startup and show your first screen**

```csharp
using Cysharp.Threading.Tasks;
using EgorLin.UIWidgets.Core;
using UnityEngine;

public sealed class GameUIBootstrap : MonoBehaviour
{
    [SerializeField] private WindowCatalogConfig _catalog;
    [SerializeField] private WindowSystemConfig _config;

    private WindowService _windowService;

    private async void Start()
    {
        _windowService = new WindowService(_catalog, _config);
        await _windowService.ShowAsync<ScreenMainMenu>(ct: destroyCancellationToken);
    }

    private void OnDestroy()
    {
        _windowService?.Dispose();
    }
}
```

---

## Architecture & Core Concepts

```text
IWindowService (WindowService)
  ├── IWindowCatalog (WindowCatalogConfig / InMemoryWindowCatalog)
  ├── WindowSystemConfig (sorting layers, order steps, PersistAcrossScenes)
  ├── IWindowPool (ComponentPool) & IResourceLoader (Direct / Addressables)
  └── UIScreen / LayoutScreen
        ├── UILayout (Canvas + CanvasScaler + UILayoutSlot[])
        └── UIWidget (TextWidget, ButtonWidget, ImageWidget, ListWidget, ...)
              └── [SerializeReference] IWidgetModule / IScreenModule
```

| Concept | Role |
|---|---|
| `IWindowService` / `WindowService` | Disposable UI orchestrator managing screen creation, pooling, layering, focus, and lifecycle observers. |
| `IWindowCatalog` | Maps screen types to `AssetRef<UIScreen>` (`WindowCatalogConfig` asset or `InMemoryWindowCatalog` for code/tests). |
| `WindowSystemConfig` | `ScriptableObject` defining layer names, sorting order steps, default sorting layer, and `PersistAcrossScenes`. |
| `UIScreen` | Base screen with `WindowPreferences` (layer, single-instance, full-coverage culling, focus, history, pooling) and `Canvas` management. |
| `LayoutScreen` | 3-prefab composition screen (`Screen → UILayout → UIWidget`) supporting `TryGetSlot<T>()` and `ILayoutSelector` target filtering. |
| `UIWidget` | Base component for all widgets and screens with `ShowAsync` / `HideAsync`, `SubWidgets` propagation, and `HideToken` / `DeInitToken`. |
| `IWidgetModule` / `IScreenModule` | Non-MonoBehaviour `[SerializeReference]` extensions with lifecycle hooks and DI resolution via `Services`. |

---

## Widget & Screen Lifecycle

```text
Uninitialized ──▶ Initializing ──▶ Initialized (or Hidden if _hiddenByDefault)
                                        │
                    ┌───────────────────┴───────────────────┐
                    ▼                                       │
                 Showing ──▶ Shown ──▶ Hiding ──▶ Hidden ───┘
                    │                   │
                    └─────────┬─────────┘
                              ▼
                          Disposed (DeInit / OnDestroy)
```

- **Recursive initialization:** `InitializeAsync` binds a widget's own modules, recursively discovers and initializes nested child `UIWidget`s with the shared `Services`, `ResourceLoader`, and `Pool`, and registers them in `SubWidgets`.
- **Recursive `ShowAsync` / `HideAsync`:** Showing a parent shows initialized (non-`_hiddenByDefault`) and parent-hidden `SubWidgets`; hiding a parent hides visible `SubWidgets` without altering widgets that were already hidden independently.
- **Scoped cancellation:** Every `UIWidget` exposes `HideToken` (canceled on hide or dispose) and `DeInitToken` (canceled on `DeInit` / `OnDestroy`).

---

## Usage Examples

### Passing Typed Arguments (`IWindowArgs<TArgs>`)

```csharp
using System.Threading;
using Cysharp.Threading.Tasks;
using EgorLin.UIWidgets.Components;
using EgorLin.UIWidgets.Core;
using UnityEngine;

public readonly struct ItemPopupArgs
{
    public readonly string Title;
    public ItemPopupArgs(string title) => Title = title;
}

public sealed class ScreenItemPopup : UIScreen, IWindowArgs<ItemPopupArgs>
{
    [SerializeField] private TextWidget _titleText;
    [SerializeField] private ButtonWidget _closeButton;

    protected override UniTask OnInitAsync(IWidgetServiceProvider services, CancellationToken ct)
    {
        _closeButton.Subscribe(this, static self => self.Hide());
        return UniTask.CompletedTask;
    }

    public void SetArgs(ItemPopupArgs args)
    {
        _titleText.SetText(args.Title);
    }
}

// Show with args & close via WindowHandle<TScreen>:
var handle = await windowService.ShowAsync<ScreenItemPopup, ItemPopupArgs>(
    new ItemPopupArgs("Upgrade Complete"),
    ct: cancellationToken);

await handle.HideAsync(ct: cancellationToken);
```

### Modal Dialogs with Typed Results (`UIScreen<TResult>`)

```csharp
using System.Threading;
using Cysharp.Threading.Tasks;
using EgorLin.UIWidgets.Components;
using EgorLin.UIWidgets.Core;
using UnityEngine;

public sealed class ScreenConfirm : UIScreen<bool>, IWindowArgs<string>
{
    [SerializeField] private TextWidget _message;
    [SerializeField] private ButtonWidget _yesButton;
    [SerializeField] private ButtonWidget _noButton;

    protected override UniTask OnInitAsync(IWidgetServiceProvider services, CancellationToken ct)
    {
        _yesButton.Subscribe(this, static self => self.SetResult(true));
        _noButton.Subscribe(this, static self => self.SetResult(false));
        return UniTask.CompletedTask;
    }

    public void SetArgs(string message) => _message.SetText(message);
}

// Await the user's choice; WindowService hides/pools the screen automatically:
bool confirmed = await windowService.ShowForResultAsync<ScreenConfirm, string, bool>(
    "Reset progress?",
    ct: cancellationToken);
```

You can also await a button click inline using `HideToken`:

```csharp
await _continueButton.OnClickAsync(HideToken);
```

### 3-Prefab Layout Composition (`LayoutScreen`)

`LayoutScreen` decouples a screen class from its `UILayout` prefabs (`Canvas` + `UILayoutSlot` markers) and reusable `UIWidget` slots:

```csharp
using System.Threading;
using Cysharp.Threading.Tasks;
using EgorLin.UIWidgets.Core;
using EgorLin.UIWidgets.Core.Layouts;

public sealed class ScreenHUD : LayoutScreen
{
    public ComponentTopBar TopBar { get; private set; }
    public ComponentOrdersPanel Orders { get; private set; }

    protected override async UniTask OnInitAsync(IWidgetServiceProvider services, CancellationToken ct)
    {
        await base.OnInitAsync(services, ct); // loads layout, applies SetFullRect(), spawns slot bindings
        TryGetSlot(out TopBar);               // resolve by widget type
        TryGetSlot("OrdersSlot", out Orders); // or by slotName / int slotId
    }
}
```

### Layers, `ShowOptions` & Back-Stack Navigation

```csharp
var navigation = new WindowNavigationService(windowService);

var options = new ShowOptions
{
    LayerOverride = 2,      // e.g., Popup layer
    AddToHistory = true,    // tracked by WindowNavigationService
    Immediate = false
};

await windowService.ShowAsync<ScreenStore>(options, cancellationToken);

// Pop the top screen from the back stack (or attach ScreenBackCloseModule):
await navigation.TryPopAsync(ct: cancellationToken);
```

### Working with Lists (`ListWidget`, `KeyedList`, `VirtualizedListWidget`)

`ListWidget<TItem>` (and non-generic `ListWidget`) handles pooling, async item initialization, and exact-instance removal:

```csharp
// Instantiate `count` distinct pooled items upfront
popUpsList.Prewarm(16);

// Declarative sync binding (reuses existing items, returns extras to pool)
rewardsList.SetItems(rewards, static (item, model, index) =>
{
    item.SetCurrency(model.CurrencyId);
    item.SetAmount(model.Amount);
});
```

Use **`KeyedList<TKey, TItem>`** for O(1) keyed HUD items (world popups, progress bars, lock badges) without manual `foreach` searches:

```csharp
using EgorLin.UIWidgets.Components;

// Over ListWidget<TilePopUpItem>:
var popUps = popUpsList.AsKeyed<int>();
// Or over non-generic ListWidget:
var popUps = popUpsList.AsKeyed<int, TilePopUpItem>();

var view = popUps.GetOrAdd(tileId, out _);
view.SetAmount(amount);

popUps.Update(tileId, newAmount, static (v, val) => v.SetAmount(val));

// Race-safe animated removal: detaches `tileId` immediately so a quick re-Add(tileId)
// won't collide, awaits HideAsync, then returns the exact old instance to the pool.
await popUps.RemoveAsync(tileId, cancellationToken);
```

For large scrollable lists (100+ items), **`VirtualizedListWidget<TItem>`** spawns only the visible viewport range (+ configurable buffer) and recycles items on scroll in $O(\log N)$:

```csharp
leaderboardList.SetItemCount(entries.Count, (item, index) =>
{
    item.Bind(entries[index], index);
});
```

### Modules: Passing DI Dependencies & Getting Modules from Code

1. **Implement `IWidgetServiceProvider`** (wrapping your DI container or service map) and pass it to `WindowService`:

```csharp
using System;
using System.Collections.Generic;
using EgorLin.UIWidgets.Core;

public sealed class DictionaryServiceProvider : IWidgetServiceProvider
{
    private readonly Dictionary<Type, object> _services = new();

    public void Register<T>(T instance) => _services[typeof(T)] = instance;

    public T Resolve<T>() =>
        TryResolve<T>(out var service)
            ? service
            : throw new InvalidOperationException($"Service '{typeof(T).Name}' is not registered.");

    public bool TryResolve<T>(out T service)
    {
        if (_services.TryGetValue(typeof(T), out var raw) && raw is T typed)
        {
            service = typed;
            return true;
        }

        service = default;
        return false;
    }
}

// Pass into WindowService at startup:
var services = new DictionaryServiceProvider();
services.Register<IAudioService>(audioService);

var windowService = new WindowService(catalog, config, serviceProvider: services);
```

2. **Resolve dependencies inside a `[Serializable]` module** via `Services` in `OnBind()`:

```csharp
using System;
using EgorLin.UIWidgets.Components;
using UnityEngine;

[Serializable]
public sealed class CustomButtonSoundModule : ButtonModule
{
    [SerializeField] private string _soundId = "ui_click";

    private IAudioService _audio;

    protected override void OnBind()
    {
        Services.TryResolve(out _audio);
    }

    public override void OnClick()
    {
        _audio?.Play(_soundId);
    }
}
```

3. **Access a module from code** via `GetModule<T>()` or `TryGetModule<T>(out var module)`:

```csharp
// Direct lookup (returns null if not attached)
var stateModule = upgradeButton.GetModule<ButtonStateModule>();
stateModule?.SetAvailable(canUpgrade);

// Safe lookup
if (titleLabel.TryGetModule<LocalizationTextModule>(out var locModule))
{
    locModule.SetLocalizationKey("shop.title");
}
```

### Transitions, Audio & Safe Area

- **Custom transitions:** Implement `IWidgetTransition` on a `WidgetModule` or a `MonoBehaviour` on the same `GameObject`.
- **Audio hook:** Register an `IUISoundPlayer` in `IWidgetServiceProvider` and attach `ButtonSoundModule` / `ScreenSoundModule`.
- **Async sprites:** `await iconWidget.SetSpriteAsync(AssetRef<Sprite>.FromKey("icons/sword"), HideToken);` cancels superseded in-flight loads and releases previous handles automatically.
- **Safe Area:** Attach `SafeAreaFitter` to any `RectTransform`—it updates on `OnEnable` / `OnRectTransformDimensionsChange` with per-edge flags (`SafeAreaEdges`) and pixel padding.

---

## Built-in Widgets

| Widget | Wraps / Purpose | Highlights |
|---|---|---|
| `UIWidget` | Base `RectTransform` widget | Lifecycle (`ShowAsync`/`HideAsync`), recursive child init & show/hide, `SubWidgets`, `[SerializeReference]` modules |
| `TextWidget` | `TMP_Text` | String/numeric caching, `ReadOnlySpan<char>`, `SetValueFormat`, `SetTextFormat`, `TextModule` hooks |
| `ButtonWidget` | `Button` | `Subscribe`, `OnClickAsync(ct)`, `IInteractableGuard` lock protection, `ButtonModule` press/click hooks |
| `ImageWidget` | `Image` | Sync `SetSprite` & cancel-safe `SetSpriteAsync(AssetRef<Sprite>)` with handle cleanup |
| `ToggleWidget` | `Toggle` | `Subscribe(Action<bool>)`, `SetIsOn(value, notify)`, `Interactable` |
| `ProgressWidget` | `Slider` | `Subscribe(Action<float>)`, `SetValue(normalized, notify)`, `Interactable` |
| `InputFieldWidget` | `TMP_InputField` | `OnValueChanged` / `OnSubmit` / `OnEndEdit` / `OnFocusChanged` signals, `SetText(value, notify)` |
| `DropdownWidget` | `TMP_Dropdown` | `SetOptions(IReadOnlyList<string>)`, `Subscribe`, `SetValue` |
| `ListWidget<TItem>` / `ListWidget` | Pooled dynamic lists | `Prewarm`, `Add` / `AddAsync`, `Remove` / `RemoveAsync`, `SetItems` / `SetItemsAsync` |
| `KeyedList<TKey, TItem>` | Keyed wrapper over `ListWidget` | O(1) `Add`, `GetOrAdd`, `TryGet`, `Update`, `Sync`, race-safe `RemoveAsync` |
| `VirtualizedListWidget<TItem>` | Pooled `ScrollRect` virtualization | $O(\log N)$ visible range, variable item sizes, `TryGetVisibleItem`, auto-recycling on scroll |
| `SafeAreaFitter` | Notch / cutout fitting | Event-driven (`OnRectTransformDimensionsChange`), edge masks, pixel padding |

---

## Optional Auto-Enabled Integrations (`versionDefines`)

Each integration assembly compiles **only** when the corresponding package is installed in your project:

| Assembly | Activated When Installed | Provides |
|---|---|---|
| `com.egorlin.uiwidgets.Addressables` | `com.unity.addressables` | `AddressablesResourceLoader` (dedup + refcount + cancel-safe) |
| `com.egorlin.uiwidgets.URP` | `com.unity.render-pipelines.universal` | `UrpCameraStackAdapter` |
| `com.egorlin.uiwidgets.DIsolated` | `com.egorlin.disolated` | `DiWidgetServiceProvider`, `container.BindUIWidgets(...)` |
| `com.egorlin.uiwidgets.ControllersTree` | `com.egorlin.controllerstree` | `ScreenControllerBase<TScreen>`, `ScreenControllerBase<TScreen, TArgs>` |
| `com.egorlin.uiwidgets.EventBus` | `com.egorlin.eventbus` | `WindowEventBusObserver`, `UIWidgetsEvents`, `EventBus*Module` |
| `com.egorlin.uiwidgets.PrimeTween` | `com.kyrylokuzyk.primetween` | `PrimeTweenTransitionModule`, `PrimeTweenButtonPressModule` |

---

## Editor Tooling (UI Toolkit)

- **`Project Settings > UIWidgets`:** Configure `UIWidgetsProjectProfile` (default Config/Catalog/LayoutPreferences, split `ScriptsRoot` / `PrefabsRoot` / `FlowRoot`, naming templates, hierarchy badges).
- **`Tools/UIWidgets/Creation Wizard`:** Generates C# scripts + prefabs (`Screen*`, `Layout*`, `Component*`, optional `ScreenControllerBase`) and registers screens in `WindowCatalogConfig`.
- **`Tools/UIWidgets/Catalog & Validator`:** Browse registered screens by layer and validate missing `[RequiredReference]` fields, legacy `UnityEngine.UI.Text` / `InputField`, broken `AssetRef<>` references, and `UILayoutSlot` issues.
- **`Tools/UIWidgets/Runtime Debugger`:** Play Mode inspector for live `WindowService` instances, layer ordering, focus state, and quick `Hide` / `HideAll` controls.
- **Inspectors & Drawers:** `UIWidgetEditor` with `AdvancedDropdown` module picker (`ModuleTypeCompatibility`), `UILayoutEditor`, `WindowCatalogConfigEditor`, `AssetRefDrawer` (direct + Addressables), `[RequiredReference]` inline validator, `[Layer]` dropdown, and Hierarchy `HiddenByDefault` badges.

---

## Assembly Structure

- `Runtime/Core/` (`com.egorlin.uiwidgets.Core`) — contracts, `WindowService`, `UIScreen`, `UIWidget`, `LayoutScreen`, pooling, resource loading, navigation
- `Runtime/Components/` (`com.egorlin.uiwidgets.Components`) — TMP widgets, lists, `KeyedList`, `VirtualizedListWidget`, `SafeAreaFitter`, built-in modules
- `Runtime/Integrations/*` — optional `versionDefines`-gated adapters
- `Editor/` (`com.egorlin.uiwidgets.Editor`, `Addressables.Editor`) — UI Toolkit settings, inspectors, drawers, wizard, catalog validator, debugger
- `Tests/` (`EditMode`, `Integrations`, `PlayMode`) — NUnit test suites (add `"com.egorlin.uiwidgets"` to `"testables"` in `Packages/manifest.json` to run in a consumer project)

---

## License

Licensed under the [MIT License](LICENSE.md).
