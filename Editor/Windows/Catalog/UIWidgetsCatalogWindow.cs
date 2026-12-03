using System;
using EgorLin.UIWidgets.Core;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace EgorLin.UIWidgets.Editor
{
    public sealed class UIWidgetsCatalogWindow : EditorWindow
    {
        private WindowCatalogConfig _catalog;
        private string _searchFilter = string.Empty;
        private ScrollView _catalogList;
        private ScrollView _issuesList;

        [MenuItem("Tools/UIWidgets/Catalog & Validator")]
        public static void Open()
        {
            var wnd = GetWindow<UIWidgetsCatalogWindow>();
            wnd.titleContent = new GUIContent("UIWidgets Catalog & Validator");
            wnd.minSize = new Vector2(560f, 420f);
        }

        private void CreateGUI()
        {
            var profile = UIWidgetsProjectProfile.FindActiveProfile();
            if (_catalog == null && profile != null)
            {
                _catalog = profile.DefaultCatalog;
            }

            var root = rootVisualElement;
            root.style.paddingLeft = 10;
            root.style.paddingRight = 10;
            root.style.paddingTop = 8;

            var topBar = new VisualElement { style = { flexDirection = FlexDirection.Row, marginBottom = 6 } };
            var catalogField = new ObjectField("Catalog")
            {
                objectType = typeof(WindowCatalogConfig),
                value = _catalog,
                style = { flexGrow = 1, marginRight = 6 }
            };
            catalogField.RegisterValueChangedCallback(evt =>
            {
                _catalog = evt.newValue as WindowCatalogConfig;
                RefreshCatalog();
            });
            topBar.Add(catalogField);

            var validateBtn = new Button(RunValidation) { text = "Run Validation" };
            topBar.Add(validateBtn);
            root.Add(topBar);

            var search = new ToolbarSearchField { style = { marginBottom = 6 } };
            search.RegisterValueChangedCallback(evt =>
            {
                _searchFilter = evt.newValue ?? string.Empty;
                RefreshCatalog();
            });
            root.Add(search);

            var split = new TwoPaneSplitView(0, 220f, TwoPaneSplitViewOrientation.Vertical);
            _catalogList = new ScrollView();
            _issuesList = new ScrollView();
            split.Add(_catalogList);
            split.Add(_issuesList);
            root.Add(split);

            RefreshCatalog();
        }

        private void RefreshCatalog()
        {
            if (_catalogList == null)
            {
                return;
            }

            _catalogList.Clear();
            if (_catalog == null)
            {
                _catalogList.Add(new HelpBox("Assign a WindowCatalogConfig asset to browse registered screens.", HelpBoxMessageType.Info));
                return;
            }

            var screens = _catalog.AllScreens;
            for (var i = 0; i < screens.Count; i++)
            {
                var sRef = screens[i];
                var labelText = sRef.IsDirect && sRef.DirectRef != null
                    ? $"[L{sRef.DirectRef.Preferences.Layer}] {sRef.DirectRef.name} ({sRef.DirectRef.GetType().Name})"
                    : $"[Key] {sRef.AddressableKey}";

                if (!string.IsNullOrEmpty(_searchFilter)
                    && labelText.IndexOf(_searchFilter, StringComparison.OrdinalIgnoreCase) < 0)
                {
                    continue;
                }

                var row = new VisualElement
                {
                    style =
                    {
                        flexDirection = FlexDirection.Row,
                        justifyContent = Justify.SpaceBetween,
                        alignItems = Align.Center,
                        paddingTop = 2,
                        paddingBottom = 2
                    }
                };
                row.Add(new Label(labelText));

                if (sRef.IsDirect && sRef.DirectRef != null)
                {
                    var targetObj = sRef.DirectRef.gameObject;
                    row.Add(new Button(() =>
                    {
                        Selection.activeObject = targetObj;
                        EditorGUIUtility.PingObject(targetObj);
                    }) { text = "Select" });
                }

                _catalogList.Add(row);
            }
        }

        private void RunValidation()
        {
            _issuesList.Clear();
            var profile = UIWidgetsProjectProfile.FindActiveProfile();
            var prefabsRoot = profile != null ? profile.PrefabsRoot : "Assets";
            var issues = UIWidgetsValidator.ValidateProject(_catalog, prefabsRoot);

            if (issues.Count == 0)
            {
                _issuesList.Add(new HelpBox("Validation passed with 0 issues.", HelpBoxMessageType.Info));
                return;
            }

            for (var i = 0; i < issues.Count; i++)
            {
                var issue = issues[i];
                var row = new VisualElement
                {
                    style =
                    {
                        flexDirection = FlexDirection.Row,
                        alignItems = Align.Center,
                        justifyContent = Justify.SpaceBetween,
                        marginBottom = 2
                    }
                };

                var left = new VisualElement { style = { flexDirection = FlexDirection.Row, alignItems = Align.Center, flexShrink = 1 } };
                var iconTex = issue.Severity == ValidationSeverity.Error ? UIWidgetsEditorIcons.Error : UIWidgetsEditorIcons.Warning;
                if (iconTex != null)
                {
                    left.Add(new Image { image = iconTex, style = { width = 14, height = 14, marginRight = 4 } });
                }

                left.Add(new Label($"[{issue.ObjectName}] {issue.Message}"));
                row.Add(left);

                if (issue.TargetObject != null)
                {
                    var targetObj = issue.TargetObject;
                    row.Add(new Button(() =>
                    {
                        Selection.activeObject = targetObj;
                        EditorGUIUtility.PingObject(targetObj);
                    }) { text = "Ping" });
                }

                _issuesList.Add(row);
            }
        }
    }
}
