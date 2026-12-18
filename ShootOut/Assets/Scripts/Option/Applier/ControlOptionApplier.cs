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

        internal bool ApplyResolved(Dictionary<Guid, string> paths)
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

                    paths.TryGetValue(binding.id, out string path);
                    if (binding.overridePath == path)
                    {
                        continue;
                    }

                    // 기존 프로세서와 인터랙션은 해당 입력 시스템의 소유로 둔다.
                    binding.overridePath = path;
                    map.ApplyBindingOverride(index, binding);
                    changed = true;
                }
            }

            return changed;
        }
    }
}
