using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using Object = UnityEngine.Object;

namespace ResourceMetadataTool.Editor
{
    internal static class ResourceAssetMover
    {
        internal static void MoveToFolder(string guid, string folder)
        {
            string current = ResourceFiles.ExistingPath(guid);
            if (current == null)
                throw new FileNotFoundException(ResourceEditorText.Get("This asset could not be found in the project."));
            MoveAsset(guid, folder, ResourceFiles.FileStem(current));
        }

        internal static void RenameAsset(string guid, string name)
        {
            string current = ResourceFiles.ExistingPath(guid);
            if (current == null) throw new FileNotFoundException(ResourceEditorText.Get("This asset could not be found in the project."));
            string folder = Path.GetDirectoryName(current);
            string oldStem = ResourceFiles.FileStem(current);
            Object main = AssetDatabase.LoadMainAssetAtPath(current);
            string oldName = main != null ? main.name : null;
            MoveAsset(guid, folder, name);
            // .asset 파일은 직렬화된 메인 오브젝트 이름이 파일명과 다를 수 있습니다.
            if (main == null || main.name == name || !AssetDatabase.IsNativeAsset(main) ||
                !current.EndsWith(".asset", StringComparison.OrdinalIgnoreCase)) return;
            try
            {
                main.name = name;
                EditorUtility.SetDirty(main);
                AssetDatabase.SaveAssetIfDirty(main);
            }
            catch
            {
                MoveAsset(guid, folder, oldStem);
                main.name = oldName;
                EditorUtility.SetDirty(main);
                AssetDatabase.SaveAssetIfDirty(main);
                throw;
            }
        }

        internal static void MoveAsset(string guid, string folder, string name)
        {
            string current = ResourceFiles.ExistingPath(guid);
            if (!ResourceFiles.IsEditableLocation(current))
                throw new IOException(ResourceEditorText.Get("Select an asset you can edit in this project."));
            folder = (folder ?? "").Replace('\\', '/').TrimEnd('/');
            string destination = destinationPath(current, folder, name);
            if (current == destination)
                return;
            ensureDestinationAvailable(guid, destination);

            var created = new List<string>();
            try
            {
                ensureFolder(folder, created);
                if (current.Equals(destination, StringComparison.OrdinalIgnoreCase))
                    moveChangingCase(current, destination);
                else
                    moveOrThrow(current, destination);
            }
            catch
            {
                for (int i = created.Count - 1; i >= 0; i--)
                {
                    if (!Directory.EnumerateFileSystemEntries(Path.Combine(ResourceFiles.GetProjectRoot(), created[i])).Any())
                        AssetDatabase.DeleteAsset(created[i]);
                }
                throw;
            }
        }

        private static string destinationPath(string current, string folder, string name)
        {
            validateName(name);
            foreach (string part in folder.Split('/'))
                validateName(part);
            if (!ResourceFiles.IsEditableLocation(folder))
                throw new IOException(ResourceEditorText.Get("Choose a folder in Assets or in an editable embedded package."));
            bool isFolder = AssetDatabase.IsValidFolder(current);
            if (isFolder && (folder.Equals(current, StringComparison.OrdinalIgnoreCase) ||
                folder.StartsWith(current + "/", StringComparison.OrdinalIgnoreCase)))
                throw new IOException(ResourceEditorText.Get("A folder cannot be moved into itself."));
            string extension = isFolder ? "" : Path.GetExtension(current);
            string destination = folder + "/" + name + extension;
            if (!isFolder && Path.GetExtension(destination) != extension)
                throw new IOException(ResourceEditorText.Get("The file extension cannot be changed."));
            return destination;
        }

        private static void ensureDestinationAvailable(string guid, string destination)
        {
            string physical = Path.Combine(ResourceFiles.GetProjectRoot(), destination);
            string targetGuid = ResourceFiles.GuidAt(destination);
            if (targetGuid != guid && (File.Exists(physical) || File.Exists(physical + ".meta") ||
                Directory.Exists(physical) || !string.IsNullOrEmpty(targetGuid)))
                throw new IOException(ResourceEditorText.Get("An asset with the same name already exists at the destination.") + "\n" + destination);
        }

        private static void moveChangingCase(string current, string destination)
        {
            string folder = Path.GetDirectoryName(current).Replace('\\', '/');
            string temporary = AssetDatabase.GenerateUniqueAssetPath(folder + "/ResourceMetadataMove_" +
                Guid.NewGuid().ToString("N") + Path.GetExtension(current));
            moveOrThrow(current, temporary);
            try
            {
                moveOrThrow(temporary, destination);
            }
            catch
            {
                moveOrThrow(temporary, current);
                throw;
            }
        }

        private static void validateName(string name)
        {
            if (string.IsNullOrWhiteSpace(name) || name.StartsWith(".") || name.EndsWith(".") || name.EndsWith("~") ||
                name != name.Trim() || name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 ||
                name.IndexOfAny(new[] { '/', '\\', ':' }) >= 0)
                throw new IOException(ResourceEditorText.Get("Enter a valid file name for the asset and each folder."));
        }

        private static void ensureFolder(string path, List<string> created)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            int separator = path.LastIndexOf('/');
            if (separator < 0) throw new IOException(ResourceEditorText.Get("The Unity project folder could not be found.") + "\n" + path);
            string parent = path.Substring(0, separator);
            ensureFolder(parent, created);
            string id = AssetDatabase.CreateFolder(parent, path.Substring(separator + 1));
            string actual = ResourceFiles.ExistingPath(id);
            if (actual != null) created.Add(actual);
            if (!string.Equals(path, actual, ResourceFiles.GetPathComparison()))
                throw new IOException(ResourceEditorText.Get("The destination folder could not be created.") + "\n" + path);
        }

        private static void moveOrThrow(string from, string to)
        {
            string problem = AssetDatabase.MoveAsset(from, to);
            if (!string.IsNullOrEmpty(problem)) throw new IOException(problem);
        }
    }
}
