using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;
#if RESOURCE_METADATA_ADDRESSABLES
using UnityEditor.AddressableAssets;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
#endif

namespace ResourceMetadataTool.Editor
{
    internal static class PlayModeMemory
    {
        internal static Dictionary<ResourceAssetReference, LoadedResourceMemory> MeasureSceneReferences(ResourceAssetReference[] references)
        {
            var sizes = new Dictionary<ResourceAssetReference, LoadedResourceMemory>();
            if (references.Length == 0) return sizes;
            var wanted = new HashSet<ResourceAssetReference>(references);
            var roots = new List<Object>();
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                var scene = SceneManager.GetSceneAt(i);
                if (scene.isLoaded) roots.AddRange(scene.GetRootGameObjects());
            }
            if (roots.Count == 0) return sizes;
            foreach (Object dependency in EditorUtility.CollectDependencies(roots.ToArray()))
            {
                if (!ResourceFiles.IsRuntimeAsset(dependency) || !EditorUtility.IsPersistent(dependency) ||
                    !AssetDatabase.TryGetGUIDAndLocalFileIdentifier(dependency, out string guid, out long id)) continue;
                var reference = new ResourceAssetReference { guid = guid, localFileId = AssetDatabase.IsMainAsset(dependency) ? 0 : id };
                if (wanted.Contains(reference)) sizes[reference] = LoadedResourceMemory.Measure(dependency);
            }
            return sizes;
        }

        internal static async Task<LoadedResourceMemory> MeasureCostAsync(Resource row)
        {
            if (!Application.isPlaying || string.IsNullOrEmpty(row.assetPath) ||
                row.assetPath.IndexOf("/Editor/", StringComparison.OrdinalIgnoreCase) >= 0)
                return default;
            var mainType = AssetDatabase.GetMainAssetTypeAtPath(row.assetPath);
            if (mainType == null || mainType == typeof(SceneAsset) || mainType == typeof(DefaultAsset) || mainType == typeof(MonoScript))
                return default;
            if (row.resource.localFileId == 0) row.assetType = mainType.FullName;

            string key = row.GetResourcesKey();
            if (key != null)
            {
                var request = Resources.LoadAsync(key, mainType);
                await request;
                return loadedBytes(request.asset, row);
            }
#if RESOURCE_METADATA_ADDRESSABLES
            var entry = AddressableAssetSettingsDefaultObject.GetSettings(false)?.FindAssetEntry(row.resource.guid, true);
            if (entry == null) return default;
            string suffix = row.resource.localFileId == 0 ? "" : "[" + row.assetName + "]";
            var sample = await loadAddressableBytes(row.resource.guid + suffix, row);
            if (sample.nativeBytes > 0 || !Application.isPlaying || string.IsNullOrEmpty(entry.address) || entry.address == row.resource.guid)
                return sample;
            return await loadAddressableBytes(entry.address + suffix, row);
#else
            return default;
#endif
        }

#if RESOURCE_METADATA_ADDRESSABLES
        private static async Task<LoadedResourceMemory> loadAddressableBytes(string key, Resource row)
        {
            var locations = Addressables.LoadResourceLocationsAsync(key, typeof(Object));
            try
            {
                var matches = await locations.Task;
                if (!Application.isPlaying || matches == null || matches.Count != 1) return default;
                var load = Addressables.LoadAssetAsync<Object>(matches[0]);
                try
                {
                    Object asset = await load.Task;
                    return load.Status == AsyncOperationStatus.Succeeded ? loadedBytes(asset, row) : default;
                }
                finally { if (load.IsValid()) Addressables.Release(load); }
            }
            finally { if (locations.IsValid()) Addressables.Release(locations); }
        }
#endif

        private static LoadedResourceMemory loadedBytes(Object asset, Resource row)
        {
            if (!Application.isPlaying || !ResourceFiles.IsRuntimeAsset(asset) ||
                (!string.IsNullOrEmpty(row.assetType) && asset.GetType().FullName != row.assetType)) return default;
            if (AssetDatabase.TryGetGUIDAndLocalFileIdentifier(asset, out string guid, out long id) &&
                (guid != row.resource.guid || (row.resource.localFileId != 0 && id != row.resource.localFileId))) return default;
            return LoadedResourceMemory.Measure(asset);
        }
    }
}
