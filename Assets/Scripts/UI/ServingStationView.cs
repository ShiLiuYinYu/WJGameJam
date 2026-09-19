using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WJ.Audio;
using WJ.Gameplay;

namespace WJ.UI
{
    /// <summary>
    /// 出餐台视图：右侧 3/4 区域上方的出餐口 + 下方的当日收入显示。
    /// 负责判断果盘是否已被拖到出餐口（高亮提示）、执行出餐结算并刷新当日收入文本。
    /// 后续顾客头像与需求对话框在此扩展。
    /// </summary>
    public class ServingStationView : MonoBehaviour
    {
        [Header("出餐口")]
        [SerializeField] private RectTransform hatchRect;
        [SerializeField] private Image hatchImage;
        [SerializeField] private Color normalColor = new Color(0.22f, 0.30f, 0.26f, 1f);
        [SerializeField] private Color readyColor = new Color(0.29f, 0.62f, 0.42f, 1f);

        [Header("结算")]
        [SerializeField] private PlatterView platterView;
        [Range(0f, 1f)]
        [SerializeField] private float readyOverlapRatio = 0.6f;

        [Header("当日收入")]
        [SerializeField] private TextMeshProUGUI revenueLabel;

        private void Start()
        {
            RefreshRevenueLabel();
            SetHighlight(false);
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
        /// 尝试出餐结算：盘上有水果才卖出（收入 = 果盘价格），并清空盘面、刷新当日收入。
        /// </summary>
        /// <returns>是否完成了一次出餐。</returns>
        public bool TryServe()
        {
            if (platterView == null)
            {
                return false;
            }

            var session = BusinessSession.Current;
            if (session == null || !session.TryServePlatter(platterView.PlacedFruits, out int revenue))
            {
                return false;
            }

            platterView.ClearPlacedFruits();
            AudioManager.Instance.PlaySfx(AudioManager.SfxCollectMoney);
            RefreshRevenueLabel();
            return true;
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
