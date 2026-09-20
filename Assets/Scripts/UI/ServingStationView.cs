using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WJ.Audio;
using WJ.Gameplay;

namespace WJ.UI
{
    /// <summary>
    /// 出餐台视图：右侧 3/4 区域上方的出餐口（含顾客立绘 / 点单 / 耐心倒计时）+ 下方的当日收入显示。
    /// 负责判断果盘是否已被拖到出餐口（高亮提示）、执行带顾客判定的出餐结算并刷新界面。
    /// </summary>
    public class ServingStationView : MonoBehaviour
    {
        private static readonly Color SuccessColor = new Color(0.24f, 0.62f, 0.36f, 1f);
        private static readonly Color WarnColor = new Color(0.82f, 0.46f, 0.20f, 1f);

        [Header("出餐口")]
        [SerializeField] private RectTransform hatchRect;
        [SerializeField] private Image hatchImage;
        [SerializeField] private Color normalColor = new Color(0.22f, 0.30f, 0.26f, 1f);
        [SerializeField] private Color readyColor = new Color(0.29f, 0.62f, 0.42f, 1f);

        [Header("结算")]
        [SerializeField] private PlatterView platterView;
        [Range(0f, 1f)]
        [SerializeField] private float readyOverlapRatio = 0.6f;

        [Header("顾客")]
        [SerializeField] private CustomerView customerView;

        [Header("当日收入")]
        [SerializeField] private TextMeshProUGUI revenueLabel;

        private float feedbackClearTime;

        private void Start()
        {
            RefreshRevenueLabel();
            SetHighlight(false);

            var session = BusinessSession.Current;
            if (session != null)
            {
                session.StateChanged += RefreshCustomer;
            }

            RefreshCustomer();
        }

        private void OnDestroy()
        {
            var session = BusinessSession.Current;
            if (session != null)
            {
                session.StateChanged -= RefreshCustomer;
            }
        }

        private void Update()
        {
            var session = BusinessSession.Current;
            if (session != null && customerView != null && session.CurrentCustomer != null)
            {
                customerView.SetPatience(session.PatienceRatio, session.PatienceRemaining);
            }

            if (feedbackClearTime > 0f && Time.unscaledTime >= feedbackClearTime)
            {
                feedbackClearTime = 0f;
                if (customerView != null)
                {
                    customerView.ShowFeedback(string.Empty, Color.white);
                }
            }
        }

        /// <summary>果盘是否已经推进出餐口（垂直重叠达到阈值）。</summary>
        public bool IsPlateReady(RectTransform plate)
        {
            if (hatchRect == null || plate == null)
            {
                return false;
            }

            float hatchBottom = hatchRect.TransformPoint(new Vector3(0f, hatchRect.rect.yMin, 0f)).y;
            float hatchTop = hatchRect.TransformPoint(new Vector3(0f, hatchRect.rect.yMax, 0f)).y;
            float hatchHeight = hatchTop - hatchBottom;
            if (hatchHeight <= 0f)
            {
                return false;
            }

            float plateTop = float.NegativeInfinity;
            var corners = new Vector3[4];
            plate.GetWorldCorners(corners);
            for (int i = 0; i < corners.Length; i++)
            {
                plateTop = Mathf.Max(plateTop, corners[i].y);
            }

            float overlap = Mathf.Clamp(plateTop - hatchBottom, 0f, hatchHeight);
            return overlap / hatchHeight >= readyOverlapRatio;
        }

        /// <summary>拖动果盘经过出餐口时切换高亮，提示「可以出餐」。</summary>
        public void SetHighlight(bool ready)
        {
            if (hatchImage != null)
            {
                hatchImage.color = ready ? readyColor : normalColor;
            }
        }

        /// <summary>
        /// 尝试出餐结算：盘上有水果且当前有顾客时，按满足比例计价（全满足 1.5×），
        /// 并清空盘面、刷新当日收入与顾客显示。
        /// </summary>
        /// <returns>是否完成了一次出餐。</returns>
        public bool TryServe()
        {
            if (platterView == null)
            {
                return false;
            }

            var session = BusinessSession.Current;
            if (session == null)
            {
                return false;
            }

            CustomerServeResult result = session.TryServePlatter(platterView.PlacedFruits);
            if (result == null)
            {
                ShowFeedback(session.AllCustomersServed ? "今日顾客已接待完" : "现在没有顾客", WarnColor);
                return false;
            }

            platterView.ClearPlacedFruits();
            AudioManager.Instance.PlaySfx(AudioManager.SfxCollectMoney);
            RefreshRevenueLabel();

            string message = result.IsFullySatisfied
                ? "谢谢！这是给你的钱～ ￥" + result.Revenue
                : "唔…这不是我想要的。（" + result.MatchedCount + "/" + result.RequiredCount + "）￥" + result.Revenue;
            ShowFeedback(message, result.IsFullySatisfied ? SuccessColor : WarnColor);
            return true;
        }

        private void RefreshCustomer()
        {
            if (customerView == null)
            {
                return;
            }

            var session = BusinessSession.Current;
            bool timedOut = session != null && session.LastCustomerTimedOut;

            if (session == null || session.CurrentCustomer == null)
            {
                customerView.ShowIdle("今日顾客已接待完");
            }
            else
            {
                customerView.ShowCustomer(session.CurrentCustomer);
            }

            if (timedOut)
            {
                ShowFeedback("顾客等不及走了…", WarnColor);
            }
        }

        private void ShowFeedback(string message, Color color)
        {
            if (customerView == null)
            {
                return;
            }

            customerView.ShowFeedback(message, color);
            feedbackClearTime = string.IsNullOrEmpty(message) ? 0f : Time.unscaledTime + 2.5f;
        }

        private void RefreshRevenueLabel()
        {
            if (revenueLabel == null)
            {
                return;
            }

            revenueLabel.text = "￥" + PlayerProfile.DayIncome;
        }
    }
}
