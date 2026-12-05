using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace ResourceMetadataTool.Editor
{
    internal sealed class ResourceMetadataTree : TreeView
    {
        private enum Kind { SCENE, GROUP, ASSET }

        private sealed class Item
        {
            internal readonly Kind kind;
            internal readonly string caption;
            internal readonly MetadataSelection selection;

            internal Item(Kind kind, string caption, MetadataSelection selection)
            {
                this.kind = kind;
                this.caption = caption;
                this.selection = selection;
            }
        }

        private sealed class Row : VisualElement
        {
            private readonly Label caption = new() { pickingMode = PickingMode.Ignore };
            private readonly Label marker = new() { name = "group-marker", pickingMode = PickingMode.Ignore };

            internal Row()
            {
                style.flexDirection = FlexDirection.Row;
                style.alignItems = Align.Center;
                style.flexGrow = 1;
                style.minWidth = 0;
                caption.name = "tree-caption";
                caption.style.flexGrow = caption.style.flexShrink = 1;
                caption.style.overflow = Overflow.Hidden;
                caption.style.textOverflow = TextOverflow.Ellipsis;
                marker.style.marginLeft = 6;
                marker.style.marginRight = 5;
                marker.style.fontSize = 10;
                marker.style.opacity = 0.85f;
                Add(caption);
                Add(marker);
            }

            internal void Bind(Item item, MetadataSelection current, string markerText)
            {
                bool activeGroup = item.kind == Kind.GROUP && current.group == item.selection.group;
                caption.text = item.caption;
                tooltip = item.caption;
                marker.text = activeGroup ? markerText : "";
                marker.style.display = activeGroup ? DisplayStyle.Flex : DisplayStyle.None;
                caption.style.unityFontStyleAndWeight = activeGroup ? FontStyle.Bold : FontStyle.Normal;
                EnableInClassList("metadata-active-group", activeGroup);
            }
        }

        private readonly Dictionary<MetadataSelection, int> ids = new();
        private readonly List<int> sceneIds = new();
        private MetadataSelection current;
        private bool updating;
        private string markerText;
        internal event Action<MetadataSelection> picked;

        internal ResourceMetadataTree()
        {
            name = "metadata-tree";
            fixedItemHeight = 24;
            selectionType = SelectionType.Single;
            makeItem = createRow;
            bindItem = bindRow;
            selectionChanged += notifySelection;
        }

        private static VisualElement createRow()
        {
            return new Row();
        }

        private void bindRow(VisualElement element, int index)
        {
            ((Row)element).Bind(GetItemDataForIndex<Item>(index), current, markerText);
        }

        internal void Show(ResourceCatalog catalog, MetadataSelection selected)
        {
            updating = true;
            try
            {
                var expanded = (from pair in ids where IsExpanded(pair.Value) select pair.Key).ToArray();
                ids.Clear();
                sceneIds.Clear();
                current = selected;
                markerText = ResourceEditorText.Get(catalog.GetIsSceneCatalog() ? "Editing" : "Selected");
                SetRootItems(buildRoots(catalog));
                Rebuild();
                foreach (int scene in sceneIds) ExpandItem(scene);
                foreach (var item in expanded)
                    if (ids.TryGetValue(item, out int id)) ExpandItem(id);
            }
            finally { updating = false; }
        }

        internal void SelectNode(MetadataSelection selected, bool scroll)
        {
            updating = true;
            try { selectItem(selected, scroll); }
            finally { updating = false; }
        }

        internal bool ContainsNode(MetadataSelection node)
        {
            return ids.ContainsKey(node);
        }

        internal bool TryParent(MetadataSelection node, out MetadataSelection parent)
        {
            parent = default;
            if (!ids.TryGetValue(node, out int id)) return false;
            int parentId = viewController.GetParentId(id);
            if (parentId < 0) return false;
            parent = GetItemDataForId<Item>(parentId).selection;
            return true;
        }

        private void selectItem(MetadataSelection selected, bool scroll)
        {
            if (!ids.TryGetValue(selected, out int id)) return;
            current = selected;
            if (!selected.GetIsAsset()) ExpandItem(id);
            SetSelectionByIdWithoutNotify(new[] { id });
            RefreshItems();
            if (scroll) ScrollToItemById(id);
        }

        private List<TreeViewItemData<Item>> buildRoots(ResourceCatalog catalog)
        {
            var resources = catalog.resources.ToDictionary(getReference);
            string[] paths = catalog.groups.Paths();
            var branches = buildBranches(catalog, resources, paths, 0, paths.Length);
            if (!catalog.GetIsSceneCatalog() && branches.Count > 0) return branches;
            string scene = catalog.GetIsSceneCatalog() ? catalog.scene : ResourceMetadataImporter.NewCatalog().scene;
            return new List<TreeViewItemData<Item>> { item(Kind.SCENE, scene, default, branches) };
        }

        private static ResourceAssetReference getReference(Resource row)
        {
            return row.resource;
        }

        private List<TreeViewItemData<Item>> buildBranches(ResourceCatalog catalog,
            Dictionary<ResourceAssetReference, Resource> resources, string[] paths, int start, int end)
        {
            var branches = new List<(int priority, TreeViewItemData<Item> tree)>();
            for (int i = start; i < end;)
            {
                var node = catalog.groups.nodes[i];
                string path = paths[i];
                var children = buildBranches(catalog, resources, paths, i + 1, node.endExclusive);
                foreach (var reference in node.members)
                {
                    var row = resources[reference];
                    string caption = !string.IsNullOrEmpty(row.key) ? row.key : row.GetRuntimeKey() ?? row.assetName ?? reference.guid;
                    children.Add(item(Kind.ASSET, caption, MetadataSelection.Asset(path, reference)));
                }
                var kind = !catalog.GetIsSceneCatalog() && node.parentIndex < 0 ? Kind.SCENE : Kind.GROUP;
                branches.Add((kind == Kind.GROUP ? node.priority : 0, item(kind, node.name, MetadataSelection.Group(path), children)));
                i = node.endExclusive;
            }
            return (from branch in branches orderby branch.priority descending select branch.tree).ToList();
        }

        private TreeViewItemData<Item> item(Kind kind, string caption, MetadataSelection node, List<TreeViewItemData<Item>> children = null)
        {
            int id = ids.Count + 1;
            ids.Add(node, id);
            if (kind == Kind.SCENE) sceneIds.Add(id);
            return new TreeViewItemData<Item>(id, new Item(kind, caption, node), children);
        }

        private void notifySelection(IEnumerable<object> selected)
        {
            if (!updating && selected.FirstOrDefault() is Item item) picked?.Invoke(item.selection);
        }
    }
}
