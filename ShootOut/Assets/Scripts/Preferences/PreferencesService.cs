using System;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.Localization.Tables;

namespace ShootOut.Preferences
{
    public enum EApplyResult
    {
        Success,
        Busy,
        InvalidKeys,
        InvalidPreferences,
        DisplayRejected
    }

    // 확정값을 소유한다. 화면 및 파일 적용은 한 번에 하나씩 실행하고 편집본은 실패 후에도 호출자가 소유한다.
    public sealed class PreferencesService
    {
        private const string TABLE = "KSO Client Settings";

        private readonly PreferencesStore store;
        private readonly ControlsBindings controls;
        private PreferencesData current;
        private StringTable strings;
        private bool busy;

        public event Action Changed;

        public PreferencesService(PreferencesStore store, ControlsBindings controls)
        {
            this.store = store;
            this.controls = controls;
        }

        public async Task InitializeAsync()
        {
            await LocalizationSettings.InitializationOperation.Task;
            DisplayOptions monitor = DisplayOptions.ReadMonitor();
            PreferencesData defaults = new PreferencesData
            {
                video = monitor.CreateDefaults()
            };
            ELoadResult load = store.TryLoad(defaults, out PreferencesData data);
            if (load == ELoadResult.InvalidJson || load == ELoadResult.UnsupportedVersion)
            {
                Debug.LogWarning($"Using default preferences: {load}.");
            }

            data.language ??= defaults.language;
            data.video ??= defaults.video;
            data.audio ??= defaults.audio;
            data.controls ??= defaults.controls;
            data.accessibility ??= defaults.accessibility;
            data.controls.controlsBindings = controls.Expand(data.controls.controlsBindings);
            data.audio.musicVolumePercent = Mathf.Clamp(
                data.audio.musicVolumePercent,
                PreferencesConstants.PREFERENCES_SLIDER_MIN,
                PreferencesConstants.PREFERENCES_SLIDER_MAX);
            data.audio.soundEffectVolumePercent = Mathf.Clamp(
                data.audio.soundEffectVolumePercent,
                PreferencesConstants.PREFERENCES_SLIDER_MIN,
                PreferencesConstants.PREFERENCES_SLIDER_MAX);
            data.accessibility.screenShakePercent = Mathf.Clamp(
                data.accessibility.screenShakePercent,
                PreferencesConstants.PREFERENCES_SLIDER_MIN,
                PreferencesConstants.PREFERENCES_SLIDER_MAX);

            Locale locale = findLocale(data.language.localeCode);
            if (locale == null)
            {
                locale = findLocale(PreferencesConstants.LOCALE_CODE_KOREAN);
                if (locale == null)
                {
                    throw new InvalidOperationException("The Korean default Locale is missing.");
                }
            }

            data.language.localeCode = locale.Identifier.Code;
            await setLanguageAsync(locale);
            controls.Apply(data.controls.controlsBindings);
            current = data;
            bool applied = await TryRefreshDisplayAsync();
            if (!applied && data.video.displayMode == EDisplayMode.ExclusiveFullscreen)
            {
                // 독점 모드 요청을 드라이버가 거부해도 메뉴에 접근해 다른 모드를 선택할 수 있어야 한다.
                data.video.displayMode = EDisplayMode.Borderless;
                applied = await TryRefreshDisplayAsync();
            }

            if (!applied)
            {
                Debug.LogWarning("The display rejected the startup preferences.");
            }
        }

        public ControlsBindings GetControls()
        {
            return controls;
        }

        public string GetText(string key)
        {
            return strings.GetEntry(key)?.LocalizedValue ?? key;
        }

        public int GetVolume(EAudioChannel channel)
        {
            return channel == EAudioChannel.Music ? current.audio.musicVolumePercent : current.audio.soundEffectVolumePercent;
        }

        public float GetScreenShakeScale()
        {
            return (float)current.accessibility.screenShakePercent / PreferencesConstants.PREFERENCES_SLIDER_MAX;
        }

        public bool NeedsKeyRepair()
        {
            return current.controls.controlsBindings.Any(slot => ControlsBindings.HasError(current.controls.controlsBindings, slot));
        }

        public PreferencesData CreateDraft()
        {
            PreferencesData draft = current.Copy();
            DisplayOptions.ReadMonitor().ResolveActive(draft.video);
            return draft;
        }

        // 모니터 교체 시 지원 가능한 값만 임시 적용한다. 원래 선택과 파일은 명시적으로 적용할 때 갱신한다.
        public async Task<bool> TryRefreshDisplayAsync()
        {
            if (busy)
            {
                return false;
            }

            busy = true;
            try
            {
                DisplayOptions monitor = DisplayOptions.ReadMonitor();
                VideoPreferencesData effective = current.Copy().video;
                monitor.ResolveActive(effective);
                return await monitor.TryApplyAsync(effective);
            }
            finally
            {
                busy = false;
            }
        }

        public async Task<EApplyResult> TryApplyAsync(PreferencesData draft)
        {
            if (busy)
            {
                return EApplyResult.Busy;
            }

            busy = true;
            try
            {
                return await commitAsync(draft);
            }
            finally
            {
                busy = false;
            }
        }

        private async Task<EApplyResult> commitAsync(PreferencesData draft)
        {
            if (draft?.language == null || draft.video == null || draft.audio == null ||
                draft.controls == null || draft.accessibility == null || draft.schemaVersion != PreferencesData.SCHEMA_VERSION)
            {
                return EApplyResult.InvalidPreferences;
            }

            PreferencesData next = draft.Copy();
            next.controls.controlsBindings = controls.Expand(next.controls.controlsBindings);
            if (next.controls.controlsBindings
                .Any(slot => ControlsBindings.HasError(next.controls.controlsBindings, slot)))
            {
                return EApplyResult.InvalidKeys;
            }

            Locale locale = findLocale(next.language.localeCode);
            if (locale == null ||
                !isValidPercent(next.audio.musicVolumePercent) ||
                !isValidPercent(next.audio.soundEffectVolumePercent) ||
                !isValidPercent(next.accessibility.screenShakePercent))
            {
                return EApplyResult.InvalidPreferences;
            }

            DisplayOptions monitor = DisplayOptions.ReadMonitor();
            monitor.ResolveActive(next.video);
            var (mode, size, rate) = DisplayOptions.Capture();
            Locale previousLocale = LocalizationSettings.SelectedLocale;
            StringTable previousStrings = strings;
            bool displayRequested = false;
            bool saved = false;
            try
            {
                await setLanguageAsync(locale);
                controls.Apply(next.controls.controlsBindings);
                displayRequested = true;
                if (!await monitor.TryApplyAsync(next.video))
                {
                    return EApplyResult.DisplayRejected;
                }

                PreferencesData file = next.Copy();
                file.controls.controlsBindings = controls.GetOverrides(file.controls.controlsBindings);
                store.Save(file);
                saved = true;
            }
            finally
            {
                // 화면 거부와 파일 오류 모두 적용 직전의 실제 상태로 복구한다.
                if (!saved)
                {
                    LocalizationSettings.SelectedLocale = previousLocale;
                    strings = previousStrings;
                    controls.Apply(current.controls.controlsBindings);
                    if (displayRequested && !Application.exitCancellationToken.IsCancellationRequested &&
                        !await DisplayOptions.TrySetAsync(mode, size, rate))
                    {
                        Debug.LogWarning("The display rejected the previous mode during rollback.");
                    }
                }
            }

            current = next;
            // 음량과 흔들림 소비자에게는 디스크에 확정된 상태만 전달한다.
            if (Changed != null)
            {
                foreach (Action listener in Changed.GetInvocationList())
                {
                    try
                    {
                        listener();
                    }
                    catch (Exception ex)
                    {
                        // 저장 후 구독자 하나가 실패해도 다른 음원에는 확정값을 전달한다.
                        Debug.LogException(ex);
                    }
                }
            }
            return EApplyResult.Success;
        }

        private async Task setLanguageAsync(Locale locale)
        {
            StringTable table = await LocalizationSettings.StringDatabase.GetTableAsync(TABLE, locale).Task;
            if (table == null)
            {
                throw new InvalidOperationException($"Missing {TABLE} for {locale.Identifier.Code}.");
            }

            LocalizationSettings.SelectedLocale = locale;
            strings = table;
        }

        private static Locale findLocale(string code)
        {
            return string.IsNullOrEmpty(code) ? null : LocalizationSettings.AvailableLocales.Locales
                .Find(locale => locale.Identifier.Code == code);
        }

        private static bool isValidPercent(int value)
        {
            return value >= PreferencesConstants.PREFERENCES_SLIDER_MIN &&
                value <= PreferencesConstants.PREFERENCES_SLIDER_MAX;
        }
    }
}
