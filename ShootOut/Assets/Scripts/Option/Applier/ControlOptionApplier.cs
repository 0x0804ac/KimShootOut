using System;
using UnityEngine.InputSystem;

namespace ShootOut.Option
{
    public sealed class ControlOptionApplier : IOptionApplier<ControlOption>
    {
        private readonly ControlOptionValidator validator;
        private readonly InputActionAsset inputActions;

        public ControlOptionApplier(ControlOptionValidator validator, InputActionAsset inputActions)
        {
            if (validator == null)
            {
                throw new ArgumentNullException(nameof(validator));
            }

            if (inputActions == null)
            {
                throw new ArgumentNullException(nameof(inputActions));
            }

            this.validator = validator;
            this.inputActions = inputActions;
        }

        public bool TryApply(ControlOption option, out bool changed)
        {
            changed = false;

            if (!validator.TryGetOverrides(option, out var overrides))
            {
                return false;
            }

            foreach (InputActionMap map in inputActions.actionMaps)
            {
                var bindings = map.bindings;

                for (int i = 0; i < bindings.Count; i++)
                {
                    InputBinding current = bindings[i];

                    overrides.TryGetValue(current.id, out string path);

                    if (current.overridePath == path &&
                        current.overrideInteractions == null &&
                        current.overrideProcessors == null)
                    {
                        continue;
                    }

                    map.ApplyBindingOverride(i, new InputBinding
                    {
                        overridePath = path
                    });

                    changed = true;
                }
            }

            return true;
        }
    }
}
