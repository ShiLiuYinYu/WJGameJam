using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WJ.Audio;
using WJ.Core;
using WJ.Gameplay;

namespace WJ.UI
{
    /// <summary>
    /// 营业场景 HUD：右上角游戏设置按钮、当前营业状态文本，以及结束营业时的拼盘回收。
    /// </summary>
    public class GameScreen : MonoBehaviour
    {
        [SerializeField] private Button settingsButton;
        [SerializeField] private TextMeshProUGUI statusLabel;
        [SerializeField] private SettingsPanel settingsPanel;
        [SerializeField] private FruitInteractionController fruitController;

        private void Start()
        {
            AudioManager.Instance.PlayBgm(AudioManager.BgmGameplay);

            if (settingsButton != null)
            {
                settingsButton.onClick.AddListener(OnSettingsClicked);
            }

            if (statusLabel != null)
            {
                statusLabel.text = "营业中 · 第 " + PlayerProfile.CurrentDay + " 天";
            }
        }

        private void OnSettingsClicked()
        {
            if (settingsPanel == null)
            {
                Debug.LogWarning("[GameScreen] 未绑定 SettingsPanel。");
                return;
            }

            settingsPanel.Open("结束营业", OnEndBusinessClicked);
        }

        private void OnEndBusinessClicked()
        {
            if (fruitController != null)
            {
                fruitController.RecyclePlatterToInventory();
            }

            SceneFlow.GoToMainMenu();
        }
    }
}
