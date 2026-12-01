using System;

namespace ShootOut.Option
{
    [Serializable]
    public sealed class AccessibilityOption
    {
        public ShakeOption shake;

        public AccessibilityOption(ShakeOption shake)
        {
            this.shake = shake;
        }
    }
}
