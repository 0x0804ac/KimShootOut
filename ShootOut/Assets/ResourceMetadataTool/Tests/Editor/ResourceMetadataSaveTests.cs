using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using ResourceMetadataTool.Editor;
using UnityEditor;
using UnityEditor.ShortcutManagement;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace ResourceMetadataTool.Tests
{
    public sealed class ResourceMetadataSaveTests
    {
        private ResourceMetadataWindow window;
        private ResourceMetadataOptions options;
        private string folder;
        private string oldProfile;
        private string testProfile;
        private string destination;
        private readonly List<MetadataSaveDialog> prompts = new();

        private static IShortcutManager getShortcuts()
        {
            return ShortcutManager.instance;
        }

        private static EventModifiers getActionKey()
        {
            return Application.platform == RuntimePlatform.OSXEditor ? EventModifiers.Command : EventModifiers.Control;
        }

        [SetUp]
        public void SetUp()
        {
            folder = AssetDatabase.GUIDToAssetPath(AssetDatabase.CreateFolder("Assets", "SaveTest" + Guid.NewGuid().ToString("N")));
            prompts.Clear();
            destination = null;
        }

        [TearDown]
        public void TearDown()
        {
            if (options != null) options.Close();
            if (window != null) { window.DiscardChanges(); window.Close(); }
            if (oldProfile != null) { getShortcuts().activeProfileId = oldProfile; oldProfile = null; }
            if (testProfile != null)
            {
                getShortcuts().DeleteProfile(testProfile);
                testProfile = null;
            }
            AssetDatabase.DeleteAsset(folder);
        }

        [UnityTest]
        public IEnumerator SaveKeysUseTheCurrentFileAndSaveAsKeepsItsActualName()
        {
            useTestProfile();
            yield return openWindow();
            var address = window.rootVisualElement.Q<TextField>("scene-address");
            address.value = "Scenes/SinglePlay";
            sendKey(window, KeyCode.S, getActionKey());
            Assert.AreEqual(1, prompts.Count, "An unsaved file should prompt exactly once.");
            Assert.AreEqual("SinglePlay.resmeta", prompts.Last().fileName);
            Assert.IsTrue(window.hasUnsavedChanges);

            string first = folder + "/Match.v1.resmeta";
            destination = first;
            sendKey(window, KeyCode.S, getActionKey());
            Assert.AreEqual(2, prompts.Count);
            Assert.AreEqual("Scenes/SinglePlay", ResourceCatalogFile.Read(first).scene);
            Assert.IsFalse(window.hasUnsavedChanges);

            string guid = ResourceFiles.GuidAt(first);
            address.Focus();
            yield return null;
            address.SelectRange(0, address.value.Length);
            foreach (char c in "Training")
                window.SendEvent(new Event { type = EventType.KeyDown, character = c });
            Assert.AreEqual("Scenes/SinglePlay", window.GetCatalog().scene);
            sendKey(window, KeyCode.S, getActionKey());
            Assert.AreEqual(2, prompts.Count, "Saving an existing file must not show the dialog.");
            Assert.AreEqual(guid, ResourceFiles.GuidAt(first));
            Assert.AreEqual("Training", ResourceCatalogFile.Read(first).scene);

            string renamed = folder + "/Tournament.v2.resmeta";
            Assert.AreEqual("", AssetDatabase.MoveAsset(first, renamed));
            address.value = "Scenes/Final";
            destination = null;
            sendKey(window, KeyCode.S, getActionKey() | EventModifiers.Shift);
            Assert.AreEqual(3, prompts.Count);
            Assert.AreEqual("Tournament.v2.resmeta", prompts.Last().fileName);
            Assert.AreEqual(folder, prompts.Last().directory);
            Assert.AreEqual("resmeta", prompts.Last().GetExtension());
            Assert.IsTrue(window.hasUnsavedChanges);
            Assert.AreEqual("Training", ResourceCatalogFile.Read(renamed).scene);

            string copy = folder + "/Playoffs.resmeta";
            destination = copy;
            sendKey(window, KeyCode.S, getActionKey() | EventModifiers.Shift);
            Assert.AreEqual(4, prompts.Count);
            Assert.AreEqual("Playoffs.resmeta", window.titleContent.text);
            address.value = "Scenes/Replay";
            window.SaveChanges();
            Assert.AreEqual(4, prompts.Count);
            Assert.AreEqual("Scenes/Replay", ResourceCatalogFile.Read(copy).scene);
            Assert.AreEqual("Training", ResourceCatalogFile.Read(renamed).scene);
        }

        [UnityTest]
        public IEnumerator TheOptionsWindowRebindsBothCommandsAndRestoresTheirDefaults()
        {
            useTestProfile();
            yield return openWindow();
            yield return openOptions();
            var root = options.rootVisualElement;
            var save = root.Q<Button>("bind-save");
            var saveAs = root.Q<Button>("bind-save-as");
            Assert.AreEqual(new ShortcutBinding(new KeyCombination(KeyCode.S, ShortcutModifiers.Action)).ToString(), save.text);
            Assert.AreEqual(new ShortcutBinding(new KeyCombination(KeyCode.S, ShortcutModifiers.Action | ShortcutModifiers.Shift)).ToString(), saveAs.text);

            submit(save);
            sendKey(options, KeyCode.F8, getActionKey());
            var newSave = new ShortcutBinding(new KeyCombination(KeyCode.F8, ShortcutModifiers.Action));
            Assert.AreEqual(newSave, getShortcuts().GetShortcutBinding(MetadataSaveShortcuts.SAVE_ID));
            submit(saveAs);
            sendKey(options, KeyCode.F8, getActionKey());
            Assert.AreEqual(ResourceEditorText.Get("Save and Save As need different shortcuts."), root.Q<Label>("shortcut-message").text);
            sendKey(options, KeyCode.Escape);
            submit(saveAs);
            sendKey(options, KeyCode.F9, getActionKey() | EventModifiers.Shift);
            Assert.IsEmpty(prompts);
            options.Close();
            yield return openOptions();
            Assert.AreEqual(newSave.ToString(), options.rootVisualElement.Q<Button>("bind-save").text);

            window.Focus();
            yield return null;
            destination = folder + "/Rebound.resmeta";
            sendKey(window, KeyCode.F8, getActionKey());
            Assert.IsTrue(File.Exists(destination));
            destination = null;
            sendKey(window, KeyCode.F9, getActionKey() | EventModifiers.Shift);
            Assert.AreEqual(2, prompts.Count);
            Assert.AreEqual("Rebound.resmeta", prompts.Last().fileName);
            options.Focus();
            yield return null;
            submit(options.rootVisualElement.Q<Button>("reset-shortcuts"));
            Assert.IsFalse(getShortcuts().IsShortcutOverridden(MetadataSaveShortcuts.SAVE_ID));
            Assert.IsFalse(getShortcuts().IsShortcutOverridden(MetadataSaveShortcuts.SAVE_AS_ID));
        }

        [Test]
        public void EditingTheReadOnlyProfileCreatesAWritableProfileWithTheNewBinding()
        {
            oldProfile = getShortcuts().activeProfileId;
            string readOnly = getShortcuts().GetAvailableProfileIds().First(getShortcuts().IsProfileReadOnly);
            getShortcuts().activeProfileId = readOnly;
            var previous = getShortcuts().GetAvailableProfileIds().ToArray();
            try
            {
                var key = new KeyCombination(KeyCode.F10, ShortcutModifiers.Alt);
                Assert.IsTrue(MetadataSaveShortcuts.TryRebind(MetadataSaveCommand.SAVE, key));
                string created = getShortcuts().activeProfileId;
                Assert.IsFalse(previous.Contains(created));
                getShortcuts().activeProfileId = readOnly;
                getShortcuts().activeProfileId = created;
                Assert.AreEqual(new ShortcutBinding(key), getShortcuts().GetShortcutBinding(MetadataSaveShortcuts.SAVE_ID));
                Assert.IsFalse(getShortcuts().IsShortcutOverridden(MetadataSaveShortcuts.SAVE_AS_ID));
            }
            finally { testProfile = getShortcuts().GetAvailableProfileIds().Except(previous).SingleOrDefault(); }
        }

        [Test]
        public void TheToolbarSavesAConvertedDraftBesideItsSourceWithTheSameBaseName()
        {
            string source = folder + "/Archive.Match.json";
            ResourceCatalogFile.Write(source, ResourceCatalog.CreateEmpty());
            string original = File.ReadAllText(source);
            ResourceMetadataWindow.OpenAsset(source);
            string title = ResourceEditorText.Format("{0} (new metadata)", Path.GetFileName(source));
            window = Resources.FindObjectsOfTypeAll<ResourceMetadataWindow>().Single(matchesTitle);
            window.SetChooseSavePath(chooseDefaultPath);
            var button = window.rootVisualElement.Q<ResourceMetadataToolbar>().Query<UnityEditor.UIElements.ToolbarButton>().ToList()
                .Single(isSaveButton);
            submit(button);
            Assert.AreEqual("Archive.Match.resmeta", window.titleContent.text);
            Assert.AreEqual(1, prompts.Count);
            Assert.IsTrue(ResourceCatalogFile.Read(folder + "/Archive.Match.resmeta").GetIsSceneCatalog());
            Assert.AreEqual(original, File.ReadAllText(source));

            bool matchesTitle(ResourceMetadataWindow w)
            {
                return w.titleContent.text == title;
            }
        }

        private string chooseDefaultPath(MetadataSaveDialog prompt)
        {
            prompts.Add(prompt);
            return prompt.directory + "/" + prompt.fileName;
        }

        private static bool isSaveButton(UnityEditor.UIElements.ToolbarButton b)
        {
            return b.text == ResourceEditorText.Get("Save");
        }

        [Test]
        public void SaveDialogUsesTheSourceOrSceneWhenADraftHasNoFilename()
        {
            var converted = new MetadataSaveDialog(null, folder + "/Old.Match.json", "Scenes/Replay");
            Assert.AreEqual("Old.Match.resmeta", converted.fileName);
            Assert.AreEqual(folder, converted.directory);
            Assert.AreEqual("Final.v2.resmeta", new MetadataSaveDialog(null, null, "Scenes/Final.v2").fileName);
            Assert.AreEqual("Lobby.resmeta", new MetadataSaveDialog(null, null, "Assets/Scenes/Lobby.unity").fileName);
            var json = new MetadataSaveDialog(folder + "/My.Data.json", null, "Different");
            Assert.AreEqual("My.Data.json", json.fileName);
            Assert.AreEqual("json", json.GetExtension());
        }

        private void useTestProfile()
        {
            oldProfile = getShortcuts().activeProfileId;
            testProfile = "MetadataSaveTest " + Guid.NewGuid().ToString("N");
            getShortcuts().CreateProfile(testProfile);
            getShortcuts().activeProfileId = testProfile;
        }

        private IEnumerator openWindow()
        {
            window = ScriptableObject.CreateInstance<ResourceMetadataWindow>();
            window.SetChooseSavePath(chooseDestination);
            window.Show();
            window.CreateGUI();
            window.Focus();
            yield return null;
            Assert.AreSame(window, EditorWindow.focusedWindow);
        }

        private string chooseDestination(MetadataSaveDialog prompt)
        {
            prompts.Add(prompt);
            return destination;
        }

        private IEnumerator openOptions()
        {
            ResourceMetadataOptions.Open(window);
            options = Resources.FindObjectsOfTypeAll<ResourceMetadataOptions>().Single();
            yield return null;
            Assert.AreSame(options, EditorWindow.focusedWindow);
        }

        private static void sendKey(EditorWindow target, KeyCode code, EventModifiers modifiers = EventModifiers.None)
        {
            target.SendEvent(new Event { type = EventType.KeyDown, keyCode = code, modifiers = modifiers });
            target.SendEvent(new Event { type = EventType.KeyUp, keyCode = code, modifiers = modifiers });
        }

        private static void submit(Button button)
        {
            button.Focus();
            using var input = NavigationSubmitEvent.GetPooled();
            input.target = button;
            button.SendEvent(input);
        }
    }
}
