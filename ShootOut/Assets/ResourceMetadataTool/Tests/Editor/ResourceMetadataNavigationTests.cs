using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using ResourceMetadataTool.Editor;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace ResourceMetadataTool.Tests
{
    public sealed class ResourceMetadataNavigationTests
    {
        private string folder;
        private Resource row;
        private readonly List<ResourceMetadataWindow> windows = new();

        [SetUp]
        public void SetUp()
        {
            folder = AssetDatabase.GUIDToAssetPath(AssetDatabase.CreateFolder("Assets", "MetadataNav" + Guid.NewGuid().ToString("N")));
            string path = folder + "/Keeper.txt";
            File.WriteAllText(path, "fixture");
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            row = new Resource { resource = ResourceFiles.ReferenceFor(AssetDatabase.LoadMainAssetAtPath(path)), key = "keeper", loadKey = "keeper" };
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var window in windows)
                if (window != null) { window.DiscardChanges(); window.Close(); }
            windows.Clear();
            AssetDatabase.DeleteAsset(folder);
        }

        [UnityTest]
        public IEnumerator FileGroupsAndInspectorShareAHorizontalDraggableSplit()
        {
            var window = openScene();
            var root = window.rootVisualElement;
            var split = root.Q<TwoPaneSplitView>();
            yield return waitFor(isSplitReady);
            var toolbar = root.Q<ResourceMetadataToolbar>();
            var left = split.fixedPane;
            var right = split.flexedPane;
            Assert.AreEqual(TwoPaneSplitViewOrientation.Horizontal, split.orientation);
            Assert.AreEqual(2, split.contentContainer.childCount);
            Assert.AreEqual("metadata-sidebar", left.name);
            Assert.AreEqual("metadata-inspector", right.name);
            Assert.AreEqual(toolbar.worldBound.width, split.worldBound.width, 2);
            Assert.LessOrEqual(toolbar.worldBound.yMax, split.worldBound.yMin + 1);
            Assert.AreEqual(left.worldBound.xMax, right.worldBound.xMin, 2);
            Assert.AreEqual("Match.resmeta", left.Q<Label>("metadata-file").text);
            Assert.AreEqual(folder, left.Q<Label>("metadata-folder").text);
            var tree = left.Q<TreeView>();
            yield return waitFor(hasAudioLabel);
            CollectionAssert.IsSubsetOf(new[] { "Scenes/Match", "Players", "Audio", "Stadium" },
                tree.Query<Label>("tree-caption").ToList().Select(getLabelText).ToArray());
            Assert.IsNotNull(right.Q<TextField>("scene-address"));

            var handle = split.Q(className: "unity-two-pane-split-view__dragline-anchor");
            Assert.IsNotNull(handle);
            float initial = left.worldBound.width;
            var start = handle.worldBound.center;
            var end = start + new Vector2(42, 0);
            pointer(handle, EventType.MouseDown, start);
            pointer(handle, EventType.MouseDrag, end);
            pointer(handle, EventType.MouseUp, end);
            yield return waitFor(hasResized);
            Assert.AreEqual(left.worldBound.xMax, right.worldBound.xMin, 2);

            float resizedWidth = left.worldBound.width;
            openFromToolbar(window, AssetDatabase.GetAssetPath(createMetadata("Lobby", "Scenes/Lobby")));
            var nextSplit = root.Q<TwoPaneSplitView>();
            yield return waitFor(isNextSplitReady);
            Assert.AreEqual(resizedWidth, nextSplit.fixedPane.worldBound.width, 2);

            bool isSplitReady()
            {
                return split?.fixedPane?.worldBound.height > 200;
            }

            bool hasAudioLabel()
            {
                return tree.Query<Label>("tree-caption").ToList().Any(isAudioLabel);
            }

            bool hasResized()
            {
                return left.worldBound.width > initial + 25;
            }

            bool isNextSplitReady()
            {
                return nextSplit.fixedPane?.worldBound.height > 200;
            }
        }

        private static bool isAudioLabel(Label label)
        {
            return label.text == "Audio";
        }

        private static string getLabelText(Label label)
        {
            return label.text;
        }

        [UnityTest]
        public IEnumerator BackRestoresSelectionsAndLeavesTextBackspaceToTheField()
        {
            var window = openScene();
            var root = window.rootVisualElement;
            var tree = root.Q<TreeView>();
            Assert.IsNull(root.Q<Button>("metadata-back"));
            yield return waitFor(isTreeReady);
            tree.Focus();
            var treeFocus = root.panel.focusController.focusedElement;
            tree.selectedIndex = 1;
            Assert.AreSame(treeFocus, root.panel.focusController.focusedElement);
            Assert.AreEqual("Players", root.Q<TextField>("group-name").value);
            tree.selectedIndex = 2;
            var key = root.Q<TextField>("resource-key");
            Assert.AreEqual("keeper", key.value);
            key.Focus();
            yield return waitFor(isPlayersSelected);
            Assert.IsNotNull(tree.Query<Label>("tree-caption").ToList().Find(isAudioLabel));
            var input = root.panel.focusController.focusedElement as VisualElement;
            Assert.IsTrue(input == key || key.Contains(input));
            key.SelectRange(key.value.Length, key.value.Length);
            sendKey(input, KeyCode.Backspace);
            Assert.IsNotNull(root.Q<TextField>("resource-key"));
            sendKey(input, KeyCode.LeftArrow, EventModifiers.Alt);
            Assert.AreEqual("Players", root.Q<TextField>("group-name").value);
            root.Q<TextField>("group-name").value = "Squad";
            tree.selectedIndex = 3;
            Assert.AreEqual("Audio", root.Q<TextField>("group-name").value);
            sendKey(tree, KeyCode.LeftArrow, EventModifiers.Alt);
            Assert.AreEqual("Squad", root.Q<TextField>("group-name").value);
            sendKey(tree, KeyCode.Backspace);
            Assert.IsNotNull(root.Q<TextField>("scene-address"));

            bool isTreeReady()
            {
                return tree.worldBound.height > 150;
            }

            bool isPlayersSelected()
            {
                return activeGroup(tree) == "Players";
            }
        }

        [UnityTest]
        public IEnumerator LegacyFileKeepsItsTreeAndCanReturnFromAnEditableGroup()
        {
            var legacy = ResourceCatalog.CreateEmpty();
            legacy.resources.Add(row);
            legacy.groups.Assign(row.resource, new[] { "Match/Audio", "Match/Players", "Replay/Hud" });
            string path = folder + "/Legacy.json";
            ResourceCatalogFile.Write(path, legacy);
            ResourceMetadataWindow.OpenAsset(path);
            var source = track("Legacy.json");
            var split = source.rootVisualElement.Q<TwoPaneSplitView>();
            yield return waitFor(isSplitReady);
            Assert.AreEqual("Legacy.json", split.fixedPane.Q<Label>("metadata-file").text);
            var tree = split.fixedPane.Q<TreeView>();
            tree.selectedIndex = 1;
            var open = split.flexedPane.Q<Button>("edit-legacy-selection");
            Assert.AreEqual(ResourceEditorText.Get("Edit group"), open.text);
            submit(open);
            var draft = track(ResourceEditorText.Format("{0} (new metadata)", "Legacy.json"));
            Assert.AreEqual("Audio", draft.rootVisualElement.Q<TextField>("group-name").value);
            Assert.AreEqual(folder, draft.rootVisualElement.Q<Label>("metadata-folder").text);
            sendKey(draft.rootVisualElement.Q<TreeView>(), KeyCode.LeftArrow, EventModifiers.Alt);
            yield return waitFor(isSourceFocused);
            Assert.AreEqual(ResourceEditorText.Get("Edit group"), source.rootVisualElement.Q<Button>("edit-legacy-selection").text);
            Assert.IsFalse(ResourceCatalogFile.Read(path).GetIsSceneCatalog());

            bool isSplitReady()
            {
                return split?.fixedPane?.worldBound.height > 150;
            }

            bool isSourceFocused()
            {
                return EditorWindow.focusedWindow == source;
            }
        }

        [UnityTest]
        public IEnumerator RelatedScenesUseProjectMetadataAndKeepStoredAddressesRemovable()
        {
            string lobbyAddress = folder + "/Lobby";
            string replayAddress = folder + "/Replay";
            var lobby = createMetadata("MenuData", lobbyAddress);
            var replay = createMetadata("ReplayData", replayAddress);
            var window = openScene();
            var root = window.rootVisualElement;
            var field = root.Q<UnityEditor.Search.ObjectField>("related-scene-picker");
            var add = root.Q<Button>("add-to-list");
            yield return waitFor(isSearchReady);
            using (var results = UnityEditor.Search.SearchService.Request(field.searchContext, UnityEditor.Search.SearchFlags.Synchronous))
            {
                var paths = results.Select(getAssetPath).Where(isInFolder).ToArray();
                CollectionAssert.AreEquivalent(new[] { AssetDatabase.GetAssetPath(lobby), AssetDatabase.GetAssetPath(replay), folder + "/Match.resmeta" }, paths);
            }
            field.searchContext.searchText = "MenuData";
            using (var results = UnityEditor.Search.SearchService.Request(field.searchContext, UnityEditor.Search.SearchFlags.Synchronous))
                Assert.IsTrue(results.Any(isLobby));
            field.searchContext.searchText = "Keeper";
            using (var results = UnityEditor.Search.SearchService.Request(field.searchContext, UnityEditor.Search.SearchFlags.Synchronous))
                Assert.IsFalse(results.Any(isKeeper));
            field.searchContext.searchText = "";
            field.value = AssetDatabase.LoadMainAssetAtPath(folder + "/Keeper.txt");
            Assert.IsFalse(add.enabledSelf);
            root.Q<TextField>("scene-address").value = "Renamed before saving";
            field.value = AssetDatabase.LoadMainAssetAtPath(folder + "/Match.resmeta");
            Assert.IsFalse(add.enabledSelf);
            field.value = lobby;
            Assert.IsTrue(add.enabledSelf);
            submit(add);
            field.value = lobby;
            Assert.IsFalse(add.enabledSelf);
            field.value = replay;
            submit(add);
            CollectionAssert.AreEqual(new[] { lobbyAddress, replayAddress }, window.GetCatalog().relatedScenes);
            Assert.AreEqual(2, root.Query<Button>("remove-related-scene").ToList().Count);
            Assert.That(root.Q<Label>("related-scene-address").text, Does.Contain("MenuData.resmeta"));

            string path = folder + "/Match.resmeta";
            window.WriteDocument(path);
            Assert.IsTrue(AssetDatabase.DeleteAsset(AssetDatabase.GetAssetPath(lobby)));
            window.Close();
            ResourceMetadataWindow.OpenAsset(path);
            window = track("Match.resmeta");
            root = window.rootVisualElement;
            Assert.AreEqual(lobbyAddress, root.Q<Label>("related-scene-address").text);
            submit(root.Q<Button>("remove-related-scene"));
            window.WriteDocument(path);
            CollectionAssert.AreEqual(new[] { replayAddress }, ResourceCatalogFile.Read(path).relatedScenes);
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<TextAsset>(folder + "/ReplayData.resmeta"));

            bool isSearchReady()
            {
                return field.searchContext != null && field.worldBound.width > 0;
            }

            bool isLobby(UnityEditor.Search.SearchItem item)
            {
                return item.ToObject() == lobby;
            }
        }

        private static string getAssetPath(UnityEditor.Search.SearchItem item)
        {
            return AssetDatabase.GetAssetPath(item.ToObject());
        }

        private bool isInFolder(string path)
        {
            return path.StartsWith(folder + "/");
        }

        private bool isKeeper(UnityEditor.Search.SearchItem item)
        {
            return AssetDatabase.GetAssetPath(item.ToObject()) == folder + "/Keeper.txt";
        }

        [UnityTest]
        public IEnumerator PriorityReordersSiblingGroupsAndKeepsTheirSelectionAndChildren()
        {
            var window = openScene();
            var root = window.rootVisualElement;
            var tree = root.Q<TreeView>();
            yield return waitFor(isTreeReady);
            tree.selectedIndex = 1;
            int playersId = tree.selectedIds.Single();
            tree.selectedIndex = 4;
            int stadiumId = tree.selectedIds.Single();
            Assert.AreEqual("Stadium", root.Q<TextField>("group-name").value);
            root.Q<IntegerField>("group-priority").value = 30;
            Assert.AreEqual(stadiumId, tree.selectedIds.Single());
            Assert.AreEqual(1, tree.selectedIndex);
            tree.SetSelectionById(playersId);
            Assert.AreEqual(2, tree.selectedIndex);
            tree.selectedIndex = 3;
            Assert.AreEqual("keeper", root.Q<TextField>("resource-key").value);
            tree.SetSelectionById(stadiumId);
            root.Q<IntegerField>("group-priority").value = 0;
            Assert.AreEqual(4, tree.selectedIndex);
            root.Q<IntegerField>("group-priority").value = -20;
            Assert.AreEqual(4, tree.selectedIndex);
            CollectionAssert.AreEqual(new[] { "Players", "Audio", "Stadium" }, window.GetCatalog().groups.nodes.Select(getGroupName));

            bool isTreeReady()
            {
                return tree.worldBound.height > 150;
            }
        }

        private static string getGroupName(ResourceGroupNode node)
        {
            return node.name;
        }

        [UnityTest]
        public IEnumerator OpenReplacesTheFileAndInspectorInTheSameWindowAndBackRestoresTheGroup()
        {
            var window = openScene();
            var root = window.rootVisualElement;
            var tree = root.Q<TreeView>();
            yield return waitFor(isTreeReady);
            tree.selectedIndex = 1;
            Assert.AreEqual("Players", root.Q<TextField>("group-name").value);
            string first = folder + "/Match.resmeta";
            string original = File.ReadAllText(first);
            string next = AssetDatabase.GetAssetPath(createMetadata("Lobby", "Scenes/Lobby"));
            var openWindows = Resources.FindObjectsOfTypeAll<ResourceMetadataWindow>();

            openFromToolbar(window, Path.GetFullPath(next));
            CollectionAssert.AreEquivalent(openWindows, Resources.FindObjectsOfTypeAll<ResourceMetadataWindow>());
            Assert.AreSame(window, EditorWindow.focusedWindow);
            Assert.AreEqual("Lobby.resmeta", window.titleContent.text);
            Assert.AreEqual("Lobby.resmeta", root.Q<Label>("metadata-file").text);
            Assert.AreEqual("Scenes/Lobby", root.Q<TextField>("scene-address").value);
            Assert.IsFalse(root.Q<ResourceMetadataTree>().ContainsNode(MetadataSelection.Group("Players")));
            Assert.IsFalse(window.hasUnsavedChanges);
            root.Q<TextField>("scene-address").value = "Scenes/Training";
            window.SetConfirmChanges(cancelChanges);
            sendKey(root.Q<TreeView>(), KeyCode.LeftArrow, EventModifiers.Alt);
            Assert.AreEqual("Lobby.resmeta", window.titleContent.text);
            Assert.IsTrue(window.hasUnsavedChanges);
            submit(toolbarButton(window, "Save"));
            Assert.AreEqual("Scenes/Training", ResourceCatalogFile.Read(next).scene);
            Assert.AreEqual(original, File.ReadAllText(first));

            Assert.AreEqual("", AssetDatabase.MoveAsset(first, folder + "/Renamed.resmeta"));
            sendKey(root.Q<TreeView>(), KeyCode.LeftArrow, EventModifiers.Alt);
            Assert.AreEqual("Renamed.resmeta", root.Q<Label>("metadata-file").text);
            Assert.AreEqual("Players", root.Q<TextField>("group-name").value);
            CollectionAssert.AreEquivalent(openWindows, Resources.FindObjectsOfTypeAll<ResourceMetadataWindow>());

            bool isTreeReady()
            {
                return tree.worldBound.height > 150;
            }
        }

        private static UnsavedChangesChoice cancelChanges(string title, string message)
        {
            return UnsavedChangesChoice.CANCEL;
        }

        [Test]
        public void CancelSameFileAndInvalidInputPreserveEditsAndDiscardOpensTheSelectedFile()
        {
            var window = openScene();
            string first = folder + "/Match.resmeta";
            string next = AssetDatabase.GetAssetPath(createMetadata("Lobby", "Lobby"));
            string broken = folder + "/Broken.json";
            File.WriteAllText(broken, "{ broken }");
            window.rootVisualElement.Q<TextField>("scene-address").value = "Pending";
            int prompts = 0;
            var choice = UnsavedChangesChoice.CANCEL;
            window.SetConfirmChanges(chooseChanges);

            openFromToolbar(window, "");
            openFromToolbar(window, Path.GetFullPath(first));
            Assert.Throws<InvalidDataException>(openBrokenFile);
            Assert.AreEqual(0, prompts);
            openFromToolbar(window, next);
            Assert.AreEqual(1, prompts);
            Assert.AreEqual("Match.resmeta", window.titleContent.text);
            Assert.AreEqual("Pending", window.GetCatalog().scene);
            Assert.IsTrue(window.hasUnsavedChanges);

            choice = UnsavedChangesChoice.DISCARD;
            openFromToolbar(window, next);
            Assert.AreEqual(2, prompts);
            Assert.AreEqual("Lobby", window.GetCatalog().scene);
            Assert.IsFalse(window.hasUnsavedChanges);
            Assert.AreEqual("Scenes/Match", ResourceCatalogFile.Read(first).scene);

            UnsavedChangesChoice chooseChanges(string title, string message)
            {
                prompts++;
                return choice;
            }

            void openBrokenFile()
            {
                window.OpenFile(broken);
            }
        }

        [UnityTest]
        public IEnumerator OpenCommitsATypedFieldAndWaitsForTheFirstSaveToSucceed()
        {
            string next = AssetDatabase.GetAssetPath(createMetadata("Lobby", "Lobby"));
            var window = ScriptableObject.CreateInstance<ResourceMetadataWindow>();
            windows.Add(window);
            window.Show();
            window.CreateGUI();
            window.Focus();
            yield return null;
            var address = window.rootVisualElement.Q<TextField>("scene-address");
            address.Focus();
            yield return null;
            address.SelectRange(0, address.value.Length);
            foreach (char c in "Pending")
                window.SendEvent(new Event { type = EventType.KeyDown, character = c });
            Assert.IsFalse(window.hasUnsavedChanges);
            CollectionAssert.Contains(address.Query<TextElement>().ToList().Select(getStatusText), "Pending");

            string destination = null;
            int prompts = 0;
            window.SetConfirmChanges(confirmSave);
            window.SetChooseSavePath(chooseDestination);
            openFromToolbar(window, next);
            yield return waitFor(hasPrompted);
            Assert.AreEqual(1, prompts);
            Assert.AreEqual("Pending", window.GetCatalog().scene);
            Assert.IsTrue(window.hasUnsavedChanges);
            destination = folder + "/FirstSave.resmeta";
            openFromToolbar(window, next);
            Assert.AreEqual("Pending", ResourceCatalogFile.Read(destination).scene);
            Assert.AreEqual("Lobby.resmeta", window.titleContent.text);
            Assert.IsFalse(window.hasUnsavedChanges);

            UnsavedChangesChoice confirmSave(string title, string message)
            {
                prompts++;
                return UnsavedChangesChoice.SAVE;
            }

            string chooseDestination(MetadataSaveDialog _)
            {
                return destination;
            }

            bool hasPrompted()
            {
                return prompts > 0;
            }
        }

        private static string getStatusText(TextElement element)
        {
            return element.text;
        }

        [Test]
        public void OpenUsesTheRequestingWindowWhenAnotherWindowAlreadyHasTheFile()
        {
            var window = openScene();
            string next = AssetDatabase.GetAssetPath(createMetadata("Lobby", "On disk"));
            ResourceMetadataWindow.OpenAsset(next);
            var other = track("Lobby.resmeta");
            other.rootVisualElement.Q<TextField>("scene-address").value = "Unsaved in other window";
            var openWindows = Resources.FindObjectsOfTypeAll<ResourceMetadataWindow>();
            window.Focus();

            openFromToolbar(window, next);
            CollectionAssert.AreEquivalent(openWindows, Resources.FindObjectsOfTypeAll<ResourceMetadataWindow>());
            Assert.AreSame(window, EditorWindow.focusedWindow);
            Assert.AreEqual("On disk", window.GetCatalog().scene);
            Assert.AreEqual("Unsaved in other window", other.GetCatalog().scene);
            Assert.IsTrue(other.hasUnsavedChanges);
        }

        [Test]
        public void OpenSwitchesBetweenLegacyAndEditableCatalogsInsideTheToolbarWindow()
        {
            var window = openScene();
            var openWindows = Resources.FindObjectsOfTypeAll<ResourceMetadataWindow>();
            var legacy = ResourceCatalog.CreateEmpty();
            legacy.resources.Add(row);
            legacy.groups.Assign(row.resource, new[] { "Match/Audio", "Replay/Hud" });
            string source = folder + "/Legacy.json";
            ResourceCatalogFile.Write(source, legacy);
            openFromToolbar(window, source);
            Assert.IsFalse(toolbarButton(window, "Save").enabledSelf);
            Assert.IsNotNull(window.rootVisualElement.Q<Button>("edit-legacy-selection"));

            string single = folder + "/Single.json";
            ResourceCatalogFile.Write(single, ResourceCatalog.CreateEmpty());
            openFromToolbar(window, single);
            Assert.IsTrue(toolbarButton(window, "Save").enabledSelf);
            Assert.IsTrue(window.hasUnsavedChanges);
            Assert.AreEqual(ResourceEditorText.Format("{0} (new metadata)", "Single.json"), window.titleContent.text);
            window.rootVisualElement.Q<TextField>("scene-address").value = "Edited draft";
            openFromToolbar(window, single);
            Assert.AreEqual("Edited draft", window.GetCatalog().scene);
            CollectionAssert.AreEquivalent(openWindows, Resources.FindObjectsOfTypeAll<ResourceMetadataWindow>());
        }

        private static void openFromToolbar(ResourceMetadataWindow window, string path)
        {
            window.SetChooseOpenPath(chooseFile);
            submit(toolbarButton(window, "Open metadata"));

            string chooseFile()
            {
                return path;
            }
        }

        private static Button toolbarButton(ResourceMetadataWindow window, string caption)
        {
            return window.rootVisualElement.Q<ResourceMetadataToolbar>().Query<Button>().ToList()
                .Single(matchesCaption);

            bool matchesCaption(Button button)
            {
                return button.text == ResourceEditorText.Get(caption);
            }
        }

        private TextAsset createMetadata(string fileName, string address)
        {
            string path = folder + "/" + fileName + ".resmeta";
            ResourceCatalogFile.Write(path, ResourceCatalog.CreateScene(address));
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            return AssetDatabase.LoadAssetAtPath<TextAsset>(path);
        }

        private ResourceMetadataWindow openScene()
        {
            var catalog = ResourceCatalog.CreateScene("Scenes/Match");
            var players = catalog.AddGroup("Players", 8);
            catalog.AddGroup("Audio");
            catalog.AddGroup("Stadium");
            catalog.resources.Add(row);
            catalog.AssignToGroup(row.resource, players);
            string path = folder + "/Match.resmeta";
            ResourceCatalogFile.Write(path, catalog);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            Assert.IsTrue(AssetDatabase.OpenAsset(AssetDatabase.LoadAssetAtPath<TextAsset>(path)));
            return track("Match.resmeta");
        }

        private ResourceMetadataWindow track(string title)
        {
            var window = Resources.FindObjectsOfTypeAll<ResourceMetadataWindow>().Single(matchesTitle);
            windows.Add(window);
            window.position = new Rect(80, 80, 860, 480);
            return window;

            bool matchesTitle(ResourceMetadataWindow w)
            {
                return w.titleContent.text == title;
            }
        }

        private static string activeGroup(TreeView tree)
        {
            return tree.Query<Label>("group-marker").ToList()
                .FirstOrDefault(isVisible)?.parent.Q<Label>("tree-caption")?.text;
        }

        private static bool isVisible(Label label)
        {
            return label.style.display.value == DisplayStyle.Flex;
        }

        private static void sendKey(VisualElement target, KeyCode code, EventModifiers modifiers = EventModifiers.None)
        {
            using var key = KeyDownEvent.GetPooled(new Event { type = EventType.KeyDown, keyCode = code, modifiers = modifiers,
                character = code == KeyCode.Backspace ? '\b' : '\0' });
            key.target = target;
            target.SendEvent(key);
        }

        private static void submit(Button button)
        {
            using var command = NavigationSubmitEvent.GetPooled();
            command.target = button;
            button.SendEvent(command);
        }

        private static void pointer(VisualElement target, EventType type, Vector2 position)
        {
            var mouse = new Event { type = type, button = 0, mousePosition = position };
            using EventBase evt = getPointerEvent(type, mouse);
            evt.target = target;
            target.SendEvent(evt);
        }

        private static EventBase getPointerEvent(EventType type, Event mouse)
        {
            switch (type)
            {
                case EventType.MouseDown:
                    return PointerDownEvent.GetPooled(mouse);
                case EventType.MouseUp:
                    return PointerUpEvent.GetPooled(mouse);
                default:
                    return PointerMoveEvent.GetPooled(mouse);
            }
        }

        private static IEnumerator waitFor(Func<bool> ready)
        {
            double deadline = EditorApplication.timeSinceStartup + 5;
            while (!ready() && EditorApplication.timeSinceStartup < deadline) yield return null;
            Assert.IsTrue(ready(), "The editor did not reach the expected layout or selection.");
        }
    }
}
