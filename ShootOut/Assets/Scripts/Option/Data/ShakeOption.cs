using System;

namespace ShootOut.Option
{
    [Serializable]
    public sealed class ShakeOption
    {
        public float cameraShakeIntensity;

        public ShakeOption(float cameraShakeIntensity = 1f)
        {
            this.cameraShakeIntensity = cameraShakeIntensity;
        }
    }
}
