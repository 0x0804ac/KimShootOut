using System;
using System.Collections.Generic;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace ResourceMetadataTool.Editor
{
    internal sealed class ResourceSceneFields : VisualElement
    {
        private readonly TextField address = new(ResourceEditorText.Get("Scene address")) { name = "scene-address", isDelayed = true };
        private readonly RelatedSceneList related = new();
        internal event Action<string> addressChanged;
        internal event Action<IEnumerable<string>> relatedChanged;
        internal event Action addGroup;

        internal ResourceSceneFields()
        {
            Add(address);
            Add(related);
            var addGroup = new Button { name = "add-group", text = ResourceEditorText.Get("Add group") };
            addGroup.BindClick(requestAddGroup);
            Add(addGroup);
            address.RegisterValueChangedCallback(onAddressChanged);
            related.changed += onRelatedScenesChanged;
        }

        private void requestAddGroup()
        {
            this.addGroup?.Invoke();
        }

        private void onAddressChanged(ChangeEvent<string> change)
        {
            addressChanged?.Invoke(change.newValue);
        }

        private void onRelatedScenesChanged(IEnumerable<string> values)
        {
            relatedChanged?.Invoke(values);
        }

        internal void Show(ResourceCatalog catalog, string fileGuid)
        {
            address.SetValueWithoutNotify(catalog.scene);
            related.Show(catalog, fileGuid);
        }

        internal void ProjectChanged()
        {
            related.ProjectChanged();
        }
    }

    internal sealed class ResourceGroupFields : VisualElement
    {
        private readonly TextField title = new(ResourceEditorText.Get("Group name")) { name = "group-name", isDelayed = true };
        private readonly IntegerField priority = new(ResourceEditorText.Get("Group priority")) { name = "group-priority",
            tooltip = ResourceEditorText.Get("Higher priorities load first and are evicted last.") };
        internal event Action<string> nameChanged;
        internal event Action<int> priorityChanged;
        internal event Action removeRequested;
        internal event Action importLocalFile;

        internal ResourceGroupFields(Action<Object> addAsset)
        {
            Add(title);
            Add(priority);
            Add(new ProjectAssetPicker(addAsset));
            this.AddManipulator(new ContextualMenuManipulator(buildFileMenu));
            var removeGroup = new Button { name = "remove-group", text = ResourceEditorText.Get("Remove group") };
            removeGroup.BindClick(requestRemove);
            Add(removeGroup);
            title.RegisterValueChangedCallback(onNameChanged);
            priority.RegisterValueChangedCallback(onPriorityChanged);
        }

        private void requestImport(DropdownMenuAction _)
        {
            importLocalFile?.Invoke();
        }

        private void buildFileMenu(ContextualMenuPopulateEvent menu)
        {
            menu.menu.AppendAction(ResourceEditorText.Get("Add Local File"), requestImport);
        }

        private void requestRemove()
        {
            removeRequested?.Invoke();
        }

        private void onNameChanged(ChangeEvent<string> change)
        {
            nameChanged?.Invoke(change.newValue);
        }

        private void onPriorityChanged(ChangeEvent<int> change)
        {
            priorityChanged?.Invoke(change.newValue);
        }

        internal void Show(ResourceGroupNode group)
        {
            title.SetValueWithoutNotify(group.name);
            priority.SetValueWithoutNotify(group.priority);
        }
    }
}
