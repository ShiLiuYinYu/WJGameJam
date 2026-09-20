using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using WJ.Audio;
using WJ.Gameplay;

namespace WJ.UI
{
    /// <summary>
    /// 商店交互控制器：处理「从果摊拖动水果到购物车（+1）」与「从购物车拖回果摊（-1）」。
    /// 挂在全屏输入区上，由它接收指针事件，再按所在区域分发；同时让拖拽图标跟随鼠标。
    /// </summary>
    public class ShopInteractionController : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        private enum DragMode
        {
            None,
            Add,
            Remove,
        }

        [Header("区域")]
        [SerializeField] private ShopScreen shopScreen;
        [SerializeField] private ShopPanelView stallView;
        [SerializeField] private ShopPanelView cartView;

        [Header("跟随鼠标的水果图标")]
        [SerializeField] private RectTransform dragIcon;
        [SerializeField] private Image dragIconImage;
        [SerializeField] private TextMeshProUGUI dragIconLabel;

        private DragMode mode;
        private FruitDefinition dragFruit;

        private void Start()
        {
            SetDragIconVisible(false);
        }

        private void Update()
        {
            if (dragFruit == null)
            {
                return;
            }

            SetDragIconVisible(true);
            FollowMouse();
        }

        /// <inheritdoc />
        public void OnPointerDown(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left)
            {
                return;
            }

            FruitDefinition definition;

            // 果摊：按下即选货，拖到购物车松手 +1
            if (stallView != null && stallView.TryGetFruitAtScreenPoint(eventData.position, out definition))
            {
                mode = DragMode.Add;
                dragFruit = definition;
                ShowIcon(definition);
                return;
            }

            // 购物车：按下即拿起，拖回果摊松手 -1
            if (cartView != null
                && cartView.TryGetFruitAtScreenPoint(eventData.position, out definition)
                && shopScreen != null
                && shopScreen.GetCartCount(definition) > 0)
            {
                mode = DragMode.Remove;
                dragFruit = definition;
                ShowIcon(definition);
            }
        }

        /// <inheritdoc />
        public void OnDrag(PointerEventData eventData)
        {
            if (dragFruit != null)
            {
                FollowMouse();
            }
        }

        /// <inheritdoc />
        public void OnPointerUp(PointerEventData eventData)
        {
            if (dragFruit == null)
            {
                return;
            }

            if (shopScreen != null)
            {
                if (mode == DragMode.Add && cartView != null && cartView.ContainsScreenPoint(eventData.position))
                {
                    if (shopScreen.TryAddToCart(dragFruit))
                    {
                        AudioManager.Instance.PlaySfx(AudioManager.SfxPlaceFruit);
                    }
                }
                else if (mode == DragMode.Remove && stallView != null && stallView.ContainsScreenPoint(eventData.position))
                {
                    shopScreen.TryRemoveFromCart(dragFruit);
                }
            }

            mode = DragMode.None;
            dragFruit = null;
            SetDragIconVisible(false);
        }

        private void ShowIcon(FruitDefinition definition)
        {
            if (dragIconImage != null && definition != null)
            {
                Sprite sprite = ResolveIconSprite(definition);
                dragIconImage.sprite = sprite;
                dragIconImage.preserveAspect = sprite != null;
                dragIconImage.color = sprite != null ? Color.white : definition.Color;
            }

            if (dragIconLabel != null && definition != null)
            {
                // 有水果贴图时不再叠加名称，避免压住贴图。
                dragIconLabel.text = ResolveIconSprite(definition) != null ? string.Empty : definition.DisplayName;
            }

            SetDragIconVisible(true);
        }

        /// <summary>取该水果在果摊 / 购物车格子上的图标精灵；都没有时返回 null（回退色块）。</summary>
        private Sprite ResolveIconSprite(FruitDefinition definition)
        {
            Sprite sprite;

            if (stallView != null && stallView.TryGetIconSprite(definition, out sprite))
            {
                return sprite;
            }

            if (cartView != null && cartView.TryGetIconSprite(definition, out sprite))
            {
                return sprite;
            }

            return null;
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
    }
}
