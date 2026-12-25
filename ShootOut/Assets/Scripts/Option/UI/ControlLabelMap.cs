using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Localization;

namespace ShootOut.Option
{
    [CreateAssetMenu(
        fileName = "ControlLabelMap",
        menuName = "ShootOut/Option/Control Label Map")]
    public sealed class ControlLabelMap : ScriptableObject
    {
        [Serializable]
        private sealed class Entry
        {
            public InputActionReference actionReference;
            public LocalizedString label = new();
        }

        [SerializeField]
        private Entry[] entries = Array.Empty<Entry>();

        public bool TryGetLabel(
            InputAction action,
            out LocalizedString label)
        {
            label = null;

            if (action == null)
            {
                return false;
            }

            // 추후에 항목이 많아지면 순차 탐색 대신 Dictionary<Guid, LocalizedString>을 사용한다.
            foreach (Entry entry in entries)
            {
                if (entry == null ||
                    entry.actionReference == null ||
                    entry.label == null ||
                    entry.label.IsEmpty)
                {
                    continue;
                }

                InputAction target = entry.actionReference.action;

                if (target != null && target.id == action.id)
                {
                    label = entry.label;
                    return true;
                }
            }

            return false;
        }
    }
}
