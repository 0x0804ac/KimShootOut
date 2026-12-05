using UnityEditor;
using UnityEngine;

[assembly: UnityEditor.Localization]

namespace ResourceMetadataTool.Editor
{
    internal static class ResourceEditorText
    {
        internal static string GetWindowTitle()
        {
            return Get("Resource Metadata");
        }

        // Unity can retain the previous PO translation when switching back to English.
        internal static string Get(string message)
        {
            return ResourceEditorLanguage.GetCurrent() == SystemLanguage.English ? message : L10n.Tr(message);
        }

        internal static string Format(string message, params object[] values)
        {
            return string.Format(Get(message), values);
        }
    }
}
