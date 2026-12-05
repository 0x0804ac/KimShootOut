using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using ResourceMetadataTool.Editor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace ResourceMetadataTool.Tests
{
    public class ResourceEditorComponentTests
    {
        private sealed class TestClickable : Clickable
        {
            internal TestClickable() : base((System.Action)null) { }

            internal void Press()
            {
                Invoke(null);
            }
        }

        [Test]
        public void ToolbarDispatchesEachButtonToItsOwnCommandOnce()
        {
            Assume.That(SystemInfo.graphicsDeviceType, Is.Not.EqualTo(UnityEngine.Rendering.GraphicsDeviceType.Null));
            var window = ScriptableObject.CreateInstance<ResourceMetadataWindow>();
            try
            {
                window.Show();
                window.CreateGUI();
                window.CreateGUI();
                var root = window.rootVisualElement;
                Assert.AreEqual(1, root.Query<ResourceMetadataToolbar>().ToList().Count);
                var captions = new[] { "Open metadata", "Save", "Save As" }.Select(ResourceEditorText.Get);
                CollectionAssert.AreEqual(captions, root.Q<ResourceMetadataToolbar>().Query<ToolbarButton>()
                    .ToList().Select(getButtonText));

                var calls = new List<string>();
                var toolbar = new ResourceMetadataToolbar(recordOpen,
                    recordSave, recordSaveAs, true);
                root.Add(toolbar);
                foreach (var button in toolbar.Query<ToolbarButton>().ToList())
                {
                    using (var submit = NavigationSubmitEvent.GetPooled())
                    {
                        submit.target = button;
                        button.SendEvent(submit);
                    }
                }
                CollectionAssert.AreEqual(new[] { "open", "save", "saveAs" }, calls);

                void recordOpen()
                {
                    calls.Add("open");
                }

                void recordSave()
                {
                    calls.Add("save");
                }

                void recordSaveAs()
                {
                    calls.Add("saveAs");
                }
            }
            finally
            {
                window.DiscardChanges();
                window.Close();
            }
        }

        private static string getButtonText(ToolbarButton button)
        {
            return button.text;
        }

        [TestCase(false)]
        [TestCase(true)]
        public void ButtonBindingRunsOnceWhileAttachedAndIsReleasedOnDetach(bool alreadyAttached)
        {
            var window = ScriptableObject.CreateInstance<ResourceMetadataWindow>();
            try
            {
                window.Show();
                var root = window.rootVisualElement;
                var click = new TestClickable();
                var button = new Button { clickable = click };
                var calls = new List<string>();
                if (alreadyAttached) root.Add(button);
                button.BindClick(calls.Add, "Scenes/Lobby");
                if (!alreadyAttached)
                {
                    click.Press();
                    Assert.IsEmpty(calls);
                    root.Add(button);
                }

                click.Press();
                for (int i = 0; i < 2; i++)
                {
                    button.RemoveFromHierarchy();
                    click.Press();
                    root.Add(button);
                    click.Press();
                }
                CollectionAssert.AreEqual(Enumerable.Repeat("Scenes/Lobby", 3), calls);
            }
            finally
            {
                window.DiscardChanges();
                window.Close();
            }
        }

        [Test]
        public void AddressAndGroupAreSharedByFileWhileLabelsBelongToEachRow()
        {
            const string GUID = "102030405060708090a0b0c0d0e0f001";
            const string OTHER = "102030405060708090a0b0c0d0e0f002";
            var catalog = ResourceCatalog.CreateEmpty();
            catalog.resources.Add(new Resource { resource = new ResourceAssetReference { guid = GUID }, label = "main", loadKey = "parent" });
            catalog.resources.Add(new Resource { resource = new ResourceAssetReference { guid = GUID, localFileId = 7 },
                address = "parent", label = "child", loadKey = "parent[child]", priority = 3 });
            catalog.resources.Add(new Resource { resource = new ResourceAssetReference { guid = OTHER }, loadKey = "unrelated" });
            var entries = new ResourceCatalogEntries(catalog);

            Assert.IsFalse(entries.UpdateAddressables(0, "", "new-label", ""));
            Assert.AreEqual("", catalog.resources[0].loadKey);
            Assert.AreEqual("parent[child]", catalog.resources[1].loadKey);
            Assert.IsTrue(entries.UpdateAddressables(0, "shared", "new-label", "Textures"));
            var sibling = catalog.resources[1];
            Assert.AreEqual("shared", sibling.address);
            Assert.AreEqual("Textures", sibling.group);
            Assert.AreEqual("child", sibling.label);
            Assert.AreEqual(3, sibling.priority);
            Assert.AreEqual("", sibling.loadKey);
            Assert.AreEqual("unrelated", catalog.resources[2].loadKey);
        }
    }
}
