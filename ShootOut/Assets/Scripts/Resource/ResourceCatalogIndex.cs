using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ResourceMetadataTool;

internal sealed class ResourceCatalogIndex
{
    private readonly ResourceCatalog catalog;
    private readonly Dictionary<ResourceAssetReference, Resource> byAsset;
    private readonly Dictionary<string, Resource> byKey;
    private readonly Dictionary<string, ResourceGroupNode> byGroup;
    private readonly Dictionary<ResourceAssetReference, ResourceGroupNode> owners = new();
    private readonly Dictionary<string, Type> assetTypes = new(StringComparer.Ordinal);
    private readonly IReadOnlyList<string> relatedScenes;
    private readonly IReadOnlyList<string> groupNames;

    internal string GetSceneAddress()
    {
        return catalog.scene;
    }

    internal IReadOnlyList<string> GetRelatedScenes()
    {
        return relatedScenes;
    }

    internal IReadOnlyList<string> GetGroupNames()
    {
        return groupNames;
    }

    internal ResourceCatalogIndex(ResourceCatalog catalog)
    {
        this.catalog = catalog;
        byAsset = catalog.resources.ToDictionary(getReference);
        relatedScenes = Array.AsReadOnly(catalog.relatedScenes?.ToArray() ?? Array.Empty<string>());
        groupNames = Array.AsReadOnly(catalog.groups.Paths());

        if (catalog.GetIsSceneCatalog())
        {
            byKey = catalog.resources.ToDictionary(getKey, StringComparer.Ordinal);
            byGroup = catalog.groups.nodes.ToDictionary(getGroupName, StringComparer.Ordinal);
            indexOwners();
        }
    }

    private static ResourceAssetReference getReference(Resource row)
    {
        return row.resource;
    }

    private static string getKey(Resource row)
    {
        return row.key;
    }

    private static string getGroupName(ResourceGroupNode group)
    {
        return group.name;
    }

    internal IReadOnlyList<Resource> Members(string path)
    {
        if (!catalog.GetIsSceneCatalog())
        {
            return rowsFor(catalog.groups.Members(path));
        }
        if (path == GetSceneAddress())
        {
            var members = from node in catalog.groups.nodes
                          from member in node.members
                          select member;
            return rowsFor(members);
        }
        return rowsFor(groupFor(path).members);
    }

    internal IReadOnlyList<Resource> MembersOfScene(string name, string path)
    {
        if (catalog.GetIsSceneCatalog())
        {
            return GetSceneAddress() == name || GetSceneAddress() == path ? Members(GetSceneAddress()) : Array.Empty<Resource>();
        }
        return !string.IsNullOrEmpty(name) && catalog.groups.Find(name) >= 0 ? Members(name) : Array.Empty<Resource>();
    }

    internal Resource Find(string path, string key)
    {
        if (string.IsNullOrEmpty(key))
        {
            throw new ArgumentException("A resource key is required.", nameof(key));
        }
        if (!catalog.GetIsSceneCatalog())
        {
            return findLegacyResource(path, key);
        }
        if (byKey.TryGetValue(key, out var row) && (path == GetSceneAddress() || groupFor(path) == owners[row.resource]))
        {
            return row;
        }
        throw new KeyNotFoundException(key);
    }

    internal string CanonicalPath(string path)
    {
        if (!catalog.GetIsSceneCatalog())
        {
            return ResourceGroupTree.Normalize(path);
        }
        return path == GetSceneAddress() ? path : GetSceneAddress() + "/" + groupFor(path).name;
    }

    internal int GroupPriority(string path)
    {
        if (catalog.GetIsSceneCatalog())
        {
            return groupFor(path).priority;
        }
        int index = catalog.groups.Find(path);
        if (index < 0)
        {
            throw new KeyNotFoundException(path);
        }
        return catalog.groups.nodes[index].priority;
    }

    internal ResourcePriorityContext Context(Resource row)
    {
        owners.TryGetValue(row.resource, out var group);
        return new ResourcePriorityContext(GetSceneAddress(), group, row);
    }

    internal ResourceMemoryCost RequiredMemory(string group, string key)
    {
        var row = Find(group, key);
        if (!row.hasLoadMemory)
        {
            throw new InvalidOperationException("Missing load memory estimate for " + key);
        }
        return row.loadMemory;
    }

    internal Type AssetType(Resource row, Type fallback)
    {
        string name = row.assetType;
        if (string.IsNullOrEmpty(name))
        {
            return fallback;
        }
        if (!assetTypes.TryGetValue(name, out var type))
        {
            var types = from assembly in AppDomain.CurrentDomain.GetAssemblies()
                        let found = assembly.GetType(name)
                        where found != null
                        select found;
            type = types.FirstOrDefault() ?? throw new TypeLoadException(name);
            assetTypes.Add(name, type);
        }
        return type;
    }

    private void indexOwners()
    {
        foreach (var group in catalog.groups.nodes)
        {
            foreach (var id in group.members)
            {
                owners.Add(id, group);
            }
        }
    }

    private IReadOnlyList<Resource> rowsFor(IEnumerable<ResourceAssetReference> members)
    {
        return (from id in members select byAsset[id]).ToArray();
    }

    private ResourceGroupNode groupFor(string path)
    {
        if (string.IsNullOrEmpty(path))
        {
            throw new ArgumentException("A group name is required.", nameof(path));
        }
        string prefix = GetSceneAddress() + "/";
        string name = path.StartsWith(prefix, StringComparison.Ordinal) ? path.Substring(prefix.Length) : path;
        return byGroup.TryGetValue(name, out var group) ? group : throw new KeyNotFoundException(path);
    }

    private Resource findLegacyResource(string path, string key)
    {
        var matches = Members(path).Where(matchesKey).Take(2).ToArray();
        if (matches.Length == 0)
        {
            throw new KeyNotFoundException(key);
        }
        if (matches.Length > 1)
        {
            throw new InvalidDataException("Ambiguous resource key in group: " + key);
        }
        return matches[0];

        bool matchesKey(Resource row)
        {
            return row.GetRuntimeKey() == key || (row.resource.localFileId == 0 && row.address == key);
        }
    }
}
