using System.Collections.Generic;
using System.Text;

namespace EgorLin.UIWidgets.Editor
{
    public static class CreationCodeGenerator
    {
        public static string GenerateLayoutScreen(
            string ns,
            string className,
            IReadOnlyList<(string componentType, string fieldName)> slots)
        {
            var sb = new StringBuilder();
            sb.AppendLine("using System.Threading;");
            sb.AppendLine("using Cysharp.Threading.Tasks;");
            sb.AppendLine("using EgorLin.UIWidgets.Core;");
            sb.AppendLine("using EgorLin.UIWidgets.Core.Layouts;");
            sb.AppendLine();
            sb.AppendLine($"namespace {ns}");
            sb.AppendLine("{");
            sb.AppendLine($"    public class {className} : LayoutScreen");
            sb.AppendLine("    {");

            if (slots != null)
            {
                for (var i = 0; i < slots.Count; i++)
                {
                    sb.AppendLine($"        public {slots[i].componentType} {slots[i].fieldName} {{ get; private set; }}");
                }

                if (slots.Count > 0)
                {
                    sb.AppendLine();
                }
            }

            sb.AppendLine("        protected override async UniTask OnInitAsync(IWidgetServiceProvider services, CancellationToken ct)");
            sb.AppendLine("        {");
            sb.AppendLine("            await base.OnInitAsync(services, ct);");
            if (slots != null)
            {
                for (var i = 0; i < slots.Count; i++)
                {
                    sb.AppendLine($"            if (TryGetSlot<{slots[i].componentType}>(out var slot{i})) {slots[i].fieldName} = slot{i};");
                }
            }
            sb.AppendLine("        }");
            sb.AppendLine("    }");
            sb.AppendLine("}");
            return sb.ToString();
        }

        public static string GenerateDirectScreen(string ns, string className)
        {
            var sb = new StringBuilder();
            sb.AppendLine("using System.Threading;");
            sb.AppendLine("using Cysharp.Threading.Tasks;");
            sb.AppendLine("using EgorLin.UIWidgets.Core;");
            sb.AppendLine();
            sb.AppendLine($"namespace {ns}");
            sb.AppendLine("{");
            sb.AppendLine($"    public class {className} : UIScreen");
            sb.AppendLine("    {");
            sb.AppendLine("        protected override UniTask OnInitAsync(IWidgetServiceProvider services, CancellationToken ct)");
            sb.AppendLine("        {");
            sb.AppendLine("            return UniTask.CompletedTask;");
            sb.AppendLine("        }");
            sb.AppendLine("    }");
            sb.AppendLine("}");
            return sb.ToString();
        }

        public static string GenerateComponent(string ns, string className, string baseClassName = "UIWidget")
        {
            var sb = new StringBuilder();
            sb.AppendLine("using EgorLin.UIWidgets.Core;");
            if (baseClassName != "UIWidget")
            {
                sb.AppendLine("using EgorLin.UIWidgets.Components;");
            }

            sb.AppendLine();
            sb.AppendLine($"namespace {ns}");
            sb.AppendLine("{");
            sb.AppendLine($"    public class {className} : {baseClassName}");
            sb.AppendLine("    {");
            sb.AppendLine("    }");
            sb.AppendLine("}");
            return sb.ToString();
        }

        public static string GenerateController(string ns, string className, string screenTypeName, string screenNs)
        {
            var sb = new StringBuilder();
            sb.AppendLine("#if UIWIDGETS_CONTROLLERSTREE");
            sb.AppendLine("using System.Threading;");
            sb.AppendLine("using Cysharp.Threading.Tasks;");
            sb.AppendLine("using EgorLin.ControllersTree.Interfaces;");
            sb.AppendLine("using EgorLin.UIWidgets.ControllersTree;");
            sb.AppendLine("using EgorLin.UIWidgets.Core;");
            if (!string.IsNullOrEmpty(screenNs))
            {
                sb.AppendLine($"using {screenNs};");
            }

            sb.AppendLine();
            sb.AppendLine($"namespace {ns}");
            sb.AppendLine("{");
            sb.AppendLine($"    public class {className} : ScreenControllerBase<{screenTypeName}>");
            sb.AppendLine("    {");
            sb.AppendLine($"        public {className}(IControllerFactory controllerFactory, IWindowService windowService)");
            sb.AppendLine("            : base(controllerFactory, windowService)");
            sb.AppendLine("        {");
            sb.AppendLine("        }");
            sb.AppendLine();
            sb.AppendLine("        protected override void OnStart()");
            sb.AppendLine("        {");
            sb.AppendLine("            OpenScreenAsync().Forget();");
            sb.AppendLine("        }");
            sb.AppendLine("    }");
            sb.AppendLine("}");
            sb.AppendLine("#endif");
            return sb.ToString();
        }
    }
}
