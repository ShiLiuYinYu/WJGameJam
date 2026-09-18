using System.Collections.Generic;
using UnityEngine;

namespace WJ.Gameplay
{
    /// <summary>
    /// 玩家跨场景的运行时状态：金钱、当前天数、物品栏、当日收支与待收货水果。
    /// 主菜单 / 营业场景 / 商店场景 / 结算场景共享同一份数据。
    /// 骨架阶段仅保存在内存中；后续接入 `WJ.Data` 存档时，从这里序列化落盘。
    /// </summary>
    public static class PlayerProfile
    {
        /// <summary>每次结算固定运费。</summary>
        public const int ShippingFee = 20;

        private static bool initialized;
        private static int money;
        private static int currentDay;
        private static bool businessDoneToday;
        private static int dayIncome;
        private static int dayExpense;
        private static FruitInventory inventory;
        private static readonly Dictionary<string, int> pendingDeliveries = new Dictionary<string, int>();

        /// <summary>玩家持有的金钱。</summary>
        public static int Money
        {
            get
            {
                EnsureInitialized();
                return money;
            }
        }

        /// <summary>当前天数（从 1 开始）。</summary>
        public static int CurrentDay
        {
            get
            {
                EnsureInitialized();
                return currentDay;
            }
        }

        /// <summary>今天是否已经营业过（同一天只能营业一次）。</summary>
        public static bool BusinessDoneToday
        {
            get
            {
                EnsureInitialized();
                return businessDoneToday;
            }
        }

        /// <summary>当日累计收入（出餐即时累加，结算界面展示）。</summary>
        public static int DayIncome
        {
            get
            {
                EnsureInitialized();
                return dayIncome;
            }
        }

        /// <summary>当日累计支出（商店结算即时累加，结算界面展示）。</summary>
        public static int DayExpense
        {
            get
            {
                EnsureInitialized();
                return dayExpense;
            }
        }

        /// <summary>玩家跨场景的物品栏。</summary>
        public static FruitInventory Inventory
        {
            get
            {
                EnsureInitialized();
                return inventory;
            }
        }

        /// <summary>在进入播放模式时重置为初始状态（第一天、无金钱、初始水果）。</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnSubsystemRegistration()
        {
            Reset();
        }

        /// <summary>首次访问时按初始状态初始化。</summary>
        public static void EnsureInitialized()
        {
            if (!initialized)
            {
                Reset();
            }
        }

        /// <summary>把玩家状态重置为初始状态：第 1 天、无金钱、物品栏按目录默认数量。</summary>
        public static void Reset()
        {
            initialized = true;
            money = 0;
            currentDay = 1;
            businessDoneToday = false;
            dayIncome = 0;
            dayExpense = 0;
            inventory = new FruitInventory();
            pendingDeliveries.Clear();
        }

        /// <summary>金钱是否足够支付。</summary>
        public static bool CanAfford(int amount)
        {
            EnsureInitialized();
            return amount <= money;
        }

        /// <summary>
        /// 尝试支付一笔金钱（同时计入当日支出）。
        /// </summary>
        /// <returns>金钱不足时返回 false 且不做任何改变。</returns>
        public static bool TrySpend(int amount)
        {
            EnsureInitialized();

            if (amount <= 0)
            {
                return true;
            }

            if (money < amount)
            {
                return false;
            }

            money -= amount;
            dayExpense += amount;
            return true;
        }

        /// <summary>增加收入（出餐即时入账，同时计入当日收入）。</summary>
        public static void CreditIncome(int amount)
        {
            EnsureInitialized();

            if (amount <= 0)
            {
                return;
            }

            money += amount;
            dayIncome += amount;
        }

        /// <summary>标记今天已营业（同一天不能再次营业）。</summary>
        public static void MarkBusinessDone()
        {
            EnsureInitialized();
            businessDoneToday = true;
        }

        /// <summary>把购买的水果加入待收货队列，在下一天统一到货。</summary>
        public static void QueueDelivery(FruitDefinition fruit, int amount)
        {
            EnsureInitialized();

            if (fruit == null || amount <= 0)
            {
                return;
            }

            pendingDeliveries.TryGetValue(fruit.Id, out int current);
            pendingDeliveries[fruit.Id] = current + amount;
        }

        /// <summary>取某种水果待收货的数量。</summary>
        public static int GetPendingCount(FruitDefinition fruit)
        {
            if (fruit == null)
            {
                return 0;
            }

            return pendingDeliveries.TryGetValue(fruit.Id, out int count) ? count : 0;
        }

        /// <summary>
        /// 进入下一天：待收货水果到货写入物品栏，清空当日收支、重置营业标记、天数 +1。
        /// </summary>
        public static void AdvanceDay()
        {
            EnsureInitialized();

            var fruits = FruitCatalog.Fruits;
            for (int i = 0; i < fruits.Count; i++)
            {
                FruitDefinition fruit = fruits[i];
                if (pendingDeliveries.TryGetValue(fruit.Id, out int amount) && amount > 0)
                {
                    inventory.Put(fruit, amount);
                }
            }

            pendingDeliveries.Clear();
            currentDay++;
            businessDoneToday = false;
            dayIncome = 0;
            dayExpense = 0;
        }
    }
}
