using System;
using System.Collections.Generic;
using UnityEngine.InputSystem;

namespace ShootOut.Option
{
    public sealed class ControlOptionApplier : IOptionApplier<ControlOption>
    {
        private readonly ControlOptionValidator validator;
        private readonly InputActionAsset inputActions;

        public ControlOptionApplier(
            ControlOptionValidator validator,
            InputActionAsset inputActions)
        {
            this.validator = validator
                ?? throw new ArgumentNullException(nameof(validator));

            if (inputActions == null)
            {
                throw new ArgumentNullException(nameof(inputActions));
            }

            this.inputActions = inputActions;
        }

        public bool TryApply(ControlOption option, out bool changed)
        {
            changed = false;
            if (!validator.TryResolve(option, out Dictionary<Guid, string> paths))
            {
                return false;
            }

            changed = ApplyResolved(paths);
            return true;
        }

        internal bool ApplyResolved(Dictionary<Guid, string> overrides)
        {
            bool changed = false;

            foreach (InputActionMap map in inputActions.actionMaps)
            {
                var bindings = map.bindings;
                for (int index = 0; index < bindings.Count; index++)
                {
                    InputBinding binding = bindings[index];
                    if (binding.isComposite)
                    {
                        continue;
                    }

                    // 사용자 지정 항목이 없으면 기본 바인딩으로 복원한다.
                    overrides.TryGetValue(binding.id, out string overridePath);

                    if (binding.overridePath == overridePath)
                    {
                        continue;
                    }

                    binding.overridePath = overridePath;
                    map.ApplyBindingOverride(index, binding);

                    changed = true;
                }
            }

            return changed;
        }
    }
}
