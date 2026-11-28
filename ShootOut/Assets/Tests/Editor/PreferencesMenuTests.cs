using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace ShootOut.Preferences.Tests
{
    public sealed class PreferencesMenuTests
    {
        // 실제 런타임 패널에서 취소 잠금, 키 캡처, 적용까지 이어지는 경로를 확인한다.
        [UnityTest]
        public IEnumerator StartupConflictsKeepMenuOpenUntilTheFixedBindingIsSaved()
        {
            yield return new EnterPlayMode();
            Task<PreferencesService> boot = PreferencesBootstrap.WhenReadyAsync();
            while (!boot.IsCompleted) { yield return null; }
            boot.GetAwaiter().GetResult();

            string path = Path.Combine(Application.temporaryCachePath, $"{Guid.NewGuid():N}.json");
            InputTestFixture input = new InputTestFixture();
            input.Setup();
            Keyboard keyboard = InputSystem.AddDevice<Keyboard>();
            GameObject host = new GameObject("Preferences menu test");
            try
            {
                InputActionAsset actions = UnityEngine.Object.Instantiate(Resources.Load<InputActionAsset>(PreferencesConstants.INPUT_ACTION_ASSET_NAME));
                ControlsBindings controls = new ControlsBindings(actions);
                PreferencesStore store = new PreferencesStore(path);
                PreferencesData initial = new PreferencesData();
                initial.controls.controlsBindings = controls.Expand(null);
                initial.controls.controlsBindings[0].controlPath = $"{PreferencesConstants.PATH_KEYBOARD}f";
                store.Save(initial);

                PreferencesService service = new PreferencesService(store, controls);
                Task init = service.InitializeAsync();
                while (!init.IsCompleted) { yield return null; }
                init.GetAwaiter().GetResult();
                PreferencesPresenter presenter = host.AddComponent<PreferencesPresenter>();
                presenter.Initialize(service, actions);
                yield return null;
                VisualElement root = host.GetComponent<UIDocument>().rootVisualElement;
                Assert.That(root.Q<Label>(className: PreferencesPresenter.STYLE_CLASS_STATUS).text,
                    Is.EqualTo(service.GetText(PreferencesPresenter.TEXT_KEY_CONTROLS_REPAIR)));
                click(root.Query<Button>().ToList().Single(button => button.text == service.GetText(PreferencesPresenter.TEXT_KEY_BUTTON_CANCEL)));
                Assert.That(root.Q<Label>(className: PreferencesPresenter.STYLE_CLASS_STATUS).text,
                    Is.EqualTo(service.GetText(PreferencesPresenter.TEXT_KEY_CONTROLS_REPAIR)));
                Assert.That(root.Query<Button>(className: PreferencesPresenter.STYLE_CLASS_INVALID).ToList().Count, Is.EqualTo(2));

                click(root.Query<Button>(className: PreferencesPresenter.STYLE_CLASS_INVALID).First());
                yield return waitFor(() => root.Query<Button>().ToList().Any(b => b.text == service.GetText(PreferencesPresenter.TEXT_KEY_CONTROLS_PRESS_KEY)),
                    "The binding button did not enter key capture.");
                yield return null;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.V));
                InputSystem.Update();
                Assert.That(keyboard.vKey.isPressed, Is.True, "The test keyboard did not receive V.");
                yield return waitFor(() => root.Query<Button>(className: PreferencesPresenter.STYLE_CLASS_INVALID).ToList().Count == 0,
                    "Binding choices after V: " + string.Join(", ", root.Query<Button>().ToList().Select(b => b.text)));
                click(root.Query<Button>().ToList().Single(button => button.text == service.GetText(PreferencesPresenter.TEXT_KEY_BUTTON_APPLY)));
                yield return waitFor(() => root.style.display.value == DisplayStyle.None, "Apply did not close the menu.");
                Assert.That(service.NeedsKeyRepair(), Is.False);
                Assert.That(root.style.display.value, Is.EqualTo(DisplayStyle.None));
                Assert.That(store.TryLoad(initial, out PreferencesData restored), Is.EqualTo(ELoadResult.Loaded));
                Assert.That(restored.controls.controlsBindings[0].controlPath, Is.EqualTo($"{PreferencesConstants.PATH_KEYBOARD}v"));
            }
            finally
            {
                host.SetActive(false);
                UnityEngine.Object.Destroy(host);
                input.TearDown();
                File.Delete(path);
            }

            yield return new ExitPlayMode();
        }

        private static void click(Button button)
        {
            button.Focus();
            using (NavigationSubmitEvent submit = NavigationSubmitEvent.GetPooled())
            {
                submit.target = button;
                button.SendEvent(submit);
            }
        }

        private static IEnumerator waitFor(Func<bool> condition, string message)
        {
            double deadline = Time.realtimeSinceStartupAsDouble + 4;
            while (!condition() && Time.realtimeSinceStartupAsDouble < deadline)
            {
                yield return null;
            }

            Assert.That(condition(), Is.True, message);
        }
    }
}
