using System.Collections.Generic;
using UnityEngine;
using WJ.Gameplay;

namespace WJ.UI
{
    /// <summary>
    /// 商店区域视图：把格子绑定到水果目录，并提供「果摊展示 / 购物车刷新」与屏幕点命中查询。
    /// 果摊与购物车各挂一份。
    /// </summary>
    public class ShopPanelView : MonoBehaviour
    {
        [SerializeField] private RectTransform slotContainer;

        private readonly List<ShopSlotView> slots = new List<ShopSlotView>();
        private RectTransform rect;

        private RectTransform PanelRect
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

        private void Awake()
        {
            slots.Clear();

            if (slotContainer == null)
            {
                return;
            }

            slots.AddRange(slotContainer.GetComponentsInChildren<ShopSlotView>(true));
        }

        /// <summary>按果摊语义展示全部水果（已解锁显示进货单价，未解锁显示锁定态与解锁天数）。</summary>
        public void ShowStall()
        {
            var fruits = FruitCatalog.Fruits;

            for (int i = 0; i < slots.Count; i++)
            {
                FruitDefinition definition = i < fruits.Count ? fruits[i] : null;
                bool locked = definition != null && !PlayerProfile.IsFruitUnlocked(definition);
                string value;
                if (definition == null)
                {
                    value = string.Empty;
                }
                else if (locked)
                {
                    value = "第 " + definition.UnlockDay + " 天解锁";
                }
                else
                {
                    value = "￥" + definition.BuyPrice;
                }

                slots[i].Bind(definition, value, locked, locked);
            }
        }

        /// <summary>按购物车内容刷新全部格子（附带文本为数量，数量为 0 时压暗）。</summary>
        public void RefreshCart(ShoppingCart cart)
        {
            var fruits = FruitCatalog.Fruits;

            for (int i = 0; i < slots.Count; i++)
            {
                FruitDefinition definition = i < fruits.Count ? fruits[i] : null;
                int count = definition != null && cart != null ? cart.GetCount(definition) : 0;
                slots[i].Bind(definition, "×" + count, count <= 0);
            }
        }

        /// <summary>取某个水果种类对应格子的图标精灵；没有精灵时返回 false。</summary>
        public bool TryGetIconSprite(FruitDefinition definition, out Sprite sprite)
        {
            sprite = null;

            if (definition == null)
            {
                return false;
            }

            for (int i = 0; i < slots.Count; i++)
            {
                if (slots[i].Definition == definition)
                {
                    sprite = slots[i].IconSprite;
                    return sprite != null;
                }
            }

            return false;
        }

        /// <summary>屏幕点是否落在该区域内。</summary>
        public bool ContainsScreenPoint(Vector2 screenPoint)
        {
            return RectTransformUtility.RectangleContainsScreenPoint(PanelRect, screenPoint, null);
        }

        /// <summary>取屏幕点下（最上层）格子对应的水果种类；没有命中返回 false。</summary>
        public bool TryGetFruitAtScreenPoint(Vector2 screenPoint, out FruitDefinition definition)
        {
            definition = null;

            for (int i = slots.Count - 1; i >= 0; i--)
            {
                if (slots[i].Definition != null && !slots[i].IsLocked && slots[i].ContainsScreenPoint(screenPoint))
                {
                    definition = slots[i].Definition;
                    return true;
                }
            }

            return false;
        }
    }
}
