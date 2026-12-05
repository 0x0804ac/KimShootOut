using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using ResourceMetadataTool.Editor;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
#if RESOURCE_METADATA_ADDRESSABLES
using UnityEditor.AddressableAssets.Settings;
#endif

namespace ResourceMetadataTool.Tests
{
    public class ResourceSizeTests
    {
        [TestCase(1255000L, "MB", "1.26")]
        [TestCase(1000000000L, "GB", "1")]
        [TestCase(1236000000L, "GB", "1.24")]
        public void OnlyTheDisplayValueIsRounded(long bytes, string unit, string expected)
        {
            Assert.AreEqual(expected, ResourceSize.FormatDisplay(bytes, unit));
        }

        [TestCase("KiB")]
        [TestCase("KB")]
        public void UnsupportedUnitsCannotBeUsedForConversion(string unit)
        {
            Assert.Throws<ArgumentOutOfRangeException>(readInvalidUnit);

            void readInvalidUnit()
            {
                ResourceSize.DisplayValue(123456L, unit);
            }
        }
    }

    public class ResourcePlayMemoryTests
    {
        [UnityTest]
        public IEnumerator PlayModeMeasuresResourcesAndSceneReferencesAndKeepsTheSamplesOnSave()
        {
            yield return new EnterPlayMode();
            if (Application.isPlaying)
            {
                string name = "MemorySample_" + Guid.NewGuid().ToString("N");
                string folder = AssetDatabase.GUIDToAssetPath(AssetDatabase.CreateFolder("Assets", name));
                var window = ScriptableObject.CreateInstance<ResourceMetadataWindow>();
                var sceneObject = new GameObject(name);
                try
                {
                    AssetDatabase.CreateFolder(folder, "Resources");
                    string path = folder + "/Resources/" + name + ".txt";
                    string diskPath = Path.Combine(ResourceFiles.GetProjectRoot(), path);
                    File.WriteAllText(diskPath, name);
                    AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                    window.CreateGUI();
                    window.AddLocalFile(diskPath);
                    string meshPath = folder + "/shape.asset";
                    var mesh = new Mesh();
                    AssetDatabase.CreateAsset(mesh, meshPath);
                    sceneObject.AddComponent<MeshFilter>().sharedMesh = mesh;
                    window.AddLocalFile(Path.Combine(ResourceFiles.GetProjectRoot(), meshPath));
                    var items = window.GetCatalog().resources;
                    double deadline = EditorApplication.timeSinceStartup + 15;
                    while (!items[1].measuredInPlayMode && EditorApplication.timeSinceStartup < deadline)
                        yield return null;
                    var row = items[0];
                    Assert.IsTrue(row.measuredInPlayMode);
                    Assert.AreEqual(Profiler.GetRuntimeMemorySizeLong(Resources.Load<TextAsset>(name)), row.memorySizeBytes);
                    Assert.IsTrue(items[1].measuredInPlayMode);
                    Assert.AreEqual(Profiler.GetRuntimeMemorySizeLong(mesh), items[1].memorySizeBytes);
                    var catalog = ResourceCatalog.CreateEmpty();
                    catalog.resources.Add(row);
                    string json = Path.Combine(ResourceFiles.GetProjectRoot(), folder, "sample.json");
                    ResourceCatalogFile.Save(catalog, json, false, new List<string>());
                    Assert.IsTrue(ResourceCatalog.FromJson(File.ReadAllText(json)).resources[0].measuredInPlayMode);
                }
                finally
                {
                    window.DiscardChanges();
                    UnityEngine.Object.DestroyImmediate(window);
                    UnityEngine.Object.DestroyImmediate(sceneObject);
                    AssetDatabase.DeleteAsset(folder);
                }
            }
            yield return new ExitPlayMode();
        }
    }

    public class ResourceEditorIntegrationTests
    {
        private string folder;

        [SetUp]
        public void CreateTemporaryFolder()
        {
            string name = "ResourceMetadataTest_" + Guid.NewGuid().ToString("N");
            string guid = AssetDatabase.CreateFolder("Assets", name);
            folder = AssetDatabase.GUIDToAssetPath(guid);
            Assert.AreEqual("Assets/" + name, folder);
        }

        [TearDown]
        public void RemoveTemporaryFolder()
        {
            if (!string.IsNullOrEmpty(folder) && folder.StartsWith("Assets/ResourceMetadataTest_", StringComparison.Ordinal))
                AssetDatabase.DeleteAsset(folder);
        }

        private static Resource row(UnityEngine.Object asset, string address = "", string label = "")
        {
            return new Resource
            {
                resource = ResourceFiles.ReferenceFor(asset),
                memoryUnit = "MB", address = address, label = label
            };
        }

        [Test]
        public void JpegUsesLoadedTextureMemoryInEverySave()
        {
            string path = folder + "/card.jpg";
            string diskPath = Path.Combine(ResourceFiles.GetProjectRoot(), path);
            var texture = new Texture2D(8, 8, TextureFormat.RGB24, false);
            byte[] jpg;
            try
            {
                texture.SetPixel(0, 0, Color.red);
                texture.Apply();
                jpg = texture.EncodeToJPG();
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(texture);
            }
            File.WriteAllBytes(diskPath, jpg);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var catalog = ResourceCatalog.CreateEmpty();
            var loaded = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            catalog.resources.Add(row(loaded));
            var notes = new List<string>();
            EditorResourceMemory.RefreshResources(catalog, notes);
            Assert.AreEqual(Profiler.GetRuntimeMemorySizeLong(loaded), catalog.resources[0].memorySizeBytes);

            // 임포트한 텍스처는 그대로 두고 디스크 파일만 늘립니다.
            using (var stream = new FileStream(diskPath, FileMode.Append))
                stream.WriteByte(0);
            string json = Path.Combine(ResourceFiles.GetProjectRoot(), folder, "catalog.json");
            ResourceCatalogFile.Save(catalog, json, false, notes);
            Resource saved = ResourceCatalog.FromJson(File.ReadAllText(json)).resources[0];
            Assert.IsEmpty(notes);
            Assert.IsTrue(saved.hasLoadMemory);
            Assert.AreEqual(Profiler.GetRuntimeMemorySizeLong(loaded), saved.memorySizeBytes);
            StringAssert.IsMatch(@"""version""\s*:\s*0\b", File.ReadAllText(json));
            Assert.AreEqual("MB", saved.memoryUnit);
        }

        [Test]
        public void SavingRefreshesTheProjectPathAndKeepsTheOriginalFileName()
        {
            string path = folder + "/card.txt";
            File.WriteAllText(Path.Combine(ResourceFiles.GetProjectRoot(), path), "card");
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            Resource row = ResourceEditorIntegrationTests.row(AssetDatabase.LoadAssetAtPath<TextAsset>(path));
            row.original_address = "/source/original-card.txt";
            var catalog = ResourceCatalog.CreateEmpty();
            catalog.resources.Add(row);
            string json = Path.Combine(ResourceFiles.GetProjectRoot(), folder, "catalog.json");
            var notes = new List<string>();
            ResourceCatalogFile.Save(catalog, json, false, notes);
            Assert.AreEqual(path, catalog.resources[0].assetPath);

            string moved = folder + "/nested/renamed.txt";
            ResourceAssetMover.MoveAsset(row.resource.guid, folder + "/nested", "renamed");
            ResourceCatalogFile.Save(catalog, json, false, notes);
            var saved = ResourceCatalog.FromJson(File.ReadAllText(json)).resources[0];
            Assert.AreEqual(moved, saved.assetPath);
            Assert.AreEqual("renamed", saved.assetName);
            Assert.AreEqual(typeof(TextAsset).FullName, saved.assetType);
            Assert.AreEqual(".txt", saved.fileExtension);
            Assert.AreEqual("original-card.txt", saved.originalFileName);
            Assert.AreEqual(Profiler.GetRuntimeMemorySizeLong(AssetDatabase.LoadMainAssetAtPath(moved)), saved.memorySizeBytes);
            Assert.AreEqual(row.resource.guid, AssetDatabase.AssetPathToGUID(moved));
            Assert.IsFalse(File.Exists(Path.Combine(ResourceFiles.GetProjectRoot(), path)));
            Assert.IsTrue(File.Exists(Path.Combine(ResourceFiles.GetProjectRoot(), moved + ".meta")));

            Assert.IsTrue(AssetDatabase.DeleteAsset(moved));
            ResourceCatalogFile.Save(catalog, json, false, notes);
            saved = ResourceCatalog.FromJson(File.ReadAllText(json)).resources[0];
            Assert.IsEmpty(saved.assetPath);
            Assert.IsEmpty(saved.assetName);
            Assert.IsEmpty(saved.assetType);
            Assert.IsEmpty(saved.fileExtension);
            Assert.AreEqual("original-card.txt", saved.originalFileName);
            Assert.IsFalse(saved.hasLoadMemory);
            Assert.AreEqual(1, notes.Count);
        }

        [Test]
        public void NativeAssetKeepsItsFileExtensionAndStoresTheEditedObjectName()
        {
            string path = folder + "/mesh.asset";
            var mesh = new Mesh();
            AssetDatabase.CreateAsset(mesh, path);
            mesh.name = "Custom";
            EditorUtility.SetDirty(mesh);
            AssetDatabase.SaveAssetIfDirty(mesh);
            Resource row = ResourceEditorIntegrationTests.row(mesh);
            ResourceFiles.RefreshMetadata(ref row);
            Assert.AreEqual("Custom", row.assetName);
            ResourceAssetMover.RenameAsset(row.resource.guid, "mesh");
            Assert.AreEqual("mesh", AssetDatabase.LoadMainAssetAtPath(path).name);
            ResourceAssetMover.RenameAsset(row.resource.guid, "mesh.v2");
            ResourceFiles.RefreshMetadata(ref row);
            Assert.AreEqual(folder + "/mesh.v2.asset", row.assetPath);
            Assert.AreEqual("mesh.v2", row.assetName);
            Assert.AreEqual(".asset", row.fileExtension);
        }

        [Test]
        public void RenamingAnExtensionlessFileCannotIntroduceAnExtension()
        {
            string path = folder + "/README";
            File.WriteAllText(Path.Combine(ResourceFiles.GetProjectRoot(), path), "readme");
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            string guid = AssetDatabase.AssetPathToGUID(path, AssetPathToGUIDOptions.OnlyExistingAssets);
            Assert.IsNotEmpty(guid);
            Assert.Throws<IOException>(renameWithExtension);
            Assert.AreEqual(path, ResourceFiles.ExistingPath(guid));

            void renameWithExtension()
            {
                ResourceAssetMover.RenameAsset(guid, "readme.txt");
            }
        }

        [Test]
        public void SavingAMissingAssetClearsItsPreviousMeasurement()
        {
            var catalog = ResourceCatalog.CreateEmpty();
            var missing = new Resource
            {
                resource = new ResourceAssetReference { guid = Guid.NewGuid().ToString("N") },
                memoryUnit = ResourceSize.GB, memorySizeBytes = 4321,
                loadMemory = new ResourceMemoryCost(5678, 1234), hasLoadMemory = true,
                measuredInPlayMode = true, measuredAssetHash = "previous"
            };
            catalog.resources.Add(missing);
            var notes = new List<string>();
            string json = Path.Combine(ResourceFiles.GetProjectRoot(), folder, "catalog.json");
            ResourceCatalogFile.Save(catalog, json, false, notes);
            var saved = ResourceCatalogFile.Read(json).resources[0];
            Assert.AreEqual(1, notes.Count);
            Assert.IsFalse(saved.hasLoadMemory);
            Assert.AreEqual(default(ResourceMemoryCost), saved.loadMemory);
            Assert.AreEqual(0L, saved.memorySizeBytes);
            Assert.IsFalse(saved.measuredInPlayMode);
            Assert.AreEqual(ResourceSize.GB, saved.memoryUnit);
        }

        [Test]
        public void LocalFileReusesExistingAssetAndEditsMoveItsFileOnce()
        {
            Assume.That(SystemInfo.graphicsDeviceType, Is.Not.EqualTo(UnityEngine.Rendering.GraphicsDeviceType.Null),
                "에디터 창의 입력 이벤트는 그래픽 장치가 있는 Unity에서 실행합니다.");
            string source = Path.Combine(ResourceFiles.GetProjectRoot(), "Temp", Guid.NewGuid() + ".txt");
            string path = folder + "/existing.txt";
            File.WriteAllText(source, Guid.NewGuid().ToString());
            File.Copy(source, Path.Combine(ResourceFiles.GetProjectRoot(), path));
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            string guid = AssetDatabase.AssetPathToGUID(path);
            var window = ScriptableObject.CreateInstance<ResourceMetadataWindow>();
            try
            {
                window.Show();
                window.CreateGUI();
                window.AddLocalFile(source);
                var root = window.rootVisualElement;
                var picker = root.Q<ObjectField>();
                Assert.AreSame(AssetDatabase.LoadMainAssetAtPath(path), picker.value);
                Assert.IsTrue(root.Q<TextField>("file-extension").isReadOnly);
                root.Q<TextField>("asset-folder").value = folder + "/moved";
                root.Q<TextField>("asset-name").value = "new.name";
                string moved = folder + "/moved/new.name.txt";
                Assert.AreEqual(moved, ResourceFiles.ExistingPath(guid));
                Assert.AreEqual("new.name", picker.value.name);
                window.AddLocalFile(source);
                Assert.AreEqual(1, window.GetCatalog().resources.Count);
                Assert.IsTrue(File.Exists(source));

                File.WriteAllText(source, "changed " + Guid.NewGuid());
                Assert.AreEqual(guid, ResourceAssetImporter.FindOrImport(source, new List<Resource>()).guid);
                string occupied = folder + "/occupied.txt";
                File.WriteAllText(Path.Combine(ResourceFiles.GetProjectRoot(), occupied), "keep");
                AssetDatabase.ImportAsset(occupied, ImportAssetOptions.ForceSynchronousImport);
                Assert.Throws<IOException>(moveToOccupiedPath);
                Assert.Throws<IOException>(moveOutsideFolder);
                Assert.AreEqual(moved, ResourceFiles.ExistingPath(guid));
                Assert.AreEqual("keep", File.ReadAllText(Path.Combine(ResourceFiles.GetProjectRoot(), occupied)));

                void moveToOccupiedPath()
                {
                    ResourceAssetMover.MoveAsset(guid, folder, "occupied");
                }

                void moveOutsideFolder()
                {
                    ResourceAssetMover.MoveAsset(guid, folder + "/../escape", "x");
                }
            }
            finally
            {
                window.DiscardChanges();
                window.Close();
                File.Delete(source);
            }
        }

        [Test]
        public void ChangingTheSelectedRowBindsEditsToItsOwnAsset()
        {
            Assume.That(SystemInfo.graphicsDeviceType, Is.Not.EqualTo(UnityEngine.Rendering.GraphicsDeviceType.Null));
            string first = folder + "/first.txt";
            string second = folder + "/second.txt";
            foreach (string path in new[] { first, second })
            {
                File.WriteAllText(Path.Combine(ResourceFiles.GetProjectRoot(), path), path);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            }
            var window = ScriptableObject.CreateInstance<ResourceMetadataWindow>();
            try
            {
                window.Show();
                window.CreateGUI();
                window.AddLocalFile(Path.Combine(ResourceFiles.GetProjectRoot(), first));
                window.AddLocalFile(Path.Combine(ResourceFiles.GetProjectRoot(), second));
                var root = window.rootVisualElement;
                var tree = root.Q<TreeView>();
                var name = root.Q<TextField>("asset-name");
                var priority = root.Q<IntegerField>();
                priority.value = 9;
                tree.selectedIndex = 2;
                Assert.AreEqual("first", name.value);
                Assert.AreEqual(0, priority.value);
                name.value = "first-edited";
                tree.selectedIndex = 3;
                Assert.AreEqual("second", name.value);
                Assert.AreEqual(9, priority.value);
                Assert.AreEqual(window.GetCatalog().resources[1].resource.guid, AssetDatabase.AssetPathToGUID(second));
                Assert.AreEqual(window.GetCatalog().resources[0].resource.guid, AssetDatabase.AssetPathToGUID(folder + "/first-edited.txt"));
                Assert.AreSame(AssetDatabase.LoadMainAssetAtPath(second), root.Q<ObjectField>().value);

                tree.selectedIndex = 1;
                root.Q<TextField>("group-name").value = "Players";
                root.Q<IntegerField>("group-priority").value = 23;
                Assert.AreEqual("Players", window.GetCatalog().groups.nodes.Single().name);
                Assert.AreEqual(23, window.GetCatalog().groups.nodes.Single().priority);
                tree.selectedIndex = 0;
                root.Q<TextField>("scene-address").value = "Scenes/Match";
                Assert.AreEqual("Scenes/Match", window.GetCatalog().scene);
                tree.selectedIndex = 3;
                Assert.AreEqual(9, root.Q<IntegerField>("asset-priority").value);
            }
            finally
            {
                window.DiscardChanges();
                window.Close();
            }
        }

        [Test]
        public void ExternalFileWithNoMatchIsImportedAndItsGuidSurvivesMoving()
        {
            string source = Path.Combine(ResourceFiles.GetProjectRoot(), "Temp", Guid.NewGuid() + ".txt");
            File.WriteAllText(source, Guid.NewGuid().ToString());
            var rows = new List<Resource>();
            const string IMPORT_FOLDER = "Assets/ResourceMetadataImports";
            bool hadImportFolder = AssetDatabase.IsValidFolder(IMPORT_FOLDER);
            string importedGuid = null;
            try
            {
                importedGuid = ResourceAssetImporter.FindOrImport(source, rows).guid;
                string path = ResourceFiles.ExistingPath(importedGuid);
                Assert.AreEqual(IMPORT_FOLDER + "/" + Path.GetFileName(source), path);
                Assert.AreSame(AssetDatabase.LoadMainAssetAtPath(path), AssetDatabase.LoadAssetAtPath<TextAsset>(path));
                ResourceAssetMover.MoveAsset(importedGuid, folder, "imported");
                Assert.AreEqual(importedGuid, ResourceAssetImporter.FindOrImport(source, rows).guid);
                File.Copy(Path.Combine(ResourceFiles.GetProjectRoot(), folder, "imported.txt.meta"), source + ".meta");
                File.WriteAllText(source, "updated source");
                Assert.AreEqual(importedGuid, ResourceAssetImporter.FindOrImport(source, rows).guid);
            }
            finally
            {
                string path = ResourceFiles.ExistingPath(importedGuid);
                if (path != null) AssetDatabase.DeleteAsset(path);
                if (!hadImportFolder && AssetDatabase.IsValidFolder(IMPORT_FOLDER) &&
                    Directory.GetFileSystemEntries(Path.Combine(ResourceFiles.GetProjectRoot(), IMPORT_FOLDER)).Length == 0)
                    AssetDatabase.DeleteAsset(IMPORT_FOLDER);
                File.Delete(source);
                File.Delete(source + ".meta");
            }
        }

#if RESOURCE_METADATA_ADDRESSABLES
        private AddressableAssetSettings createSettings()
        {
            string settingsFolder = folder + "/Settings";
            AssetDatabase.CreateFolder(folder, "Settings");
            return AddressableAssetSettings.Create(settingsFolder, "MetadataTestSettings", true, true);
        }

        private Resource addTextFile(string name, string address, string label)
        {
            string path = folder + "/" + name + ".txt";
            File.WriteAllText(Path.Combine(ResourceFiles.GetProjectRoot(), path), name);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            return row(AssetDatabase.LoadAssetAtPath<TextAsset>(path), address, label);
        }

        [Test]
        public void SavingAgainUpdatesTheEntryAndKeepsItsGroupAndOtherLabels()
        {
            var settings = createSettings();
            var group = settings.CreateGroup("Preserve", false, false, false, null);
            Resource row = addTextFile("card", "cards/keeper", "match");
            var entry = settings.CreateOrMoveEntry(row.resource.guid, group);
            entry.SetAddress("old/address", true);
            entry.SetLabel("external", true, true, true);
            var catalog = ResourceCatalog.CreateEmpty();
            catalog.resources.Add(row);
            string json = Path.Combine(ResourceFiles.GetProjectRoot(), folder, "catalog.json");
            var notes = new List<string>();
            for (int i = 0; i < 2; i++)
            {
                AddressableCatalogWriter.ApplyAndWrite(catalog, settings, writeCatalog, notes);
                catalog = ResourceCatalog.FromJson(File.ReadAllText(json));
                Assert.AreEqual("cards/keeper", catalog.resources[0].loadKey);
                Assert.AreEqual("cards/keeper", entry.address);
                Assert.IsTrue(entry.labels.Contains("match"));
            }
            row = catalog.resources[0];
            row.address = "cards/goalkeeper";
            row.label = "team";
            catalog.resources[0] = row;
            AddressableCatalogWriter.ApplyAndWrite(catalog, settings, writeCatalog, notes);
            Assert.AreSame(group, settings.FindAssetEntry(row.resource.guid).parentGroup);
            Assert.AreEqual(row.address, entry.address);
            Assert.IsTrue(entry.labels.Contains("team"));
            Assert.IsFalse(entry.labels.Contains("match"));
            Assert.IsTrue(entry.labels.Contains("external"));

            row.address = row.label = "";
            catalog.resources[0] = row;
            AddressableCatalogWriter.ApplyAndWrite(catalog, settings, writeCatalog, notes);
            Assert.AreEqual("old/address", entry.address);
            Assert.IsFalse(entry.labels.Contains("team"));
            Assert.IsTrue(entry.labels.Contains("external"));
            Assert.IsEmpty(notes);

            void writeCatalog()
            {
                ResourceCatalogFile.Write(json, catalog);
            }
        }

        [Test]
        public void SubAssetUsesParentEntryAndItsOwnLoadKey()
        {
            var settings = createSettings();
            string path = folder + "/keeper.asset";
            var main = new Mesh { name = "Keeper" };
            var clip = new AnimationClip { name = "Dive" };
            AssetDatabase.CreateAsset(main, path);
            AssetDatabase.AddObjectToAsset(clip, path);
            AssetDatabase.SetMainObject(main, path);
            AssetDatabase.SaveAssetIfDirty(main);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var catalog = ResourceCatalog.CreateEmpty();
            catalog.resources.Add(row(AssetDatabase.LoadMainAssetAtPath(path), "players/keeper", "player"));
            catalog.resources.Add(row(AssetDatabase.LoadAssetAtPath<AnimationClip>(path), "players/keeper", "animation"));
            Assert.AreNotEqual(0, catalog.resources[1].resource.localFileId);
            var notes = new List<string>();
            string json = Path.Combine(ResourceFiles.GetProjectRoot(), folder, "catalog.json");
            EditorResourceMemory.RefreshResources(catalog, notes);
            int applied = AddressableCatalogWriter.ApplyAndWrite(catalog, settings, writeCatalog, notes);
            var entry = settings.FindAssetEntry(catalog.resources[0].resource.guid);
            Assert.AreEqual(1, applied);
            Assert.AreSame(settings.DefaultGroup, entry.parentGroup);
            Assert.IsTrue(entry.labels.Contains("player"));
            Assert.IsTrue(entry.labels.Contains("animation"));
            Assert.AreEqual("players/keeper[Dive]", catalog.resources[1].loadKey);
            List<Resource> saved = ResourceCatalog.FromJson(File.ReadAllText(json)).resources;
            Assert.AreEqual(path, saved[0].assetPath);
            Assert.AreEqual(path, saved[1].assetPath);
            Assert.AreEqual(typeof(Mesh).FullName, saved[0].assetType);
            Assert.AreEqual(typeof(AnimationClip).FullName, saved[1].assetType);
            Assert.AreEqual("Dive", saved[1].assetName);
            Assert.IsEmpty(notes);

            void writeCatalog()
            {
                ResourceCatalogFile.Write(json, catalog);
            }
        }

        [Test]
        public void JsonWriteFailureRestoresOldEntryAndRemovesNewEntry()
        {
            var settings = createSettings();
            var catalog = ResourceCatalog.CreateEmpty();
            Resource first = addTextFile("old", "cards/updated", "test-rollback");
            Resource second = addTextFile("new", "cards/new", "test-rollback");
            first.group = second.group = settings.CreateGroup("Target", false, false, false, null).Name;
            var existing = settings.CreateOrMoveEntry(first.resource.guid, settings.DefaultGroup);
            existing.SetAddress("previous", true);
            catalog.resources.Add(first);
            catalog.resources.Add(second);
            Assert.Throws<IOException>(applyWithFailedWrite);
            Assert.AreEqual("previous", existing.address);
            Assert.AreSame(settings.DefaultGroup, existing.parentGroup);
            Assert.IsFalse(existing.labels.Contains("test-rollback"));
            Assert.IsNull(settings.FindAssetEntry(second.resource.guid));
            Assert.IsFalse(settings.GetLabels().Contains("test-rollback"));

            void applyWithFailedWrite()
            {
                AddressableCatalogWriter.ApplyAndWrite(catalog, settings, failWrite, new List<string>());
            }
        }

        private static void failWrite()
        {
            throw new IOException("test write failure");
        }

        [Test]
        public void GroupAloneRegistersOrMovesEntriesAndPersistsInJson()
        {
            var settings = createSettings();
            var target = settings.CreateGroup("Players", false, false, false, null);
            Resource first = addTextFile("old", "", "");
            Resource second = addTextFile("new", "", "");
            var entry = settings.CreateOrMoveEntry(first.resource.guid, settings.DefaultGroup);
            entry.SetAddress("keep/address");
            entry.SetLabel("external", true, true, true);
            first.group = second.group = target.Name;
            var catalog = ResourceCatalog.CreateEmpty();
            catalog.resources.Add(first);
            catalog.resources.Add(second);
            string json = Path.Combine(ResourceFiles.GetProjectRoot(), folder, "groups.json");
            var notes = new List<string>();
            Assert.AreEqual(2, AddressableCatalogWriter.ApplyAndWrite(catalog, settings,
                writeCatalog, notes));
            Assert.AreSame(target, entry.parentGroup);
            Assert.AreSame(target, settings.FindAssetEntry(second.resource.guid).parentGroup);
            Assert.AreEqual("keep/address", entry.address);
            Assert.IsTrue(entry.labels.Contains("external"));
            Assert.AreEqual(target.Name, ResourceCatalog.FromJson(File.ReadAllText(json)).resources[1].group);
            Assert.IsEmpty(notes);

            void writeCatalog()
            {
                ResourceCatalogFile.Write(json, catalog);
            }
        }
#endif
    }
}
