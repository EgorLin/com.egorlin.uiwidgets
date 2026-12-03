using System;
using System.Collections.Generic;
using UnityEditor.IMGUI.Controls;

namespace EgorLin.UIWidgets.Editor
{
    internal sealed class ModuleTypeDropdown : AdvancedDropdown
    {
        private sealed class ModuleItem : AdvancedDropdownItem
        {
            public readonly Type ModuleType;

            public ModuleItem(Type moduleType) : base(moduleType.Name)
            {
                ModuleType = moduleType;
            }
        }

        private readonly List<Type> _types;
        private readonly Action<Type> _onSelected;

        public ModuleTypeDropdown(AdvancedDropdownState state, List<Type> types, Action<Type> onSelected)
            : base(state)
        {
            _types = types;
            _onSelected = onSelected;
            minimumSize = new UnityEngine.Vector2(260f, 320f);
        }

        protected override AdvancedDropdownItem BuildRoot()
        {
            var root = new AdvancedDropdownItem("Add Widget Module");
            var categories = new Dictionary<string, AdvancedDropdownItem>(StringComparer.Ordinal);

            for (var i = 0; i < _types.Count; i++)
            {
                var type = _types[i];
                var category = ModuleTypeCompatibility.GetCategoryName(type);
                if (!categories.TryGetValue(category, out var parent))
                {
                    parent = new AdvancedDropdownItem(category);
                    categories[category] = parent;
                    root.AddChild(parent);
                }

                parent.AddChild(new ModuleItem(type));
            }

            return root;
        }

        protected override void ItemSelected(AdvancedDropdownItem item)
        {
            if (item is ModuleItem moduleItem)
            {
                _onSelected?.Invoke(moduleItem.ModuleType);
            }
        }
    }
}
