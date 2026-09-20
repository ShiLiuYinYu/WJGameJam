using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WJ.Gameplay;

namespace WJ.UI
{
    /// <summary>
    /// 商店中的单个水果格子：底图为 物品栏格子，图标为水果贴图（缺图时回退色块），
    /// 附带文本显示进货单价或数量。果摊与购物车共用该视图。
    /// </summary>
    public class ShopSlotView : MonoBehaviour
    {
        [SerializeField] private Image icon;
        [SerializeField] private TextMeshProUGUI nameLabel;
        [SerializeField] private TextMeshProUGUI valueLabel;

        private RectTransform rect;

        /// <summary>该格子对应的水果种类，未绑定时为 null。</summary>
        public FruitDefinition Definition { get; private set; }

        /// <summary>该格子图标使用的精灵图，未配置时为 null（此时回退为色块）。</summary>
        public Sprite IconSprite
        {
            get { return icon != null ? icon.sprite : null; }
        }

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

            bool hasSprite = icon != null && icon.sprite != null;

            // 有水果贴图时不再叠加名称文字，避免压住贴图。
            if (nameLabel != null)
            {
                nameLabel.text = definition != null && !hasSprite ? definition.DisplayName : string.Empty;
            }

            if (icon != null && definition != null)
            {
                if (hasSprite)
                {
                    icon.color = new Color(1f, 1f, 1f, dim ? 0.35f : 1f);
                }
                else
                {
                    Color color = definition.Color;
                    if (dim)
                    {
                        color *= 0.4f;
                    }

                    color.a = 1f;
                    icon.color = color;
                }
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
