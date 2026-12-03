using System;
using System.Collections.Generic;
using UnityEngine;

namespace EgorLin.UIWidgets.Core.Layouts
{
    [Serializable]
    public struct AspectRange
    {
        public float MinAspect;
        public float MaxAspect;

        public bool Contains(float aspect)
        {
            return aspect >= MinAspect && aspect <= MaxAspect;
        }
    }

    [Serializable]
    public struct LayoutTargetFilter
    {
        public bool CheckPlatform;
        public RuntimePlatform[] Platforms;
        public bool CheckAspects;
        public AspectRange[] Aspects;
    }

    public readonly struct LayoutQueryContext
    {
        public RuntimePlatform Platform { get; }
        public int ScreenWidth { get; }
        public int ScreenHeight { get; }
        public float Aspect => ScreenHeight > 0 ? (float)ScreenWidth / ScreenHeight : 0f;

        public LayoutQueryContext(RuntimePlatform platform, int screenWidth, int screenHeight)
        {
            Platform = platform;
            ScreenWidth = screenWidth;
            ScreenHeight = screenHeight;
        }

        public static LayoutQueryContext Current => new LayoutQueryContext(Application.platform, Screen.width, Screen.height);
    }

    public interface ILayoutSelector
    {
        int SelectLayoutIndex(IReadOnlyList<LayoutScreen.LayoutEntry> layouts, in LayoutQueryContext context);
    }

    public sealed class DefaultLayoutSelector : ILayoutSelector
    {
        public static readonly DefaultLayoutSelector Instance = new DefaultLayoutSelector();

        public int SelectLayoutIndex(IReadOnlyList<LayoutScreen.LayoutEntry> layouts, in LayoutQueryContext context)
        {
            if (layouts == null || layouts.Count == 0)
            {
                return -1;
            }

            for (var i = 0; i < layouts.Count; i++)
            {
                if (IsMatch(layouts[i].TargetFilter, in context))
                {
                    return i;
                }
            }

            return 0;
        }

        private static bool IsMatch(in LayoutTargetFilter filter, in LayoutQueryContext context)
        {
            if (filter.CheckPlatform && filter.Platforms != null && filter.Platforms.Length > 0)
            {
                var platformMatched = false;
                for (var i = 0; i < filter.Platforms.Length; i++)
                {
                    if (filter.Platforms[i] == context.Platform)
                    {
                        platformMatched = true;
                        break;
                    }
                }

                if (!platformMatched)
                {
                    return false;
                }
            }

            if (filter.CheckAspects && filter.Aspects != null && filter.Aspects.Length > 0)
            {
                if (context.ScreenHeight <= 0)
                {
                    return false;
                }

                var aspect = context.Aspect;
                var aspectMatched = false;
                for (var i = 0; i < filter.Aspects.Length; i++)
                {
                    if (filter.Aspects[i].Contains(aspect))
                    {
                        aspectMatched = true;
                        break;
                    }
                }

                if (!aspectMatched)
                {
                    return false;
                }
            }

            return true;
        }
    }
}
