using System.IO;
using UnityEditor;
using UnityEditor.AssetImporters;
using UnityEditor.Callbacks;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ResourceMetadataTool.Editor
{
    [ScriptedImporter(1, new[] { ResourceCatalog.EXTENSION, ResourceCatalog.ALTERNATE_EXTENSION })]
    internal sealed class ResourceMetadataImporter : ScriptedImporter
    {
        public override void OnImportAsset(AssetImportContext context)
        {
            string json = File.ReadAllText(context.assetPath);
            var asset = new TextAsset(json) { name = Path.GetFileNameWithoutExtension(context.assetPath) };
            context.AddObjectToAsset("metadata", asset);
            context.SetMainObject(asset);
        }

        [MenuItem("Assets/Create/Resource Metadata")]
        private static void createAsset()
        {
            var catalog = NewCatalog();
            string path = new MetadataSaveDialog(null, null, catalog.scene, "Assets").Show("Create resource metadata");
            if (string.IsNullOrEmpty(path)) return;
            ResourceCatalogFile.Write(path, catalog);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            Selection.activeObject = AssetDatabase.LoadAssetAtPath<TextAsset>(path);
            ResourceMetadataWindow.OpenAsset(path);
        }

        internal static ResourceCatalog NewCatalog()
        {
            string scene = SceneManager.GetActiveScene().name;
            return ResourceCatalog.CreateScene(string.IsNullOrWhiteSpace(scene) ? "Scene" : scene);
        }

        [OnOpenAsset(0)]
        internal static bool OpenMetadata(EntityId instanceId, int line)
        {
            string path = AssetDatabase.GetAssetPath(instanceId);
            if (!ResourceCatalogFile.IsMetadata(path)) return false;
            ResourceMetadataWindow.OpenAsset(path);
            return true;
        }
    }
}
