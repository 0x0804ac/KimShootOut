using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using ResourceMetadataTool.Editor;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace ResourceMetadataTool.Tests
{
    public class ResourceGroupBudgetTests
    {
        private static Resource row()
        {
            return new Resource {
                resource = new ResourceAssetReference { guid = Guid.NewGuid().ToString("N") },
                memorySizeBytes = 1499999L, memoryUnit = ResourceSize.MB,
                loadMemory = new ResourceMemoryCost(1499999L, 1000001L), hasLoadMemory = true
            };
        }

        [Test]
        public void SceneDescendantsAreContiguousAndASharedAssetIsListedOnce()
        {
            var catalog = ResourceCatalog.CreateEmpty();
            var first = row();
            var second = row();
            catalog.resources.AddRange(new[] { first, second });
            catalog.groups.Assign(first.resource, new[] { "Lobby/UI/Cards", "Lobby/UI-2", "Match" });
            catalog.groups.Assign(second.resource, new[] { "Lobby/UI/Icons" });
            var tree = ResourceCatalog.FromJson(JsonUtility.ToJson(catalog)).groups;
            CollectionAssert.AreEqual(new[] { "Lobby", "Lobby/UI", "Lobby/UI/Cards", "Lobby/UI/Icons", "Lobby/UI-2", "Match" }, tree.Paths());
            CollectionAssert.AreEqual(new[] { -1, 0, 1, 1, 0, -1 }, tree.nodes.Select(getParentIndex));
            CollectionAssert.AreEqual(new[] { 5, 4, 3, 4, 5, 6 }, tree.nodes.Select(getSubtreeEnd));
            CollectionAssert.AreEqual(new[] { first.resource, second.resource }, tree.Members("Lobby"));
            CollectionAssert.AreEqual(new[] { first.resource }, tree.Members("Match"));
            Assert.Throws<ArgumentException>(assignInvalidPath);
            Assert.AreEqual(3, tree.PathsFor(first.resource).Count());

            void assignInvalidPath()
            {
                tree.Assign(first.resource, new[] { "Lobby//Cards" });
            }
        }

        private static int getParentIndex(ResourceGroupNode node)
        {
            return node.parentIndex;
        }

        private static int getSubtreeEnd(ResourceGroupNode node)
        {
            return node.endExclusive;
        }

        [Test]
        public void FlatJsonHandlesDeepGroupsAndRejectsBrokenSubtreeBounds()
        {
            var catalog = ResourceCatalog.CreateEmpty();
            var asset = row();
            catalog.resources.Add(asset);
            string path = string.Join("/", Enumerable.Repeat("Group", 80));
            catalog.groups.Assign(asset.resource, new[] { path });
            var parsed = ResourceCatalog.FromJson(JsonUtility.ToJson(catalog));
            CollectionAssert.AreEqual(new[] { asset.resource }, parsed.groups.Members(path));
            catalog.groups.nodes[0].endExclusive = 81;
            Assert.Throws<InvalidDataException>(readInvalidCatalog);

            void readInvalidCatalog()
            {
                ResourceCatalog.FromJson(JsonUtility.ToJson(catalog));
            }
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(5)]
        [TestCase(99)]
        public void ReadingAndSavingAlwaysUsesVersionZeroAndPreservesCatalogData(int inputVersion)
        {
            var catalog = ResourceCatalog.CreateEmpty();
            var asset = row();
            asset.resource.localFileId = 7400000123L;
            asset.memoryUnit = ResourceSize.GB;
            asset.address = "cards/player";
            asset.loadKey = "cards/player[icon]";
            catalog.resources.Add(asset);
            catalog.groups.Assign(asset.resource, new[] { "Menu/Cards" });
            string json = JsonUtility.ToJson(catalog);
            const string MARKER = "\"version\":0";
            StringAssert.Contains(MARKER, json);

            var parsed = ResourceCatalog.FromJson(json.Replace(MARKER, "\"version\":" + inputVersion));
            var loaded = parsed.resources.Single();
            Assert.AreEqual(0, parsed.GetVersion());
            Assert.AreEqual(asset.resource, loaded.resource);
            Assert.AreEqual(asset.loadKey, loaded.loadKey);
            Assert.AreEqual(asset.address, loaded.address);
            Assert.AreEqual(asset.memoryUnit, loaded.memoryUnit);
            Assert.AreEqual(asset.memorySizeBytes, loaded.memorySizeBytes);
            Assert.IsTrue(loaded.hasLoadMemory);
            Assert.AreEqual(asset.loadMemory, loaded.loadMemory);
            CollectionAssert.AreEqual(new[] { asset.resource }, parsed.groups.Members("Menu"));
            string saved = JsonUtility.ToJson(parsed);
            StringAssert.Contains(MARKER, saved);
            StringAssert.DoesNotContain("\"memorySize\":", saved);
            StringAssert.DoesNotContain("\"sizeMode\":", saved);
        }

        [Test]
        public void UnknownDisplayUnitDefaultsToMegabytesAndKeepsMeasuredBytes()
        {
            var catalog = ResourceCatalog.CreateEmpty();
            var asset = row();
            asset.memoryUnit = "unsupported";
            catalog.resources.Add(asset);
            var parsed = ResourceCatalog.FromJson(JsonUtility.ToJson(catalog));
            var loaded = parsed.resources.Single();
            Assert.AreEqual(ResourceSize.MB, loaded.memoryUnit);
            Assert.AreEqual(asset.loadMemory, loaded.loadMemory);
            CollectionAssert.AreEqual(new[] { asset.resource }, parsed.groups.Members(ResourceGroupTree.SHARED));
        }

        [Test]
        public void CatalogStillValidatesItsContentsWithoutAVersionCheck()
        {
            var catalog = ResourceCatalog.CreateEmpty();
            var asset = row();
            asset.loadMemory.gpuBytes = -1;
            catalog.resources.Add(asset);
            Assert.Throws<InvalidDataException>(readInvalidCatalog);

            void readInvalidCatalog()
            {
                ResourceCatalog.FromJson(JsonUtility.ToJson(catalog));
            }
        }

        [TestCase("{\"version\":0}")]
        [TestCase("{\"resources\":null}")]
        [TestCase("{\"nested\":{\"resources\":[]}}")]
        public void MissingRootResourceArrayIsRejected(string json)
        {
            Assert.Throws<InvalidDataException>(readUnsupportedVersion);

            void readUnsupportedVersion()
            {
                ResourceCatalog.FromJson(json);
            }
        }

        [Test]
        public void EmptyResourceArrayIsAValidCatalog()
        {
            string json = "{\"ignored\":{\"resources\":[]},\"resources\":[],\"groups\":{\"nodes\":[]}}";
            Assert.IsEmpty(ResourceCatalog.FromJson(json).resources);
        }

        [Test]
        public void MemoryFieldOffersOnlyDecimalMegabytesAndGigabytes()
        {
            var field = new ResourceMemoryFields();
            var asset = row();
            field.Show(asset);
            CollectionAssert.AreEqual(new[] { "MB", "GB" }, field.Q<DropdownField>().choices);
            Assert.AreEqual("1.5", ResourceSize.FormatDisplay(asset.loadMemory.cpuBytes, "MB"));
            Assert.AreEqual("1.24", ResourceSize.FormatDisplay(1236000000, "GB"));
            Assert.AreEqual((1.5m, 1m), asset.loadMemory.GetMegabytes());
            Assert.AreEqual((0m, 0m), asset.loadMemory.GetGigabytes());
            Assert.AreEqual(1499999L, asset.loadMemory.cpuBytes);
        }

        [Test]
        public void ChosenDestinationIsUsedOnlyForNewLocalFiles()
        {
            string name = "ImportLocation" + Guid.NewGuid().ToString("N");
            string directory = "Assets/" + name;
            string external = Path.Combine(Path.GetTempPath(), name + ".txt");
            var rows = new List<Resource>();
            try
            {
                AssetDatabase.CreateFolder("Assets", name);
                File.WriteAllText(external, name);
                Assert.Throws<OperationCanceledException>(importWithoutFolder);
                string expected = directory + "/" + Path.GetFileName(external);
                Assert.IsFalse(File.Exists(expected));
                var id = ResourceAssetImporter.FindOrImport(external, rows, chooseFolder);
                Assert.AreEqual(expected, AssetDatabase.GUIDToAssetPath(id.guid));
                var same = ResourceAssetImporter.FindOrImport(external, rows, rejectFolderPrompt);
                Assert.AreEqual(id, same);

                void importWithoutFolder()
                {
                    ResourceAssetImporter.FindOrImport(external, rows, cancelFolderSelection);
                }

                string chooseFolder()
                {
                    return directory;
                }
            }
            finally
            {
                AssetDatabase.DeleteAsset(directory);
                File.Delete(external);
            }
        }

        private static string cancelFolderSelection()
        {
            return null;
        }

        private static string rejectFolderPrompt()
        {
            throw new AssertionException("Unexpected folder prompt");
        }

        [Test]
        public void GraphicsBudgetsHandleTexturesLargerThanUInt32()
        {
            const int EDGE = 16384;
            const long BASE_LEVEL = (long)EDGE * EDGE * 16;
            long bytes = LoadedResourceMemory.ImageBytes(EDGE, EDGE, 1,
                UnityEngine.Experimental.Rendering.GraphicsFormat.R32G32B32A32_SFloat, 2);
            Assert.AreEqual(BASE_LEVEL + BASE_LEVEL / 4, bytes);
        }

        [Test]
        public void LoadedTextureIncludesItsMipChainInTheGraphicsBudget()
        {
            var texture = new Texture2D(32, 32, TextureFormat.RGBA32, true);
            try
            {
                texture.Apply();
                var sample = LoadedResourceMemory.Measure(texture);
                Assert.Greater(sample.cost.cpuBytes, 0);
                Assert.AreEqual(5460, sample.cost.gpuBytes);
            }
            finally { Object.DestroyImmediate(texture); }
        }
    }
}
