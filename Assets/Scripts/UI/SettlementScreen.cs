using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using WJ.Audio;
using WJ.Core;
using WJ.Gameplay;

namespace WJ.UI
{
    /// <summary>
    /// 结算场景控制器：展示当日收入与支出，按任意键进入下一天并返回主菜单。
    /// </summary>
    public class SettlementScreen : MonoBehaviour
    {
        [Header("结算显示")]
        [SerializeField] private TextMeshProUGUI titleLabel;
        [SerializeField] private TextMeshProUGUI incomeLabel;
        [SerializeField] private TextMeshProUGUI expenseLabel;
        [SerializeField] private TextMeshProUGUI hintLabel;

        private float readyTime;

        private void Start()
        {
            AudioManager.Instance.PlayBgm(AudioManager.BgmSettlement);

            if (titleLabel != null)
            {
                titleLabel.text = "第 " + PlayerProfile.CurrentDay + " 天结算";
            }

            if (incomeLabel != null)
            {
                incomeLabel.text = "￥" + PlayerProfile.DayIncome;
            }

            if (expenseLabel != null)
            {
                expenseLabel.text = "￥" + PlayerProfile.DayExpense;
            }

            if (hintLabel != null)
            {
                hintLabel.text = "按任意键进入下一天";
            }

            // 留出一小段缓冲，避免进入场景的按键被立刻当成「进入下一天」。
            readyTime = Time.unscaledTime + 0.25f;
        }

        private void Update()
        {
            if (Time.unscaledTime < readyTime)
            {
                return;
            }

            if (AnyKeyPressed())
            {
                PlayerProfile.AdvanceDay();

                // 推进到第 10 天即通关：进入通关场景（不再回主菜单）。
                if (PlayerProfile.HasReachedClearDay)
                {
                    SceneFlow.GoToClear();
                }
                else
                {
                    SceneFlow.GoToMainMenu();
                }
            }
        }

        /// <summary>是否检测到任意按键。</summary>
        private static bool AnyKeyPressed()
        {
            // 旧输入系统（activeInputHandler = Both 时可用）
            if (Input.anyKeyDown)
            {
                return true;
            }

            // 新输入系统兜底：项目若切换为「仅新输入系统」仍可用
            var keyboard = Keyboard.current;
            return keyboard != null && keyboard.anyKey.wasPressedThisFrame;
        }
    }
}
