using EgorLin.UIWidgets.Components;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace EgorLin.UIWidgets.Editor
{
    [CustomPropertyDrawer(typeof(SafeAreaEdges))]
    public sealed class SafeAreaEdgesDrawer : PropertyDrawer
    {
        public override VisualElement CreatePropertyGUI(SerializedProperty property)
        {
            var field = new EnumFlagsField(property.displayName, (SafeAreaEdges)property.intValue);
            field.BindProperty(property);
            return field;
        }
    }
}
