using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace EgorLin.UIWidgets.Editor
{
    public sealed class UIWidgetsCreationWizardWindow : EditorWindow
    {
        private TextField _featureField;
        private TextField _variantField;
        private TextField _suffixField;
        private Toggle _layoutModeToggle;
        private Toggle _controllerToggle;
        private TextField _componentsField;
        private VisualElement _previewBox;

        [MenuItem("Tools/UIWidgets/Creation Wizard")]
        public static void Open()
        {
            var wnd = GetWindow<UIWidgetsCreationWizardWindow>();
            wnd.titleContent = new GUIContent("UIWidgets Creation Wizard");
            wnd.minSize = new Vector2(520f, 440f);
        }

        private void CreateGUI()
        {
            var root = rootVisualElement;
            root.style.paddingLeft = 12;
            root.style.paddingRight = 12;
            root.style.paddingTop = 10;

            root.Add(new Label("UIWidgets Creation Wizard")
            {
                style = { fontSize = 16, unityFontStyleAndWeight = FontStyle.Bold, marginBottom = 8 }
            });

            _featureField = new TextField("Feature") { value = "Example" };
            _variantField = new TextField("Variant") { value = "Base" };
            _suffixField = new TextField("Suffix (optional)") { value = "" };
            _layoutModeToggle = new Toggle("Use LayoutScreen (3-Prefab Split)") { value = true };
            _controllerToggle = new Toggle("Generate ControllersTree Controller") { value = false };
            _componentsField = new TextField("Components (comma-sep)") { value = "Root" };

            _featureField.RegisterValueChangedCallback(_ => RefreshPreview());
            _variantField.RegisterValueChangedCallback(_ => RefreshPreview());
            _suffixField.RegisterValueChangedCallback(_ => RefreshPreview());
            _layoutModeToggle.RegisterValueChangedCallback(_ => RefreshPreview());
            _controllerToggle.RegisterValueChangedCallback(_ => RefreshPreview());
            _componentsField.RegisterValueChangedCallback(_ => RefreshPreview());

            root.Add(_featureField);
            root.Add(_variantField);
            root.Add(_suffixField);
            root.Add(_layoutModeToggle);
            root.Add(_controllerToggle);
            root.Add(_componentsField);

            root.Add(new Label("Output Preview")
            {
                style = { unityFontStyleAndWeight = FontStyle.Bold, marginTop = 10, marginBottom = 4 }
            });

            _previewBox = new ScrollView
            {
                style =
                {
                    flexGrow = 1,
                    backgroundColor = new Color(0.14f, 0.14f, 0.16f, 0.6f),
                    paddingLeft = 8,
                    paddingRight = 8,
                    paddingTop = 6,
                    paddingBottom = 6,
                    marginBottom = 8
                }
            };
            root.Add(_previewBox);

            var createBtn = new Button(ExecuteCreate)
            {
                text = "Create Scripts & Prefabs",
                style = { height = 28 }
            };
            root.Add(createBtn);

            RefreshPreview();
        }

        private void RefreshPreview()
        {
            if (_previewBox == null)
            {
                return;
            }

            _previewBox.Clear();
            var profile = UIWidgetsProjectProfile.FindActiveProfile();
            if (profile == null)
            {
                _previewBox.Add(new HelpBox(
                    "No UIWidgetsProjectProfile found. Using default paths; configure in Project Settings > UIWidgets.",
                    HelpBoxMessageType.Info));
            }

            var plan = BuildPlan(profile);
            _previewBox.Add(new Label($"Screen C#: {plan.ScreenScriptPath} ({plan.ScreenNamespace}.{plan.ScreenName})"));
            _previewBox.Add(new Label($"Screen Prefab: {plan.ScreenPrefabPath}"));

            if (plan.IsLayoutScreen)
            {
                _previewBox.Add(new Label($"Layout Prefab: {plan.LayoutPrefabPath}"));
            }

            for (var i = 0; i < plan.Components.Count; i++)
            {
                var c = plan.Components[i];
                _previewBox.Add(new Label($"Component C#: {c.ScriptPath} ({c.Namespace}.{c.ClassName})"));
                _previewBox.Add(new Label($"Component Prefab: {c.PrefabPath}"));
            }

            if (plan.GenerateController)
            {
                _previewBox.Add(new Label($"Controller C#: {plan.ControllerScriptPath} ({plan.ControllerNamespace}.{plan.ControllerName})"));
            }
        }

        private void ExecuteCreate()
        {
            var profile = UIWidgetsProjectProfile.FindActiveProfile();
            var plan = BuildPlan(profile);

            var job = new PendingWizardJob
            {
                IsLayoutScreen = plan.IsLayoutScreen,
                ScreenTypeName = $"{plan.ScreenNamespace}.{plan.ScreenName}",
                ScreenPrefabPath = plan.ScreenPrefabPath,
                LayoutPrefabPath = plan.LayoutPrefabPath,
                CatalogAssetPath = profile != null && profile.DefaultCatalog != null ? AssetDatabase.GetAssetPath(profile.DefaultCatalog) : null,
                LayoutPreferencesAssetPath = profile != null && profile.DefaultLayoutPreferences != null ? AssetDatabase.GetAssetPath(profile.DefaultLayoutPreferences) : null
            };

            var slotRefs = new List<(string componentType, string fieldName)>();
            for (var i = 0; i < plan.Components.Count; i++)
            {
                var comp = plan.Components[i];
                WriteScript(comp.ScriptPath, CreationCodeGenerator.GenerateComponent(comp.Namespace, comp.ClassName));
                slotRefs.Add((comp.ClassName, comp.ShortName));
                job.Components.Add(new PendingWizardComponent
                {
                    TypeName = $"{comp.Namespace}.{comp.ClassName}",
                    PrefabPath = comp.PrefabPath,
                    SlotName = comp.ShortName,
                    SlotId = i + 1
                });
            }

            var screenCode = plan.IsLayoutScreen
                ? CreationCodeGenerator.GenerateLayoutScreen(plan.ScreenNamespace, plan.ScreenName, slotRefs)
                : CreationCodeGenerator.GenerateDirectScreen(plan.ScreenNamespace, plan.ScreenName);
            WriteScript(plan.ScreenScriptPath, screenCode);

            if (plan.GenerateController)
            {
                var ctrlCode = CreationCodeGenerator.GenerateController(
                    plan.ControllerNamespace,
                    plan.ControllerName,
                    plan.ScreenName,
                    plan.ScreenNamespace);
                WriteScript(plan.ControllerScriptPath, ctrlCode);
            }

            PendingWizardJobRunner.SaveJob(job);
            AssetDatabase.Refresh();
            Debug.Log($"[UIWidgets Wizard] Generated scripts for '{plan.ScreenName}'. Prefabs will assemble after script compilation.");
        }

        private static void WriteScript(string path, string content)
        {
            var dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }

            File.WriteAllText(path, content);
        }

        private sealed class WizardPlan
        {
            public bool IsLayoutScreen;
            public bool GenerateController;
            public string ScreenName;
            public string ScreenNamespace;
            public string ScreenScriptPath;
            public string ScreenPrefabPath;
            public string LayoutPrefabPath;
            public string ControllerName;
            public string ControllerNamespace;
            public string ControllerScriptPath;
            public readonly List<ComponentPlan> Components = new List<ComponentPlan>();
        }

        private sealed class ComponentPlan
        {
            public string ShortName;
            public string ClassName;
            public string Namespace;
            public string ScriptPath;
            public string PrefabPath;
        }

        private WizardPlan BuildPlan(UIWidgetsProjectProfile profile)
        {
            var scriptsRoot = profile != null ? profile.ScriptsRoot : "Assets/App/Scripts/Features/UI";
            var prefabsRoot = profile != null ? profile.PrefabsRoot : "Assets/App/Content/UI";
            var flowRoot = profile != null ? profile.FlowRoot : "Assets/App/Scripts/Features/Flow/UI";
            var rootNs = profile != null ? profile.RootNamespace : "App.Scripts.Features.UI";

            var feature = CreationPathResolver.SanitizeIdentifier(_featureField?.value);
            var variant = CreationPathResolver.SanitizeIdentifier(_variantField?.value);
            var suffix = string.IsNullOrWhiteSpace(_suffixField?.value) ? string.Empty : CreationPathResolver.SanitizeIdentifier(_suffixField.value);

            var screenName = CreationPathResolver.ExpandTemplate(
                profile != null ? profile.ScreenNameTemplate : "Screen{Feature}{Suffix}",
                scriptsRoot, prefabsRoot, flowRoot, feature, variant, suffix);
            var layoutName = CreationPathResolver.ExpandTemplate(
                profile != null ? profile.LayoutNameTemplate : "Layout{Feature}{Suffix}",
                scriptsRoot, prefabsRoot, flowRoot, feature, variant, suffix);
            var controllerName = CreationPathResolver.ExpandTemplate(
                profile != null ? profile.ControllerNameTemplate : "ControllerUI{Feature}{Suffix}",
                scriptsRoot, prefabsRoot, flowRoot, feature, variant, suffix);

            var screenFolder = CreationPathResolver.ExpandTemplate(
                profile != null ? profile.ScreenPathTemplate : "{ScriptsRoot}/{Feature}/{Variant}/Screens",
                scriptsRoot, prefabsRoot, flowRoot, feature, variant, suffix);
            var compFolder = CreationPathResolver.ExpandTemplate(
                profile != null ? profile.ComponentPathTemplate : "{ScriptsRoot}/{Feature}/{Variant}/Components",
                scriptsRoot, prefabsRoot, flowRoot, feature, variant, suffix);
            var ctrlFolder = CreationPathResolver.ExpandTemplate(
                profile != null ? profile.FlowControllerPathTemplate : "{FlowRoot}/{Feature}/{Variant}/Controllers",
                scriptsRoot, prefabsRoot, flowRoot, feature, variant, suffix);

            var screenPrefabFolder = CreationPathResolver.ExpandTemplate(
                profile != null ? profile.ScreenPrefabPathTemplate : "{PrefabsRoot}/{Feature}/{Variant}/Screens",
                scriptsRoot, prefabsRoot, flowRoot, feature, variant, suffix);
            var layoutPrefabFolder = CreationPathResolver.ExpandTemplate(
                profile != null ? profile.LayoutPrefabPathTemplate : "{PrefabsRoot}/{Feature}/{Variant}/Layouts",
                scriptsRoot, prefabsRoot, flowRoot, feature, variant, suffix);
            var compPrefabFolder = CreationPathResolver.ExpandTemplate(
                profile != null ? profile.ComponentPrefabPathTemplate : "{PrefabsRoot}/{Feature}/{Variant}/Components",
                scriptsRoot, prefabsRoot, flowRoot, feature, variant, suffix);

            var plan = new WizardPlan
            {
                IsLayoutScreen = _layoutModeToggle == null || _layoutModeToggle.value,
                GenerateController = _controllerToggle != null && _controllerToggle.value,
                ScreenName = screenName,
                ScreenNamespace = CreationPathResolver.ComputeNamespace(screenFolder, scriptsRoot, rootNs),
                ScreenScriptPath = $"{screenFolder}/{screenName}.cs",
                ScreenPrefabPath = $"{screenPrefabFolder}/{screenName}.prefab",
                LayoutPrefabPath = $"{layoutPrefabFolder}/{layoutName}.prefab",
                ControllerName = controllerName,
                ControllerNamespace = CreationPathResolver.ComputeNamespace(ctrlFolder, flowRoot, "App.Scripts.Features.Flow.UI"),
                ControllerScriptPath = $"{ctrlFolder}/{controllerName}.cs"
            };

            var rawComps = (_componentsField?.value ?? string.Empty).Split(',');
            for (var i = 0; i < rawComps.Length; i++)
            {
                var trimmed = rawComps[i].Trim();
                if (string.IsNullOrEmpty(trimmed))
                {
                    continue;
                }

                var shortName = CreationPathResolver.SanitizeIdentifier(trimmed);
                var className = CreationPathResolver.ExpandTemplate(
                    profile != null ? profile.ComponentNameTemplate : "Component{Feature}{Suffix}",
                    scriptsRoot, prefabsRoot, flowRoot, feature, variant, shortName);

                plan.Components.Add(new ComponentPlan
                {
                    ShortName = shortName,
                    ClassName = className,
                    Namespace = CreationPathResolver.ComputeNamespace(compFolder, scriptsRoot, rootNs),
                    ScriptPath = $"{compFolder}/{className}.cs",
                    PrefabPath = $"{compPrefabFolder}/{className}.prefab"
                });
            }

            return plan;
        }
    }
}
