using System;
using System.Collections.Generic;
using UnityEngine.UIElements;

namespace ResourceMetadataTool.Editor
{
    internal sealed class ResourceAddressableFields : VisualElement
    {
        private readonly TextField address;
        private readonly TextField label;
        private readonly DropdownField group;
        private readonly Label loadKey;
        private string currentGroup;

        internal event Action<string, string, string> changed;

        internal ResourceAddressableFields(bool groupsAvailable)
        {
            address = new TextField(ResourceEditorText.Get("File address"))
            {
                name = "file-address",
                tooltip = ResourceEditorText.Get("The main asset and its sub-assets share this parent address.")
            };
            label = new TextField(ResourceEditorText.Get("Label"))
            {
                tooltip = ResourceEditorText.Get("Labels entered for the same file are applied to its parent Addressables entry.")
            };
            group = new DropdownField(ResourceEditorText.Get("Addressables group"))
            {
                formatListItemCallback = formatGroup,
                formatSelectedValueCallback = formatGroup
            };
            group.SetEnabled(groupsAvailable);
            loadKey = new Label();
            loadKey.style.whiteSpace = WhiteSpace.Normal;
            Add(address);
            Add(label);
            Add(group);
            Add(loadKey);

            address.RegisterValueChangedCallback(onFieldChanged);
            label.RegisterValueChangedCallback(onFieldChanged);
            group.RegisterValueChangedCallback(onFieldChanged);
        }

        private void onFieldChanged(ChangeEvent<string> _)
        {
            changed?.Invoke(address.value, label.value, group.value);
        }

        internal void Show(Resource row, string activeGroup, List<string> choices)
        {
            address.SetValueWithoutNotify(row.address ?? "");
            label.SetValueWithoutNotify(row.label ?? "");
            currentGroup = activeGroup;
            if (!string.IsNullOrEmpty(row.group) && !choices.Contains(row.group))
                choices.Add(row.group);
            group.choices = choices;
            group.SetValueWithoutNotify(row.group ?? "");
            ShowLoadKey(row);
        }

        internal void ShowLoadKey(Resource row)
        {
            string key = row.GetRuntimeKey();
            if (!string.IsNullOrEmpty(key)) loadKey.text = ResourceEditorText.Format("Applied load key  {0}", key);
            else loadKey.text = row.hasLoadMemory ? ResourceEditorText.Get("Save with Addressables sync enabled or move this asset into a Resources folder to load it at runtime.") : "";
        }

        private string formatGroup(string value)
        {
            if (!string.IsNullOrEmpty(value))
                return value;
            return string.IsNullOrEmpty(currentGroup)
                ? ResourceEditorText.Get("Use the default group for new entries")
                : ResourceEditorText.Format("Keep current group ({0})", currentGroup);
        }
    }
}
