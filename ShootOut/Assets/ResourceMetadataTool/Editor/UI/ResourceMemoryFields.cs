using System;
using System.Collections.Generic;
using UnityEngine.UIElements;

namespace ResourceMetadataTool.Editor
{
    internal sealed class ResourceMemoryFields : VisualElement
    {
        private readonly DropdownField unit;
        private readonly Label size;

        internal event Action<string> unitChanged;

        internal ResourceMemoryFields()
        {
            var units = new List<string> { ResourceSize.MB, ResourceSize.GB };
            unit = new DropdownField(ResourceEditorText.Get("Memory display unit"), units, 0);
            unit.RegisterValueChangedCallback(onUnitChanged);
            size = new Label
            {
                tooltip = ResourceEditorText.Get("CPU uses the native sizes of the asset and its dependencies. GPU is an estimate of their graphics allocations.")
            };
            size.style.whiteSpace = WhiteSpace.Normal;
            Add(unit);
            Add(size);
        }

        private void onUnitChanged(ChangeEvent<string> change)
        {
            unitChanged?.Invoke(change.newValue);
        }

        internal void Show(Resource row, string note = null)
        {
            unit.SetValueWithoutNotify(row.memoryUnit);
            if (!row.hasLoadMemory)
            {
                size.text = ResourceEditorText.Get("Load memory has not been measured.");
                if (!string.IsNullOrEmpty(note))
                    size.text += " · " + note;
                return;
            }
            string source = row.measuredInPlayMode
                ? ResourceEditorText.Get("loaded in Play mode") : ResourceEditorText.Get("loaded in the Editor");
            size.text = ResourceEditorText.Format("CPU budget {0} {2} · GPU estimate {1} {2} · {3}",
                ResourceSize.FormatDisplay(row.loadMemory.cpuBytes, row.memoryUnit),
                ResourceSize.FormatDisplay(row.loadMemory.gpuBytes, row.memoryUnit), row.memoryUnit, source);
        }
    }
}
