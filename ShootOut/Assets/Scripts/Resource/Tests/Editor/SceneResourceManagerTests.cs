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

public sealed class SceneResourceManagerTests
{
    [UnityTest]
    public IEnumerator ImportedSceneMetadataLoadsByDesignerKeyAndCallsRegisteredGroupFunctions()
    {
        yield return new EnterPlayMode();
        if (Application.isPlaying)
        {
            string id = "SceneMetadata" + Guid.NewGuid().ToString("N");
            string folder = AssetDatabase.GUIDToAssetPath(AssetDatabase.CreateFolder("Assets", id));
            var manager = ResourceManager.GetInstance();
            const string SCENE = "Content/Scenes/Final";
            const string FN = "EvaluatePlayer";
            ResourceLease<TextAsset> lease = null;
            try
            {
                AssetDatabase.CreateFolder(folder, "Resources");
                var catalog = ResourceCatalog.CreateScene(SCENE);
                catalog.SetRelatedScenes(new[] { "Content/Scenes/Replay" });
                var group = catalog.AddGroup("Players", 4);
                foreach (string key in new[] { "keeper", "ball" })
                {
                    string assetPath = folder + "/Resources/" + id + key + ".txt";
                    File.WriteAllText(assetPath, key);
                    AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceSynchronousImport);
                    var asset = AssetDatabase.LoadAssetAtPath<TextAsset>(assetPath);
                    var row = new Resource { key = key, resource = ResourceFiles.ReferenceFor(asset), priority = 7,
                        address = "items/" + key, priorityMode = key == "keeper" ? ResourcePriorityMode.DYNAMIC : ResourcePriorityMode.STATIC,
                        priorityFunction = key == "keeper" ? FN : "" };
                    catalog.resources.Add(row);
                    catalog.AssignToGroup(row.resource, group);
                }
                string path = folder + "/Resources/" + id + ".resmeta";
                ResourceCatalogFile.Save(catalog, path, false, new List<string>());
                TextAsset metadata = Resources.Load<TextAsset>(id);
                manager.UseCatalog(metadata);
                CollectionAssert.AreEqual(new[] { "Content/Scenes/Replay" }, manager.GetRelatedScenes());
                CollectionAssert.AreEqual(new[] { "Players" }, manager.GetGroupNames());
                Assert.AreEqual(2, manager.GetGroupResources(SCENE).Count);
                Assert.AreEqual(4, manager.GetGroupPriority("Players"));
                Assert.Throws<KeyNotFoundException>(getUnknownPriority);
                int score = 9;
                manager.RegisterPriorityFunction(FN, getPriority);
                Assert.AreEqual(9, manager.GetResourcePriority(SCENE + "/Players", "keeper"));
                score = -5;
                Assert.AreEqual(-5, manager.GetResourcePriority("Players", "keeper"));
                Assert.AreEqual(7, manager.GetResourcePriority("Players", "ball"));
                Assert.Throws<KeyNotFoundException>(getMissingMemory);
                Assert.Greater(manager.GetRequiredMemory("keeper").cpuBytes, 0);
                var acquire = manager.AcquireResourceAsync<TextAsset>("keeper");
                yield return ResourceTestTasks.Wait(acquire);
                lease = acquire.Result;
                manager.UseCatalog(metadata);
                Assert.AreEqual("keeper", lease.GetValue().text);
                var replacement = ResourceCatalog.CreateScene("Next").ToJson();
                Assert.Throws<InvalidOperationException>(replaceActiveCatalog);
                Assert.AreEqual(SCENE, manager.GetSceneAddress());
                yield return ResourceTestTasks.Wait(manager.LoadGroupResourceAsync<TextAsset>(SCENE));
                Assert.AreSame(lease.GetValue(), manager.GetResource<TextAsset>("keeper"));
                Assert.AreEqual("ball", manager.GetResource<TextAsset>(SCENE, "ball").text);

                yield return ResourceTestTasks.Wait(manager.ReleaseSceneGroupAsync(metadata, SCENE));
                Assert.AreEqual("keeper", lease.GetValue().text);
                Assert.Throws<InvalidOperationException>(readReleasedGroup);
                lease.Dispose();
                lease = null;
                yield return ResourceTestTasks.Wait(manager.TrimUnusedAsync());
                Assert.AreEqual(default(ResourceMemoryCost), manager.GetResidentMemory());

                void readReleasedGroup()
                {
                    manager.GetResource<TextAsset>(SCENE, "ball");
                }

                void getUnknownPriority()
                {
                    manager.GetResourcePriority("Players", "keeper");
                }

                int getPriority(ResourcePriorityContext context)
                {
                    Assert.AreEqual(SCENE, context.GetScene());
                    Assert.AreEqual("Players", context.GetGroup());
                    Assert.AreEqual(4, context.GetGroupPriority());
                    Assert.AreEqual("keeper", context.GetAsset().key);
                    return score;
                }

                void getMissingMemory()
                {
                    manager.GetRequiredMemory("items/keeper");
                }

                void replaceActiveCatalog()
                {
                    manager.Initialize(replacement);
                }
            }
            finally
            {
                lease?.Dispose();
                manager.ReleaseGroupResource(SCENE);
                manager.UnregisterPriorityFunction(FN);
                AssetDatabase.DeleteAsset(folder);
            }
        }
        yield return new ExitPlayMode();
    }

    [TestCase("resmeta")]
    [TestCase("resmetad")]
    public void ImportedMetadataCanBeSelectedByResourcesKeyOrFilePath(string extension)
    {
        string id = "MetadataFormat" + Guid.NewGuid().ToString("N");
        string folder = AssetDatabase.GUIDToAssetPath(AssetDatabase.CreateFolder("Assets", id));
        try
        {
            AssetDatabase.CreateFolder(folder, "Resources");
            AssetDatabase.CreateFolder(folder + "/Resources", id);
            string key = id + "/Catalog.v2";
            string path = folder + "/Resources/" + key + "." + extension;
            var catalog = ResourceCatalog.CreateScene("Scenes/Training");
            catalog.SetRelatedScenes(new[] { "Lobby" });
            catalog.AddGroup("Effects", 12);
            ResourceCatalogFile.Write(path, catalog);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var asset = AssetDatabase.LoadAssetAtPath<TextAsset>(path);
            Assert.IsTrue(ProjectSceneMetadata.TryGetAddress(asset, out string address));
            Assert.AreEqual(catalog.scene, address);

            var manager = ResourceManager.GetInstance();
            manager.LoadCatalogFromResources(key + "." + extension);
            Assert.AreEqual(catalog.scene, manager.GetSceneAddress());
            CollectionAssert.AreEqual(catalog.relatedScenes, manager.GetRelatedScenes());
            Assert.AreEqual(12, manager.GetGroupPriority("Effects"));
            manager.LoadCatalogFromResources(key);
            manager.LoadCatalogFile(path);
            CollectionAssert.AreEqual(new[] { "Effects" }, manager.GetGroupNames());
            Assert.Throws<FileNotFoundException>(loadMissingCatalog);
            Assert.AreEqual(catalog.scene, manager.GetSceneAddress());

            void loadMissingCatalog()
            {
                manager.LoadCatalogFromResources(id + "/Missing");
            }
        }
        finally
        {
            AssetDatabase.DeleteAsset(folder);
        }
    }
}
