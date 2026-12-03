using System;
using System.Collections.Generic;
using EgorLin.UIWidgets.Components;
using EgorLin.UIWidgets.Core;
using UnityEditor;

namespace EgorLin.UIWidgets.Editor
{
    public static class ModuleTypeCompatibility
    {
        public static bool IsModuleCompatible(Type ownerType, Type moduleType)
        {
            if (ownerType == null || moduleType == null)
            {
                return false;
            }

            if (moduleType.IsAbstract || moduleType.IsInterface || moduleType.ContainsGenericParameters)
            {
                return false;
            }

            if (!typeof(IWidgetModule).IsAssignableFrom(moduleType))
            {
                return false;
            }

            if (typeof(IScreenModule).IsAssignableFrom(moduleType) && !typeof(UIScreen).IsAssignableFrom(ownerType))
            {
                return false;
            }

            if (typeof(IButtonModule).IsAssignableFrom(moduleType) && !typeof(ButtonWidget).IsAssignableFrom(ownerType))
            {
                return false;
            }

            if (typeof(ITextModule).IsAssignableFrom(moduleType) && !typeof(TextWidget).IsAssignableFrom(ownerType))
            {
                return false;
            }

            if (typeof(IImageModule).IsAssignableFrom(moduleType) && !typeof(ImageWidget).IsAssignableFrom(ownerType))
            {
                return false;
            }

            if (typeof(IListModule).IsAssignableFrom(moduleType) && !DerivesFromGenericList(ownerType))
            {
                return false;
            }

            return true;
        }

        public static string GetCategoryName(Type moduleType)
        {
            if (typeof(IScreenModule).IsAssignableFrom(moduleType))
            {
                return "Screen Modules";
            }

            if (typeof(IButtonModule).IsAssignableFrom(moduleType))
            {
                return "Button Modules";
            }

            if (typeof(ITextModule).IsAssignableFrom(moduleType))
            {
                return "Text Modules";
            }

            if (typeof(IImageModule).IsAssignableFrom(moduleType))
            {
                return "Image Modules";
            }

            if (typeof(IListModule).IsAssignableFrom(moduleType))
            {
                return "List Modules";
            }

            return "Widget Modules";
        }

        public static List<Type> GetCompatibleModuleTypes(Type ownerType)
        {
            var result = new List<Type>();
            var derived = TypeCache.GetTypesDerivedFrom<IWidgetModule>();
            for (var i = 0; i < derived.Count; i++)
            {
                var candidate = derived[i];
                if (IsModuleCompatible(ownerType, candidate))
                {
                    result.Add(candidate);
                }
            }

            result.Sort(static (a, b) => string.Compare(a.Name, b.Name, StringComparison.Ordinal));
            return result;
        }

        private static bool DerivesFromGenericList(Type type)
        {
            while (type != null)
            {
                if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(ListWidget<>))
                {
                    return true;
                }

                type = type.BaseType;
            }

            return false;
        }
    }
}
