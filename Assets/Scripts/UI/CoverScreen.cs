using UnityEngine;
using UnityEngine.UI;
using WJ.Audio;
using WJ.Core;
using WJ.Gameplay;

namespace WJ.UI
{
    /// <summary>
    /// 封面场景界面控制器（游戏最外层入口）。
    /// 居中展示游戏标题，以及开始游戏 / 读取存档 / 游戏设置 / 退出游戏四个入口。
    /// </summary>
    public class CoverScreen : MonoBehaviour
    {
        [Header("按钮")]
        [SerializeField] private Button startButton;
        [SerializeField] private Button loadButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button quitButton;

        [Header("设置面板")]
        [SerializeField] private SettingsPanel settingsPanel;

        [Header("存档读档面板")]
        [SerializeField] private SaveLoadPanel saveLoadPanel;

        private void Start()
        {
            AudioManager.Instance.PlayBgm(AudioManager.BgmCover);

            if (startButton != null)
            {
                startButton.onClick.AddListener(OnStartClicked);
            }

            if (loadButton != null)
            {
                loadButton.onClick.AddListener(OnLoadClicked);
            }

            if (settingsButton != null)
            {
                settingsButton.onClick.AddListener(OnSettingsClicked);
            }

            if (quitButton != null)
            {
                quitButton.onClick.AddListener(OnQuitClicked);
            }
        }

        private void OnStartClicked()
        {
            // 开始游戏 = 新游戏：重置玩家进度后进入主菜单枢纽。
            PlayerProfile.Reset();
            SceneFlow.GoToMainMenu();
        }

        private void OnLoadClicked()
        {
            if (saveLoadPanel == null)
            {
                Debug.LogWarning("[CoverScreen] 未绑定 SaveLoadPanel。");
                return;
            }

            // 读档成功后直接进入主菜单枢纽继续游戏。
            saveLoadPanel.Open(SceneFlow.GoToMainMenu);
        }

        private void OnSettingsClicked()
        {
            if (settingsPanel == null)
            {
                Debug.LogWarning("[CoverScreen] 未绑定 SettingsPanel。");
                return;
            }

            settingsPanel.Open("退出游戏", SceneFlow.QuitGame);
        }

        private void OnQuitClicked()
        {
            SceneFlow.QuitGame();
        }
    }
}
