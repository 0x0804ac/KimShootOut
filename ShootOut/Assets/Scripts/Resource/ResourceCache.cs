using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using ResourceMetadataTool;
using Object = UnityEngine.Object;

[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("ShootOut.Resources.Tests")]

internal sealed class LoadedResource : IDisposable
{
    private Object asset;
    private Action release;

    internal Object GetAsset()
    {
        return asset;
    }

    private void SetAsset(Object value)
    {
        asset = value;
    }

    internal LoadedResource(Object asset, Action release = null)
    {
        SetAsset(asset);
        this.release = release;
    }

    public void Dispose()
    {
        SetAsset(null);
        var action = release;
        release = null;
        action?.Invoke();
    }
}

internal sealed class ResourceCache : IDisposable
{
    private sealed class Entry
    {
        internal Resource row;
        internal LoadedResource loaded;
        internal int pins;
    }

    private readonly Dictionary<ResourceAssetReference, LinkedListNode<Entry>> byAsset = new();
    private readonly LinkedList<Entry> recency = new();
    private readonly SemaphoreSlim gate = new(1, 1);
    private readonly Func<ResourceMemoryCost, ResourceMemoryCost> available;
    private readonly Func<Resource, Type, Task<LoadedResource>> load;
    private readonly Func<Task> collect;
    private readonly Func<Resource, (int group, int asset)> rank;
    private bool disposed;
    private ResourceMemoryCost resident;

    internal ResourceMemoryCost GetResident()
    {
        return resident;
    }

    private void SetResident(ResourceMemoryCost value)
    {
        resident = value;
    }

    internal bool GetBusy()
    {
        return gate.CurrentCount == 0 || recency.Any(isPinned);
    }

    internal async Task WaitForPendingLoadsAsync(CancellationToken cancellation)
    {
        await gate.WaitAsync(cancellation);
        gate.Release();
    }

    private static bool isPinned(Entry entry)
    {
        return entry.pins > 0;
    }

    internal ResourceCache(Func<ResourceMemoryCost, ResourceMemoryCost> available,
        Func<Resource, Type, Task<LoadedResource>> load, Func<Task> collect, Func<Resource, (int group, int asset)> rank = null)
    {
        this.available = available;
        this.load = load;
        this.collect = collect;
        this.rank = rank ?? defaultRank;
    }

    private static (int group, int asset) defaultRank(Resource row)
    {
        return (0, row.priority);
    }

    internal async Task<ResourceLease<T>> AcquireAsync<T>(Resource row, Type type) where T : Object
    {
        await gate.WaitAsync();
        try
        {
            ensureActive();
            if (!byAsset.TryGetValue(row.resource, out var node))
            {
                node = await loadEntryAsync(row, type);
            }
            if (node.Value.loaded.GetAsset() is not T || !type.IsInstanceOfType(node.Value.loaded.GetAsset()))
            {
                throw new InvalidCastException(row.GetRuntimeKey());
            }
            node.Value.pins++;
            touch(node);
            return new ResourceLease<T>(readAsset, releasePin);

            T readAsset()
            {
                return (T)touch(node).loaded.GetAsset();
            }

            void releasePin()
            {
                node.Value.pins--;
            }
        }
        finally { gate.Release(); }
    }

    private async Task<LinkedListNode<Entry>> loadEntryAsync(Resource row, Type type)
    {
        if (string.IsNullOrEmpty(row.GetRuntimeKey()))
        {
            throw new InvalidOperationException("No runtime load key for " + row.assetPath);
        }
        if (!row.hasLoadMemory)
        {
            throw new InvalidOperationException("Missing load memory estimate for " + row.GetRuntimeKey());
        }
        await makeRoomAsync(row.loadMemory);
        ensureActive();
        var loaded = await load(row, type);
        try
        {
            ensureActive();
            if (loaded?.GetAsset() == null || !type.IsInstanceOfType(loaded.GetAsset()))
            {
                throw new InvalidCastException(row.GetRuntimeKey());
            }
            var total = resident.Add(row.loadMemory);
            var node = recency.AddLast(new Entry { row = row, loaded = loaded });
            byAsset.Add(row.resource, node);
            SetResident(total);
            return node;
        }
        catch { loaded?.Dispose(); throw; }
    }

    private async Task makeRoomAsync(ResourceMemoryCost cost)
    {
        var free = available(resident);
        while (!cost.Fits(free))
        {
            var victims = chooseVictims(cost.RemainingAfter(free));
            foreach (var victim in victims)
            {
                evict(victim);
            }
            // Shared bundles, scene references and the driver can delay real reclamation.
            await collect();
            ensureActive();
            free = available(resident);
        }
    }

    private List<LinkedListNode<Entry>> chooseVictims(ResourceMemoryCost deficit)
    {
        var victims = new List<LinkedListNode<Entry>>();
        // OrderBy is stable, so equally important idle assets retain their LRU order.
        var idleEntries = from item in recency
                          where item.pins == 0
                          orderby rank(item.row)
                          select item;
        foreach (var entry in idleEntries)
        {
            var node = byAsset[entry.row.resource];
            victims.Add(node);
            deficit = deficit.RemainingAfter(node.Value.row.loadMemory);
            if (deficit.Equals(default))
            {
                return victims;
            }
        }
        throw new InsufficientMemoryException("Insufficient CPU or GPU memory for this resource.");
    }

    private Entry touch(LinkedListNode<Entry> node)
    {
        ensureActive();
        recency.Remove(node);
        recency.AddLast(node);
        return node.Value;
    }

    private void evict(LinkedListNode<Entry> node)
    {
        var entry = node.Value;
        recency.Remove(node);
        byAsset.Remove(entry.row.resource);
        SetResident(resident.RemainingAfter(entry.row.loadMemory));
        entry.loaded.Dispose();
    }

    internal async Task TrimAsync()
    {
        await gate.WaitAsync();
        try
        {
            ensureActive();
            var idle = (from node in byAsset.Values where node.Value.pins == 0 select node).ToArray();
            foreach (var node in idle)
            {
                evict(node);
            }
            if (idle.Length > 0)
            {
                await collect();
            }
        }
        finally { gate.Release(); }
    }

    private void ensureActive()
    {
        if (disposed)
        {
            throw new ObjectDisposedException(nameof(ResourceCache));
        }
    }

    public void Dispose()
    {
        disposed = true;
        while (recency.First != null)
        {
            evict(recency.First);
        }
    }
}
