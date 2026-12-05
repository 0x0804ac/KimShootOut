using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;

namespace ResourceMetadataTool.Editor
{
    internal static class AddressableLoadKeys
    {
        internal static ILookup<string, int> ByFile(ResourceCatalog draft)
        {
            return Enumerable.Range(0, draft.resources.Count).ToLookup(getFileGuid, StringComparer.OrdinalIgnoreCase);

            string getFileGuid(int i)
            {
                return draft.resources[i].resource.guid;
            }
        }

        internal static bool HasBrackets(string text)
        {
            return text.IndexOf('[') >= 0 || text.IndexOf(']') >= 0;
        }

        internal static void Populate(ResourceCatalog draft, IEnumerable<int> indices, string path,
            string parentAddress, List<string> notes)
        {
            Dictionary<long, string> subNames = null;
            foreach (int index in indices)
            {
                Resource row = draft.resources[index];
                if (row.resource.localFileId == 0)
                    row.loadKey = parentAddress;
                else
                {
                    if (subNames == null)
                        subNames = subObjectNames(path);
                    if (subNames.TryGetValue(row.resource.localFileId, out string name))
                        row.loadKey = parentAddress + "[" + name + "]";
                    else
                    {
                        row.loadKey = "";
                        notes.Add(path + " #" + row.resource.localFileId + " — " + ResourceEditorText.Get("A unique sub-asset name could not be determined."));
                    }
                }
                draft.resources[index] = row;
            }
        }

        private static Dictionary<long, string> subObjectNames(string path)
        {
            var names = new Dictionary<long, string>();
            if (AssetDatabase.GetMainAssetTypeAtPath(path) == typeof(SceneAsset) || AssetDatabase.IsValidFolder(path))
                return names;
            var unique = from asset in AssetDatabase.LoadAllAssetRepresentationsAtPath(path)
                         where asset != null
                         group asset by asset.name into namesakes
                         where namesakes.Count() == 1
                         select namesakes;
            foreach (var group in unique)
            {
                if (!string.IsNullOrEmpty(group.Key) && !HasBrackets(group.Key) &&
                    AssetDatabase.TryGetGUIDAndLocalFileIdentifier(group.First(), out string _, out long id))
                    names[id] = group.Key;
            }
            return names;
        }
    }
}
