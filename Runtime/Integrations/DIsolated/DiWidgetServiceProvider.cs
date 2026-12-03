#if UIWIDGETS_DISOLATED
using System;
using EgorLin.DIsolated.Core;
using EgorLin.UIWidgets.Core;

namespace EgorLin.UIWidgets.DIsolated
{
    public sealed class DiWidgetServiceProvider : IWidgetServiceProvider
    {
        private readonly IObjectResolver _resolver;

        public DiWidgetServiceProvider(IObjectResolver resolver)
        {
            _resolver = resolver ?? throw new ArgumentNullException(nameof(resolver));
        }

        public T Resolve<T>()
        {
            return _resolver.Resolve<T>();
        }

        public bool TryResolve<T>(out T service)
        {
            if (_resolver is DiContainer container && container.TryResolve(typeof(T), out var obj) && obj is T typed)
            {
                service = typed;
                return true;
            }

            try
            {
                service = _resolver.Resolve<T>();
                return service != null;
            }
            catch
            {
                service = default;
                return false;
            }
        }
    }
}
#endif
