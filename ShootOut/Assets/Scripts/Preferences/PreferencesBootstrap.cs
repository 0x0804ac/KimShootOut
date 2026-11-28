using System;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ShootOut.Preferences
{
    // 씬을 전환해도 하나의 서비스와 입력 에셋을 사용한다. 게임플레이는 이 에셋의 액션을 구독한다.
    public static class PreferencesBootstrap
    {
        private const string PREFERENCES_GAMEOBJECT_NAME = "Preferences";

        private static Task<PreferencesService> sReady;
        private static PreferencesPresenter sPresenter;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void reset()
        {
            sReady = null;
            sPresenter = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static async void initialize()
        {
            try
            {
                await WhenReadyAsync();
            }
            catch (OperationCanceledException) when (Application.exitCancellationToken.IsCancellationRequested)
            {
                // 정상적인 종료
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
            }
        }

        public static Task<PreferencesService> WhenReadyAsync()
        {
            return sReady ??= createAsync();
        }

        // 메인 메뉴의 환경 설정 버튼 또는 다른 클라이언트 UI가 호출하는 진입점이다.
        public static async Task OpenAsync()
        {
            await WhenReadyAsync();
            sPresenter.Open();
        }

        private static async Task<PreferencesService> createAsync()
        {
            await Awaitable.NextFrameAsync(Application.exitCancellationToken);
            InputActionAsset template = Resources.Load<InputActionAsset>(PreferencesConstants.INPUT_ACTION_ASSET_NAME);
            if (template == null)
            {
                throw new InvalidOperationException($"Missing {PreferencesConstants.INPUT_ACTION_ASSET_NAME} input asset.");
            }

            InputActionAsset actions = UnityEngine.Object.Instantiate(template);
            GameObject host = new GameObject(PREFERENCES_GAMEOBJECT_NAME);
            UnityEngine.Object.DontDestroyOnLoad(host);
            sPresenter = host.AddComponent<PreferencesPresenter>();
            try
            {
                PreferencesStore store = new PreferencesStore(PreferencesConstants.GetPreferencesFilePath(Application.persistentDataPath));
                PreferencesService service = new PreferencesService(store, new ControlsBindings(actions));
                await service.InitializeAsync();
                sPresenter.Initialize(service, actions);
                return service;
            }
            catch
            {
                UnityEngine.Object.Destroy(host);
                UnityEngine.Object.Destroy(actions);
                throw;
            }
        }
    }
}
