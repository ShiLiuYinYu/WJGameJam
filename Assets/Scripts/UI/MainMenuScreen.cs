using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WJ.Audio;
using WJ.Core;
using WJ.Gameplay;

namespace WJ.UI
{
    /// <summary>
    /// 主菜单界面控制器。
    /// 展示玩家金钱（额度）与当前天数，提供开始营业 / 进货（商店）/ 店铺升级 / 存档读档 / 游戏设置入口。
    /// 同一天只能营业一次：已营业后「开始营业」按钮置灰。
    /// </summary>
    public class MainMenuScreen : MonoBehaviour
    {
        private static readonly Color StartEnabledColor = new Color(0.29f, 0.62f, 0.42f, 1f);
        private static readonly Color StartDisabledColor = new Color(0.30f, 0.34f, 0.37f, 1f);

        [Header("信息显示")]
        [SerializeField] private TextMeshProUGUI moneyLabel;
        [SerializeField] private TextMeshProUGUI dayLabel;

        [Header("按钮")]
        [SerializeField] private Button startButton;
        [SerializeField] private Button shopButton;
        [SerializeField] private Button upgradeButton;
        [SerializeField] private Button saveLoadButton;
        [SerializeField] private Button settingsButton;

        [Header("设置面板")]
        [SerializeField] private SettingsPanel settingsPanel;

        [Header("存档读档面板")]
        [SerializeField] private SaveLoadPanel saveLoadPanel;

        [Header("店铺升级确认弹窗")]
        [SerializeField] private UpgradePanel upgradePanel;

        private TextMeshProUGUI upgradeLabel;

        private void Start()
        {
            AudioManager.Instance.PlayBgm(AudioManager.BgmMainMenu);

            if (upgradeButton != null)
            {
                upgradeLabel = upgradeButton.GetComponentInChildren<TextMeshProUGUI>();
            }

            if (startButton != null)
            {
                startButton.onClick.AddListener(OnStartClicked);
            }

            if (shopButton != null)
            {
                shopButton.onClick.AddListener(OnShopClicked);
            }

            if (upgradeButton != null)
            {
                upgradeButton.onClick.AddListener(OnUpgradeClicked);
            }

            if (saveLoadButton != null)
            {
                saveLoadButton.onClick.AddListener(OnSaveLoadClicked);
            }

            if (settingsButton != null)
            {
                settingsButton.onClick.AddListener(OnSettingsClicked);
            }

            Refresh();
        }

        /// <summary>刷新金钱、天数与「开始营业」可用状态。</summary>
        public void Refresh()
        {
            if (moneyLabel != null)
            {
                moneyLabel.text = "￥" + PlayerProfile.Money;
            }

            if (dayLabel != null)
            {
                dayLabel.text = "第 " + PlayerProfile.CurrentDay + " 天";
            }

            if (startButton != null)
            {
                bool available = !PlayerProfile.BusinessDoneToday;
                startButton.interactable = available;

                if (startButton.image != null)
                {
                    // 使用按钮底图精灵时用「白/灰」相乘着色，回退色块时用原来的绿/灰。
                    if (startButton.image.sprite != null)
                    {
                        startButton.image.color = available ? Color.white : StartDisabledColor;
                    }
                    else
                    {
                        startButton.image.color = available ? StartEnabledColor : StartDisabledColor;
                    }
                }
            }

            if (upgradeButton != null)
            {
                upgradeButton.interactable = PlayerProfile.CanUpgradeShop;
            }

            if (upgradeLabel != null)
            {
                if (PlayerProfile.ShopLevel >= PlayerProfile.MaxShopLevel)
                {
                    upgradeLabel.text = "店铺升级(已满级)";
                }
                else if (PlayerProfile.UpgradedToday)
                {
                    upgradeLabel.text = "店铺升级(今日已升级)";
                }
                else
                {
                    upgradeLabel.text = "店铺升级(￥" + PlayerProfile.NextShopUpgradeCost + ")";
                }
            }
        }

        private void OnStartClicked()
        {
            if (PlayerProfile.BusinessDoneToday)
            {
                return;
            }

            // 进入营业即标记今日已营业，避免同一天重复营业。
            PlayerProfile.MarkBusinessDone();
            SceneFlow.GoToGame();
        }

        private void OnShopClicked()
        {
            SceneFlow.GoToShop();
        }

        private void OnUpgradeClicked()
        {
            if (upgradePanel == null)
            {
                Debug.LogWarning("[MainMenuScreen] 未绑定 UpgradePanel。");
                return;
            }

            if (!PlayerProfile.CanUpgradeShop)
            {
                return;
            }

            int cost = PlayerProfile.NextShopUpgradeCost;
            upgradePanel.Open(
                "升级店铺需要 ￥" + cost + "（每天只能升级一次）。\n当前等级 " + PlayerProfile.ShopLevel + "。确定升级吗？",
                ConfirmUpgrade);
        }

        private void ConfirmUpgrade()
        {
            int cost;
            if (!PlayerProfile.TryUpgradeShop(out cost))
            {
                Refresh();
                return;
            }

            AudioManager.Instance.PlaySfx(AudioManager.SfxPayMoney);
            Refresh();
        }

        private void OnSaveLoadClicked()
        {
            if (saveLoadPanel == null)
            {
                Debug.LogWarning("[MainMenuScreen] 未绑定 SaveLoadPanel。");
                return;
            }

            saveLoadPanel.Open(Refresh);
        }

        private void OnSettingsClicked()
        {
            if (settingsPanel == null)
            {
                Debug.LogWarning("[MainMenuScreen] 未绑定 SettingsPanel。");
                return;
            }

            settingsPanel.Open("返回主菜单", SceneFlow.GoToCover);
        }
    }
}
