using System.Collections.Generic;
using EgorLin.UIWidgets.Core.Attributes;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace EgorLin.UIWidgets.Editor
{
    [CustomPropertyDrawer(typeof(LayerAttribute))]
    public sealed class LayerDrawer : PropertyDrawer
    {
        private static readonly string[] DefaultLayerNames =
        {
            "Background",
            "HUD",
            "Popup",
            "Overlay",
            "Tutorial",
            "System"
        };

        public override VisualElement CreatePropertyGUI(SerializedProperty property)
        {
            if (property.propertyType != SerializedPropertyType.Integer)
            {
                return new PropertyField(property);
            }

            var profile = UIWidgetsProjectProfile.FindActiveProfile();
            var names = profile != null && profile.DefaultConfig != null && profile.DefaultConfig.LayerNames.Length > 0
                ? profile.DefaultConfig.LayerNames
                : DefaultLayerNames;

            var choices = new List<string>(names.Length);
            for (var i = 0; i < names.Length; i++)
            {
                choices.Add($"{i}: {names[i]}");
            }

            var current = property.intValue;
            if (current < 0 || current >= choices.Count)
            {
                return new PropertyField(property);
            }

            var popup = new PopupField<string>(property.displayName, choices, current);
            popup.RegisterValueChangedCallback(evt =>
            {
                var idx = choices.IndexOf(evt.newValue);
                if (idx >= 0)
                {
                    property.intValue = idx;
                    property.serializedObject.ApplyModifiedProperties();
                }
            });

            popup.TrackPropertyValue(property, prop =>
            {
                var idx = prop.intValue;
                if (idx >= 0 && idx < choices.Count)
                {
                    popup.SetValueWithoutNotify(choices[idx]);
                }
            });

            return popup;
        }
    }
}
