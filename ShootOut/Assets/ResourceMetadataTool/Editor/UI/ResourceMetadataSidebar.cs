using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace ResourceMetadataTool.Editor
{
    internal sealed class ResourceMetadataSidebar : VisualElement
    {
        private readonly Label file = new() { name = "metadata-file" };
        private readonly Label folder = new() { name = "metadata-folder" };
        private readonly Label empty = new(ResourceEditorText.Get("No groups in this scene.")) { name = "metadata-empty" };
        private readonly ResourceMetadataTree tree = new();

        internal ResourceMetadataTree GetTree()
        {
            return tree;
        }

        internal ResourceMetadataSidebar()
        {
            name = "metadata-sidebar";
            style.minWidth = 170;
            style.minHeight = 0;
            addFileHeader();
            addTree();
        }

        private void addFileHeader()
        {
            var header = new VisualElement();
            header.style.flexShrink = 0;
            header.style.paddingLeft = header.style.paddingRight = 7;
            header.style.paddingTop = header.style.paddingBottom = 6;
            var line = new VisualElement();
            line.style.flexDirection = FlexDirection.Row;
            line.style.alignItems = Align.Center;
            var icon = new Image { image = EditorGUIUtility.IconContent("TextAsset Icon").image, pickingMode = PickingMode.Ignore };
            icon.style.width = icon.style.height = 16;
            icon.style.marginRight = 4;
            file.style.unityFontStyleAndWeight = FontStyle.Bold;
            file.style.flexShrink = 1;
            clip(file);
            line.Add(icon);
            line.Add(file);
            header.Add(line);
            folder.style.fontSize = 10;
            folder.style.opacity = 0.75f;
            clip(folder);
            header.Add(folder);
            Add(header);
        }

        private void addTree()
        {
            empty.style.marginLeft = 8;
            empty.style.opacity = 0.75f;
            tree.style.flexGrow = 1;
            tree.style.minHeight = 0;
            Add(empty);
            Add(tree);
        }

        private static void clip(Label label)
        {
            label.style.overflow = Overflow.Hidden;
            label.style.textOverflow = TextOverflow.Ellipsis;
            label.style.whiteSpace = WhiteSpace.NoWrap;
        }

        internal void ShowFile(string path, string sourcePath)
        {
            bool draft = string.IsNullOrEmpty(path);
            string location = (draft ? sourcePath : path)?.Replace('\\', '/');
            if (!string.IsNullOrEmpty(location) && Path.IsPathRooted(location))
                location = ResourceFiles.ToAssetPath(location) ?? location;

            string name = Path.GetFileName(location);
            file.text = string.IsNullOrEmpty(name) ? ResourceEditorText.Get("Unsaved metadata") :
                draft ? ResourceEditorText.Format("{0} (new metadata)", name) : name;
            folder.text = string.IsNullOrEmpty(location) ? "" : Path.GetDirectoryName(location)?.Replace('\\', '/');
            folder.style.display = string.IsNullOrEmpty(folder.text) ? DisplayStyle.None : DisplayStyle.Flex;
            file.tooltip = folder.tooltip = location ?? file.text;
        }

        internal void ShowTree(ResourceCatalog catalog, MetadataSelection selected)
        {
            empty.style.display = catalog.groups.nodes.Count == 0 ? DisplayStyle.Flex : DisplayStyle.None;
            tree.Show(catalog, selected);
        }
    }
}
