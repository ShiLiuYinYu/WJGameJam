using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using WJ.Gameplay;

namespace WJ.UI
{
    /// <summary>
    /// 水果交互控制器：统一处理「从物品栏取出 / 放到拼果盘 / 放回物品栏 / 移动盘中水果」。
    /// 挂在全屏输入区上，由它接收左键点击，再按指针所在区域分发；
    /// 同时负责让「手持水果」图标跟随鼠标。
    /// </summary>
    public class FruitInteractionController : MonoBehaviour, IPointerClickHandler
    {
        [Header("区域")]
        [SerializeField] private InventoryView inventoryView;
        [SerializeField] private PlatterView platterView;

        [Header("跟随鼠标的水果图标")]
        [SerializeField] private RectTransform dragIcon;
        [SerializeField] private Image dragIconImage;
        [SerializeField] private TextMeshProUGUI dragIconLabel;

        [Header("依赖")]
        [SerializeField] private SettingsPanel settingsPanel;

        private FruitInventory inventory;
        private FruitDefinition held;

        private void Start()
        {
            if (BusinessSession.Current != null)
            {
                inventory = BusinessSession.Current.Inventory;
            }

            if (inventory == null)
            {
                inventory = new FruitInventory();
                Debug.LogWarning("[FruitInteractionController] 未找到 BusinessSession，物品栏使用临时数据。");
            }

            RefreshInventoryView();
            SetDragIconVisible(false);
        }

        private void Update()
        {
            if (held == null)
            {
                return;
            }

            if (settingsPanel != null && settingsPanel.IsOpen)
            {
                SetDragIconVisible(false);
                return;
            }

            SetDragIconVisible(true);
            FollowMouse();
        }

        /// <inheritdoc />
        public void OnPointerClick(PointerEventData eventData)
        {
            if (settingsPanel != null && settingsPanel.IsOpen)
            {
                return;
            }

            if (eventData.button != PointerEventData.InputButton.Left)
            {
                return;
            }

            if (held == null)
            {
                TryPickUp(eventData.position);
            }
            else
            {
                TryDrop(eventData.position);
            }

            RefreshInventoryView();
        }

        /// <summary>结束营业回收：把盘面上与手持的水果全部放回物品栏。</summary>
        public void RecyclePlatterToInventory()
        {
            if (platterView != null)
            {
                var fruits = platterView.TakeAllFruits();
                for (int i = 0; i < fruits.Count; i++)
                {
                    inventory.Put(fruits[i]);
                }
            }

            if (held != null)
            {
                inventory.Put(held);
                held = null;
                SetDragIconVisible(false);
            }

            RefreshInventoryView();
        }

        private void TryPickUp(Vector2 screenPoint)
        {
            FruitDefinition definition;

            if (inventoryView != null && inventoryView.TryGetFruitAtScreenPoint(screenPoint, out definition))
            {
                if (inventory.TryTake(definition))
                {
                    held = definition;
                    ShowHeldIcon();
                }

                return;
            }

            if (platterView != null && platterView.TryTakeTopFruit(screenPoint, out definition))
            {
                held = definition;
                ShowHeldIcon();
            }
        }

        private void TryDrop(Vector2 screenPoint)
        {
            if (inventoryView != null && inventoryView.ContainsScreenPoint(screenPoint))
            {
                inventory.Put(held);
                held = null;
                SetDragIconVisible(false);
                return;
            }

            if (platterView != null && platterView.ContainsScreenPoint(screenPoint))
            {
                platterView.PlaceFruit(held, screenPoint);
                held = null;
                SetDragIconVisible(false);
            }
        }

        private void ShowHeldIcon()
        {
            if (dragIconImage != null && held != null)
            {
                dragIconImage.color = held.Color;
            }

            if (dragIconLabel != null && held != null)
            {
                dragIconLabel.text = held.DisplayName;
            }

            SetDragIconVisible(true);
        }

        private void FollowMouse()
        {
            if (dragIcon == null)
            {
                return;
            }

            var parent = dragIcon.parent as RectTransform;
            if (parent == null)
            {
                return;
            }

            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, Input.mousePosition, null, out Vector2 localPoint))
            {
                dragIcon.anchoredPosition = localPoint;
            }
        }

        private void SetDragIconVisible(bool visible)
        {
            if (dragIcon != null && dragIcon.gameObject.activeSelf != visible)
            {
                dragIcon.gameObject.SetActive(visible);
            }
        }

        private void RefreshInventoryView()
        {
            if (inventoryView != null)
            {
                inventoryView.Refresh(inventory);
            }
        }
    }
}
