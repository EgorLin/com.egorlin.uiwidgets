using System.Text;

namespace EgorLin.UIWidgets.Editor
{
    public static class CreationPathResolver
    {
        public static string ExpandTemplate(
            string template,
            string scriptsRoot,
            string prefabsRoot,
            string flowRoot,
            string feature,
            string variant,
            string suffix)
        {
            if (string.IsNullOrEmpty(template))
            {
                return string.Empty;
            }

            return template
                .Replace("{ScriptsRoot}", TrimTrailingSlash(scriptsRoot))
                .Replace("{PrefabsRoot}", TrimTrailingSlash(prefabsRoot))
                .Replace("{FlowRoot}", TrimTrailingSlash(flowRoot))
                .Replace("{Feature}", feature ?? string.Empty)
                .Replace("{Variant}", string.IsNullOrEmpty(variant) ? "Base" : variant)
                .Replace("{Suffix}", suffix ?? string.Empty)
                .Replace("//", "/");
        }

        public static string ComputeNamespace(string scriptFolderPath, string scriptsRoot, string rootNamespace)
        {
            var normalizedFolder = (scriptFolderPath ?? string.Empty).Replace('\\', '/').TrimEnd('/');
            var normalizedRoot = (scriptsRoot ?? string.Empty).Replace('\\', '/').TrimEnd('/');

            if (!string.IsNullOrEmpty(normalizedRoot) && normalizedFolder.StartsWith(normalizedRoot))
            {
                var remainder = normalizedFolder.Substring(normalizedRoot.Length).Trim('/');
                if (string.IsNullOrEmpty(remainder))
                {
                    return rootNamespace;
                }

                return $"{rootNamespace}.{remainder.Replace('/', '.')}";
            }

            return rootNamespace;
        }

        public static string SanitizeIdentifier(string raw)
        {
            if (string.IsNullOrEmpty(raw))
            {
                return "Unnamed";
            }

            var sb = new StringBuilder(raw.Length);
            for (var i = 0; i < raw.Length; i++)
            {
                var ch = raw[i];
                if (char.IsLetterOrDigit(ch) || ch == '_')
                {
                    if (sb.Length == 0 && char.IsDigit(ch))
                    {
                        sb.Append('_');
                    }

                    sb.Append(ch);
                }
            }

            return sb.Length > 0 ? sb.ToString() : "Unnamed";
        }

        private static string TrimTrailingSlash(string value)
        {
            return string.IsNullOrEmpty(value) ? string.Empty : value.Replace('\\', '/').TrimEnd('/');
        }
    }
}
