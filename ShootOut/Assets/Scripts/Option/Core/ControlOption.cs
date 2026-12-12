using System;

namespace ShootOut.Option
{
    [Serializable]
    public sealed class ControlOption : IOption
    {
        public string bindingOverridesJson;

        public ControlOption(ControlOption original)
        {
            bindingOverridesJson = original.bindingOverridesJson;
        }

        public ControlOption(string bindingOverridesJson = "")
        {
            this.bindingOverridesJson = bindingOverridesJson;
        }
    }
}
