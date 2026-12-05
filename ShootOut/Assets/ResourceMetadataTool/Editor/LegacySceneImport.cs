using System;
using System.Collections.Generic;
using System.Linq;

namespace ResourceMetadataTool.Editor
{
    internal static class LegacySceneImport
    {
        internal static string[] Scenes(ResourceCatalog source)
        {
            return (from node in source.groups.nodes where node.parentIndex < 0 select node.name).ToArray();
        }

        internal static ResourceCatalog ConvertSingleScene(ResourceCatalog source)
        {
            if (source.GetIsSceneCatalog()) return null;
            var scenes = Scenes(source);
            if (scenes.Length > 1) return null;
            string scene = scenes.FirstOrDefault() ?? ResourceMetadataImporter.NewCatalog().scene;
            if (Memberships(source, scene).Values.Any(hasMultipleOwners)) return null;
            return Convert(source, scene, new Dictionary<ResourceAssetReference, string>());
        }

        private static bool hasMultipleOwners(List<string> groups)
        {
            return groups.Count > 1;
        }

        internal static Dictionary<ResourceAssetReference, List<string>> Memberships(ResourceCatalog source, string scene)
        {
            var memberships = new Dictionary<ResourceAssetReference, List<string>>();
            int root = source.groups.Find(scene);
            if (root < 0) return memberships;
            string[] paths = source.groups.Paths();
            for (int i = root; i < source.groups.nodes[root].endExclusive; i++)
                foreach (var id in source.groups.nodes[i].members)
                {
                    if (!memberships.TryGetValue(id, out var names)) memberships.Add(id, names = new List<string>());
                    names.Add(paths[i]);
                }
            return memberships;
        }

        internal static ResourceCatalog Convert(ResourceCatalog source, string scene,
            IReadOnlyDictionary<ResourceAssetReference, string> owners)
        {
            return Convert(source, scene, owners, default, out _);
        }

        internal static ResourceCatalog Convert(ResourceCatalog source, string scene,
            IReadOnlyDictionary<ResourceAssetReference, string> owners, MetadataSelection selected, out MetadataSelection destination)
        {
            destination = default;
            var target = ResourceCatalog.CreateScene(scene);
            target.SetRelatedScenes(from name in Scenes(source) where name != scene select name);
            var known = source.resources.ToDictionary(getReference);
            var assigned = new HashSet<ResourceAssetReference>();
            string[] paths = source.groups.Paths();
            int root = source.groups.Find(scene);
            if (root < 0) return target;
            for (int i = root; i < source.groups.nodes[root].endExclusive; i++)
            {
                var old = source.groups.nodes[i];
                if (i == root && old.members.Count == 0) continue;
                string name = i == root ? ResourceGroupTree.SHARED : paths[i].Substring(scene.Length + 1).Replace("/", " › ");
                var group = target.AddGroup(ResourceCatalogEntries.UniqueName(name, groupNameExists), old.priority);
                if (i != root && paths[i] == selected.group) destination = MetadataSelection.Group(group.name);
                foreach (var id in old.members)
                {
                    if (owners.TryGetValue(id, out string owner) && owner != paths[i]) continue;
                    if (!assigned.Add(id)) continue;
                    var row = known[id];
                    string stem = row.key ?? row.GetRuntimeKey() ?? row.address ?? row.assetName ?? id.guid;
                    row.key = ResourceCatalogEntries.UniqueName(stem, keyExists);
                    target.resources.Add(row);
                    group.members.Add(id);
                }
            }
            if (selected.GetIsAsset() && target.OwnerOf(selected.asset) is ResourceGroupNode ownerGroup)
                destination = MetadataSelection.Asset(ownerGroup.name, selected.asset);
            var guids = new HashSet<string>(from id in assigned select id.guid, StringComparer.OrdinalIgnoreCase);
            target.addressableState.AddRange(from state in source.addressableState where guids.Contains(state.guid) select state);
            return target;

            bool groupNameExists(string name)
            {
                foreach (var node in target.groups.nodes)
                    if (node.name == name) return true;
                return false;
            }

            bool keyExists(string key)
            {
                foreach (var row in target.resources)
                    if (row.key == key) return true;
                return false;
            }
        }

        private static ResourceAssetReference getReference(Resource row)
        {
            return row.resource;
        }
    }
}
