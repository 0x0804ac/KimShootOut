using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.InputSystem;

namespace ShootOut.Option
{
    /* 참고: 아직 많이 미완성, 구조 바뀔 예정 */
    public sealed class OptionManager
    {
        private readonly IOptionStorage storage;

        private readonly List<IOptionModule> modules = new List<IOptionModule>();

        private OptionData data;

        public event Action<OptionData> OnOptionChanged;

        public OptionManager(
            IOptionStorage storage,
            AudioMixer audioMixer,
            InputActionAsset inputActions,
            ICameraShakeController cameraShake)
        {
            this.storage = storage;

            modules = new List<IOptionModule>()
            {
                new LanguageOptionModule(),
                new VideoOptionModule(),
                new AudioOptionModule(audioMixer),
                new ControlOptionModule(inputActions),
                new AccessibilityOptionModule(cameraShake)
            };
        }

        public void Initialize()
        {
            data = storage.Load();
            data ??= OptionDefaults.Create();

            applyAll();
            save();

            OnOptionChanged?.Invoke(data);
        }

        private void applyAll()
        {
            foreach (IOptionModule module in modules)
            {
                if (module.Validate(data))
                {
                    module.Apply(data);
                }
                else
                {
                    Debug.LogError($"Option data is invalid for {module.GetType().Name}.");
                    module.ApplyDefault(data);
                }
            }
        }

        private void save()
        {
            storage.Save(data);
        }
    }
}
