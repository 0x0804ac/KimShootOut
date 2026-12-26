using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace ShootOut.Option
{
    // 옵션 UI 테스트용 스크립트
    [RequireComponent(typeof(UIDocument))]
    public class MainMenuTest : MonoBehaviour
    {
        [SerializeField] Button mainMenuOptionButton;
        [SerializeField] Button inGameOptionButton;

        private void OnEnable()
        {
            VisualElement root = GetComponent<UIDocument>().rootVisualElement;
            if (root != null)
            {
                mainMenuOptionButton = root.Q<Button>("main-menu-option-test");
                inGameOptionButton = root.Q<Button>("in-game-option-test");

                if (mainMenuOptionButton != null)
                {
                    mainMenuOptionButton.clicked += openMainMenuOption;
                    mainMenuOptionButton.SetEnabled(true);
                }
                if (inGameOptionButton != null)
                {
                    inGameOptionButton.clicked += openInGameOption;
                    inGameOptionButton.SetEnabled(true);
                }
            }
        }

        private void OnDisable()
        {
            if (mainMenuOptionButton != null)
            {
                mainMenuOptionButton.clicked -= openMainMenuOption;
                mainMenuOptionButton.SetEnabled(false);
                mainMenuOptionButton = null;
            }
            if (inGameOptionButton != null)
            {
                inGameOptionButton.clicked -= openInGameOption;
                inGameOptionButton.SetEnabled(false);
                inGameOptionButton = null;
            }
        }

        private void openMainMenuOption()
        {
            SceneManager.LoadSceneAsync("OptionMenuTest");
        }

        private void openInGameOption()
        {
            SceneManager.LoadSceneAsync("InGameOptionTest");
        }
    }
}
