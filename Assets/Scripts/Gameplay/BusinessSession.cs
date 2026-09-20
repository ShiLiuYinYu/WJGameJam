using System;
using System.Collections.Generic;
using UnityEngine;
using WJ.Levels;

namespace WJ.Gameplay
{
    /// <summary>
    /// 单次营业会话的运行时状态。
    /// 进入营业场景时生成当日顾客队列（数量 / 外观 / 偏好），并承载接待进度与顾客耐心计时。
    /// 金钱与物品栏等跨场景数据由 <see cref="PlayerProfile"/> 统一持有。
    /// </summary>
    public class BusinessSession : MonoBehaviour
    {
        /// <summary>每位顾客的耐心时长（秒）；超时顾客离开，本单作废。</summary>
        public const float CustomerPatience = 25f;

        /// <summary>当前营业会话实例，未进入营业场景时为 null。</summary>
        public static BusinessSession Current { get; private set; }

        [SerializeField] private int currentLevelId = 1;

        private readonly List<CustomerOrder> queue = new List<CustomerOrder>();
        private int currentIndex = -1;
        private float patienceRemaining;
        private bool lastCustomerTimedOut;

        /// <summary>顾客队列 / 接待进度变化时触发（首位进店、出餐、超时、全部接待完）。</summary>
        public event Action StateChanged;

        /// <summary>当前关卡序号。</summary>
        public int CurrentLevelId => currentLevelId;

        /// <summary>当前关卡定义，未配置时返回 null。</summary>
        public LevelDefinition CurrentLevel => LevelCatalog.Get(currentLevelId);

        /// <summary>本次营业的物品栏状态（跨场景共享 <see cref="PlayerProfile.Inventory"/>）。</summary>
        public FruitInventory Inventory { get; private set; }

        /// <summary>耐心计时是否暂停（打开设置面板时暂停）。</summary>
        public bool Paused { get; set; }

        /// <summary>上一位顾客是否是因耐心耗尽而离开（供界面提示）。</summary>
        public bool LastCustomerTimedOut => lastCustomerTimedOut;

        /// <summary>当前正在接待的顾客；全部接待完或尚未开始时为 null。</summary>
        public CustomerOrder CurrentCustomer
        {
            get { return currentIndex >= 0 && currentIndex < queue.Count ? queue[currentIndex] : null; }
        }

        /// <summary>当日顾客总数。</summary>
        public int TotalCustomers => queue.Count;

        /// <summary>尚未接待的顾客数（含当前这位）。</summary>
        public int RemainingCustomers
        {
            get
            {
                int remaining = queue.Count - currentIndex;
                return remaining > 0 ? remaining : 0;
            }
        }

        /// <summary>今日顾客是否已全部接待完。</summary>
        public bool AllCustomersServed => currentIndex >= queue.Count;

        /// <summary>当前顾客剩余耐心（秒）。</summary>
        public float PatienceRemaining => patienceRemaining;

        /// <summary>当前顾客耐心比例（0~1），用于倒计时表现。</summary>
        public float PatienceRatio => CustomerPatience > 0f ? Mathf.Clamp01(patienceRemaining / CustomerPatience) : 0f;

        private void Awake()
        {
            Current = this;
            Inventory = PlayerProfile.Inventory;
            BuildQueue();
        }

        private void OnDestroy()
        {
            if (Current == this)
            {
                Current = null;
            }
        }

        private void Update()
        {
            if (Paused || CurrentCustomer == null)
            {
                return;
            }

            patienceRemaining -= Time.deltaTime;
            if (patienceRemaining <= 0f)
            {
                // 超时：顾客离开，本单作废（盘上水果保留）。
                lastCustomerTimedOut = true;
                AdvanceCustomer();
            }
        }

        /// <summary>按当前天数 / 商店等级 / 果盘容量生成当日顾客队列，并让第一位进店。</summary>
        private void BuildQueue()
        {
            queue.Clear();

            int count = PlayerProfile.CustomersPerDay;
            for (int i = 0; i < count; i++)
            {
                queue.Add(CustomerOrder.Create(PlayerProfile.CurrentDay, PlayerProfile.ShopLevel, PlayerProfile.PlatterCapacity));
            }

            currentIndex = queue.Count > 0 ? 0 : queue.Count;
            patienceRemaining = CustomerPatience;
            lastCustomerTimedOut = false;
            RaiseStateChanged();
        }

        /// <summary>
        /// 结算一次出餐：盘上有水果且当前有顾客时，按满足比例计价并接待下一位。
        /// </summary>
        /// <param name="fruits">果盘上的水果（空盘不结算）。</param>
        /// <returns>结算结果；未能出餐时为 null。</returns>
        public CustomerServeResult TryServePlatter(IReadOnlyList<FruitDefinition> fruits)
        {
            if (fruits == null || fruits.Count == 0)
            {
                return null;
            }

            CustomerOrder order = CurrentCustomer;
            if (order == null)
            {
                return null;
            }

            int basePrice = PlatterPricing.Calculate(fruits);
            int matched = order.CountMatched(fruits);
            bool satisfied = order.IsFullySatisfied(fruits);
            int revenue = Mathf.RoundToInt(basePrice * order.GetSatisfactionMultiplier(fruits));
            PlayerProfile.CreditIncome(revenue);
            PlayerProfile.RecordCustomerServed(fruits.Count);

            var result = new CustomerServeResult(order, matched, order.Preferences.Count, satisfied, basePrice, revenue);
            lastCustomerTimedOut = false;
            AdvanceCustomer();
            return result;
        }

        private void AdvanceCustomer()
        {
            currentIndex++;
            patienceRemaining = CustomerPatience;
            RaiseStateChanged();
        }

        private void RaiseStateChanged()
        {
            if (StateChanged != null)
            {
                StateChanged();
            }
        }
    }
}
