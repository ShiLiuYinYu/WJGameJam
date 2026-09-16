using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WJ.Gameplay;

namespace WJ.UI
{
    /// <summary>
    /// 物品栏中的单个格子：显示水果色块、名称与右下角数量。
    /// </summary>
    public class InventorySlotView : MonoBehaviour
    {
        [SerializeField] private Image icon;
        [SerializeField] private TextMeshProUGUI nameLabel;
        [SerializeField] private TextMeshProUGUI countLabel;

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
        public void Bind(FruitDefinition definition, int count)
        {
            Definition = definition;

            if (nameLabel != null)
            {
                nameLabel.text = definition != null ? definition.DisplayName : string.Empty;
            }

            if (icon != null && definition != null)
            {
                Color color = definition.Color;
                if (count <= 0)
                {
                    color *= 0.4f;
                }

                color.a = 1f;
                icon.color = color;
            }

            SetCount(count);
        }

        /// <summary>刷新数量文本。</summary>
        public void SetCount(int count)
        {
            if (countLabel != null)
            {
                countLabel.text = count.ToString();
            }
        }

        /// <summary>屏幕点是否落在该格子上。</summary>
        public bool ContainsScreenPoint(Vector2 screenPoint)
        {
            return RectTransformUtility.RectangleContainsScreenPoint(SlotRect, screenPoint, null);
        }
    }
}
