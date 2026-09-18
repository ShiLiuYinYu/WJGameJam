using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WJ.Gameplay;

namespace WJ.UI
{
    /// <summary>
    /// 商店中的单个水果格子：显示水果色块、名称与附带文本（价格或数量）。
    /// 果摊与购物车共用该视图。
    /// </summary>
    public class ShopSlotView : MonoBehaviour
    {
        [SerializeField] private Image icon;
        [SerializeField] private TextMeshProUGUI nameLabel;
        [SerializeField] private TextMeshProUGUI valueLabel;

        private RectTransform rect;

        /// <summary>该格子对应的水果种类，未绑定时为 null。</summary>
        public FruitDefinition Definition { get; private set; }

        private RectTransform SlotRect
        {
            get
            {
                if (rect == null)
                {
                    rect = (RectTransform)transform;
                }

                return rect;
            }
        }

        /// <summary>把格子绑定到某个水果种类并刷新显示。</summary>
        /// <param name="definition">水果种类。</param>
        /// <param name="value">附带文本（果摊显示价格，购物车显示数量）。</param>
        /// <param name="dim">是否压暗（数量为 0 的购物车格子）。</param>
        public void Bind(FruitDefinition definition, string value, bool dim)
        {
            Definition = definition;

            if (nameLabel != null)
            {
                nameLabel.text = definition != null ? definition.DisplayName : string.Empty;
            }

            if (icon != null && definition != null)
            {
                Color color = definition.Color;
                if (dim)
                {
                    color *= 0.4f;
                }

                color.a = 1f;
                icon.color = color;
            }

            SetValue(value);
        }

        /// <summary>刷新附带文本。</summary>
        public void SetValue(string value)
        {
            if (valueLabel != null)
            {
                valueLabel.text = value;
            }
        }

        /// <summary>屏幕点是否落在该格子上。</summary>
        public bool ContainsScreenPoint(Vector2 screenPoint)
        {
            return RectTransformUtility.RectangleContainsScreenPoint(SlotRect, screenPoint, null);
        }
    }
}
