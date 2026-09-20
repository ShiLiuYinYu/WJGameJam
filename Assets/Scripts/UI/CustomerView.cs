using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WJ.Gameplay;

namespace WJ.UI
{
    /// <summary>
    /// 出餐口的顾客视图：立绘 + 点单对话框 + 耐心倒计时。
    /// 立绘数组按「种类 × 2 + 性别」× 每张 25 帧（5×5 雪碧图）顺序排列（小孩男 / 小孩女 / …），
    /// 逐帧随耐心推进（25s / 25 帧）；缺帧时回退占位色块。
    /// </summary>
    public class CustomerView : MonoBehaviour
    {
        /// <summary>每张立绘的帧数（5 列 × 5 行）。</summary>
        public const int FramesPerPortrait = 25;

        [Header("立绘")]
        [SerializeField] private Image portrait;
        [SerializeField] private Sprite[] frames;

        [Header("对话")]
        [SerializeField] private TextMeshProUGUI nameLabel;
        [SerializeField] private TextMeshProUGUI dialogueLabel;

        [Header("耐心倒计时")]
        [SerializeField] private Image patienceFill;
        [SerializeField] private TextMeshProUGUI patienceLabel;

        [Header("提示")]
        [SerializeField] private TextMeshProUGUI hintLabel;

        private int portraitBaseIndex;
        private int currentFrame = -1;
        private Color fallbackColor = Color.white;

        /// <summary>显示一位顾客的立绘与点单。</summary>
        public void ShowCustomer(CustomerOrder order)
        {
            if (order == null)
            {
                return;
            }

            CustomerDefinition customer = order.Customer;
            portraitBaseIndex = customer.PortraitIndex * FramesPerPortrait;
            fallbackColor = CustomerCatalog.GetFallbackColor(customer.Kind);
            currentFrame = -1;

            if (portrait != null)
            {
                portrait.enabled = true;
            }

            SetFrame(0);

            if (nameLabel != null)
            {
                nameLabel.text = customer.DisplayName;
            }

            if (dialogueLabel != null)
            {
                dialogueLabel.text = order.DialogueText;
            }

            SetPatience(1f, BusinessSession.CustomerPatience);
        }

        /// <summary>清空顾客显示并给出说明（如「今日顾客已接待完」）。</summary>
        public void ShowIdle(string message)
        {
            if (portrait != null)
            {
                portrait.enabled = false;
            }

            currentFrame = -1;

            if (nameLabel != null)
            {
                nameLabel.text = string.Empty;
            }

            if (dialogueLabel != null)
            {
                dialogueLabel.text = message;
            }

            SetPatience(0f, 0f);
        }

        /// <summary>刷新耐心倒计时（比例 0~1 与剩余秒数），并按耐心推进立绘帧。</summary>
        public void SetPatience(float ratio, float seconds)
        {
            if (patienceFill != null)
            {
                patienceFill.fillAmount = Mathf.Clamp01(ratio);
                patienceFill.color = Color.Lerp(new Color(0.86f, 0.28f, 0.28f, 1f), new Color(0.29f, 0.62f, 0.42f, 1f), Mathf.Clamp01(ratio));
            }

            if (patienceLabel != null)
            {
                patienceLabel.text = seconds > 0f ? Mathf.CeilToInt(seconds) + "s" : string.Empty;
            }

            if (portrait != null && portrait.enabled && seconds > 0f)
            {
                int frame = Mathf.Clamp(Mathf.FloorToInt(BusinessSession.CustomerPatience - seconds), 0, FramesPerPortrait - 1);
                SetFrame(frame);
            }
        }

        /// <summary>在提示行显示一条反馈文本。</summary>
        public void ShowFeedback(string message, Color color)
        {
            if (hintLabel != null)
            {
                hintLabel.text = message;
                hintLabel.color = color;
            }
        }

        private void SetFrame(int frame)
        {
            if (frame == currentFrame)
            {
                return;
            }

            currentFrame = frame;

            if (portrait == null)
            {
                return;
            }

            int index = portraitBaseIndex + frame;
            Sprite sprite = frames != null && index >= 0 && index < frames.Length ? frames[index] : null;
            portrait.sprite = sprite;
            portrait.preserveAspect = true;
            portrait.color = sprite != null ? Color.white : fallbackColor;
        }
    }
}
