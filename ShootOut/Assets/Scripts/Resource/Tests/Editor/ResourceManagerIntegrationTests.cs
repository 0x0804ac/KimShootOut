using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using NUnit.Framework;
using ResourceMetadataTool;
using ResourceMetadataTool.Editor;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

public class ResourceManagerIntegrationTests
{
    [UnityTest]
    public IEnumerator EditorCatalogLoadsThroughResourcesAndOverlappingGroupsShareOneLeaseCount()
    {
        yield return new EnterPlayMode();
        if (Application.isPlaying)
        {
            string name = "ResourceManagerTest" + Guid.NewGuid().ToString("N");
            string folder = AssetDatabase.GUIDToAssetPath(AssetDatabase.CreateFolder("Assets", name));
            string scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            if (string.IsNullOrEmpty(scene)) scene = "TestScene";
            string child = scene + "/Cards";
            const string OTHER = "OtherScene";
            var manager = ResourceManager.GetInstance();
            ResourceLease<TextAsset> lease = null;
            try
            {
                AssetDatabase.CreateFolder(folder, "Resources");
                string assetPath = folder + "/Resources/" + name + ".txt";
                File.WriteAllText(assetPath, name);
                AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceSynchronousImport);
                var catalog = ResourceCatalog.CreateEmpty();
                var asset = AssetDatabase.LoadAssetAtPath<TextAsset>(assetPath);
                var row = new Resource { resource = ResourceFiles.ReferenceFor(asset) };
                catalog.resources.Add(row);
                catalog.groups.Assign(row.resource, new[] { child, OTHER });

                // Exercise default discovery in a clean project and preserve any existing project catalog.
                bool useDefault = Resources.Load<TextAsset>(ResourceCatalog.DEFAULT_RESOURCES_KEY) == null;
                string key = useDefault ? ResourceCatalog.DEFAULT_RESOURCES_KEY : name + "Catalog";
                string path = folder + "/Resources/" + key + ".json";
                var notes = new List<string>();
                ResourceCatalogFile.Save(catalog, path, false, notes);
                Assert.IsEmpty(notes);
                if (!useDefault) manager.Initialize(Resources.Load<TextAsset>(key));
                Assert.AreEqual(row.resource, manager.GetGroupResources(scene).Single().resource);
                if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == scene)
                    Assert.AreEqual(row.resource, manager.GetActiveSceneResources().Single().resource);
                var cost = manager.GetRequiredMemory(child, name);
                Assert.Greater(cost.cpuBytes, 0L);
                Assert.AreEqual(0L, cost.gpuBytes);
                manager.SetMemoryLimits(cost);
                var request = manager.AcquireResourceAsync<TextAsset>(scene, name);
                yield return ResourceTestTasks.Wait(request);
                lease = request.Result;
                Assert.AreEqual(name, lease.GetValue().text);
                yield return ResourceTestTasks.Wait(manager.LoadGroupResourceAsync<TextAsset>(scene));
                yield return ResourceTestTasks.Wait(manager.LoadGroupResourceAsync<TextAsset>(OTHER));
                Assert.AreSame(lease.GetValue(), manager.GetResource<TextAsset>(OTHER, name));
                Assert.AreEqual(cost, manager.GetResidentMemory());
                manager.ReleaseGroupResource(scene);
                lease.Dispose();
                yield return ResourceTestTasks.Wait(manager.TrimUnusedAsync());
                Assert.AreEqual(cost, manager.GetResidentMemory());
                manager.ReleaseGroupResource(OTHER);
                yield return ResourceTestTasks.Wait(manager.TrimUnusedAsync());
                Assert.AreEqual(default(ResourceMemoryCost), manager.GetResidentMemory());
            }
            finally
            {
                lease?.Dispose();
                manager.ReleaseGroupResource(scene);
                manager.ReleaseGroupResource(OTHER);
                AssetDatabase.DeleteAsset(folder);
            }
        }
        yield return new ExitPlayMode();
    }

}

internal static class ResourceTestTasks
{
    internal static IEnumerator Wait(Task task)
    {
        double deadline = EditorApplication.timeSinceStartup + 30;
        while (!task.IsCompleted && EditorApplication.timeSinceStartup < deadline) yield return null;
        Assert.IsTrue(task.IsCompleted, "Resource operation timed out.");
        task.GetAwaiter().GetResult();
    }
}
