using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

#if RESOURCE_METADATA_ADDRESSABLES
using UnityEditor.AddressableAssets;
#endif

namespace ResourceMetadataTool.Editor
{
    internal readonly struct MetadataDocument
    {
        internal readonly ResourceCatalog catalog;
        internal readonly string filePath;
        internal readonly string sourcePath;

        internal MetadataDocument(ResourceCatalog catalog, string filePath, string sourcePath = null)
        {
            this.catalog = catalog;
            this.filePath = filePath;
            this.sourcePath = sourcePath;
        }

        internal static MetadataDocument Read(string path)
        {
            var catalog = ResourceCatalogFile.Read(path);
            var draft = LegacySceneImport.ConvertSingleScene(catalog);
            return draft == null ? new MetadataDocument(catalog, path) : new MetadataDocument(draft, null, path);
        }
    }

    internal static class ResourceCatalogFile
    {
        internal static ResourceCatalog Read(string path)
        {
            return Parse(File.ReadAllText(path));
        }

        internal static ResourceCatalog Parse(string json)
        {
            try
            {
                return ResourceCatalog.FromJson(json, ResourceEditorText.Get);
            }
            catch (Exception ex) when (ex is ArgumentException || ex is System.Xml.XmlException)
            {
                throw new InvalidDataException(ResourceEditorText.Get("The file does not contain valid JSON."), ex);
            }
        }

        internal static int Save(ResourceCatalog draft, string path, bool sync, List<string> notes)
        {
            EditorResourceMemory.RefreshResources(draft, notes);
            prepareLoadKeys(draft);
            int applied = writeCatalog(draft, path, sync, notes);
            importProjectCatalog(path);
            return applied;
        }

        private static void prepareLoadKeys(ResourceCatalog draft)
        {
            // loadKey는 이번 저장에서 확인한 키입니다. 파일과 함께 저장한 이전 키를 재사용하지 않습니다.
            for (int i = 0; i < draft.resources.Count; i++)
            {
                Resource row = draft.resources[i];
                row.loadKey = "";
                row.address = (row.address ?? "").Trim();
                row.label = (row.label ?? "").Trim();
                draft.resources[i] = row;
            }
        }

        private static int writeCatalog(ResourceCatalog draft, string path, bool sync, List<string> notes)
        {
#if RESOURCE_METADATA_ADDRESSABLES
            var settings = AddressableAssetSettingsDefaultObject.GetSettings(false);
            if (sync)
                return AddressableCatalogWriter.ApplyAndWrite(draft, settings, writeFile, notes);
            if (settings != null)
            {
                foreach (var indices in AddressableLoadKeys.ByFile(draft))
                {
                    string projectPath = ResourceFiles.ExistingPath(indices.Key);
                    var entry = settings.FindAssetEntry(indices.Key, true);
                    if (entry != null && projectPath != null)
                        AddressableLoadKeys.Populate(draft, indices, projectPath, entry.address, notes);
                }
            }
#endif
            writeFile();
            return 0;

            void writeFile()
            {
                Write(path, draft);
            }
        }

        internal static void Write(string path, ResourceCatalog data)
        {
            if (!IsMetadata(path) && !string.Equals(Path.GetExtension(path), ".json", StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException(ResourceEditorText.Get("Use the .resmeta, .resmetad, or .json extension."));
            if (IsMetadata(path) && !data.GetIsSceneCatalog())
                throw new InvalidDataException(ResourceEditorText.Get("Enter a scene address."));

            // 같은 디렉터리에 먼저 완성본을 써야, 쓰기 실패 시 기존 JSON이 보존됩니다.
            string directory = Path.GetDirectoryName(Path.GetFullPath(path));
            string temporary = Path.Combine(directory, "." + Guid.NewGuid().ToString("N") + ".tmp~");
            try
            {
                File.WriteAllText(temporary, data.ToJson(true, ResourceEditorText.Get), new UTF8Encoding(false));
                if (File.Exists(path))
                    File.Replace(temporary, path, null);
                else
                    File.Move(temporary, path);
            }
            finally
            {
                if (File.Exists(temporary))
                    File.Delete(temporary);
            }
        }

        internal static bool IsMetadata(string path)
        {
            return ResourceCatalog.IsMetadataPath(path);
        }

        private static void importProjectCatalog(string path)
        {
            string assetPath = ResourceFiles.ToAssetPath(Path.GetFullPath(path));
            if (assetPath != null) AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceSynchronousImport);
        }
    }
}
