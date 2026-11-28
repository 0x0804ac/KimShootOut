using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace ShootOut.Preferences
{
    public enum ERebindResult
    {
        Unchanged,
        Changed,
        Conflict,
        Invalid
    }

    // 현재는 키보드만 사용한다.
    public sealed class ControlsBindings
    {
        private const string KEYBOARD = "Keyboard";

        private readonly InputActionAsset actions;
        private readonly List<ControlsBindingData> defaults = new List<ControlsBindingData>();

        public ControlsBindings(InputActionAsset actions)
        {
            this.actions = actions;
            foreach (InputAction action in actions.FindActionMap("Gameplay", true).actions)
            {
                foreach (InputBinding binding in action.bindings)
                {
                    if (binding.groups == KEYBOARD || isKeyboardPath(binding.path))
                    {
                        defaults.Add(new ControlsBindingData
                        {
                            actionId = action.id.ToString(),
                            bindingId = binding.id.ToString(),
                            controlPath = binding.path
                        });
                    }
                }
            }
        }

        public InputActionAsset GetActions()
        {
            return actions;
        }

        public string GetActionName(ControlsBindingData binding)
        {
            return actions.FindAction(binding.actionId, true).name;
        }

        //기본 키 목록에 사용자의 변경 사항이 반영된 결과 목록
        public List<ControlsBindingData> Expand(List<ControlsBindingData> saved)
        {
            List<ControlsBindingData> result = new List<ControlsBindingData>();
            foreach (ControlsBindingData slot in defaults)
            {
                ControlsBindingData prior = saved?.Find(b => b != null &&
                b.actionId == slot.actionId &&
                b.bindingId == slot.bindingId);
                result.Add(new ControlsBindingData
                {
                    actionId = slot.actionId,
                    bindingId = slot.bindingId,
                    controlPath = prior == null ? slot.controlPath : prior.controlPath
                });
            }

            return result;
        }

        public List<ControlsBindingData> GetOverrides(List<ControlsBindingData> bindings)
        {
            return bindings.Where(b => defaults.Any(d => d.bindingId == b.bindingId &&
                !sameKey(d.controlPath, b.controlPath))).ToList();
        }

        public static bool HasError(List<ControlsBindingData> bindings, ControlsBindingData slot)
        {
            return !isUsableKey(slot.controlPath) ||
                bindings.Any(other => other != slot && sameKey(other.controlPath, slot.controlPath));
        }

        // 충돌 검사 후에 변경이 진행된다.
        public static ERebindResult TryRebind(List<ControlsBindingData> bindings, ControlsBindingData target,
            string path, out ControlsBindingData conflict)
        {
            conflict = null;

            if (!bindings.Contains(target) || !isUsableKey(path))
            {
                return ERebindResult.Invalid;
            }

            if (sameKey(target.controlPath, path))
            {
                return ERebindResult.Unchanged;
            }

            conflict = bindings.Find(other => other != target && sameKey(other.controlPath, path));
            if (conflict != null)
            {
                return ERebindResult.Conflict;
            }

            target.controlPath = path;
            return ERebindResult.Changed;
        }

        public void Apply(List<ControlsBindingData> bindings)
        {
            foreach (ControlsBindingData binding in bindings)
            {
                InputAction action = actions.FindAction(binding.actionId, true);
                int index = action.bindings.IndexOf(b => b.id.ToString() == binding.bindingId);
                if (index < 0)
                {
                    throw new InvalidOperationException($"Unknown binding: {binding.bindingId}");
                }

                action.ApplyBindingOverride(index, isUsableKey(binding.controlPath) ? binding.controlPath : "");
            }
        }

        private static bool sameKey(string a, string b)
        {
            return string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
        }

        private static bool isKeyboardPath(string path)
        {
            return path != null &&
                path.StartsWith(PreferencesConstants.PATH_KEYBOARD, StringComparison.OrdinalIgnoreCase) &&
                path.Length > PreferencesConstants.PATH_KEYBOARD.Length;
        }

        private static bool isUsableKey(string path)
        {
            if (!isKeyboardPath(path))
            {
                return false;
            }

            string keyName = path[PreferencesConstants.PATH_KEYBOARD.Length..];
            return Keyboard.current == null || Keyboard.current.TryGetChildControl<KeyControl>(keyName) != null;
        }
    }
}
