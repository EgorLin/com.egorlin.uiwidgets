using System;
using Cysharp.Threading.Tasks;
using EgorLin.UIWidgets.Core;
using UnityEditor;
using UnityEditor.IMGUI.Controls;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace EgorLin.UIWidgets.Editor
{
    [CustomEditor(typeof(UIWidget), editorForChildClasses: true)]
    [CanEditMultipleObjects]
    public class UIWidgetEditor : UnityEditor.Editor
    {
        public override VisualElement CreateInspectorGUI()
        {
            var root = new VisualElement();
            BuildHeader(root);
            BuildStandardFields(root);
            BuildModulesSection(root);
            return root;
        }

        private void BuildHeader(VisualElement root)
        {
            var widget = target as UIWidget;
            if (widget == null)
            {
                return;
            }

            var header = new VisualElement
            {
                style =
                {
                    flexDirection = FlexDirection.Row,
                    alignItems = Align.Center,
                    justifyContent = Justify.SpaceBetween,
                    backgroundColor = new Color(0.18f, 0.19f, 0.22f, 0.7f),
                    paddingLeft = 8,
                    paddingRight = 8,
                    paddingTop = 6,
                    paddingBottom = 6,
                    marginBottom = 6,
                    borderTopLeftRadius = 4,
                    borderTopRightRadius = 4,
                    borderBottomLeftRadius = 4,
                    borderBottomRightRadius = 4
                }
            };

            var left = new VisualElement { style = { flexDirection = FlexDirection.Row, alignItems = Align.Center } };
            var typeLabel = new Label(widget.GetType().Name)
            {
                style = { unityFontStyleAndWeight = FontStyle.Bold, marginRight = 8 }
            };
            var statePill = new Label(widget.State.ToString())
            {
                style =
                {
                    backgroundColor = new Color(0.24f, 0.36f, 0.52f),
                    color = Color.white,
                    paddingLeft = 6,
                    paddingRight = 6,
                    paddingTop = 2,
                    paddingBottom = 2,
                    borderTopLeftRadius = 3,
                    borderTopRightRadius = 3,
                    borderBottomLeftRadius = 3,
                    borderBottomRightRadius = 3,
                    fontSize = 11
                }
            };
            left.Add(typeLabel);
            left.Add(statePill);
            header.Add(left);

            var right = new VisualElement { style = { flexDirection = FlexDirection.Row } };
            var showBtn = new Button(() => widget.ShowAsync().Forget()) { text = "Show" };
            var hideBtn = new Button(() => widget.HideAsync().Forget()) { text = "Hide" };
            right.Add(showBtn);
            right.Add(hideBtn);
            right.style.display = Application.isPlaying ? DisplayStyle.Flex : DisplayStyle.None;
            header.Add(right);

            if (Application.isPlaying)
            {
                root.schedule.Execute(() =>
                {
                    if (widget != null)
                    {
                        statePill.text = widget.State.ToString();
                    }
                }).Every(200);
            }

            root.Add(header);
        }

        private void BuildStandardFields(VisualElement root)
        {
            var iterator = serializedObject.GetIterator();
            if (!iterator.NextVisible(true))
            {
                return;
            }

            do
            {
                if (iterator.name == "m_Script" || iterator.name == "_modules")
                {
                    continue;
                }

                var field = new PropertyField(iterator.Copy());
                field.Bind(serializedObject);
                root.Add(field);
            }
            while (iterator.NextVisible(false));
        }

        private void BuildModulesSection(VisualElement root)
        {
            var modulesProp = serializedObject.FindProperty("_modules");
            if (modulesProp == null)
            {
                return;
            }

            var section = new Foldout
            {
                text = "Modules",
                value = true,
                style = { marginTop = 8 }
            };

            var listContainer = new VisualElement();
            section.Add(listContainer);

            void RebuildModules()
            {
                listContainer.Clear();
                serializedObject.Update();

                if (modulesProp.arraySize == 0)
                {
                    listContainer.Add(new Label("No modules attached.")
                    {
                        style = { color = new Color(0.6f, 0.6f, 0.6f), marginBottom = 4, marginLeft = 4 }
                    });
                }

                for (var i = 0; i < modulesProp.arraySize; i++)
                {
                    var index = i;
                    var elemProp = modulesProp.GetArrayElementAtIndex(index);
                    var card = new VisualElement
                    {
                        style =
                        {
                            borderLeftWidth = 2,
                            borderLeftColor = new Color(0.32f, 0.56f, 0.85f),
                            backgroundColor = new Color(0.16f, 0.17f, 0.19f, 0.45f),
                            paddingLeft = 6,
                            paddingRight = 6,
                            paddingTop = 4,
                            paddingBottom = 4,
                            marginBottom = 4
                        }
                    };

                    var cardHeader = new VisualElement
                    {
                        style =
                        {
                            flexDirection = FlexDirection.Row,
                            justifyContent = Justify.SpaceBetween,
                            alignItems = Align.Center
                        }
                    };

                    var typeName = ExtractManagedTypeName(elemProp.managedReferenceFullTypename);
                    cardHeader.Add(new Label(typeName)
                    {
                        style = { unityFontStyleAndWeight = FontStyle.Bold }
                    });

                    var removeBtn = new Button(() =>
                    {
                        serializedObject.Update();
                        modulesProp.DeleteArrayElementAtIndex(index);
                        serializedObject.ApplyModifiedProperties();
                        RebuildModules();
                    })
                    {
                        text = "×",
                        tooltip = "Remove module",
                        style = { width = 22 }
                    };
                    cardHeader.Add(removeBtn);
                    card.Add(cardHeader);

                    var propField = new PropertyField(elemProp) { label = string.Empty };
                    propField.Bind(serializedObject);
                    card.Add(propField);
                    listContainer.Add(card);
                }
            }

            var addButton = new Button();
            addButton.text = "+ Add Module";
            addButton.clicked += () =>
            {
                var compatible = ModuleTypeCompatibility.GetCompatibleModuleTypes(target.GetType());
                if (compatible.Count == 0)
                {
                    return;
                }

                var dropdown = new ModuleTypeDropdown(new AdvancedDropdownState(), compatible, moduleType =>
                {
                    serializedObject.Update();
                    var newIndex = modulesProp.arraySize;
                    modulesProp.InsertArrayElementAtIndex(newIndex);
                    var newElem = modulesProp.GetArrayElementAtIndex(newIndex);
                    newElem.managedReferenceValue = Activator.CreateInstance(moduleType);
                    serializedObject.ApplyModifiedProperties();
                    RebuildModules();
                });

                dropdown.Show(addButton.worldBound);
            };

            RebuildModules();
            section.Add(addButton);
            root.Add(section);
        }

        private static string ExtractManagedTypeName(string fullTypename)
        {
            if (string.IsNullOrEmpty(fullTypename))
            {
                return "(Null Module)";
            }

            var spaceIdx = fullTypename.IndexOf(' ');
            var typePart = spaceIdx >= 0 ? fullTypename.Substring(spaceIdx + 1) : fullTypename;
            var dotIdx = typePart.LastIndexOf('.');
            return dotIdx >= 0 ? typePart.Substring(dotIdx + 1) : typePart;
        }
    }
}
