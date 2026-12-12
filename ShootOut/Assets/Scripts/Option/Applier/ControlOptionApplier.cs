using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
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
                throw new System.ArgumentNullException(nameof(validator));
            }

            if (inputActions == null)
            {
                throw new System.ArgumentNullException(nameof(inputActions));
            }

            this.validator = validator;
            this.inputActions = inputActions;
        }

        public bool TryApply(ControlOption option, out bool changed)
        {
            changed = false;

            if (!validator.IsValid(option))
            {
                return false;
            }

            // A missing ID in the saved snapshot restores the binding's defaults.
            Dictionary<Guid, InputBinding> overrides = new();
            if (option.bindingOverridesJson.Length > 0)
            {
                var bindings = (JArray)JObject.Parse(option.bindingOverridesJson)["bindings"];
                foreach (JObject entry in bindings)
                {
                    Guid id = Guid.Parse((string)entry["id"]);
                    overrides.Add(id, new InputBinding
                    {
                        overridePath = readOverride(entry, "path"),
                        overrideInteractions = readOverride(entry, "interactions"),
                        overrideProcessors = readOverride(entry, "processors")
                    });
                }
            }

            foreach (var map in inputActions.actionMaps)
            {
                var bindings = map.bindings;
                for (int i = 0; i < bindings.Count; i++)
                {
                    InputBinding current = bindings[i];
                    overrides.TryGetValue(current.id, out InputBinding desired);
                    if (current.overridePath == desired.overridePath &&
                        current.overrideInteractions == desired.overrideInteractions &&
                        current.overrideProcessors == desired.overrideProcessors)
                    {
                        continue;
                    }

                    map.ApplyBindingOverride(i, desired);
                    changed = true;
                }
            }

            return true;
        }

        private static string readOverride(JObject entry, string property)
        {
            string value = (string)entry[property];
            return value == ControlOptionValidator.NULL ? null : value;
        }
    }
}
