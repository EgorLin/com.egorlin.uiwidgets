using System.Collections.Generic;
using EgorLin.UIWidgets.Components;
using EgorLin.UIWidgets.Core;
using EgorLin.UIWidgets.Editor;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace EgorLin.UIWidgets.Tests.EditMode
{
    public class EditorToolsTests
    {
        private sealed class DummyScreen : UIScreen { }
        private sealed class DummyScreenMod : ScreenModule { }
        private sealed class DummyButtonMod : ButtonModule { }
        private sealed class DummyWidgetMod : WidgetModule { }

        [Test]
        public void CreationPathResolver_ExpandsTemplates_AndComputesNamespace()
        {
            var folder = CreationPathResolver.ExpandTemplate(
                "{ScriptsRoot}/{Feature}/{Variant}/Screens",
                "Assets/App/Scripts/Features/UI",
                "Assets/App/Content/UI",
                "Assets/App/Scripts/Features/Flow/UI",
                "Orders",
                "Base",
                "");

            Assert.AreEqual("Assets/App/Scripts/Features/UI/Orders/Base/Screens", folder);

            var ns = CreationPathResolver.ComputeNamespace(
                folder,
                "Assets/App/Scripts/Features/UI",
                "App.Scripts.Features.UI");

            Assert.AreEqual("App.Scripts.Features.UI.Orders.Base.Screens", ns);
        }

        [Test]
        public void CreationCodeGenerator_GeneratesV2Namespaces_NotLegacyUIWindows()
        {
            var code = CreationCodeGenerator.GenerateLayoutScreen(
                "App.Scripts.Features.UI.Orders.Base.Screens",
                "ScreenOrders",
                new[] { ("ComponentOrders", "Orders") });

            StringAssert.Contains("using EgorLin.UIWidgets.Core;", code);
            StringAssert.Contains("public class ScreenOrders : LayoutScreen", code);
            StringAssert.DoesNotContain("UnityEngine.UI.Windows", code);
        }

        [Test]
        public void ModuleTypeCompatibility_FiltersScreenButtonTextImageListModules()
        {
            Assert.IsTrue(ModuleTypeCompatibility.IsModuleCompatible(typeof(DummyScreen), typeof(DummyScreenMod)));
            Assert.IsFalse(ModuleTypeCompatibility.IsModuleCompatible(typeof(ButtonWidget), typeof(DummyScreenMod)));

            Assert.IsTrue(ModuleTypeCompatibility.IsModuleCompatible(typeof(ButtonWidget), typeof(DummyButtonMod)));
            Assert.IsFalse(ModuleTypeCompatibility.IsModuleCompatible(typeof(TextWidget), typeof(DummyButtonMod)));

            Assert.IsTrue(ModuleTypeCompatibility.IsModuleCompatible(typeof(ButtonWidget), typeof(DummyWidgetMod)));
            Assert.IsTrue(ModuleTypeCompatibility.IsModuleCompatible(typeof(DummyScreen), typeof(DummyWidgetMod)));
        }

        [Test]
        public void UIWidgetsValidator_DetectsMissingRequiredReference_AndLegacyUIText()
        {
            var go = new GameObject("Root", typeof(RectTransform), typeof(TextWidget), typeof(Text));
            var issues = new List<ValidationIssue>();

            try
            {
                UIWidgetsValidator.ValidateGameObjectHierarchy(go, "Assets/Test.prefab", issues);
                Assert.GreaterOrEqual(issues.Count, 2);
                Assert.IsTrue(issues.Exists(i => i.Severity == ValidationSeverity.Error && i.Message.Contains("RequiredReference")));
                Assert.IsTrue(issues.Exists(i => i.Severity == ValidationSeverity.Warning && i.Message.Contains("Legacy UnityEngine.UI.Text")));
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void UIWidgetsProjectProfile_FindActiveProfile_CachesNullLookupUntilInvalidated()
        {
            UIWidgetsProjectProfile.InvalidateCache();
            var first = UIWidgetsProjectProfile.FindActiveProfile();
            var second = UIWidgetsProjectProfile.FindActiveProfile();
            Assert.AreSame(first, second);

            UIWidgetsProjectProfile.InvalidateCache();
            var third = UIWidgetsProjectProfile.FindActiveProfile();
            Assert.AreSame(first, third);
        }
    }
}
