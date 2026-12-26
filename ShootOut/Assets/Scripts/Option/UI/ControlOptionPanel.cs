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
        private const string ENTRY_AWAITING_INPUT = "Controls_AwaitingInput";
        private const string ENTRY_UNASSIGNED = "Controls_Unassigned";
        private const string PATH_KEYBOARD = "<Keyboard>";
        private const string KEY_ESCAPE = "<Keyboard>/escape";

        [SerializeField] private ControlLabelMap labelMap;

        private ScrollView controlList;
        private RebindingOperation rebind;

        private sealed class BindingButton : Button
        {
            private IVisualElementScheduledItem resetColor;

            public void ShowConflict()
            {
                style.backgroundColor = Color.red;
                // 같은 키로 다시 충돌하면 마지막 시도부터 1초를 센다.
                resetColor ??= schedule.Execute(() => style.backgroundColor = StyleKeyword.Null);
                resetColor.ExecuteLater(1000);
            }
        }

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
            if (controlList == null)
            {
                Debug.LogError($"{CONTROL_LIST}가 없습니다.", this);
                return false;
            }

            return true;
        }

        protected override void unregisterUIEvents()
        {
            cancel();
        }

        protected override void clearUIElements()
        {
            controlList?.Clear();
            controlList = null;
        }

        protected override void refresh()
        {
            cancel();

            controlList.Clear();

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

            BindingButton button = new() { name = $"binding-{binding.id}" };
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
                .OnApplyBinding((operation, path) => assignKey(binding, path))
                .OnCancel(finish)
                .OnComplete(finish)
                .Start();
        }

        private void assignKey(ControlBinding target, string path)
        {
            if (string.IsNullOrWhiteSpace(path) ||
                InputSystem.FindControl(path) is not KeyControl key ||
                key.keyCode == Key.None || key.synthetic)
            {
                return;
            }

            bool hasConflict = false;
            foreach (ControlBinding other in GetDraft().controlOption.bindings)
            {
                if (other != target && !string.IsNullOrWhiteSpace(other.path) &&
                    InputControlPath.Matches(other.path, key))
                {
                    controlList.Q<BindingButton>($"binding-{other.id}")?.ShowConflict();
                    hasConflict = true;
                }
            }

            if (hasConflict)
            {
                return;
            }

            ControlBinding original = Array.Find(OptionDefaults.DefaultControlOption().bindings,
                binding => binding.id == target.id);
            if (original == null)
            {
                return;
            }

            target.isDefault = string.Equals(path, original.path, StringComparison.OrdinalIgnoreCase);
            target.path = target.isDefault ? original.path : path;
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
