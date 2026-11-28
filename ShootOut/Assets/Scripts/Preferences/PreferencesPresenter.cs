using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.UIElements;

namespace ShootOut.Preferences
{
    // 메뉴는 편집본을 소유한다. 적용, 취소, 키 교환, 흔들림 미리보기는 서로 독립적인 사용자 동작이다.
    public sealed class PreferencesPresenter : MonoBehaviour
    {
        public const string TEXT_KEY_PREFERENCES = "Preferences";
        public const string TEXT_KEY_CONTROLS_REPAIR = "Repair";
        public const string TEXT_KEY_CONTROLS_PRESS_KEY = "PressKey";
        public const string PANEL_SETTINGS_PATH = "PreferencesPanel";
        public const string STYLE_SHEETS_PATH = "PreferencesMenu";
        public const string STYLE_CLASS_INVALID = "invalid";
        public const string STYLE_CLASS_STATUS = "status";
        public const string TEXT_KEY_BUTTON_APPLY = "Apply";
        public const string TEXT_KEY_BUTTON_CANCEL = "Cancel";

        private const string STYLE_CLASS_BODY = "body";
        private const string STYLE_CLASS_CARD = "card";
        private const string STYLE_CLASS_HEADING = "heading";
        private const string STYLE_CLASS_PREFERENCES = "preferences";
        private const string STYLE_CLASS_ROW = "row";
        private const string STYLE_CLASS_SELECTED = "selected";
        private const string TEXT_KEY_VIDEO_DISPLAY_MODE = "DisplayMode";
        private const string TEXT_KEY_VIDEO_RESOLUTION = "Resolution";
        private const string TEXT_KEY_AUDIO_MUSIC = "Music";
        private const string TEXT_KEY_AUDIO_EFFECTS = "Effects";
        private const string TEXT_KEY_CONTROLS_APPLY_FAILED = "ApplyFailed";
        private const string TEXT_KEY_CONTROLS_SWAP = "Swap";
        private const string TEXT_KEY_CONTROLS_SWAP_PROMPT = "SwapPrompt";
        private const string TEXT_KEY_CONTROLS_UNASSIGNED = "Unassigned";
        private const string TEXT_KEY_ACCESSIBILITY_SHAKE = "Shake";
        private const string TEXT_KEY_BUTTON_TEST = "Test";
        private const string TEXT_KEY_DESKTOP_RESOLUTION = "DesktopResolution";
        private const string TEXT_KEY_PREFIX_ACTION = "Action.";

        private const string TEXT_KEY_CATEGORY_LANGUAGE = "Language";
        private const string TEXT_KEY_CATEGORY_VIDEO = "Video";
        private const string TEXT_KEY_CATEGORY_AUDIO = "Audio";
        private const string TEXT_KEY_CATEGORY_CONTROLS = "Controls";
        private const string TEXT_KEY_CATEGORY_ACCESSIBILITY = "Accessibility";
        private const int TAB_LANGUAGE = 0;
        private const int TAB_VIDEO = 1;
        private const int TAB_AUDIO = 2;
        private const int TAB_CONTROLS = 3;
        private const int TAB_ACCESSIBILITY = 4;

        private static readonly string[] sTabs =
        {
            TEXT_KEY_CATEGORY_LANGUAGE,
            TEXT_KEY_CATEGORY_VIDEO,
            TEXT_KEY_CATEGORY_AUDIO,
            TEXT_KEY_CATEGORY_CONTROLS,
            TEXT_KEY_CATEGORY_ACCESSIBILITY
        };

        private PreferencesService service;
        private InputActionAsset ownedActions;
        private PreferencesData draft;

        private VisualElement root;
        private VisualElement panel;
        private VisualElement body;
        private Label status;

        private ControlsBindingData capturing;
        private ControlsBindingData conflict;

        private int tab;
        private bool applying;
        private DisplayInfo display;
        private float nextMonitorCheck;
        private float previewStart = -1f;

        private void OnEnable()
        {
            InputSystem.onEvent += onInputEvent;
        }

        private void OnDisable()
        {
            InputSystem.onEvent -= onInputEvent;
        }

        public void Initialize(PreferencesService service, InputActionAsset ownedActions)
        {
            this.service = service;
            this.ownedActions = ownedActions;
            display = Screen.mainWindowDisplayInfo;

            if (service.NeedsKeyRepair())
            {
                Open();
            }
        }

        public void Open()
        {
            if (draft != null)
            {
                return;
            }

            if (root == null)
            {
                PanelSettings settings = Resources.Load<PanelSettings>(PANEL_SETTINGS_PATH);
                StyleSheet style = Resources.Load<StyleSheet>(STYLE_SHEETS_PATH);
                if (settings == null || style == null)
                {
                    throw new InvalidOperationException("Missing preferences UI resources.");
                }

                UIDocument document = gameObject.AddComponent<UIDocument>();
                document.panelSettings = settings;
                document.sortingOrder = 100;
                root = document.rootVisualElement;
                root.styleSheets.Add(style);
                root.AddToClassList(STYLE_CLASS_PREFERENCES);
            }

            draft = service.CreateDraft();
            tab = service.NeedsKeyRepair() ? TAB_CONTROLS : TAB_LANGUAGE;
            root.style.display = DisplayStyle.Flex;
            render();
            if (service.NeedsKeyRepair())
            {
                status.text = getText(TEXT_KEY_CONTROLS_REPAIR);
            }
        }

        private void Update()
        {
            if (service == null)
            {
                return;
            }

            if (!applying && Time.unscaledTime >= nextMonitorCheck)
            {
                nextMonitorCheck = Time.unscaledTime + 1f;
                DisplayInfo next = Screen.mainWindowDisplayInfo;
                if (!display.Equals(next))
                {
                    refreshMonitorAsync(next);
                }
            }

            if (previewStart >= 0 && panel != null)
            {
                float elapsed = Time.unscaledTime - previewStart;
                Vector2 offset = PreferencesShake.Sample(elapsed,
                    draft.accessibility.screenShakePercent / 100f);
                panel.style.translate = new Translate(offset.x, offset.y);

                if (elapsed >= PreferencesShake.DURATION)
                {
                    previewStart = -1f;
                }
            }
        }

        private void OnDestroy()
        {
            if (ownedActions != null)
            {
                ownedActions.Disable();
                Destroy(ownedActions);
            }
        }

        private async void refreshMonitorAsync(DisplayInfo next)
        {
            applying = true;
            try
            {
                bool applied = await service.TryRefreshDisplayAsync();
                display = next;
                if (!applied)
                {
                    Debug.LogWarning("The display rejected the monitor change.");
                }
                if (draft != null && tab == TAB_VIDEO)
                {
                    DisplayOptions.ReadMonitor().ResolveActive(draft.video);
                    render();
                }
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                display = next;
            }
            finally
            {
                applying = false;
            }
        }

        private void render()
        {
            previewStart = -1f;

            root.Clear();

            panel = new VisualElement();
            panel.AddToClassList(STYLE_CLASS_CARD);
            root.Add(panel);

            Label heading = new Label(getText(TEXT_KEY_PREFERENCES));
            heading.AddToClassList(STYLE_CLASS_HEADING);
            panel.Add(heading);

            VisualElement tabs = row(panel);
            for (int index = 0; index < sTabs.Length; index++)
            {
                int selected = index;
                Button button = addButton(tabs, getText(sTabs[index]), () => selectTab(selected));
                button.EnableInClassList(STYLE_CLASS_SELECTED, index == tab);
            }

            body = new ScrollView();
            body.AddToClassList(STYLE_CLASS_BODY);
            panel.Add(body);

            status = new Label();
            status.AddToClassList(STYLE_CLASS_STATUS);

            switch (tab)
            {
                case TAB_LANGUAGE:
                    language();
                    break;
                case TAB_VIDEO:
                    video();
                    break;
                case TAB_AUDIO:
                    slider(TEXT_KEY_AUDIO_MUSIC,
                        draft.audio.musicVolumePercent,
                        value => draft.audio.musicVolumePercent = value);
                    slider(TEXT_KEY_AUDIO_EFFECTS,
                        draft.audio.soundEffectVolumePercent,
                        value => draft.audio.soundEffectVolumePercent = value);
                    break;
                case TAB_CONTROLS:
                    keys();
                    break;
                case TAB_ACCESSIBILITY:
                    slider(TEXT_KEY_ACCESSIBILITY_SHAKE,
                        draft.accessibility.screenShakePercent,
                        value => draft.accessibility.screenShakePercent = value);
                    addButton(body, getText(TEXT_KEY_BUTTON_TEST), () => previewStart = Time.unscaledTime);
                    break;
            }

            panel.Add(status);
            VisualElement footer = row(panel);
            addButton(footer, getText(TEXT_KEY_BUTTON_CANCEL), cancel);
            addButton(footer, getText(TEXT_KEY_BUTTON_APPLY), applyAsync);
        }

        private void selectTab(int selected)
        {
            capturing = null;
            conflict = null;
            tab = selected;
            render();
        }

        private void language()
        {
            List<Locale> locales = LocalizationSettings.AvailableLocales.Locales;
            choice(TEXT_KEY_CATEGORY_LANGUAGE,
                locales.Select(l => l.Identifier.CultureInfo?.NativeName ?? l.LocaleName).ToList(),
                locales.FindIndex(l => l.Identifier.Code == draft.language.localeCode),
                index => draft.language.localeCode = locales[index].Identifier.Code);
        }

        private void video()
        {
            List<EDisplayMode> modes = new List<EDisplayMode>
            {
                EDisplayMode.Borderless,
                EDisplayMode.Windowed
            };
            if (DisplayOptions.SupportsExclusive())
            {
                modes.Insert(0, EDisplayMode.ExclusiveFullscreen);
            }

            DisplayOptions options = DisplayOptions.ReadMonitor();
            options.ResolveActive(draft.video);
            choice(TEXT_KEY_VIDEO_DISPLAY_MODE,
                modes.Select(mode => getText(mode.ToString())).ToList(),
                modes.IndexOf(draft.video.displayMode),
                index =>
                {
                    draft.video.displayMode = modes[index];
                    render();
                });

            if (draft.video.displayMode == EDisplayMode.Windowed)
            {
                List<ScreenResolution> sizes = options.GetWindowedOptions().ToList();
                choice(TEXT_KEY_VIDEO_RESOLUTION,
                    sizes.Select(size => size.ToString()).ToList(),
                    sizes.IndexOf(draft.video.windowedResolution),
                    index => draft.video.windowedResolution = sizes[index]);
            }
            else if (draft.video.displayMode == EDisplayMode.ExclusiveFullscreen)
            {
                List<FullscreenResolution> sizes = options.GetFullscreenOptions().ToList();
                choice(TEXT_KEY_VIDEO_RESOLUTION,
                    sizes.Select(size => size.ToString()).ToList(),
                    sizes.IndexOf(draft.video.fullscreenResolution),
                    index => draft.video.fullscreenResolution = sizes[index]);
            }
            else
            {
                body.Add(new Label(getText(TEXT_KEY_DESKTOP_RESOLUTION)));
            }
        }

        private void keys()
        {
            foreach (ControlsBindingData binding in draft.controls.controlsBindings)
            {
                VisualElement line = row(body);
                line.Add(new Label(getText(TEXT_KEY_PREFIX_ACTION + service.GetControls().GetActionName(binding))));
                string path = binding.controlPath;
                string key = string.IsNullOrEmpty(path) ? getText(TEXT_KEY_CONTROLS_UNASSIGNED) :
                    InputControlPath.ToHumanReadableString(path, InputControlPath.HumanReadableStringOptions.OmitDevice);
                Button button = addButton(line,
                    binding == capturing ? getText(TEXT_KEY_CONTROLS_PRESS_KEY) : key,
                    () =>
                    {
                        conflict = null;
                        capturing = binding;
                        render();
                    });
                button.EnableInClassList(STYLE_CLASS_INVALID,
                    ControlsBindings.HasError(draft.controls.controlsBindings, binding));
            }

            if (conflict != null)
            {
                string name = getText(TEXT_KEY_PREFIX_ACTION + service.GetControls().GetActionName(conflict));
                body.Add(new Label(string.Format(getText(TEXT_KEY_CONTROLS_SWAP_PROMPT), name)));
                VisualElement buttons = row(body);
                addButton(buttons, getText(TEXT_KEY_CONTROLS_SWAP), () =>
                {
                    (capturing.controlPath, conflict.controlPath) = (conflict.controlPath, capturing.controlPath);
                    selectTab(TAB_CONTROLS);
                });
                addButton(buttons, getText(TEXT_KEY_BUTTON_CANCEL), () => selectTab(TAB_CONTROLS));
            }
        }

        private void onInputEvent(InputEventPtr inputEvent, InputDevice device)
        {
            if (capturing == null || conflict != null ||
                device is not Keyboard || // 키보드 입력이 아닐 경우? (마우스, 컨트롤러 등)
                (!inputEvent.IsA<StateEvent>() && !inputEvent.IsA<DeltaStateEvent>()))
            {
                return;
            }

            foreach (InputControl control in inputEvent.EnumerateChangedControls(device, 0.5f))
            {
                if (control is KeyControl key)
                {
                    capture(PreferencesConstants.PATH_KEYBOARD + key.name);
                    return;
                }
            }
        }

        private void capture(string path)
        {
            ERebindResult result = ControlsBindings.TryRebind(
                draft.controls.controlsBindings,
                capturing,
                path,
                out conflict);
            if (result != ERebindResult.Conflict)
            {
                capturing = null;
            }

            render();
        }

        private void cancel()
        {
            if (applying)
            {
                return;
            }

            if (service.NeedsKeyRepair())
            {
                selectTab(TAB_CONTROLS);
                status.text = getText(TEXT_KEY_CONTROLS_REPAIR);
                return;
            }

            close();
        }

        private async void applyAsync()
        {
            if (applying)
            {
                return;
            }

            if (conflict != null)
            {
                return;
            }

            capturing = null;
            conflict = null;
            applying = true;
            panel.SetEnabled(false);
            try
            {
                EApplyResult result = await service.TryApplyAsync(draft);
                if (result == EApplyResult.InvalidKeys)
                {
                    selectTab(TAB_CONTROLS);
                    status.text = getText(TEXT_KEY_CONTROLS_REPAIR);
                    return;
                }

                if (result != EApplyResult.Success)
                {
                    render();
                    status.text = getText(TEXT_KEY_CONTROLS_APPLY_FAILED);
                    return;
                }

                display = Screen.mainWindowDisplayInfo;
                close();
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                render();
                status.text = getText(TEXT_KEY_CONTROLS_APPLY_FAILED);
            }
            finally
            {
                applying = false;
            }
        }

        private void close()
        {
            draft = null;
            capturing = null;
            conflict = null;
            previewStart = -1f;
            root.Clear();
            root.style.display = DisplayStyle.None;
        }

        private void choice(string label, List<string> items, int current, Action<int> changed)
        {
            DropdownField field = new DropdownField(getText(label), items, Math.Max(0, current));
            field.RegisterValueChangedCallback(evt => changed(field.index));
            body.Add(field);
        }

        private void slider(string label, int value, Action<int> changed)
        {
            SliderInt field = new SliderInt(getText(label), PreferencesConstants.PREFERENCES_SLIDER_MIN, PreferencesConstants.PREFERENCES_SLIDER_MAX)
            {
                value = value
            };
            VisualElement line = row(body);
            line.Add(field);
            Label percent = new Label($"{value}%");
            line.Add(percent);
            field.RegisterValueChangedCallback(evt =>
            {
                changed(evt.newValue);
                percent.text = $"{evt.newValue}%";
            });
        }

        private string getText(string key)
        {
            return service.GetText(key);
        }

        private static VisualElement row(VisualElement parent)
        {
            VisualElement line = new VisualElement();
            line.AddToClassList(STYLE_CLASS_ROW);
            parent.Add(line);
            return line;
        }

        private static Button addButton(VisualElement parent, string label, Action clicked)
        {
            Button button = new Button(clicked)
            {
                text = label
            };
            parent.Add(button);
            return button;
        }
    }
}
