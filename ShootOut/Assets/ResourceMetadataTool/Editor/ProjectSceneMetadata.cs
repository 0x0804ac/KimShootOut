using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Search;
using UnityEngine;

namespace ResourceMetadataTool.Editor
{
    internal sealed class ProjectSceneMetadata
    {
        // Read just the scene header when resolving links. A group can contain thousands of resources.
        [Serializable]
        private sealed class Header { public string scene = ""; }

        private string[] files;
        private Dictionary<string, string> pathsByAddress;

        private IEnumerable<string> getFiles()
        {
            return files ??= AssetDatabase.FindAssets("t:TextAsset")
                .Select(AssetDatabase.GUIDToAssetPath).Where(ResourceCatalogFile.IsMetadata)
                .OrderBy(getSortKey, StringComparer.Ordinal).ToArray();
        }

        private static string getSortKey(string path)
        {
            return path;
        }

        internal SearchContext CreateSearch()
        {
            var provider = new SearchProvider("resource-metadata-scenes", ResourceEditorText.Get("Related scene metadata")) {
                fetchItems = fetchSceneItems,
                toObject = loadSceneAsset
            };
            return SearchService.CreateContext(provider, "");
        }

        private object fetchSceneItems(SearchContext context, List<SearchItem> _, SearchProvider source)
        {
            return search(context, source);
        }

        private static UnityEngine.Object loadSceneAsset(SearchItem item, Type _)
        {
            return AssetDatabase.LoadAssetAtPath<TextAsset>(item.id);
        }

        private IEnumerable<SearchItem> search(SearchContext context, SearchProvider provider)
        {
            foreach (string path in getFiles())
                if (string.IsNullOrWhiteSpace(context.searchQuery) || SearchUtils.MatchSearchGroups(context, path, true))
                    yield return provider.CreateItem(context, path, 0, Path.GetFileName(path), path, AssetDatabase.GetCachedIcon(path) as Texture2D, null);
        }

        internal static bool TryGetAddress(UnityEngine.Object asset, out string address)
        {
            address = null;
            if (asset is not TextAsset text || !ResourceCatalogFile.IsMetadata(AssetDatabase.GetAssetPath(text))) return false;
            try
            {
                var header = JsonUtility.FromJson<Header>(text.text);
                address = ResourceCatalog.SceneAddress(header?.scene);
                return true;
            }
            catch (ArgumentException) { return false; }
        }

        internal string PathFor(string address)
        {
            pathsByAddress ??= findPaths();
            return pathsByAddress.TryGetValue(address, out string path) ? path : null;
        }

        internal void Invalidate()
        {
            files = null;
            pathsByAddress = null;
        }

        private Dictionary<string, string> findPaths()
        {
            var paths = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (string file in getFiles())
                if (TryGetAddress(AssetDatabase.LoadAssetAtPath<TextAsset>(file), out var address))
                {
                    // The runtime link identifies a scene address. Only show a file if that address identifies it uniquely.
                    if (!paths.TryAdd(address, file)) paths[address] = null;
                }
            return paths;
        }
    }
}
