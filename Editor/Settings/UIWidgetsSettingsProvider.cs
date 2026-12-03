using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace EgorLin.UIWidgets.Editor
{
    public static class UIWidgetsSettingsProvider
    {
        [SettingsProvider]
        public static SettingsProvider CreateSettingsProvider()
        {
            var provider = new SettingsProvider("Project/UIWidgets", SettingsScope.Project)
            {
                label = "UIWidgets",
                keywords = new[] { "UIWidgets", "Window", "Screen", "Layout", "Catalog" },
                activateHandler = (_, rootElement) =>
                {
                    rootElement.style.paddingLeft = 12;
                    rootElement.style.paddingRight = 12;
                    rootElement.style.paddingTop = 10;

                    var title = new Label("UIWidgets v2 Project Settings")
                    {
                        style =
                        {
                            fontSize = 18,
                            unityFontStyleAndWeight = FontStyle.Bold,
                            marginBottom = 8
                        }
                    };
                    rootElement.Add(title);

                    var toolsRow = new VisualElement
                    {
                        style =
                        {
                            flexDirection = FlexDirection.Row,
                            marginBottom = 10
                        }
                    };

                    var wizardBtn = new Button(UIWidgetsCreationWizardWindow.Open) { text = "Creation Wizard" };
                    var catalogBtn = new Button(UIWidgetsCatalogWindow.Open) { text = "Catalog & Validator" };
                    var debuggerBtn = new Button(UIWidgetsDebuggerWindow.Open) { text = "Runtime Debugger" };
                    toolsRow.Add(wizardBtn);
                    toolsRow.Add(catalogBtn);
                    toolsRow.Add(debuggerBtn);
                    rootElement.Add(toolsRow);

                    var body = new VisualElement();
                    rootElement.Add(body);
                    RebuildProfileBody(body);
                }
            };

            return provider;
        }

        private static void RebuildProfileBody(VisualElement body)
        {
            body.Clear();
            var profile = UIWidgetsProjectProfile.FindActiveProfile();

            if (profile == null)
            {
                body.Add(new HelpBox(
                    "No UIWidgetsProjectProfile asset found in the project. Create one to configure paths, naming templates, and default catalog/config.",
                    HelpBoxMessageType.Info));

                var createBtn = new Button(() =>
                {
                    var created = UIWidgetsProjectProfile.CreateDefaultProfileAsset();
                    EditorGUIUtility.PingObject(created);
                    RebuildProfileBody(body);
                })
                {
                    text = "Create UIWidgetsProjectProfile (Assets/Settings/UIWidgetsProjectProfile.asset)",
                    style = { marginTop = 6 }
                };
                body.Add(createBtn);
                return;
            }

            var profileField = new ObjectField("Active Profile")
            {
                objectType = typeof(UIWidgetsProjectProfile),
                value = profile
            };
            profileField.SetEnabled(false);
            profileField.style.marginBottom = 6;
            body.Add(profileField);

            var inspector = new InspectorElement(profile);
            body.Add(inspector);
        }
    }
}
