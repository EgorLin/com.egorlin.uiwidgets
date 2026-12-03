using EgorLin.UIWidgets.Core;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace EgorLin.UIWidgets.Editor
{
    [CustomEditor(typeof(WindowCatalogConfig))]
    public sealed class WindowCatalogConfigEditor : UnityEditor.Editor
    {
        public override VisualElement CreateInspectorGUI()
        {
            var root = new VisualElement();

            var toolbar = new VisualElement { style = { flexDirection = FlexDirection.Row, marginBottom = 6 } };
            toolbar.Add(new Button(SyncTypeNames) { text = "Sync Type Names" });
            toolbar.Add(new Button(UIWidgetsCatalogWindow.Open) { text = "Open Catalog & Validator" });
            root.Add(toolbar);

            InspectorElement.FillDefaultInspector(root, serializedObject, this);
            return root;
        }

        private void SyncTypeNames()
        {
            var catalog = (WindowCatalogConfig)target;
            serializedObject.Update();
            var entriesProp = serializedObject.FindProperty("_entries");
            for (var i = 0; i < entriesProp.arraySize; i++)
            {
                var entryProp = entriesProp.GetArrayElementAtIndex(i);
                var screenProp = entryProp.FindPropertyRelative("Screen");
                var directProp = screenProp.FindPropertyRelative("_directRef");
                var typeNameProp = entryProp.FindPropertyRelative("AssemblyQualifiedTypeName");

                var direct = directProp.objectReferenceValue;
                if (direct != null)
                {
                    typeNameProp.stringValue = direct.GetType().AssemblyQualifiedName;
                }
            }

            serializedObject.ApplyModifiedProperties();
            catalog.InvalidateCache();
            EditorUtility.SetDirty(catalog);
        }
    }
}
