using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using NUnit.Framework;
using ResourceMetadataTool;
using UnityEngine;
using Object = UnityEngine.Object;

public class ResourceCacheTests
{
    private readonly List<string> unloaded = new();
    private ResourceMemoryCost capacity;
    private ResourceCache cache;
    private int loads;
    private int collections;

    [SetUp]
    public void SetUp()
    {
        capacity = new ResourceMemoryCost(100, 100);
        unloaded.Clear();
        loads = collections = 0;
        cache = new ResourceCache(getRemainingMemory, load, collect);
    }

    private ResourceMemoryCost getRemainingMemory(ResourceMemoryCost resident)
    {
        return capacity.RemainingAfter(resident);
    }

    [TearDown]
    public void TearDown()
    {
        cache.Dispose();
    }

    private static Resource row(string key, long cpu, long gpu)
    {
        return new() {
            resource = new ResourceAssetReference { guid = Guid.NewGuid().ToString("N") }, loadKey = key,
            loadMemory = new ResourceMemoryCost(cpu, gpu), hasLoadMemory = true
        };
    }

    private Task<LoadedResource> load(Resource resource, Type type)
    {
        loads++;
        var asset = new TextAsset(resource.loadKey);
        return Task.FromResult(new LoadedResource(asset, unloadAsset));

        void unloadAsset()
        {
            unloaded.Add(resource.loadKey);
            Object.DestroyImmediate(asset);
        }
    }

    private Task collect()
    {
        collections++;
        return Task.CompletedTask;
    }

    private Task<ResourceLease<TextAsset>> acquire(Resource resource)
    {
        return cache.AcquireAsync<TextAsset>(resource, typeof(TextAsset));
    }

    private async Task cacheIdle(Resource resource)
    {
        (await acquire(resource)).Dispose();
    }

    [Test]
    public void CustomLimitCannotExceedHardwareAndEachPoolChecksRealAndCachedUsage()
    {
        var free = MemoryProfiler.FreeWithinBudgets(new ResourceMemoryCost(100, 80), new ResourceMemoryCost(90, 0),
            new ResourceMemoryCost(25, 60), new ResourceMemoryCost(50, 150));
        Assert.AreEqual(new ResourceMemoryCost(10, 20), free);
    }

    [Test]
    public async Task LastAccessUpdatesRecencyAndOnlyTheOldestIsEvicted()
    {
        var first = row("A", 40, 40);
        await cacheIdle(first);
        await cacheIdle(row("B", 40, 40));
        await cacheIdle(first);
        await cacheIdle(row("C", 40, 40));
        CollectionAssert.AreEqual(new[] { "B" }, unloaded);
        Assert.AreEqual(3, loads);
        Assert.AreEqual(1, collections);
        Assert.AreEqual(new ResourceMemoryCost(80, 80), cache.GetResident());
    }

    [Test]
    public async Task EvictionReevaluatesGroupAndAssetPriorityThenBreaksTiesByLru()
    {
        cache.Dispose();
        var priorities = new Dictionary<string, (int group, int asset)> {
            ["first"] = (2, -100), ["second"] = (1, 99), ["third"] = (1, 99), ["new"] = (1, 0), ["extra"] = (1, 0)
        };
        cache = new ResourceCache(getRemainingMemory, load, collect, getPriority);
        await cacheIdle(row("first", 30, 30));
        await cacheIdle(row("second", 30, 30));
        await cacheIdle(row("third", 30, 30));
        priorities["third"] = (1, -1);
        await cacheIdle(row("new", 40, 40));
        CollectionAssert.AreEqual(new[] { "third" }, unloaded);
        priorities["new"] = (1, 99);
        await cacheIdle(row("extra", 20, 20));
        CollectionAssert.AreEqual(new[] { "third", "second" }, unloaded);

        (int group, int asset) getPriority(Resource item)
        {
            return priorities[item.loadKey];
        }
    }

    [Test]
    public async Task AdmissionCanRequireDifferentVictimsForCpuAndGpu()
    {
        await cacheIdle(row("CPU", 60, 5));
        await cacheIdle(row("GPU", 5, 60));
        using var active = await acquire(row("new", 80, 80));
        CollectionAssert.AreEqual(new[] { "CPU", "GPU" }, unloaded);
        Assert.AreEqual(new ResourceMemoryCost(80, 80), cache.GetResident());
        Assert.AreEqual(1, collections);
    }

    [Test]
    public async Task UnsatisfiableRequestProtectsPinsAndLeavesIdleEntriesAlone()
    {
        await cacheIdle(row("idle", 5, 10));
        using var active = await acquire(row("pinned", 55, 0));
        var pending = acquire(row("new", 70, 70));
        Assert.ThrowsAsync<InsufficientMemoryException>(waitForAdmission);
        Assert.IsEmpty(unloaded);
        Assert.AreEqual("pinned", active.GetValue().text);
        Assert.AreEqual(2, loads);

        async Task waitForAdmission()
        {
            await pending;
        }
    }

    [Test]
    public async Task CacheRefusesUnknownCostsAndChecksActualHeadroomAgainAfterRelease()
    {
        var unknown = row("unknown", 0, 0);
        unknown.hasLoadMemory = false;
        Assert.ThrowsAsync<InvalidOperationException>(acquireUnknown);
        Assert.AreEqual(0, loads);
        cache.Dispose();
        var headroom = new ResourceMemoryCost(100, 100);
        cache = new ResourceCache(getHeadroom, load, collect);
        await cacheIdle(row("A", 60, 60));
        headroom = default;
        Assert.ThrowsAsync<InsufficientMemoryException>(acquireSecond);
        CollectionAssert.AreEqual(new[] { "A" }, unloaded);
        Assert.AreEqual(1, collections);
        Assert.AreEqual(1, loads);
        Assert.AreEqual(default(ResourceMemoryCost), cache.GetResident());

        async Task acquireUnknown()
        {
            await acquire(unknown);
        }

        ResourceMemoryCost getHeadroom(ResourceMemoryCost _)
        {
            return headroom;
        }
    }

    private async Task acquireSecond()
    {
        await acquire(row("B", 50, 50));
    }

    [Test]
    public async Task ConcurrentAcquisitionsShareOneLoadAndTrimWaitsForEveryLease()
    {
        cache.Dispose();
        var completion = new TaskCompletionSource<LoadedResource>();
        cache = new ResourceCache(getCapacity, pendingLoad, collect);
        var item = row("shared", 15, 20);
        var first = acquire(item);
        var second = acquire(item);
        completion.SetResult(await load(item, typeof(TextAsset)));
        var a = await first;
        var b = await second;
        Assert.AreSame(a.GetValue(), b.GetValue());
        a.Dispose();
        a.Dispose();
        await cache.TrimAsync();
        Assert.IsEmpty(unloaded);
        b.Dispose();
        await cache.TrimAsync();
        CollectionAssert.AreEqual(new[] { "shared" }, unloaded);
        Assert.AreEqual(default(ResourceMemoryCost), cache.GetResident());

        Task<LoadedResource> pendingLoad(Resource resource, Type type)
        {
            return completion.Task;
        }
    }

    private ResourceMemoryCost getCapacity(ResourceMemoryCost _)
    {
        return capacity;
    }

    [Test]
    public async Task CachedAssetMustMatchTheTypeRequestedByAGroup()
    {
        var item = row("text", 10, 0);
        await cacheIdle(item);
        Assert.ThrowsAsync<InvalidCastException>(acquireAsTexture);
        Assert.AreEqual(1, loads);
        await cache.TrimAsync();
        CollectionAssert.AreEqual(new[] { "text" }, unloaded);

        async Task acquireAsTexture()
        {
            await cache.AcquireAsync<Object>(item, typeof(Texture2D));
        }
    }

    [Test]
    public async Task FailedLoadsLeaveNoReservationAndCanBeRetried()
    {
        cache.Dispose();
        bool fail = true;
        cache = new ResourceCache(getCapacity, loadWithFailure, collect);
        var item = row("retry", 10, 3);
        Assert.ThrowsAsync<InvalidOperationException>(acquireItem);
        Assert.AreEqual(default(ResourceMemoryCost), cache.GetResident());
        fail = false;
        using var lease = await acquire(item);
        Assert.AreEqual("retry", lease.GetValue().text);

        Task<LoadedResource> loadWithFailure(Resource item, Type type)
        {
            return fail ? Task.FromException<LoadedResource>(new InvalidOperationException("fixture")) : load(item, type);
        }

        async Task acquireItem()
        {
            await acquire(item);
        }
    }
}
