using System;

namespace ShootOut.Option
{
    [Serializable]
    public sealed class ControlOption
    {
        public string bindingOverridesJson;

        public ControlOption(string bindingOverridesJson = "")
        {
            this.bindingOverridesJson = bindingOverridesJson;
        }
    }
}
