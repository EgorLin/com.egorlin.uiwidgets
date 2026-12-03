using EgorLin.UIWidgets.Core.Attributes;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace EgorLin.UIWidgets.Editor
{
    [CustomPropertyDrawer(typeof(RequiredReferenceAttribute))]
    public sealed class RequiredReferenceDrawer : PropertyDrawer
    {
        public override VisualElement CreatePropertyGUI(SerializedProperty property)
        {
            var container = new VisualElement();
            var field = new PropertyField(property);
            container.Add(field);

            var warning = new VisualElement
            {
                style =
                {
                    flexDirection = FlexDirection.Row,
                    alignItems = Align.Center,
                    marginLeft = 16,
                    marginBottom = 2
                }
            };

            var icon = new Image
            {
                image = UIWidgetsEditorIcons.Error,
                style = { width = 14, height = 14, marginRight = 4 }
            };
            var label = new Label("Required reference is missing")
            {
                style = { color = new Color(0.95f, 0.32f, 0.32f), fontSize = 11 }
            };
            warning.Add(icon);
            warning.Add(label);
            container.Add(warning);

            void RefreshWarning()
            {
                var isMissing = property.propertyType == SerializedPropertyType.ObjectReference
                                && property.objectReferenceValue == null;
                warning.style.display = isMissing ? DisplayStyle.Flex : DisplayStyle.None;
            }

            RefreshWarning();
            container.TrackPropertyValue(property, _ => RefreshWarning());
            return container;
        }
    }
}
