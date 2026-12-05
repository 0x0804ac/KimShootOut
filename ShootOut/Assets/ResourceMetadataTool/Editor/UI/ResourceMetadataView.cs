using System;
using UnityEngine;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace ResourceMetadataTool.Editor
{
    internal sealed class ResourceMetadataView : TwoPaneSplitView
    {
        private readonly ScrollView inspector = new() { name = "metadata-fields" };
        private readonly VisualElement options = new();
        private readonly Label title = new() { name = "metadata-inspector-title" };
        private readonly Label status = new();
        private readonly ResourceMetadataSidebar sidebar = new();
        private readonly ResourceSceneFields scene = new();
        private readonly ResourceGroupFields group;
        private readonly ResourceDetailsView details;

        internal event Action<bool> syncOnSaveChanged;

        internal ResourceMetadataSidebar GetSidebar()
        {
            return sidebar;
        }

        internal ResourceMetadataTree GetTree()
        {
            return sidebar.GetTree();
        }

        internal ResourceSceneFields GetScene()
        {
            return scene;
        }

        internal ResourceGroupFields GetGroup()
        {
            return group;
        }

        internal ResourceDetailsView GetDetails()
        {
            return details;
        }

        internal ResourceMetadataView(float sidebarWidth, bool syncOnSave, bool addressablesAvailable, Action<Object> addProjectAsset)
            : base(0, sidebarWidth, TwoPaneSplitViewOrientation.Horizontal)
        {
            name = "metadata-split";
            viewDataKey = "resource-metadata-pane-width";
            style.flexGrow = 1;
            style.flexBasis = 0;
            style.minHeight = 0;
            group = new ResourceGroupFields(addProjectAsset);
            details = new ResourceDetailsView(addressablesAvailable);
            buildOptions(syncOnSave, addressablesAvailable);
            Add(sidebar);
            Add(buildInspector());
        }

        private VisualElement buildInspector()
        {
            var pane = new VisualElement { name = "metadata-inspector" };
            pane.style.minWidth = 270;
            pane.style.minHeight = 0;
            title.style.unityFontStyleAndWeight = FontStyle.Bold;
            title.style.whiteSpace = WhiteSpace.Normal;
            title.style.marginLeft = title.style.marginRight = 8;
            title.style.marginTop = title.style.marginBottom = 6;
            inspector.style.minHeight = 0;
            inspector.style.flexGrow = 1;
            status.style.whiteSpace = WhiteSpace.Normal;
            status.style.marginLeft = 6;
            ShowStatus("");
            pane.Add(title);
            pane.Add(inspector);
            pane.Add(options);
            pane.Add(status);
            return pane;
        }

        private void buildOptions(bool syncOnSave, bool available)
        {
            var sync = new Toggle(ResourceEditorText.Get("Apply Addressables on save"));
            sync.SetValueWithoutNotify(syncOnSave && available);
            sync.SetEnabled(available);
            sync.RegisterValueChangedCallback(onSyncOnSaveChanged);
            options.Add(sync);
            if (available) return;
            string help = ResourceEditorText.Get(
                "Install Addressables in the Package Manager to apply addresses, labels, and groups when saving. You can still save the catalog as JSON.");
            options.Add(new HelpBox(help, HelpBoxMessageType.Info));
        }

        private void onSyncOnSaveChanged(ChangeEvent<bool> change)
        {
            syncOnSaveChanged?.Invoke(change.newValue);
        }

        internal void Inspect(VisualElement fields, string heading, bool sceneDocument = true)
        {
            title.text = title.tooltip = heading;
            options.style.display = sceneDocument ? DisplayStyle.Flex : DisplayStyle.None;
            if (fields.parent == inspector.contentContainer) return;
            inspector.Clear();
            inspector.Add(fields);
            inspector.scrollOffset = Vector2.zero;
        }

        internal bool CommitEdits()
        {
            if (panel?.focusController?.focusedElement is not VisualElement input || !inspector.Contains(input)) return false;
            input.Blur();
            return true;
        }

        internal void ShowStatus(string message)
        {
            status.text = message;
            status.style.display = string.IsNullOrEmpty(message) ? DisplayStyle.None : DisplayStyle.Flex;
        }
    }
}
