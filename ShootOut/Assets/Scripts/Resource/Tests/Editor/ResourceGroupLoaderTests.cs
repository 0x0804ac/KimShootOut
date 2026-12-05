using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using NUnit.Framework;
using ResourceMetadataTool;
using UnityEngine;
using Object = UnityEngine.Object;

public sealed class ResourceGroupLoaderTests
{
    [Test]
    public async Task FailedGroupLoadReleasesPartialResultsAndRetryReevaluatesPriority()
    {
        var metadata = ResourceCatalog.CreateScene("Match");
        var cards = metadata.AddGroup("Cards", 8);
        var sounds = metadata.AddGroup("Sounds", 2);
        addRow(metadata, cards, "Card", 5);
        addRow(metadata, cards, "SelectedCard", 0);
        addRow(metadata, sounds, "Sound", 20);
        var catalog = new ResourceCatalogIndex(metadata);

        var order = new List<string>();
        var released = new List<string>();
        bool fail = true;
        int selectedPriority = 1;
        var asset = new TextAsset("fixture");

        Task<ResourceLease<Object>> acquire(Resource row, Type type)
        {
            order.Add(row.key);
            if (fail && row.key == "Sound")
            {
                return Task.FromException<ResourceLease<Object>>(new InvalidOperationException("Sound failed."));
            }
            return Task.FromResult(new ResourceLease<Object>(readAsset, recordRelease));

            Object readAsset()
            {
                return asset;
            }

            void recordRelease()
            {
                released.Add(row.key);
            }
        }

        using var groups = new ResourceGroupLoader(catalog, acquire, getPriority);
        try
        {
            Assert.ThrowsAsync<InvalidOperationException>(loadMatch);
            CollectionAssert.AreEqual(new[] { "Card", "SelectedCard", "Sound" }, order);
            CollectionAssert.AreEquivalent(new[] { "Card", "SelectedCard" }, released);
            Assert.IsFalse(groups.GetHasEntries());

            order.Clear();
            fail = false;
            selectedPriority = 9;
            await groups.LoadAsync<TextAsset>("Match");
            CollectionAssert.AreEqual(new[] { "SelectedCard", "Card", "Sound" }, order);
            groups.Release("Match");
            Assert.AreEqual(5, released.Count);

            async Task loadMatch()
            {
                await groups.LoadAsync<TextAsset>("Match");
            }
        }
        finally
        {
            Object.DestroyImmediate(asset);
        }

        (int group, int asset) getPriority(Resource row)
        {
            return (catalog.Context(row).GetGroupPriority(), row.key == "SelectedCard" ? selectedPriority : row.priority);
        }
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task ReleasingAPendingGroupKeepsALaterRequestForTheSameGroup(bool oldLoadFails)
    {
        var metadata = ResourceCatalog.CreateScene("Match");
        var group = metadata.AddGroup("Cards");
        addRow(metadata, group, "card", 0);

        var pending = new Queue<TaskCompletionSource<ResourceLease<Object>>>();

        Task<ResourceLease<Object>> acquire(Resource _, Type type)
        {
            Assert.AreEqual(typeof(TextAsset), type);
            var request = new TaskCompletionSource<ResourceLease<Object>>();
            pending.Enqueue(request);
            return request.Task;
        }

        var asset = new TextAsset("card");
        using var groups = new ResourceGroupLoader(new ResourceCatalogIndex(metadata), acquire, defaultRank);
        int releases = 0;

        ResourceLease<Object> lease()
        {
            return new(readAsset, recordRelease);

            Object readAsset()
            {
                return asset;
            }

            void recordRelease()
            {
                releases++;
            }
        }
        try
        {
            var first = groups.LoadAsync<TextAsset>("Cards");
            Assert.AreSame(first, groups.LoadAsync<TextAsset>("Match/Cards"));
            groups.Release("Match/Cards");
            Assert.IsTrue(first.IsCanceled);
            var second = groups.LoadAsync<TextAsset>("Cards");
            var oldRequest = pending.Dequeue();
            if (oldLoadFails) oldRequest.SetException(new InvalidOperationException("Previous request failed."));
            else oldRequest.SetResult(lease());
            pending.Dequeue().SetResult(lease());
            await second;

            Assert.AreSame(second, groups.LoadAsync<TextAsset>("Match/Cards"));
            Assert.AreSame(asset, groups.Get<TextAsset>("card"));
            groups.Release("Cards");
            Assert.IsFalse(groups.GetHasEntries());
            Assert.AreEqual(oldLoadFails ? 1 : 2, releases);
        }
        finally
        {
            Object.DestroyImmediate(asset);
        }
    }

    private static (int group, int asset) defaultRank(Resource _)
    {
        return (0, 0);
    }

    private static void addRow(ResourceCatalog catalog, ResourceGroupNode group, string key, int priority)
    {
        var row = new Resource { key = key, priority = priority,
            resource = new ResourceAssetReference { guid = Guid.NewGuid().ToString("N") } };
        catalog.resources.Add(row);
        catalog.AssignToGroup(row.resource, group);
    }
}
