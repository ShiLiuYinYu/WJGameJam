using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WJ.Audio;
using WJ.Core;
using WJ.Gameplay;

namespace WJ.UI
{
    /// <summary>
    /// 商店界面控制器：管理购物车、右下纸片的列竖式（目前金钱 - 所需金钱 = 余额）、确认结算与下一天。
    /// 确认结算时立即扣款（货款 + 运费），水果计入待收货队列，次日到货。
    /// </summary>
    public class ShopScreen : MonoBehaviour
    {
        [Header("区域")]
        [SerializeField] private ShopPanelView stallView;
        [SerializeField] private ShopPanelView cartView;

        [Header("列竖式显示")]
        [SerializeField] private TextMeshProUGUI moneyLabel;
        [SerializeField] private TextMeshProUGUI costLabel;
        [SerializeField] private TextMeshProUGUI balanceLabel;
        [SerializeField] private TextMeshProUGUI hintLabel;

        [Header("按钮")]
        [SerializeField] private Button backButton;
        [SerializeField] private Button checkoutButton;
        [SerializeField] private Button nextDayButton;

        private readonly ShoppingCart cart = new ShoppingCart();

        private void Start()
        {
            AudioManager.Instance.PlayBgm(AudioManager.BgmGameplay);

            if (backButton != null)
            {
                backButton.onClick.AddListener(OnBackClicked);
            }

            if (checkoutButton != null)
            {
                checkoutButton.onClick.AddListener(OnCheckoutClicked);
            }

            if (nextDayButton != null)
            {
                nextDayButton.onClick.AddListener(OnNextDayClicked);
            }

            if (stallView != null)
            {
                stallView.ShowStall();
            }

            SetHint("从左侧果摊拖动水果到购物车，每次 1 个。");
            Refresh();
        }

        /// <summary>取购物车中某种水果已选购的数量。</summary>
        public int GetCartCount(FruitDefinition fruit)
        {
            return cart.GetCount(fruit);
        }

        /// <summary>向购物车加入 1 个水果。</summary>
        public bool TryAddToCart(FruitDefinition fruit)
        {
            if (fruit == null)
            {
                return false;
            }

            cart.Add(fruit);
            SetHint("已选择 " + fruit.DisplayName + " ×1");
            Refresh();
            return true;
        }

        /// <summary>从购物车移除 1 个水果。</summary>
        public bool TryRemoveFromCart(FruitDefinition fruit)
        {
            if (fruit == null || !cart.TryRemove(fruit))
            {
                return false;
            }

            SetHint("已移除 " + fruit.DisplayName + " ×1");
            Refresh();
            return true;
        }

        private void OnBackClicked()
        {
            // 放弃本次选购（购物车为场景级状态），直接返回主菜单。
            SceneFlow.GoToMainMenu();
        }

        private void OnCheckoutClicked()
        {
            if (cart.ItemCount == 0)
            {
                SetHint("购物车为空，请先选择水果。");
                return;
            }

            int total = cart.CalculateCost() + PlayerProfile.ShippingFee;
            if (!PlayerProfile.TrySpend(total))
            {
                SetHint("金钱不足：需要 ￥" + total + "，目前 ￥" + PlayerProfile.Money + "。");
                return;
            }

            var fruits = FruitCatalog.Fruits;
            for (int i = 0; i < fruits.Count; i++)
            {
                FruitDefinition fruit = fruits[i];
                int count = cart.GetCount(fruit);
                if (count > 0)
                {
                    PlayerProfile.QueueDelivery(fruit, count);
                }
            }

            cart.Clear();
            AudioManager.Instance.PlaySfx(AudioManager.SfxPayMoney);
            SetHint("已确认结算：支出 ￥" + total + "（含运费 ￥" + PlayerProfile.ShippingFee + "），水果次日到货。");
            Refresh();
        }

        private void OnNextDayClicked()
        {
            SceneFlow.GoToSettlement();
        }

        private void Refresh()
        {
            if (cartView != null)
            {
                cartView.RefreshCart(cart);
            }

            int money = PlayerProfile.Money;
            int cost = cart.ItemCount > 0 ? cart.CalculateCost() + PlayerProfile.ShippingFee : 0;

            // 列竖式：被减数（目前金钱）在上，减数（所需金钱）在下，横线下方为余额。
            if (moneyLabel != null)
            {
                moneyLabel.text = "￥" + money;
            }

            if (costLabel != null)
            {
                costLabel.text = "￥" + cost;
            }

            if (balanceLabel != null)
            {
                balanceLabel.text = "￥" + (money - cost);
            }

            if (checkoutButton != null)
            {
                checkoutButton.interactable = cart.ItemCount > 0;
            }

            // 购物车不为空时先结算，避免漏单。
            if (nextDayButton != null)
            {
                nextDayButton.interactable = cart.ItemCount == 0;
            }
        }

        private void SetHint(string message)
        {
            if (hintLabel != null)
            {
                hintLabel.text = message;
            }
        }
    }
}
