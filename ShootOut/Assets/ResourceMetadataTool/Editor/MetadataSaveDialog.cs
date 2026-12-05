using System;
using System.IO;
using System.Linq;
using UnityEditor;

namespace ResourceMetadataTool.Editor
{
    internal enum UnsavedChangesChoice { SAVE, CANCEL, DISCARD }

    internal readonly struct MetadataSaveDialog
    {
        internal readonly string fileName;
        internal readonly string directory;

        internal string GetExtension()
        {
            return Path.GetExtension(fileName).TrimStart('.');
        }

        internal MetadataSaveDialog(string currentPath, string sourcePath, string scene, string initialFolder = null)
        {
            fileName = string.IsNullOrEmpty(currentPath) ? draftName(sourcePath, scene) : Path.GetFileName(currentPath);
            directory = initialFolder ?? initialDirectory(string.IsNullOrEmpty(currentPath) ? sourcePath : currentPath);
        }

        internal string Show(string title)
        {
            return EditorUtility.SaveFilePanelInProject(ResourceEditorText.Get(title), fileName, GetExtension(), "", directory);
        }

        internal static string Prompt(MetadataSaveDialog dialog)
        {
            return dialog.Show("Save metadata");
        }

        internal static UnsavedChangesChoice ConfirmChanges(string title, string message)
        {
            return (UnsavedChangesChoice)EditorUtility.DisplayDialogComplex(title, message, ResourceEditorText.Get("Save"),
                ResourceEditorText.Get("Cancel"), ResourceEditorText.Get("Discard changes"));
        }

        private static string draftName(string sourcePath, string scene)
        {
            if (!string.IsNullOrEmpty(sourcePath))
                return Path.ChangeExtension(Path.GetFileName(sourcePath), ResourceCatalog.EXTENSION);

            string leaf = (scene ?? "").Trim().Replace('\\', '/').TrimEnd('/').Split('/').Last();
            var invalid = Path.GetInvalidFileNameChars();
            string stem = new string(leaf.Select(sanitizeCharacter).ToArray()).Trim().Trim('.');
            if (stem.EndsWith(".unity", StringComparison.OrdinalIgnoreCase) || ResourceCatalogFile.IsMetadata(stem))
                stem = Path.GetFileNameWithoutExtension(stem);
            return (string.IsNullOrWhiteSpace(stem) ? "Scene" : stem) + "." + ResourceCatalog.EXTENSION;

            char sanitizeCharacter(char c)
            {
                return Array.IndexOf(invalid, c) < 0 ? c : '_';
            }
        }

        private static string initialDirectory(string path)
        {
            if (!string.IsNullOrEmpty(path))
            {
                string folder = ResourceFiles.ToAssetPath(Path.GetDirectoryName(Path.GetFullPath(path)));
                if (folder != null && AssetDatabase.IsValidFolder(folder)) return folder;
            }
            return AssetDatabase.IsValidFolder("Assets/Resources") ? "Assets/Resources" : "Assets";
        }
    }
}
