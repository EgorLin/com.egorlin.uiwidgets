using EgorLin.UIWidgets.Core.Layouts;
using UnityEditor;
using UnityEngine.UIElements;

namespace EgorLin.UIWidgets.Editor
{
    [CustomEditor(typeof(UILayout))]
    [CanEditMultipleObjects]
    public sealed class UILayoutEditor : UIWidgetEditor
    {
        public override VisualElement CreateInspectorGUI()
        {
            var root = base.CreateInspectorGUI();

            var collectBtn = new Button(() =>
            {
                foreach (var obj in targets)
                {
                    if (!(obj is UILayout layout))
                    {
                        continue;
                    }

                    var slots = layout.GetComponentsInChildren<UILayoutSlot>(true);
                    Undo.RecordObject(layout, "Collect Child Slots");
                    var so = new SerializedObject(layout);
                    var slotsProp = so.FindProperty("_slots");
                    slotsProp.arraySize = slots.Length;
                    for (var i = 0; i < slots.Length; i++)
                    {
                        slotsProp.GetArrayElementAtIndex(i).objectReferenceValue = slots[i];
                    }

                    so.ApplyModifiedProperties();
                    EditorUtility.SetDirty(layout);
                }
            })
            {
                text = "Collect Child Slots",
                style = { marginTop = 6 }
            };

            root.Add(collectBtn);
            return root;
        }
    }
}
