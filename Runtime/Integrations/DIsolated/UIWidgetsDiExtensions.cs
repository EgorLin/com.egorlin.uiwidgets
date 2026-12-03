#if UIWIDGETS_DISOLATED
using EgorLin.DIsolated.Core;
using EgorLin.UIWidgets.Core;
using EgorLin.UIWidgets.Core.Layouts;
using UnityEngine;

namespace EgorLin.UIWidgets.DIsolated
{
    public static class UIWidgetsDiExtensions
    {
        public static void BindUIWidgets(
            this DiContainer container,
            IWindowCatalog catalog,
            WindowSystemConfig config = null,
            IResourceLoader resourceLoader = null,
            IWindowPool pool = null,
            ILayoutSelector layoutSelector = null,
            Transform uiRoot = null,
            Camera uiCamera = null,
            bool bindNavigation = true,
            bool bindInteractableGuard = false)
        {
            var provider = new DiWidgetServiceProvider(container);
            container.BindInstance<IWidgetServiceProvider>(provider);

            var windowService = new WindowService(
                catalog,
                config,
                resourceLoader,
                pool,
                provider,
                layoutSelector,
                uiRoot,
                uiCamera);
            container.BindInstance<IWindowService>(windowService);

            if (bindNavigation)
            {
                var nav = new WindowNavigationService(windowService);
                container.BindInstance<IWindowNavigationService>(nav);
            }

            if (bindInteractableGuard)
            {
                var guard = new InteractableGuard();
                container.BindInstance<IInteractableGuard>(guard);
            }
        }
    }
}
#endif
