using UnityEngine;
using UnityEngine.UI;
using WJ.Core;

namespace WJ.UI
{
    /// <summary>
    /// 主菜单界面：开始营业 / 游戏设置。
    /// </summary>
    public class MainMenuScreen : MonoBehaviour
    {
        [SerializeField] private Button startButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private SettingsPanel settingsPanel;

        private void Awake()
        {
            if (startButton != null)
            {
                startButton.onClick.AddListener(OnStartClicked);
            }

            if (settingsButton != null)
            {
                settingsButton.onClick.AddListener(OnSettingsClicked);
            }
        }

        private void OnStartClicked()
        {
            SceneFlow.GoToGame();
        }

        private void OnSettingsClicked()
        {
            if (settingsPanel == null)
            {
                Debug.LogWarning("[MainMenuScreen] 未绑定 SettingsPanel。");
                return;
            }

            settingsPanel.Open("退出游戏", SceneFlow.QuitGame);
        }
    }
}
