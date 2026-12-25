using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.Localization;
using UnityEngine.UIElements;
using RebindingOperation = UnityEngine.InputSystem.InputActionRebindingExtensions.RebindingOperation;

namespace ShootOut.Option
{
    public sealed class ControlOptionPanel : OptionView
    {
        internal const string CONTROL_LIST = "control-list";
        private const string BINDING_ERROR = "binding-error";
        private const string ENTRY_AWAITING_INPUT = "Controls_AwaitingInput";
        private const string ENTRY_UNASSIGNED = "Controls_Unassigned";
        private const string PATH_KEYBOARD = "<Keyboard>";
        private const string KEY_ESCAPE = "<Keyboard>/escape";

        [SerializeField] private ControlLabelMap labelMap;

        private ScrollView controlList;
        private Label bindingError;
        private RebindingOperation rebind;
        /*
        protected override void OnDisable()
        {
            cancel();
        }
        */
        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus)
            {
                cancel();
            }
        }

        protected override bool tryGetUIElements(VisualElement root)
        {
            controlList = root?.Q<ScrollView>(CONTROL_LIST);
            bindingError = root?.Q<Label>(BINDING_ERROR);
            if (controlList == null || bindingError == null)
            {
                Debug.LogError($"{CONTROL_LIST} 또는 {BINDING_ERROR}가 없습니다.", this);
                return false;
            }

            return true;
        }
        /*
        protected override void initializeUI()
        {
            base.initializeUI();
        }
        // refresh()에서 해당 동작이 실행되기 때문에 필요하지 않음
        protected override void registerUIEvents()
        {
            base.registerUIEvents();
        }
        */
        protected override void unregisterUIEvents()
        {
            cancel();
        }

        protected override void clearUIElements()
        {
            controlList?.Clear();

            controlList = null;
            bindingError = null;
        }

        protected override void refresh()
        {
            cancel();

            controlList.Clear();
            bindingError.style.display = DisplayStyle.None;

            foreach (ControlBinding binding in GetDraft().controlOption.bindings)
            {
                controlList.Add(createRow(binding));
            }
        }

        private VisualElement createRow(ControlBinding binding)
        {
            VisualElement row = new();
            row.style.flexDirection = FlexDirection.Row;
            row.style.alignItems = Align.Center;
            row.style.marginBottom = 8;

            Label label = new(binding.action);
            label.style.flexGrow = 1;
            label.style.flexShrink = 1;
            label.style.whiteSpace = WhiteSpace.Normal;

            InputAction action =
                InputSystem.actions.FindAction(binding.action);

            if (labelMap != null &&
                labelMap.TryGetLabel(action, out LocalizedString localizedLabel))
            {
                label.SetBinding(nameof(Label.text), localizedLabel);
            }

            Button button = new() { name = $"binding-{binding.id}" };
            button.style.width = 170;
            button.style.minHeight = 36;

            showKey(button, binding.path);
            button.clicked += () => startRebinding(binding, button);

            row.Add(label);
            row.Add(button);

            return row;
        }

        private void startRebinding(ControlBinding binding, Button button)
        {
            cancel();
            bindingError.style.display = DisplayStyle.None;
            button.SetBinding(nameof(Button.text), new LocalizedString(OPTION_TABLE, ENTRY_AWAITING_INPUT));

            void finish(RebindingOperation operation)
            {
                operation.Dispose();
                rebind = null;
                showKey(button, binding.path);
            }

            // 실제 InputAction에 연결하지 않고 입력 경로만 임시본에 전달한다.
            rebind = new RebindingOperation()
                .WithControlsHavingToMatchPath(PATH_KEYBOARD)
                .WithExpectedControlType<KeyControl>()
                .WithCancelingThrough(KEY_ESCAPE)
                .WithMatchingEventsBeingSuppressed()
                .OnApplyBinding((operation, path) =>
                {
                    if (!tryAssignKey(binding, path))
                    {
                        bindingError.style.display = DisplayStyle.Flex;
                    }
                })
                .OnCancel(finish)
                .OnComplete(finish)
                .Start();
        }

        private bool tryAssignKey(ControlBinding target, string path)
        {
            if (string.IsNullOrWhiteSpace(path) ||
                InputSystem.FindControl(path) is not KeyControl key ||
                key.keyCode == Key.None || key.synthetic)
            {
                return false;
            }

            foreach (ControlBinding other in GetDraft().controlOption.bindings)
            {
                if (other != target && !string.IsNullOrWhiteSpace(other.path) &&
                    InputControlPath.Matches(other.path, key))
                {
                    return false;
                }
            }

            ControlBinding original = Array.Find(OptionDefaults.DefaultControlOption().bindings,
                binding => binding.id == target.id);
            if (original == null)
            {
                return false;
            }

            target.isDefault = string.Equals(path, original.path, StringComparison.OrdinalIgnoreCase);
            target.path = target.isDefault ? original.path : path;
            return true;
        }

        private void cancel()
        {
            rebind?.Cancel();
        }

        private static void showKey(Button button, string path)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                button.SetBinding(nameof(Button.text), new LocalizedString(OPTION_TABLE, ENTRY_UNASSIGNED));
                return;
            }

            button.ClearBinding(nameof(Button.text));
            button.text = new InputBinding(path).ToDisplayString(control: InputSystem.FindControl(path));
        }
    }
}
