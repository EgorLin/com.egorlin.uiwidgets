using System;
using System.Collections.Generic;
using EgorLin.UIWidgets.Core;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace EgorLin.UIWidgets.Editor
{
    [CustomPropertyDrawer(typeof(AssetRef<>), true)]
    public sealed class AssetRefDrawer : PropertyDrawer
    {
        public override VisualElement CreatePropertyGUI(SerializedProperty property)
        {
            var directProp = property.FindPropertyRelative("_directRef");
            var keyProp = property.FindPropertyRelative("_addressableKey");
            var assetType = ExtractTargetType(fieldInfo?.FieldType);

            var root = new VisualElement
            {
                style =
                {
                    flexDirection = FlexDirection.Row,
                    alignItems = Align.Center,
                    marginTop = 1,
                    marginBottom = 1
                }
            };

            var useKey = directProp.objectReferenceValue == null && !string.IsNullOrEmpty(keyProp.stringValue);

            var modeButton = new Button
            {
                text = useKey ? "Key" : "Direct",
                tooltip = "Toggle between Direct asset reference and Addressable key",
                style =
                {
                    width = 52,
                    marginRight = 4
                }
            };

            var objectField = new ObjectField(property.displayName)
            {
                objectType = assetType,
                allowSceneObjects = true,
                style = { flexGrow = 1 }
            };
            objectField.BindProperty(directProp);

            var keyField = new TextField(property.displayName)
            {
                style = { flexGrow = 1 }
            };
            keyField.BindProperty(keyProp);

            var pingBtn = new Button(() =>
            {
                var resolved = AssetRefAddressablesBridge.TryResolveEditorAsset?.Invoke(keyProp.stringValue, assetType);
                if (resolved != null)
                {
                    EditorGUIUtility.PingObject(resolved);
                }
            })
            {
                text = "Find",
                tooltip = "Locate Addressable asset in Project window",
                style = { width = 44, marginLeft = 2 }
            };

            void UpdateVisibility(bool keyMode)
            {
                modeButton.text = keyMode ? "Key" : "Direct";
                objectField.style.display = keyMode ? DisplayStyle.None : DisplayStyle.Flex;
                keyField.style.display = keyMode ? DisplayStyle.Flex : DisplayStyle.None;
                pingBtn.style.display = keyMode && AssetRefAddressablesBridge.IsAvailable
                    ? DisplayStyle.Flex
                    : DisplayStyle.None;
            }

            modeButton.clicked += () =>
            {
                useKey = !useKey;
                if (useKey)
                {
                    var currentObj = directProp.objectReferenceValue;
                    if (currentObj != null && string.IsNullOrEmpty(keyProp.stringValue))
                    {
                        var detectedKey = AssetRefAddressablesBridge.TryGetAddressableKey?.Invoke(currentObj);
                        if (!string.IsNullOrEmpty(detectedKey))
                        {
                            keyProp.stringValue = detectedKey;
                        }
                    }

                    directProp.objectReferenceValue = null;
                }
                else
                {
                    if (directProp.objectReferenceValue == null && !string.IsNullOrEmpty(keyProp.stringValue))
                    {
                        var resolved = AssetRefAddressablesBridge.TryResolveEditorAsset?.Invoke(keyProp.stringValue, assetType);
                        if (resolved != null)
                        {
                            directProp.objectReferenceValue = resolved;
                        }
                    }

                    keyProp.stringValue = string.Empty;
                }

                property.serializedObject.ApplyModifiedProperties();
                UpdateVisibility(useKey);
            };

            UpdateVisibility(useKey);

            root.Add(objectField);
            root.Add(keyField);
            root.Add(pingBtn);
            root.Add(modeButton);
            return root;
        }

        private static Type ExtractTargetType(Type fieldType)
        {
            if (fieldType == null)
            {
                return typeof(UnityEngine.Object);
            }

            if (fieldType.IsArray)
            {
                fieldType = fieldType.GetElementType();
            }
            else if (fieldType.IsGenericType && fieldType.GetGenericTypeDefinition() == typeof(List<>))
            {
                fieldType = fieldType.GetGenericArguments()[0];
            }

            while (fieldType != null)
            {
                if (fieldType.IsGenericType && fieldType.GetGenericTypeDefinition() == typeof(AssetRef<>))
                {
                    return fieldType.GetGenericArguments()[0];
                }

                fieldType = fieldType.BaseType;
            }

            return typeof(UnityEngine.Object);
        }
    }
}
