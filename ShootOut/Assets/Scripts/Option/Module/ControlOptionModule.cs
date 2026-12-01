using UnityEngine;
using UnityEngine.InputSystem;

namespace ShootOut.Option
{
    public sealed class ControlOptionModule : IOptionModule
    {
        private readonly InputActionAsset inputActions;

        public ControlOptionModule(InputActionAsset inputActions)
        {
            /*
            if (inputActions == null)
            {
                throw new System.ArgumentNullException(nameof(inputActions));
            }
            */
            this.inputActions = inputActions;
        }

        public bool Validate(OptionData data)
        {
            return data.control != null &&
                !string.IsNullOrEmpty(data.control.bindingOverridesJson);
        }

        public void Apply(OptionData data)
        {
            if (inputActions == null)
            {
                Debug.LogWarning("Input action asset is null.");
                return;
            }

            inputActions.LoadBindingOverridesFromJson(data.control.bindingOverridesJson);
        }

        public void ApplyDefault(OptionData data)
        {
            if (inputActions == null)
            {
                Debug.LogWarning("Input action asset is null.");
                return;
            }

            inputActions.RemoveAllBindingOverrides();
            Apply(data);
        }
        /*
        ControlOption 갱신 방법 메모
        public void SaveJson(ControlOption option)
        {
            string json = inputActions.SaveBindingOverridesAsJson();
            option.bindingOverridesJson = json;
        }
        */
    }
}
