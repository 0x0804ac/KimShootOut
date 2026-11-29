using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Localization.Settings;
using UnityEngine.Localization.Tables;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace ShootOut.Option.Tests
{
    public sealed class OptionTests
    {
        private string directory;
        private InputActionAsset actions;
        private ControlsBindings controls;

        [SetUp]
        public void SetUp()
        {
            directory = Path.Combine(Application.temporaryCachePath, $"option-test-{Guid.NewGuid():N}");
            Directory.CreateDirectory(directory);
            actions = UnityEngine.Object.Instantiate(Resources.Load<InputActionAsset>(OptionConstants.INPUT_ACTION_ASSET_NAME));
            controls = new ControlsBindings(actions);
        }

        [TearDown]
        public void TearDown()
        {
            UnityEngine.Object.DestroyImmediate(actions);
            Directory.Delete(directory, true);
        }

        [Test]
        public void DuplicateKeysSurviveLoadAndRebindingNeverImplicitlySwaps()
        {
            List<ControlsBindingData> slots = controls.Expand(null);
            Assert.That(slots.Select(slot => slot.controlPath), Is.EquivalentTo(new[]
            {
                $"{OptionConstants.PATH_KEYBOARD}space", $"{OptionConstants.PATH_KEYBOARD}f",
                $"{OptionConstants.PATH_KEYBOARD}g"
            }));
            Assert.That(ControlsBindings.TryRebind(slots, slots[0], slots[1].controlPath, out var conflict),
                Is.EqualTo(ERebindResult.Conflict));
            Assert.That(conflict, Is.SameAs(slots[1]));
            Assert.That(slots[0].controlPath, Is.EqualTo($"{OptionConstants.PATH_KEYBOARD}space"));
            slots[0].controlPath = slots[1].controlPath;
            slots = controls.Expand(controls.GetOverrides(slots));
            Assert.That(slots.Count(slot => ControlsBindings.HasError(slots, slot)), Is.EqualTo(2));
            slots[0].controlPath = "";
            Assert.That(ControlsBindings.HasError(slots, slots[0]), Is.True);
            Assert.That(ControlsBindings.HasError(slots, slots[1]), Is.False);
        }

        [Test]
        public void FullscreenRetainsFractionalRatesAndWindowedCollapsesSizes()
        {
            Resolution[] supported =
            {
                mode(1920, 1080, 60000, 1001), mode(1920, 1080, 60, 1), mode(1280, 720, 60, 1)
            };
            DisplayOptions monitor = new DisplayOptions(supported, default);
            Assert.That(monitor.GetFullscreenOptions().Count, Is.EqualTo(3));
            Assert.That(monitor.GetWindowedOptions().Count, Is.EqualTo(2));
            VideoOptionData data = new VideoOptionData
            {
                displayMode = EDisplayMode.Windowed,
                windowedResolution = new ScreenResolution(1200, 700),
                fullscreenResolution = monitor.GetFullscreenOptions()[1]
            };
            FullscreenResolution savedFullscreen = data.fullscreenResolution;
            monitor.ResolveActive(data);
            Assert.That(data.windowedResolution, Is.EqualTo(new ScreenResolution(1280, 720)));
            Assert.That(data.fullscreenResolution, Is.EqualTo(savedFullscreen));
            data.displayMode = EDisplayMode.Borderless;
            monitor.ResolveActive(data);
            Assert.That(data.fullscreenResolution, Is.EqualTo(savedFullscreen));
            Assert.That(data.windowedResolution.width, Is.EqualTo(1280));
        }

        [Test]
        public void ApplyingReplacesFileAndEditingDoesNotMutateCommittedSettings()
        {
            OptionStore store = new OptionStore(OptionConstants.GetOptionFilePath(directory));
            Assert.That(store.TryLoad(new OptionData(), out OptionData initial), Is.EqualTo(ELoadResult.Missing));
            Assert.That(initial.language.localeCode, Is.EqualTo(OptionConstants.LOCALE_CODE_KOREAN));
            Assert.That(initial.accessibility.screenShakePercent, Is.EqualTo(OptionConstants.OPTION_SLIDER_MAX));
            store.Save(initial);
            OptionData draft = initial.Copy();
            draft.audio.musicVolumePercent = OptionConstants.OPTION_SLIDER_MIN;
            draft.video.windowedResolution.width = 1280;
            Assert.That(initial.video.windowedResolution.width, Is.Zero); // ScreenResolution() 기본값?
            Assert.That(initial.audio.musicVolumePercent, Is.EqualTo(OptionConstants.OPTION_SLIDER_MAX));
            store.Save(draft);
            Assert.That(store.TryLoad(new OptionData(), out OptionData restored), Is.EqualTo(ELoadResult.Loaded));
            Assert.That(restored.audio.musicVolumePercent, Is.Zero);
            Assert.That(restored.video.windowedResolution.width, Is.EqualTo(1280));
            Assert.That(Directory.GetFiles(directory).Length, Is.EqualTo(1));
        }

        [Test]
        public void LegacyFileLoadsAndMigratesOnSave()
        {
            string path = OptionConstants.GetOptionFilePath(directory);
            string legacy = Path.Combine(directory, "preferences.json");
            File.WriteAllText(legacy, "{\"audio\":{\"musicVolumePercent\":37}}");
            OptionStore store = new OptionStore(path);
            Assert.That(store.TryLoad(new OptionData(), out OptionData data), Is.EqualTo(ELoadResult.Loaded));
            Assert.That(data.audio.musicVolumePercent, Is.EqualTo(37));
            Assert.That(File.Exists(path), Is.False);
            store.Save(data);
            Assert.That(File.Exists(legacy), Is.False);
            Assert.That(store.TryLoad(new OptionData(), out data), Is.EqualTo(ELoadResult.Loaded));
            Assert.That(data.audio.musicVolumePercent, Is.EqualTo(37));
        }

        [Test]
        public void UnsupportedFileIsBackedUpOnFirstSuccessfulSave()
        {
            string path = OptionConstants.GetOptionFilePath(directory);
            File.WriteAllText(path, "{\"schemaVersion\":91,\"futureField\":true}", System.Text.Encoding.UTF8);
            byte[] original = File.ReadAllBytes(path);
            OptionStore store = new OptionStore(path);
            Assert.That(store.TryLoad(new OptionData(), out OptionData draft), Is.EqualTo(ELoadResult.UnsupportedVersion));
            Assert.That(File.ReadAllBytes(path), Is.EqualTo(original));
            Assert.That(Directory.GetFiles(directory, "*.bak"), Is.Empty);
            using (File.Open(path, FileMode.Open, FileAccess.Read, FileShare.None))
            {
                Assert.Throws<IOException>(() => store.Save(draft));
            }

            Assert.That(File.ReadAllBytes(path), Is.EqualTo(original));
            store.Save(draft);
            store.Save(draft);
            Assert.That(File.ReadAllBytes(Directory.GetFiles(directory, "*.bak").Single()), Is.EqualTo(original));
            Assert.That(store.TryLoad(draft, out _), Is.EqualTo(ELoadResult.Loaded));
        }

        [Test]
        public void BothLocalesCoverTheSameSettingsAndTheMenuResourcesImport()
        {
            Assert.That(Resources.Load<PanelSettings>(OptionPresenter.PANEL_SETTINGS_PATH).themeStyleSheet, Is.Not.Null);
            Assert.That(Resources.Load<StyleSheet>(OptionPresenter.STYLE_SHEETS_PATH), Is.Not.Null);
            Assert.That(LocalizationSettings.HasSettings, Is.True);
            foreach (string locale in new[] { OptionConstants.LOCALE_CODE_KOREAN, OptionConstants.LOCALE_CODE_ENGLISH })
            {
                StringTable table = AssetDatabase.LoadAssetAtPath<StringTable>(
                    $"Assets/Localization/KSO Client Settings_{locale}.asset");
                foreach (var entry in table.SharedData.Entries)
                {
                    Assert.That(table.GetEntry(entry.Key)?.LocalizedValue, Is.Not.Null.And.Not.Empty, entry.Key);
                }
            }
        }

        [UnityTest]
        public IEnumerator FailedSaveRestoresLocaleAndInputAndAllowsRetry()
        {
            string path = OptionConstants.GetOptionFilePath(directory);
            OptionService service = new OptionService(new OptionStore(path), controls);
            var previousLocale = LocalizationSettings.SelectedLocale;
            try
            {
                Task init = service.InitializeAsync();
                while (!init.IsCompleted)
                {
                    yield return null;
                }
                init.GetAwaiter().GetResult();
                OptionData draft = service.CreateDraft();
                draft.language.localeCode = "en";
                draft.controls.controlsBindings[0].controlPath = $"{OptionConstants.PATH_KEYBOARD}v";
                draft.audio.soundEffectVolumePercent = 42;
                // 파일 자리의 디렉터리로 저장 실패를 유도하고 같은 편집본으로 재시도한다.
                Directory.CreateDirectory(path);
                Task<EApplyResult> apply = service.TryApplyAsync(draft);
                while (!apply.IsCompleted)
                {
                    yield return null;
                }
                Assert.That(apply.IsFaulted, Is.True);
                Assert.That(apply.Exception.GetBaseException(), Is.InstanceOf<IOException>());
                Assert.That(LocalizationSettings.SelectedLocale.Identifier.Code, Is.EqualTo(OptionConstants.LOCALE_CODE_KOREAN));
                Assert.That(actions.FindAction("ChargePower").bindings[0].effectivePath, Is.EqualTo($"{OptionConstants.PATH_KEYBOARD}space"));
                Assert.That(service.CreateDraft().audio.soundEffectVolumePercent, Is.EqualTo(OptionConstants.OPTION_SLIDER_MAX));
                Directory.Delete(path);
                Task<EApplyResult> retry = service.TryApplyAsync(draft);
                while (!retry.IsCompleted)
                {
                    yield return null;
                }
                Assert.That(retry.GetAwaiter().GetResult(), Is.EqualTo(EApplyResult.Success));
                Assert.That(LocalizationSettings.SelectedLocale.Identifier.Code, Is.EqualTo(OptionConstants.LOCALE_CODE_ENGLISH));
                Assert.That(service.GetText("Controls"), Is.EqualTo("Controls"));
                Assert.That(service.CreateDraft().audio.soundEffectVolumePercent, Is.EqualTo(42));
                Assert.That(File.Exists(path), Is.True);
            }
            finally
            {
                LocalizationSettings.SelectedLocale = previousLocale;
            }
        }

        private static Resolution mode(int width, int height, uint numerator, uint denominator)
        {
            return new Resolution
            {
                width = width,
                height = height,
                refreshRateRatio = new RefreshRate
                {
                    numerator = numerator,
                    denominator = denominator
                }
            };
        }
    }
}
