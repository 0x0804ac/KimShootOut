using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using ResourceMetadataTool.Editor;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace ResourceMetadataTool.Tests
{
    public class SceneMetadataTests
    {
        [Test]
        public void SceneDocumentOwnsItsGroupsAndPreservesEmptyGroupsAndRelatedAddresses()
        {
            var catalog = ResourceCatalog.CreateScene("Scenes/Season/Final");
            catalog.SetRelatedScenes(new[] { "Scenes/Lobby", "Scenes/Replay", "Scenes/Lobby" });
            var empty = catalog.AddGroup("Music", -1);
            var group = catalog.AddGroup("Cards", 20);
            var row = new Resource { key = "keeper", address = "Art/Card", priorityMode = ResourcePriorityMode.DYNAMIC,
                priorityFunction = "Distance", resource = new ResourceAssetReference { guid = Guid.NewGuid().ToString("N") } };
            catalog.resources.Add(row);
            catalog.AssignToGroup(row.resource, group);
            var saved = catalog.ToJson();
            StringAssert.Contains("\"groups\":[{", saved);
            StringAssert.DoesNotContain("\"nodes\"", saved);
            var read = ResourceCatalog.FromJson(saved);
            Assert.AreEqual("Scenes/Season/Final", read.scene);
            CollectionAssert.AreEqual(new[] { "Scenes/Lobby", "Scenes/Replay" }, read.relatedScenes);
            Assert.AreEqual(0, read.GetVersion());
            Assert.IsEmpty(read.groups.nodes[0].members);
            Assert.AreEqual(20, read.OwnerOf(row.resource).priority);
            Assert.AreEqual("Distance", read.resources.Single().priorityFunction);
            catalog.AssignToGroup(row.resource, empty);
            catalog.RemoveGroup(group);
            Assert.AreEqual("Music", catalog.OwnerOf(row.resource).name);
            catalog.RemoveGroup(empty);
            Assert.IsEmpty(catalog.resources);
            Assert.IsEmpty(ResourceCatalog.FromJson(catalog.ToJson()).groups.nodes);
        }

        [Test]
        public void LegacySharedAssetsCanChooseAnOwnerWithoutChangingTheSource()
        {
            var source = ResourceCatalog.CreateEmpty();
            var row = new Resource { resource = new ResourceAssetReference { guid = Guid.NewGuid().ToString("N") }, loadKey = "keeper" };
            source.resources.Add(row);
            source.groups.Assign(row.resource, new[] { "Final/Cards", "Final/Icons", "Replay/HUD" });
            var paths = LegacySceneImport.Memberships(source, "Final")[row.resource];
            CollectionAssert.AreEqual(new[] { "Final/Cards", "Final/Icons" }, paths);
            var owners = new Dictionary<ResourceAssetReference, string> { [row.resource] = "Final/Icons" };
            var converted = LegacySceneImport.Convert(source,"Final",owners);
            Assert.AreEqual("Icons", converted.OwnerOf(row.resource).name);
            Assert.AreEqual(1, converted.resources.Count);
            CollectionAssert.AreEqual(new[] { "Replay" }, converted.relatedScenes);
            Assert.AreEqual(3, source.groups.PathsFor(row.resource).Count());
        }

        [Test]
        public void SceneRejectsAmbiguousKeysAndUnconfiguredDynamicPriorities()
        {
            var catalog = ResourceCatalog.CreateScene("A");
            var group = catalog.AddGroup("B");
            foreach (string name in new[] { "one", "two" })
            {
                var row = new Resource { key = name, resource = new ResourceAssetReference { guid = Guid.NewGuid().ToString("N") } };
                catalog.resources.Add(row);
                catalog.AssignToGroup(row.resource, group);
            }
            Assert.Throws<ArgumentException>(setDuplicateKey);
            var dynamicRow = catalog.resources[1];
            dynamicRow.priorityMode = ResourcePriorityMode.DYNAMIC;
            catalog.resources[1] = dynamicRow;
            Assert.Throws<InvalidDataException>(serializeCatalog);

            void setDuplicateKey()
            {
                catalog.SetKey(1, "one");
            }

            void serializeCatalog()
            {
                catalog.ToJson();
            }
        }

        [Test]
        public void ChangingTheProjectAssetPreservesItsKeyAndGroupAndInvalidatesItsOldMemory()
        {
            string folder = AssetDatabase.GUIDToAssetPath(AssetDatabase.CreateFolder("Assets", "Binding_" + Guid.NewGuid().ToString("N")));
            try
            {
                var assets = new List<TextAsset>();
                foreach (string name in new[] { "first", "second", "third" })
                {
                    string path = folder + "/" + name + ".txt";
                    File.WriteAllText(path, name);
                    AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                    assets.Add(AssetDatabase.LoadAssetAtPath<TextAsset>(path));
                }
                var catalog = ResourceCatalog.CreateScene("Final");
                var group = catalog.AddGroup("Audio");
                var entries = new ResourceCatalogEntries(catalog);
                int index = entries.RegisterProjectAsset(assets[0]).index;
                var row = catalog.resources[index];
                catalog.AssignToGroup(row.resource, group);
                row.key = "theme";
                row.address = "music/theme";
                row.loadKey = "old-sound";
                row.loadMemory = new ResourceMemoryCost(100, 0);
                row.hasLoadMemory = true;
                catalog.resources[index] = row;
                int other = entries.RegisterProjectAsset(assets[2]).index;
                catalog.AssignToGroup(catalog.resources[other].resource, group);
                Assert.Throws<ArgumentException>(assignDuplicateAsset);
                entries.SetProjectAsset(index, assets[1]);
                var changed = catalog.resources[index];
                Assert.AreEqual(ResourceFiles.ReferenceFor(assets[1]), changed.resource);
                Assert.AreSame(group, catalog.OwnerOf(changed.resource));
                Assert.IsNull(catalog.OwnerOf(row.resource));
                Assert.AreEqual("theme", changed.key);
                Assert.AreEqual("music/theme", changed.address);
                Assert.IsEmpty(changed.loadKey);
                Assert.IsFalse(changed.hasLoadMemory);

                void assignDuplicateAsset()
                {
                    entries.SetProjectAsset(index, assets[2]);
                }
            }
            finally { AssetDatabase.DeleteAsset(folder); }
        }

        [Test]
        public void OpeningTheImportedAssetEditsTheSelectedTreeNodeAndReopensTheSavedDocument()
        {
            string folder = AssetDatabase.GUIDToAssetPath(AssetDatabase.CreateFolder("Assets", "Metadata_" + Guid.NewGuid().ToString("N")));
            string path = folder + "/Match.resmeta";
            ResourceMetadataWindow window = null;
            try
            {
                ResourceCatalogFile.Write(path, ResourceCatalog.CreateScene("Match"));
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                window = open(path);
                var root = window.rootVisualElement;
                root.Q<TextField>("scene-address").value = "Scenes/Match";
                foreach (string name in new[] { "Lobby", "Replay" })
                {
                    string relatedPath = folder + "/" + name + ".resmeta";
                    ResourceCatalogFile.Write(relatedPath, ResourceCatalog.CreateScene("Scenes/" + name));
                    AssetDatabase.ImportAsset(relatedPath, ImportAssetOptions.ForceSynchronousImport);
                    root.Q<UnityEditor.Search.ObjectField>("related-scene-picker").value = AssetDatabase.LoadMainAssetAtPath(relatedPath);
                    submit(root.Q<Button>("add-to-list"));
                }
                submit(root.Q<Button>("add-group"));
                root.Q<TextField>("group-name").value = "Players";
                root.Q<IntegerField>("group-priority").value = 12;
                string resourcePath = folder + "/marker.txt";
                File.WriteAllText(resourcePath, "owned file");
                AssetDatabase.ImportAsset(resourcePath, ImportAssetOptions.ForceSynchronousImport);
                window.AddLocalFile(Path.GetFullPath(resourcePath));
                root.Q<TextField>("resource-key").value = "keeper";
                root.Q<TextField>("file-address").value = "players/keeper";
                root.Q<DropdownField>("priority-mode").index = 1;
                root.Q<TextField>("priority-function").value = "Distance";
                Assert.AreSame(AssetDatabase.LoadMainAssetAtPath(resourcePath), root.Q<ObjectField>("assigned-asset").value);
                Assert.AreEqual(DisplayStyle.None, root.Q<IntegerField>("asset-priority").style.display.value);
                window.WriteDocument(path);
                window.Close();
                window = open(path);
                var group = window.GetCatalog().groups.nodes.Single();
                var row = window.GetCatalog().resources.Single();
                Assert.AreEqual("Scenes/Match", window.GetCatalog().scene);
                CollectionAssert.AreEqual(new[] { "Scenes/Lobby","Scenes/Replay" }, window.GetCatalog().relatedScenes);
                Assert.AreEqual("Players", group.name);
                Assert.AreEqual(12, group.priority);
                Assert.AreEqual("keeper", row.key);
                Assert.AreEqual("players/keeper", row.address);
                Assert.AreEqual(ResourcePriorityMode.DYNAMIC, row.priorityMode);
                Assert.AreEqual("Distance", row.priorityFunction);
                Assert.Greater(row.loadMemory.cpuBytes, 0);
                CollectionAssert.AreEqual(new[] { row.resource }, group.members);
                var tree = window.rootVisualElement.Q<TreeView>();
                submit(window.rootVisualElement.Q<Button>("add-group"));
                window.rootVisualElement.Q<TextField>("group-name").value = "Bench";
                tree.ExpandAll();
                tree.selectedIndex = 2;
                window.rootVisualElement.Q<DropdownField>("asset-group").value = "Bench";
                Assert.AreEqual("Bench", window.GetCatalog().OwnerOf(row.resource).name);
                tree.selectedIndex = 1;
                submit(window.rootVisualElement.Q<Button>("remove-group"));
                Assert.AreEqual(1, window.GetCatalog().resources.Count);
                tree.selectedIndex = 1;
                submit(window.rootVisualElement.Q<Button>("remove-group"));
                Assert.IsEmpty(window.GetCatalog().groups.nodes);
                Assert.IsEmpty(window.GetCatalog().resources);
                Assert.IsTrue(File.Exists(resourcePath));
            }
            finally
            {
                if (window != null) { window.DiscardChanges(); window.Close(); }
                AssetDatabase.DeleteAsset(folder);
            }
        }

        private static ResourceMetadataWindow open(string path)
        {
            var asset = AssetDatabase.LoadAssetAtPath<TextAsset>(path);
            Assert.IsNotNull(asset);
            Assert.IsInstanceOf<ResourceMetadataImporter>(AssetImporter.GetAtPath(path));
            Assert.IsTrue(AssetDatabase.OpenAsset(asset));
            var window = Resources.FindObjectsOfTypeAll<ResourceMetadataWindow>().Single(matchesTitle);
            window.CreateGUI();
            return window;

            bool matchesTitle(ResourceMetadataWindow w)
            {
                return w.titleContent.text == Path.GetFileName(path);
            }
        }

        private static void submit(Button button)
        {
            Assert.IsNotNull(button);
            using var command = NavigationSubmitEvent.GetPooled();
            command.target = button;
            button.SendEvent(command);
        }
    }
}
