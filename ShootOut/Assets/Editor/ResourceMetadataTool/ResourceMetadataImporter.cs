using System;
using System.IO;
using UnityEditor;
using UnityEditor.AssetImporters;
using UnityEditor.Callbacks;
using UnityEngine;
using static UnityEditor.L10n;

namespace ShootOut.Editor.ResourceMetadataTool
{
    [ScriptedImporter(1, new[] { "resmeta", "resmetad" })]
    internal sealed class ResourceMetadataImporter : ScriptedImporter
    {
        public override void OnImportAsset(AssetImportContext context)
        {
            string json = File.ReadAllText(context.assetPath);
            var asset = new TextAsset(json) { name = Path.GetFileNameWithoutExtension(context.assetPath) };
            context.AddObjectToAsset("metadata", asset);
            context.SetMainObject(asset);
        }

        internal static bool IsMetadata(string path)
        {
            string extension = Path.GetExtension(path);
            return string.Equals(extension, ".resmeta", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(extension, ".resmetad", StringComparison.OrdinalIgnoreCase);
        }

        [MenuItem("Assets/Create/Resource Metadata")]
        private static void createAsset()
        {
            string path = EditorUtility.SaveFilePanelInProject(Tr("Create resource metadata"),
                "ResourceMetadata", "resmeta", "");
            if (string.IsNullOrEmpty(path))
            {
                return;
            }

            try
            {
                var asset = new ResourceCatalogFile().Save(path);
                Selection.activeObject = asset;
                ResourceMetadataWindow.OpenAsset(asset);
            }
            catch (Exception error)
            {
                EditorUtility.DisplayDialog(Tr("Resource Metadata"), error.Message, "OK");
            }
        }

        [OnOpenAsset(0)]
        internal static bool OpenMetadata(EntityId instanceId, int line)
        {
            string path = AssetDatabase.GetAssetPath(instanceId);
            if (!IsMetadata(path))
            {
                return false;
            }

            ResourceMetadataWindow.OpenAsset(AssetDatabase.LoadAssetAtPath<TextAsset>(path));
            return true;
        }
    }
}
