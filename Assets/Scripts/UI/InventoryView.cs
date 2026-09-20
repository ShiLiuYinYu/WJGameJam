using System.Collections.Generic;
using UnityEngine;
using WJ.Gameplay;

namespace WJ.UI
{
    /// <summary>
    /// 左侧物品栏视图：把格子绑定到水果目录并刷新数量，并提供按屏幕点拾取格子的查询。
    /// </summary>
    public class InventoryView : MonoBehaviour
    {
        [SerializeField] private RectTransform slotContainer;

        private readonly List<InventorySlotView> slots = new List<InventorySlotView>();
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

            slots.AddRange(slotContainer.GetComponentsInChildren<InventorySlotView>(true));
        }

        /// <summary>按水果目录绑定全部格子并刷新数量。</summary>
        public void Refresh(FruitInventory inventory)
        {
            var fruits = FruitCatalog.Fruits;

            for (int i = 0; i < slots.Count; i++)
            {
                FruitDefinition definition = i < fruits.Count ? fruits[i] : null;
                int count = definition != null && inventory != null ? inventory.GetCount(definition) : 0;
                slots[i].Bind(definition, count);
            }
        }

        /// <summary>屏幕点是否落在物品栏区域内。</summary>
        public bool ContainsScreenPoint(Vector2 screenPoint)
        {
            return RectTransformUtility.RectangleContainsScreenPoint(PanelRect, screenPoint, null);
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

        /// <summary>取屏幕点下（最上层）格子对应的水果种类；没有命中返回 false。</summary>
        public bool TryGetFruitAtScreenPoint(Vector2 screenPoint, out FruitDefinition definition)
        {
            definition = null;

            for (int i = slots.Count - 1; i >= 0; i--)
            {
                if (slots[i].Definition != null && slots[i].ContainsScreenPoint(screenPoint))
                {
                    definition = slots[i].Definition;
                    return true;
                }
            }

            return false;
        }
    }
}
