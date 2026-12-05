using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine.UIElements;

namespace ResourceMetadataTool.Editor
{
    internal sealed class LegacyScenePicker : VisualElement
    {
        private readonly ResourceCatalog source;
        private readonly Action<ResourceCatalog, MetadataSelection> open;
        private readonly VisualElement choices = new();
        private readonly Button edit;
        private readonly Dictionary<string, Dictionary<ResourceAssetReference, string>> byScene = new(StringComparer.Ordinal);
        private MetadataSelection selected;
        private string scene;

        internal LegacyScenePicker(ResourceCatalog source, Action<ResourceCatalog, MetadataSelection> open)
        {
            this.source = source;
            this.open = open;
            edit = new Button { name = "edit-legacy-selection" };
            edit.BindClick(OpenSelection);
            Add(new Label(ResourceEditorText.Get("Open this scene as a new metadata file to edit it.")) { style = { whiteSpace = WhiteSpace.Normal } });
            Add(choices);
            Add(edit);
        }

        internal bool GetNeedsOwnerChoice()
        {
            return choices.childCount > 0;
        }

        internal bool GetHasSelectedChild()
        {
            return selected.GetIsAsset() || (!string.IsNullOrEmpty(selected.group) && selected.group != scene);
        }

        internal void Show(MetadataSelection selection)
        {
            selected = selection;
            string address = string.IsNullOrEmpty(selected.group) ? ResourceMetadataImporter.NewCatalog().scene : selected.group.Split('/')[0];
            if (scene != address) showOwners(address);
            edit.text = ResourceEditorText.Get(selected.GetIsAsset() ? "Edit asset" : GetHasSelectedChild() ? "Edit group" : "Edit scene");
        }

        internal void OpenSelection()
        {
            var converted = LegacySceneImport.Convert(source, scene, byScene[scene], selected, out var destination);
            open(converted, destination);
        }

        private void showOwners(string address)
        {
            scene = address;
            choices.Clear();
            if (!byScene.TryGetValue(scene, out var owners)) byScene.Add(scene, owners = new());
            var memberships = LegacySceneImport.Memberships(source, scene);
            foreach (var row in source.resources)
            {
                var id = row.resource;
                if (!memberships.TryGetValue(id, out var paths) || paths.Count < 2) continue;
                if (!owners.ContainsKey(id)) owners.Add(id, paths[0]);
                var group = new DropdownField(ResourceEditorText.Format("Owning group for {0}", row.GetRuntimeKey() ?? row.assetName ?? id.guid),
                    paths, paths.IndexOf(owners[id]));
                group.RegisterValueChangedCallback(selectOwner);
                choices.Add(group);

                void selectOwner(ChangeEvent<string> change)
                {
                    owners[id] = change.newValue;
                }
            }
        }
    }
}
