namespace ShootOut.Option
{
    public interface ICameraShakeController
    {
        void SetIntensity(float intensity);
    }

    public sealed class AccessibilityOptionModule : IOptionModule
    {
        private const float CAMERA_SHAKE_MIN_INTENSITY = 0f;
        private const float CAMERA_SHAKE_MAX_INTENSITY = 1f;

        private readonly ICameraShakeController cameraShake;

        public AccessibilityOptionModule(ICameraShakeController cameraShake)
        {
            /*
            if (cameraShake == null)
            {
                throw new System.ArgumentNullException(nameof(cameraShake));
            }
            */
            this.cameraShake = cameraShake;
        }

        public bool Validate(OptionData data)
        {
            return data.accessibility != null &&
                   data.accessibility.shake != null &&
                   data.accessibility.shake.cameraShakeIntensity >= CAMERA_SHAKE_MIN_INTENSITY &&
                   data.accessibility.shake.cameraShakeIntensity <= CAMERA_SHAKE_MAX_INTENSITY;
        }

        public void Apply(OptionData data)
        {
            cameraShake.SetIntensity(data.accessibility.shake.cameraShakeIntensity);
        }

        public void ApplyDefault(OptionData data)
        {
            cameraShake.SetIntensity(CAMERA_SHAKE_MAX_INTENSITY);
        }
    }
}
