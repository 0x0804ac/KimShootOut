using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Search;
using UnityEngine;
using UnityEngine.Search;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;
using SearchObjectField = UnityEditor.Search.ObjectField;

namespace ResourceMetadataTool.Editor
{
    internal sealed class RelatedSceneList : VisualElement
    {
        private readonly SearchObjectField field = new(ResourceEditorText.Get("Related scene metadata")) {
            name = "related-scene-picker", objectType = typeof(TextAsset) };
        private readonly VisualElement rows = new() { name = "related-scene-list" };
        private readonly ProjectSceneMetadata project = new();
        private readonly ProjectAssetPicker picker;
        private ResourceCatalog scene;
        private string fileGuid;

        internal event Action<IEnumerable<string>> changed;

        internal RelatedSceneList()
        {
            picker = new ProjectAssetPicker(field, canAdd, add);
            field.RegisterCallback<AttachToPanelEvent>(onAttach);
            field.RegisterCallback<DetachFromPanelEvent>(onDetach);
            Add(picker);
            Add(rows);
        }

        private void onAttach(AttachToPanelEvent _)
        {
            startSearch();
        }

        private void onDetach(DetachFromPanelEvent _)
        {
            releaseSearch();
        }

        private void startSearch()
        {
            field.searchContext = project.CreateSearch();
            field.searchViewState = new SearchViewState(field.searchContext, SearchViewFlags.ListView) {
                excludeClearItem = true, hideTabs = true, windowTitle = new GUIContent(field.label) };
        }

        private void releaseSearch()
        {
            field.searchViewState = null;
            field.searchContext?.Dispose();
            field.searchContext = null;
        }

        internal void Show(ResourceCatalog catalog, string guid)
        {
            scene = catalog;
            fileGuid = guid;
            refresh();
        }

        internal void ProjectChanged()
        {
            project.Invalidate();
            if (panel != null && scene != null) refresh();
        }

        private bool canAdd(Object asset)
        {
            return tryGetLink(asset, out _);
        }

        private bool tryGetLink(Object asset, out string address)
        {
            address = null;
            if (scene == null || !ProjectSceneMetadata.TryGetAddress(asset, out address)) return false;
            return ResourceFiles.GuidAt(AssetDatabase.GetAssetPath(asset)) != fileGuid &&
                address != scene.scene && !scene.relatedScenes.Contains(address);
        }

        private void add(Object asset)
        {
            if (!tryGetLink(asset, out string address)) return;
            field.SetValueWithoutNotify(null);
            changed?.Invoke(scene.relatedScenes.Append(address));
        }

        private void remove(string address)
        {
            changed?.Invoke(scene.relatedScenes.Where(isOtherScene));

            bool isOtherScene(string value)
            {
                return value != address;
            }
        }

        private void refresh()
        {
            picker.Refresh();
            rows.Clear();
            foreach (string address in scene.relatedScenes) rows.Add(createRow(address));
        }

        private VisualElement createRow(string address)
        {
            string path = project.PathFor(address);
            var row = new VisualElement();
            row.style.flexDirection = FlexDirection.Row;
            row.style.alignItems = Align.Center;
            var caption = new Label(path == null ? address : address + "   ·   " + Path.GetFileName(path)) {
                name = "related-scene-address", tooltip = path ?? address };
            caption.style.flexGrow = caption.style.flexShrink = 1;
            caption.style.whiteSpace = WhiteSpace.Normal;
            row.Add(caption);
            var removeButton = new Button { name = "remove-related-scene", text = "×",
                tooltip = ResourceEditorText.Format("Remove {0} from related scenes", address) };
            removeButton.BindClick(remove, address);
            row.Add(removeButton);
            return row;
        }
    }
}
