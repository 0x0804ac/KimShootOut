using System;
using UnityEditor.UIElements;

namespace ResourceMetadataTool.Editor
{
    internal sealed class ResourceMetadataToolbar : Toolbar
    {
        internal ResourceMetadataToolbar(Action openCatalog, Action saveCatalog, Action saveCatalogAs, bool editable)
        {
            addButton("Open metadata", openCatalog);
            addButton("Save", saveCatalog).SetEnabled(editable);
            addButton("Save As", saveCatalogAs).SetEnabled(editable);
        }

        private ToolbarButton addButton(string caption, Action command)
        {
            var button = new ToolbarButton { text = ResourceEditorText.Get(caption) };
            button.BindClick(command);
            Add(button);
            return button;
        }
    }
}
