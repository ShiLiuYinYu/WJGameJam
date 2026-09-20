using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WJ.Audio;
using WJ.Core;
using WJ.Gameplay;

namespace WJ.UI
{
    /// <summary>
    /// 通关场景控制器：玩家推进到第 10 天时展示本轮游玩的统计信息，
    /// 并清除自动存档位（槽位 0，即界面上的「存档位 1」）。
    /// 背景沿用结算场景的浅色木板，因此文字统一使用深棕色。
    /// </summary>
    public class ClearScreen : MonoBehaviour
    {
        [Header("统计显示")]
        [SerializeField] private TextMeshProUGUI titleLabel;
        [SerializeField] private TextMeshProUGUI maxMoneyLabel;
        [SerializeField] private TextMeshProUGUI servedCustomersLabel;
        [SerializeField] private TextMeshProUGUI soldFruitsLabel;

        [Header("返回按钮")]
        [SerializeField] private Button backButton;

        private void Start()
        {
            AudioManager.Instance.PlayBgm(AudioManager.BgmSettlement);

            // 通关后清除自动存档位（槽位 0，UI 上显示为「存档位 1」）。
            PlayerProfile.ClearAutoSave();

            if (titleLabel != null)
            {
                titleLabel.text = "恭喜通关";
            }

            if (maxMoneyLabel != null)
            {
                maxMoneyLabel.text = "￥" + PlayerProfile.MaxMoney;
            }

            if (servedCustomersLabel != null)
            {
                servedCustomersLabel.text = PlayerProfile.CustomersServed + " 位";
            }

            if (soldFruitsLabel != null)
            {
                soldFruitsLabel.text = PlayerProfile.FruitsSold + " 个";
            }

            if (backButton != null)
            {
                backButton.onClick.AddListener(OnBackClicked);
            }
        }

        private void OnBackClicked()
        {
            SceneFlow.GoToCover();
        }
    }
}
