#if UNITY_EDITOR
using System;
using System.Collections.Generic;

namespace EgorLin.UIWidgets.Core
{
    internal static class WindowServiceDiagnostics
    {
        private static readonly List<WeakReference<WindowService>> ActiveServices = new List<WeakReference<WindowService>>();

        public static void Register(WindowService service)
        {
            if (service == null)
            {
                return;
            }

            PruneDead();
            for (var i = 0; i < ActiveServices.Count; i++)
            {
                if (ActiveServices[i].TryGetTarget(out var existing) && ReferenceEquals(existing, service))
                {
                    return;
                }
            }

            ActiveServices.Add(new WeakReference<WindowService>(service));
        }

        public static void Unregister(WindowService service)
        {
            if (service == null)
            {
                return;
            }

            for (var i = ActiveServices.Count - 1; i >= 0; i--)
            {
                if (!ActiveServices[i].TryGetTarget(out var existing) || ReferenceEquals(existing, service))
                {
                    ActiveServices.RemoveAt(i);
                }
            }
        }

        public static void GetActiveServices(List<WindowService> results)
        {
            results.Clear();
            for (var i = ActiveServices.Count - 1; i >= 0; i--)
            {
                if (ActiveServices[i].TryGetTarget(out var service))
                {
                    results.Add(service);
                }
                else
                {
                    ActiveServices.RemoveAt(i);
                }
            }
        }

        private static void PruneDead()
        {
            for (var i = ActiveServices.Count - 1; i >= 0; i--)
            {
                if (!ActiveServices[i].TryGetTarget(out _))
                {
                    ActiveServices.RemoveAt(i);
                }
            }
        }
    }
}
#endif
