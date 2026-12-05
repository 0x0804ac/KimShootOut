using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ResourceMetadataTool.Editor
{
    internal static class ResourceFiles
    {
        internal static string GetProjectRoot()
        {
            return Path.GetDirectoryName(Application.dataPath);
        }

        internal static StringComparison GetPathComparison()
        {
            return Application.platform == RuntimePlatform.WindowsEditor
                ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        }

        internal static bool SameSource(string stored, string selected)
        {
            return stored != null &&
                   string.Equals(stored.Replace('\\', '/'), selected.Replace('\\', '/'), GetPathComparison());
        }

        internal static string ToAssetPath(string fullPath)
        {
            string prefix = Application.dataPath.Replace('\\', '/').TrimEnd('/') + "/";
            string path = Path.GetFullPath(fullPath).Replace('\\', '/');
            if (string.Equals(path.TrimEnd('/'), prefix.TrimEnd('/'), GetPathComparison())) return "Assets";
            if (path.StartsWith(prefix, GetPathComparison()))
                return "Assets/" + path.Substring(prefix.Length);

            // PackageCache와 로컬 UPM 패키지는 물리 경로와 Project 창의 경로가 다릅니다.
            string logical = FileUtil.GetLogicalPath(path)?.Replace('\\', '/');
            if (string.IsNullOrEmpty(logical))
                return null;
            string root = GetProjectRoot().Replace('\\', '/').TrimEnd('/') + "/";
            if (logical.StartsWith(root, GetPathComparison()))
                logical = logical.Substring(root.Length);
            return logical.StartsWith("Packages/", StringComparison.Ordinal) && !string.IsNullOrEmpty(GuidAt(logical))
                ? logical : null;
        }

        internal static string PhysicalSourcePath(string assetPath)
        {
            string physical = FileUtil.GetPhysicalPath(assetPath);
            if (string.IsNullOrEmpty(physical))
                return "";
            string full = Path.GetFullPath(Path.Combine(GetProjectRoot(), physical));
            return File.Exists(full) || Directory.Exists(full) ? full : "";
        }

        internal static string GuidAt(string path)
        {
            return AssetDatabase.AssetPathToGUID(path, AssetPathToGUIDOptions.OnlyExistingAssets);
        }

        internal static string ExistingPath(string guid)
        {
            if (string.IsNullOrEmpty(guid))
                return null;
            string path = AssetDatabase.GUIDToAssetPath(guid);
            return !string.IsNullOrEmpty(path) && string.Equals(GuidAt(path), guid, StringComparison.OrdinalIgnoreCase)
                ? path : null;
        }

        internal static ResourceAssetReference ReferenceFor(Object asset)
        {
            if (asset == null || !EditorUtility.IsPersistent(asset))
                throw new InvalidDataException(ResourceEditorText.Get("Select a saved asset in the Project window."));
            string path = AssetDatabase.GetAssetPath(asset);
            if (string.IsNullOrEmpty(path))
                throw new InvalidDataException(ResourceEditorText.Get("The project path for this object could not be found."));
            if (AssetDatabase.IsMainAsset(asset))
                return MainReference(path);
            if (!AssetDatabase.TryGetGUIDAndLocalFileIdentifier(asset, out string guid, out long id) || id == 0 ||
                string.IsNullOrEmpty(AssetDatabase.GUIDToAssetPath(guid)))
                throw new InvalidDataException(ResourceEditorText.Get("No persistent identifier is available for this asset."));
            return new ResourceAssetReference { guid = guid, localFileId = id };
        }

        internal static IEnumerable<(long id, Object asset)> SubAssets(string path, string ownerGuid)
        {
            if (string.IsNullOrEmpty(path) || AssetDatabase.IsValidFolder(path) ||
                AssetDatabase.GetMainAssetTypeAtPath(path) == typeof(SceneAsset))
                yield break;

            foreach (Object candidate in AssetDatabase.LoadAllAssetsAtPath(path))
            {
                if (candidate != null && !AssetDatabase.IsMainAsset(candidate) &&
                    AssetDatabase.TryGetGUIDAndLocalFileIdentifier(candidate, out string guid, out long id) &&
                    guid == ownerGuid && id != 0)
                    yield return (id, candidate);
            }
        }

        private static Object resolve(ResourceAssetReference reference, string path)
        {
            if (string.IsNullOrEmpty(path))
                return null;
            if (reference.localFileId == 0)
                return AssetDatabase.LoadMainAssetAtPath(path);
            foreach (var sub in SubAssets(path, reference.guid))
                if (sub.id == reference.localFileId)
                    return sub.asset;
            return null;
        }

        internal static Object RefreshMetadata(ref Resource row)
        {
            string path = ExistingPath(row.resource.guid);
            Object asset = resolve(row.resource, path);
            row.assetPath = path ?? "";
            row.assetName = asset != null ? asset.name : "";
            row.assetType = asset != null ? asset.GetType().FullName : "";
            row.fileExtension = path != null && !AssetDatabase.IsValidFolder(path) ? Path.GetExtension(path) : "";
            if (!string.IsNullOrEmpty(row.original_address))
                row.SetOriginalPath(row.original_address);
            return asset;
        }

        internal static bool IsRuntimeAsset(Object asset)
        {
            return asset != null && !(asset is DefaultAsset || asset is SceneAsset || asset is MonoScript);
        }

        internal static bool IsEditableLocation(string path)
        {
            if (string.IsNullOrEmpty(path)) return false;
            if (path == "Assets" || path.StartsWith("Assets/", StringComparison.Ordinal)) return true;
            if (!path.StartsWith("Packages/", StringComparison.Ordinal)) return false;
            var package = UnityEditor.PackageManager.PackageInfo.FindForAssetPath(path);
            return package != null && package.source == UnityEditor.PackageManager.PackageSource.Embedded;
        }

        internal static string FileStem(string path)
        {
            return AssetDatabase.IsValidFolder(path)
                ? Path.GetFileName(path) : Path.GetFileNameWithoutExtension(path);
        }

        internal static ResourceAssetReference MainReference(string assetPath)
        {
            string guid = GuidAt(assetPath);
            if (!Guid.TryParseExact(guid, "N", out Guid id) || id == Guid.Empty || AssetDatabase.LoadMainAssetAtPath(assetPath) == null)
                throw new InvalidDataException(ResourceEditorText.Get("Unity did not register this file as an asset.") + "\n" + assetPath);
            return new ResourceAssetReference { guid = guid };
        }
    }
}
