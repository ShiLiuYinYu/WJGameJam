using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using WJ.Audio;
using WJ.Gameplay;

namespace WJ.UI
{
    /// <summary>
    /// 水果交互控制器：统一处理「从物品栏取出 / 放到果盘 / 放回物品栏 / 移动盘中水果 / 拖动果盘到出餐口」。
    /// 挂在全屏输入区上，由它接收指针事件，再按所在区域分发；
    /// 同时负责让「手持水果」图标跟随鼠标。
    /// 左键按在果盘空白处并移动 = 拖动果盘，原地按下抬起 = 点击放置/拾取水果。
    /// </summary>
    public class FruitInteractionController : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        /// <summary>按下后移动超过该像素距离即视为「拖动果盘」，否则视为点击。</summary>
        private const float DragThreshold = 12f;

        [Header("区域")]
        [SerializeField] private InventoryView inventoryView;
        [SerializeField] private PlatterView platterView;

        [Header("出餐口")]
        [SerializeField] private ServingStationView servingStation;

        [Header("跟随鼠标的水果图标")]
        [SerializeField] private RectTransform dragIcon;
        [SerializeField] private Image dragIconImage;
        [SerializeField] private TextMeshProUGUI dragIconLabel;

        [Header("依赖")]
        [SerializeField] private SettingsPanel settingsPanel;

        [Header("提示文本")]
        [SerializeField] private TextMeshProUGUI hintLabel;

        private FruitInventory inventory;
        private FruitDefinition held;
        private bool pressed;
        private bool draggingPlate;
        private Vector2 pressPosition;
        private float hintClearTime;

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
            if (hintLabel != null && hintClearTime > 0f && Time.unscaledTime >= hintClearTime)
            {
                hintLabel.text = string.Empty;
                hintClearTime = 0f;
            }

            if (held == null)
            {
                return;
            }

            if (IsSettingsOpen())
            {
                SetDragIconVisible(false);
                return;
            }

            SetDragIconVisible(true);
            FollowMouse();
        }

        /// <inheritdoc />
        public void OnPointerDown(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left || IsSettingsOpen())
            {
                return;
            }

            pressed = true;
            draggingPlate = false;
            pressPosition = eventData.position;

            // 左键按下即拾取，之后拖动鼠标即可移动水果（按下拖动）。
            if (held == null)
            {
                TryPickUp(eventData.position);
                RefreshInventoryView();
            }
        }

        /// <inheritdoc />
        public void OnDrag(PointerEventData eventData)
        {
            if (!pressed)
            {
                return;
            }

            // 手持水果时拖动只是让手持图标跟随鼠标，抬手即放置（不拖果盘）
            if (held != null)
            {
                FollowMouse();
                return;
            }

            if (platterView == null)
            {
                return;
            }

            if (!draggingPlate)
            {
                if (Vector2.Distance(eventData.position, pressPosition) < DragThreshold || !platterView.BeginPlateDrag(pressPosition))
                {
                    return;
                }

                draggingPlate = true;
            }

            platterView.DragPlateTo(eventData.position);

            if (servingStation != null)
            {
                servingStation.SetHighlight(servingStation.IsPlateReady(platterView.PlateRect));
            }
        }

        /// <inheritdoc />
        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left || !pressed)
            {
                return;
            }

            pressed = false;

            if (draggingPlate)
            {
                EndPlateDrag();
                return;
            }

            if (IsSettingsOpen())
            {
                return;
            }

            if (held != null)
            {
                TryDrop(eventData.position);
                RefreshInventoryView();
            }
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

                platterView.ResetPlatePosition();
            }

            if (held != null)
            {
                inventory.Put(held);
                held = null;
                SetDragIconVisible(false);
            }

            RefreshInventoryView();
        }

        private void EndPlateDrag()
        {
            bool ready = servingStation != null && platterView != null && servingStation.IsPlateReady(platterView.PlateRect);
            if (ready)
            {
                servingStation.TryServe();
            }

            draggingPlate = false;

            if (platterView != null)
            {
                platterView.ResetPlatePosition();
            }

            if (servingStation != null)
            {
                servingStation.SetHighlight(false);
            }
        }

        private bool IsSettingsOpen()
        {
            return settingsPanel != null && settingsPanel.IsOpen;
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
                Sprite sprite = null;
                if (inventoryView != null)
                {
                    inventoryView.TryGetIconSprite(held, out sprite);
                }

                // 果盘按体积限容：放不下时退回物品栏并提示。
                if (!platterView.CanPlace(held))
                {
                    ShowHint("果盘放不下了");
                    inventory.Put(held);
                    held = null;
                    SetDragIconVisible(false);
                    return;
                }

                platterView.PlaceFruit(held, sprite, screenPoint);
                AudioManager.Instance.PlaySfx(AudioManager.SfxPlaceFruit);
                held = null;
                SetDragIconVisible(false);
            }
        }

        /// <summary>在提示文本上显示一条限时消息。</summary>
        private void ShowHint(string message)
        {
            if (hintLabel == null)
            {
                return;
            }

            hintLabel.text = message;
            hintClearTime = Time.unscaledTime + 2f;
        }

        private void ShowHeldIcon()
        {
            if (held == null)
            {
                return;
            }

            Sprite sprite = null;
            bool hasSprite = inventoryView != null && inventoryView.TryGetIconSprite(held, out sprite);

            if (dragIconImage != null)
            {
                dragIconImage.sprite = hasSprite ? sprite : null;
                dragIconImage.preserveAspect = hasSprite;
                dragIconImage.color = hasSprite ? Color.white : held.Color;
            }

            if (dragIconLabel != null)
            {
                dragIconLabel.text = hasSprite ? string.Empty : held.DisplayName;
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
