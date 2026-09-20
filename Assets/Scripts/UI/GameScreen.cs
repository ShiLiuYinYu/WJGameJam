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

            if (settingsPanel != null)
            {
                settingsPanel.Closed += OnSettingsClosed;
            }

            var session = BusinessSession.Current;
            if (session != null)
            {
                session.StateChanged += RefreshStatus;
            }

            RefreshStatus();
        }

        private void OnDestroy()
        {
            if (settingsPanel != null)
            {
                settingsPanel.Closed -= OnSettingsClosed;
            }

            var session = BusinessSession.Current;
            if (session != null)
            {
                session.StateChanged -= RefreshStatus;
            }
        }

        private void RefreshStatus()
        {
            if (statusLabel == null)
            {
                return;
            }

            var session = BusinessSession.Current;
            string text = "营业中 · 第 " + PlayerProfile.CurrentDay + " 天";
            if (session != null)
            {
                text += session.AllCustomersServed
                    ? " · 今日已接待完"
                    : " · 剩余顾客 " + session.RemainingCustomers;
            }

            statusLabel.text = text;
        }

        private void OnSettingsClicked()
        {
            if (settingsPanel == null)
            {
                Debug.LogWarning("[GameScreen] 未绑定 SettingsPanel。");
                return;
            }

            var session = BusinessSession.Current;
            if (session != null)
            {
                session.Paused = true;
            }

            settingsPanel.Open("结束营业", OnEndBusinessClicked);
        }

        private void OnSettingsClosed()
        {
            var session = BusinessSession.Current;
            if (session != null)
            {
                session.Paused = false;
            }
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
