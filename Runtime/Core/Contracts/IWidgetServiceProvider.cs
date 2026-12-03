using System;

namespace EgorLin.UIWidgets.Core
{
    public interface IWidgetServiceProvider
    {
        T Resolve<T>();
        bool TryResolve<T>(out T service);
    }

    public sealed class NullWidgetServiceProvider : IWidgetServiceProvider
    {
        public static readonly NullWidgetServiceProvider Instance = new NullWidgetServiceProvider();

        private NullWidgetServiceProvider()
        {
        }

        public T Resolve<T>()
        {
            throw new InvalidOperationException($"No IWidgetServiceProvider configured to resolve service of type '{typeof(T).FullName}'.");
        }

        public bool TryResolve<T>(out T service)
        {
            service = default;
            return false;
        }
    }
}
