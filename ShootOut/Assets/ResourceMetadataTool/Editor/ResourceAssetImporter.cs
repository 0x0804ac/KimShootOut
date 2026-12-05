using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using UnityEditor;
using UnityEngine;

namespace ResourceMetadataTool.Editor
{
    internal static class ResourceAssetImporter
    {
        private const string IMPORT_FOLDER_NAME = "ResourceMetadataImports";
        private const string IMPORT_FOLDER = "Assets/" + IMPORT_FOLDER_NAME;

        internal static ResourceAssetReference FindOrImport(string source, List<Resource> rows, Func<string> chooseFolder = null)
        {
            source = Path.GetFullPath(source);
            if (!File.Exists(source))
                throw new FileNotFoundException(ResourceEditorText.Get("The selected source file could not be found."), source);
            if (source.EndsWith(".meta", StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException(ResourceEditorText.Get("Select the source file paired with the .meta file."));
            string assetPath = ResourceFiles.ToAssetPath(source);
            if (assetPath != null)
            {
                if (string.IsNullOrEmpty(ResourceFiles.GuidAt(assetPath)))
                    AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceSynchronousImport);
                return ResourceFiles.MainReference(assetPath);
            }

            string sourceGuid = ResourceAssetImporter.sourceGuid(source);
            if (sourceGuid != null)
            {
                string knownPath = ResourceFiles.ExistingPath(sourceGuid);
                return knownPath == null ? importFile(source, sourceGuid, chooseFolder) : ResourceFiles.MainReference(knownPath);
            }

            string preference = sourcePreferenceKey(source);
            string existing = (from row in rows
                               where ResourceFiles.SameSource(row.original_address, source)
                               let path = ResourceFiles.ExistingPath(row.resource.guid)
                               where path != null
                               select path).FirstOrDefault()
                ?? ResourceFiles.ExistingPath(EditorPrefs.GetString(preference))
                ?? findMatchingFile(source);
            var reference = existing == null ? importFile(source, null, chooseFolder) : ResourceFiles.MainReference(existing);
            EditorPrefs.SetString(preference, reference.guid);
            return reference;
        }

        private static string sourcePreferenceKey(string source)
        {
            string key = (ResourceFiles.GetProjectRoot() + "\n" + source).Replace('\\', '/');
            if (ResourceFiles.GetPathComparison() == StringComparison.OrdinalIgnoreCase)
                key = key.ToUpperInvariant();
            return "ResourceMetadataTool.Source." + Hash128.Compute(key);
        }

        // .meta가 없는 외부 원본은 동일한 내용인지 확인합니다. 일치하는 파일이 여럿이면 원본 이름도 비교합니다.
        private static string findMatchingFile(string source)
        {
            string extension = Path.GetExtension(source);
            string filename = Path.GetFileName(source);
            long length = new FileInfo(source).Length;
            var candidates = AssetDatabase.GetAllAssetPaths()
                .Where(isCandidate)
                .ToLookup(hasSameFilename);
            byte[] sourceHash = null;
            using (var sha = SHA256.Create())
            {
                bool hasSameContents(string path)
                {
                    string physical = FileUtil.GetPhysicalPath(path);
                    if (string.IsNullOrEmpty(physical)) return false;
                    var file = new FileInfo(Path.Combine(ResourceFiles.GetProjectRoot(), physical));
                    if (!file.Exists || file.Length != length) return false;
                    if (sourceHash == null)
                        using (var input = File.OpenRead(source)) sourceHash = sha.ComputeHash(input);
                    using (var input = file.OpenRead())
                        return sourceHash.SequenceEqual(sha.ComputeHash(input));
                }
                var matches = candidates[true].Where(hasSameContents).Take(2).ToArray();
                if (matches.Length == 0) matches = candidates[false].Where(hasSameContents).Take(2).ToArray();
                if (matches.Length <= 1) return matches.FirstOrDefault();
            }
            throw new InvalidDataException(ResourceEditorText.Get("Several assets have identical contents. Use the project asset field to add the file you want."));

            bool isCandidate(string path)
            {
                bool inProject = path.StartsWith("Assets/", StringComparison.Ordinal) ||
                                 path.StartsWith("Packages/", StringComparison.Ordinal);
                return inProject && string.Equals(Path.GetExtension(path), extension, StringComparison.OrdinalIgnoreCase);
            }

            bool hasSameFilename(string path)
            {
                return string.Equals(Path.GetFileName(path), filename, StringComparison.OrdinalIgnoreCase);
            }
        }

        private static string importFolder(Func<string> chooseFolder)
        {
            if (chooseFolder != null)
            {
                string selected = chooseFolder();
                if (string.IsNullOrEmpty(selected)) throw new OperationCanceledException();
                if (!AssetDatabase.IsValidFolder(selected) || !ResourceFiles.IsEditableLocation(selected))
                    throw new IOException(ResourceEditorText.Get("Choose a folder in Assets or in an editable embedded package."));
                return selected;
            }
            if (!AssetDatabase.IsValidFolder(IMPORT_FOLDER) &&
                string.IsNullOrEmpty(AssetDatabase.CreateFolder("Assets", IMPORT_FOLDER_NAME)))
                throw new IOException(ResourceEditorText.Get("The import folder could not be created.") + "\n" + IMPORT_FOLDER);
            return IMPORT_FOLDER;
        }

        private static ResourceAssetReference importFile(string source, string sourceGuid, Func<string> chooseFolder)
        {
            string folder = importFolder(chooseFolder);
            string filename = Path.GetFileName(source);
            string assetPath = folder + "/" + filename;
            string collisionFolder = null;
            // 스크립트처럼 파일명이 의미 있는 형식은 충돌해도 원래 이름을 유지합니다.
            string wanted = Path.Combine(ResourceFiles.GetProjectRoot(), assetPath);
            if (File.Exists(wanted) || Directory.Exists(wanted) || File.Exists(wanted + ".meta"))
            {
                string folderGuid = AssetDatabase.CreateFolder(folder, "Import");
                if (string.IsNullOrEmpty(folderGuid))
                    throw new IOException(ResourceEditorText.Get("A separate folder could not be created for the file with the same name."));
                collisionFolder = AssetDatabase.GUIDToAssetPath(folderGuid);
                assetPath = collisionFolder + "/" + filename;
            }
            string destination = Path.Combine(ResourceFiles.GetProjectRoot(), assetPath);
            bool created = false;
            bool metaCreated = false;
            bool importStarted = false;
            try
            {
                copyNew(source, destination, ref created);
                if (sourceGuid != null)
                    copyNew(source + ".meta", destination + ".meta", ref metaCreated);
                importStarted = true;
                AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceSynchronousImport);
                return ResourceFiles.MainReference(assetPath);
            }
            catch
            {
                if (created && (!importStarted || !AssetDatabase.DeleteAsset(assetPath)))
                {
                    File.Delete(destination);
                    if (metaCreated || importStarted)
                        File.Delete(destination + ".meta");
                }
                string parent = Path.GetDirectoryName(destination);
                if (collisionFolder != null && Directory.Exists(parent) && Directory.GetFileSystemEntries(parent).Length == 0)
                    AssetDatabase.DeleteAsset(collisionFolder);
                throw;
            }
        }

        private static void copyNew(string source, string destination, ref bool created)
        {
            using (var input = File.OpenRead(source))
            using (var output = new FileStream(destination, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                created = true;
                input.CopyTo(output);
            }
        }

        private static string sourceGuid(string source)
        {
            string path = source + ".meta";
            if (!File.Exists(path))
                return null;
            foreach (string line in File.ReadLines(path))
            {
                if (line.StartsWith("guid:", StringComparison.Ordinal) &&
                    Guid.TryParseExact(line.Substring(5).Trim(), "N", out Guid guid) && guid != Guid.Empty)
                    return guid.ToString("N");
            }
            return null;
        }
    }
}
