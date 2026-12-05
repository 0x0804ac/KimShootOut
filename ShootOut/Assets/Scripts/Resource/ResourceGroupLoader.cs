using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ResourceMetadataTool;
using Object = UnityEngine.Object;

internal sealed class ResourceGroupLoader : IDisposable
{
    private readonly Dictionary<(string path, Type type), GroupEntry> entries = new();
    private readonly ResourceCatalogIndex catalog;
    private readonly Func<Resource, Type, Task<ResourceLease<Object>>> acquire;
    private readonly Func<Resource, (int group, int asset)> rank;

    internal bool GetHasEntries()
    {
        return entries.Count > 0;
    }

    internal ResourceGroupLoader(ResourceCatalogIndex catalog, Func<Resource, Type, Task<ResourceLease<Object>>> acquire,
        Func<Resource, (int group, int asset)> rank)
    {
        this.catalog = catalog;
        this.acquire = acquire;
        this.rank = rank;
    }

    internal Task LoadAsync<T>(string group) where T : Object
    {
        string path = catalog.CanonicalPath(group);
        var key = (path, typeof(T));
        if (entries.TryGetValue(key, out var existing))
        {
            return existing.GetReady();
        }

        var members = orderedMembers(path, typeof(T));
        var entry = new GroupEntry();
        entries.Add(key, entry);
        entry.Start(members, acquire, removeEntry);
        return entry.GetReady();

        void removeEntry()
        {
            removeIfCurrent(key, entry);
        }
    }

    internal T Get<T>(string key) where T : Object
    {
        var resource = catalog.Find(catalog.GetSceneAddress(), key);
        return getLoaded<T>(entries.Values, resource);
    }

    internal T Get<T>(string group, string key) where T : Object
    {
        string path = catalog.CanonicalPath(group);
        var resource = catalog.Find(path, key);
        var matching = from pair in entries where pair.Key.path == path select pair.Value;
        return getLoaded<T>(matching, resource);
    }

    internal void Release(string group)
    {
        string path = catalog.CanonicalPath(group);
        var keys = (from key in entries.Keys where key.path == path select key).ToArray();
        foreach (var key in keys)
        {
            if (entries.Remove(key, out var entry))
            {
                entry.Dispose();
            }
        }
    }

    private IEnumerable<(Resource row, Type type)> orderedMembers(string path, Type requested)
    {
        return from row in catalog.Members(path)
               let type = catalog.AssetType(row, requested)
               where requested.IsAssignableFrom(type)
               orderby rank(row) descending
               select (row, type);
    }

    private static T getLoaded<T>(IEnumerable<GroupEntry> groups, Resource row) where T : Object
    {
        foreach (var group in groups)
        {
            if (group.TryGet(row.resource, out var value) && value is T asset)
            {
                return asset;
            }
        }
        throw new InvalidOperationException("No loaded group owns this resource: " + (row.key ?? row.GetRuntimeKey()));
    }

    private void removeIfCurrent((string path, Type type) key, GroupEntry group)
    {
        if (entries.TryGetValue(key, out var current) && current == group)
        {
            entries.Remove(key);
        }
    }

    public void Dispose()
    {
        var groups = entries.Values.ToArray();
        entries.Clear();
        foreach (var group in groups)
        {
            group.Dispose();
        }
    }
}
