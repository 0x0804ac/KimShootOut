using System;
using UnityEditor.UIElements;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace ResourceMetadataTool.Editor
{
    internal sealed class ProjectAssetPicker : VisualElement
    {
        private readonly BaseField<Object> field;
        private readonly Func<Object, bool> canAdd;
        private readonly Button addButton;

        internal ProjectAssetPicker(Action<Object> addAsset)
            : this(new ObjectField(ResourceEditorText.Get("Project asset")) { objectType = typeof(Object), allowSceneObjects = false },
                hasAsset, addAsset) { }

        private static bool hasAsset(Object asset)
        {
            return asset != null;
        }

        internal ProjectAssetPicker(BaseField<Object> field, Func<Object, bool> canAdd, Action<Object> addAsset)
        {
            this.field = field;
            this.canAdd = canAdd;
            style.flexDirection = FlexDirection.Row;
            field.style.flexGrow = 1;
            field.style.minWidth = 0;
            addButton = new Button { name = "add-to-list", text = ResourceEditorText.Get("Add to List") };
            addButton.BindClick(addSelectedAsset);
            Add(field);
            Add(addButton);
            field.RegisterValueChangedCallback(onAssetChanged);
            Refresh();

            void addSelectedAsset()
            {
                addAsset(field.value);
            }
        }

        private void onAssetChanged(ChangeEvent<Object> _)
        {
            Refresh();
        }

        internal void Refresh()
        {
            addButton.SetEnabled(canAdd(field.value));
        }
    }
}
