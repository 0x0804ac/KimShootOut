using System;
using System.Collections;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.Localization;
using UnityEngine.UIElements;
using RebindingOperation = UnityEngine.InputSystem.InputActionRebindingExtensions.RebindingOperation;

namespace ShootOut.Option
{
    [RequireComponent(typeof(UIDocument))]
    public sealed class ControlOptionPanel : MonoBehaviour
    {
        private ScrollView controlList;
        private Label bindingError;
        private OptionDraft draft;
        private RebindingOperation rebind;

        private void OnEnable()
        {
            VisualElement root = GetComponent<UIDocument>().rootVisualElement;
            controlList = root.Q<ScrollView>("control-list");
            bindingError = root.Q<Label>("binding-error");
            if (controlList == null || bindingError == null)
            {
                Debug.LogError("조작 목록 또는 오류 안내 문구를 찾을 수 없습니다.", this);
                return;
            }

            StartCoroutine(initialize());
        }

        private void OnDisable()
        {
            StopAllCoroutines();
            rebind?.Cancel();
            controlList?.Clear();
            controlList = null;
            bindingError = null;
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus)
            {
                rebind?.Cancel();
            }
        }

        public OptionDraft GetDraft()
        {
            return draft;
        }

        public void Bind(OptionDraft draft)
        {
            this.draft = draft ?? throw new ArgumentNullException(nameof(draft));
            rebind?.Cancel();
            if (controlList == null || bindingError == null)
            {
                return;
            }

            controlList.Clear();
            bindingError.style.display = DisplayStyle.None;
            foreach (ControlBinding binding in draft.controlOption.bindings)
            {
                controlList.Add(createRow(binding));
            }
        }

        private IEnumerator initialize()
        {
            OptionService service = OptionManager.GetInstance().GetService();
            Task initialization = service.InitializeAsync();
            while (!initialization.IsCompleted)
            {
                yield return null;
            }

            if (initialization.IsCompletedSuccessfully)
            {
                Bind(draft ?? service.CreateDraft());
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
            string key = binding.action switch
            {
                "Gameplay/ChargePower" => "Controls_Binding_ChargePower",
                "Gameplay/UsePassiveItem" => "Controls_Binding_PassiveItem",
                "Gameplay/UseActiveItem" => "Controls_Binding_ActiveItem",
                _ => null
            };
            if (key != null)
            {
                label.SetBinding(nameof(Label.text), new LocalizedString("Option", key));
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

        private static void showKey(Button button, string path)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                button.SetBinding(nameof(Button.text), new LocalizedString("Option", "Controls_Unassigned"));
                return;
            }

            button.ClearBinding(nameof(Button.text));
            button.text = new InputBinding(path).ToDisplayString(control: InputSystem.FindControl(path));
        }

        private void startRebinding(ControlBinding binding, Button button)
        {
            rebind?.Cancel();
            bindingError.style.display = DisplayStyle.None;
            button.SetBinding(nameof(Button.text), new LocalizedString("Option", "Controls_AwaitingInput"));

            void finish(RebindingOperation operation)
            {
                operation.Dispose();
                rebind = null;
                showKey(button, binding.path);
            }

            // 실제 InputAction에 연결하지 않고 입력 경로만 임시본에 전달한다.
            rebind = new RebindingOperation()
                .WithControlsHavingToMatchPath("<Keyboard>")
                .WithExpectedControlType<KeyControl>()
                .WithCancelingThrough("<Keyboard>/escape")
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

            foreach (ControlBinding other in draft.controlOption.bindings)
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
    }
}
