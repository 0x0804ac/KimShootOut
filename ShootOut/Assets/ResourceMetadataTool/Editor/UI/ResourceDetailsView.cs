using System;
using System.IO;
using UnityEditor.UIElements;
using UnityEngine.UIElements;
using System.Collections.Generic;
using Object = UnityEngine.Object;

namespace ResourceMetadataTool.Editor
{
    internal sealed class ResourceDetailsView : VisualElement
    {
        private readonly VisualElement form = new VisualElement();
        private readonly HelpBox missingAsset = new HelpBox(
            ResourceEditorText.Get("This asset could not be found in the project."), HelpBoxMessageType.Warning);
        private readonly TextField folder = new TextField(ResourceEditorText.Get("Asset folder"))
        {
            name = "asset-folder", isDelayed = true
        };
        private readonly TextField assetName = new TextField(ResourceEditorText.Get("Asset name"))
        {
            name = "asset-name", isDelayed = true,
            tooltip = ResourceEditorText.Get("Enter the name without the extension. Changing it also renames the file in the project.")
        };
        private readonly TextField extension = new TextField(ResourceEditorText.Get("File extension"))
        {
            name = "file-extension", isReadOnly = true, tooltip = ResourceEditorText.Get("The file extension of the asset.")
        };
        private readonly TextField assetType = new TextField(ResourceEditorText.Get("Asset type"))
        {
            isReadOnly = true, tooltip = ResourceEditorText.Get("The Unity object type of the selected asset.")
        };
        private readonly ObjectField asset = new(ResourceEditorText.Get("Project asset")) {
            name = "assigned-asset", objectType = typeof(Object), allowSceneObjects = false };
        private readonly TextField key = new(ResourceEditorText.Get("Resource key")) { name = "resource-key", isDelayed = true };
        private readonly DropdownField owner = new(ResourceEditorText.Get("Owning group")) { name = "asset-group" };
        private readonly DropdownField priorityMode = new(ResourceEditorText.Get("Priority mode"),
            new List<string> { ResourceEditorText.Get("Static"), ResourceEditorText.Get("Dynamic") }, 0) { name = "priority-mode" };
        private readonly IntegerField priority = new(ResourceEditorText.Get("Priority")) { name = "asset-priority" };
        private readonly TextField function = new(ResourceEditorText.Get("Priority function")) { name = "priority-function", isDelayed = true,
            tooltip = ResourceEditorText.Get("Enter the name registered with ResourceManager.RegisterPriorityFunction.") };
        private string boundGuid;
        private readonly ResourceMemoryFields memory = new ResourceMemoryFields();
        private readonly ResourceAddressableFields addressables;

        internal event Action<Object> assetChanged;
        internal event Action<string> ownerChanged;
        internal event Action<string> keyChanged;
        internal event Action<ResourcePriorityMode> modeChanged;
        internal event Action<string> functionChanged;
        internal event Action<string, string> folderChanged;
        internal event Action<string, string> nameChanged;
        internal event Action<int> priorityChanged;
        internal event Action removeRequested;

        internal ResourceMemoryFields GetMemory()
        {
            return memory;
        }

        internal ResourceAddressableFields GetAddressables()
        {
            return addressables;
        }

        internal ResourceDetailsView(bool groupsAvailable)
        {
            addressables = new ResourceAddressableFields(groupsAvailable);
            buildForm();
            registerFieldEvents();
        }

        private void buildForm()
        {
            form.style.marginLeft = 8;
            form.style.marginRight = 8;
            Add(form);
            form.Add(missingAsset);
            form.Add(asset);
            form.Add(key);
            form.Add(owner);
            form.Add(folder);
            form.Add(assetName);
            form.Add(extension);
            form.Add(assetType);
            form.Add(priorityMode);
            form.Add(priority);
            form.Add(function);
            form.Add(memory);
            form.Add(addressables);
            var remove = new Button { text = ResourceEditorText.Get("Remove from List") };
            remove.BindClick(requestRemove);
            form.Add(remove);
        }

        private void requestRemove()
        {
            removeRequested?.Invoke();
        }

        private void registerFieldEvents()
        {
            owner.RegisterValueChangedCallback(onOwnerChanged);
            asset.RegisterValueChangedCallback(onAssetChanged);
            key.RegisterValueChangedCallback(onKeyChanged);
            priorityMode.RegisterValueChangedCallback(onModeChanged);
            function.RegisterValueChangedCallback(onFunctionChanged);
            folder.RegisterValueChangedCallback(onFolderChanged);
            assetName.RegisterValueChangedCallback(onNameChanged);
            priority.RegisterValueChangedCallback(onPriorityChanged);
        }

        private void onOwnerChanged(ChangeEvent<string> change)
        {
            ownerChanged?.Invoke(change.newValue);
        }

        private void onAssetChanged(ChangeEvent<Object> change)
        {
            assetChanged?.Invoke(change.newValue);
        }

        private void onKeyChanged(ChangeEvent<string> change)
        {
            keyChanged?.Invoke(change.newValue);
        }

        private void onModeChanged(ChangeEvent<string> _)
        {
            modeChanged?.Invoke((ResourcePriorityMode)priorityMode.index);
        }

        private void onFunctionChanged(ChangeEvent<string> change)
        {
            functionChanged?.Invoke(change.newValue);
        }

        private void onFolderChanged(ChangeEvent<string> change)
        {
            folderChanged?.Invoke(boundGuid, change.newValue);
        }

        private void onNameChanged(ChangeEvent<string> change)
        {
            nameChanged?.Invoke(boundGuid, change.newValue);
        }

        private void onPriorityChanged(ChangeEvent<int> change)
        {
            priorityChanged?.Invoke(change.newValue);
        }

        internal void ShowPriority(Resource row)
        {
            priorityMode.SetValueWithoutNotify(priorityMode.choices[(int)row.priorityMode]);
            function.SetValueWithoutNotify(row.priorityFunction ?? "");
            priority.style.display = row.priorityMode == ResourcePriorityMode.STATIC ? DisplayStyle.Flex : DisplayStyle.None;
            function.style.display = row.priorityMode == ResourcePriorityMode.DYNAMIC ? DisplayStyle.Flex : DisplayStyle.None;
            priority.SetValueWithoutNotify(row.priority);
        }

        internal void ShowOwner(string group, List<string> choices)
        {
            owner.choices = choices;
            owner.SetValueWithoutNotify(group);
        }

        internal void ShowAsset(Resource row, Object current, bool editable, string measurementNote)
        {
            boundGuid = row.resource.guid;
            string path = row.assetPath;
            asset.SetValueWithoutNotify(current);
            key.SetValueWithoutNotify(row.key);
            ShowPriority(row);
            missingAsset.style.display = current != null ? DisplayStyle.None : DisplayStyle.Flex;
            folder.SetValueWithoutNotify(string.IsNullOrEmpty(path) ? "" : Path.GetDirectoryName(path)?.Replace('\\', '/'));
            folder.tooltip = path;
            folder.isReadOnly = assetName.isReadOnly = !editable;
            string name = row.assetName;
            if (row.resource.localFileId != 0 || string.IsNullOrEmpty(name))
                name = string.IsNullOrEmpty(path) ? "" : ResourceFiles.FileStem(path);
            assetName.SetValueWithoutNotify(name);
            extension.SetValueWithoutNotify(row.fileExtension);
            assetType.SetValueWithoutNotify(row.assetType);
            memory.Show(row, measurementNote);
        }
    }
}
