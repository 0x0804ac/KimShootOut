using System;
using System.Threading.Tasks;
using ResourceMetadataTool;
using Object = UnityEngine.Object;

internal sealed class ResourceCatalogSession : IDisposable
{
    private readonly ResourcePriorities priorities;
    private readonly ResourceCatalogIndex catalog;
    private readonly ResourceCache cache;
    private readonly ResourceGroupLoader groups;

    internal ResourceCatalogIndex GetCatalog()
    {
        return catalog;
    }

    internal ResourceCache GetCache()
    {
        return cache;
    }

    internal ResourceGroupLoader GetGroups()
    {
        return groups;
    }

    internal bool GetInUse()
    {
        return groups.GetHasEntries() || cache.GetBusy();
    }

    internal ResourceCatalogSession(ResourceCatalog catalog, Func<ResourceMemoryCost, ResourceMemoryCost> available,
        ResourcePriorities priorities)
    {
        this.priorities = priorities;
        this.catalog = new ResourceCatalogIndex(catalog);
        cache = new ResourceCache(available, ResourceAssetLoader.LoadAsync, ResourceAssetLoader.CollectUnusedAsync, rank);
        groups = new ResourceGroupLoader(this.catalog, cache.AcquireAsync<Object>, rank);
    }

    internal Task<ResourceLease<T>> AcquireAsync<T>(string group, string key) where T : Object
    {
        var row = catalog.Find(group, key);
        Type type = catalog.AssetType(row, typeof(T));
        if (!typeof(T).IsAssignableFrom(type))
        {
            throw new InvalidCastException(key);
        }
        return cache.AcquireAsync<T>(row, type);
    }

    internal int GetResourcePriority(string group, string key)
    {
        return rank(catalog.Find(group, key)).asset;
    }

    private (int group, int asset) rank(Resource row)
    {
        var context = catalog.Context(row);
        return (context.GetGroupPriority(), priorities.Evaluate(context));
    }

    public void Dispose()
    {
        groups.Dispose();
        cache.Dispose();
    }
}
