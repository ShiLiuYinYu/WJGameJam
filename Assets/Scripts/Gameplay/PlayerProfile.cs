using System.Collections.Generic;
using UnityEngine;
using WJ.Data;

namespace WJ.Gameplay
{
    /// <summary>
    /// 玩家跨场景的运行时状态：金钱、当前天数、物品栏、当日收支与待收货水果。
    /// 主菜单 / 营业场景 / 商店场景 / 结算场景共享同一份数据。
    /// 通过 <see cref="CaptureSaveData"/> / <see cref="ApplySaveData"/> 与 <see cref="SaveSystem"/> 双向转换；
    /// 推进到第二天时自动写入自动存档槽（槽位 0）。
    /// </summary>
    public static class PlayerProfile
    {
        /// <summary>每次结算固定运费。</summary>
        public const int ShippingFee = 20;

        /// <summary>商店最高等级（0 ~ 3）。</summary>
        public const int MaxShopLevel = 3;

        /// <summary>基础果盘容量（3 × 3 = 9 格）。</summary>
        public const int BasePlatterCapacity = 9;

        /// <summary>第 1 次升级后的果盘容量（3 × 4 = 12 格）。</summary>
        public const int UpgradedPlatterCapacity = 12;

        /// <summary>基础每日顾客数。</summary>
        public const int BaseCustomersPerDay = 3;

        /// <summary>通关天数：推进到第 10 天即通关。</summary>
        public const int ClearDay = 10;

        /// <summary>每日顾客数随天数增长：每 N 天 +1。</summary>
        public const int CustomerGrowthDays = 2;

        private static readonly int[] ShopUpgradeCosts = { 50, 100, 200 };

        private static bool initialized;
        private static int money;
        private static int currentDay;
        private static bool businessDoneToday;
        private static bool upgradedToday;
        private static int shopLevel;
        private static int dayIncome;
        private static int dayExpense;
        private static int maxMoney;
        private static int customersServed;
        private static int fruitsSold;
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

        /// <summary>今天是否已经升级过店铺（同一天只能升级一次）。</summary>
        public static bool UpgradedToday
        {
            get
            {
                EnsureInitialized();
                return upgradedToday;
            }
        }

        /// <summary>当前商店等级（0 ~ <see cref="MaxShopLevel"/>）。</summary>
        public static int ShopLevel
        {
            get
            {
                EnsureInitialized();
                return shopLevel;
            }
        }

        /// <summary>当前果盘容量（格）：第 1 次升级后为 3 × 4，否则为 3 × 3。</summary>
        public static int PlatterCapacity
        {
            get
            {
                EnsureInitialized();
                return shopLevel >= 1 ? UpgradedPlatterCapacity : BasePlatterCapacity;
            }
        }

        /// <summary>
        /// 今日顾客数 = 基础 3 人 + 每 <see cref="CustomerGrowthDays"/> 天 +1（按已过天数），
        /// 第 3 次升级后再 +1。
        /// </summary>
        public static int CustomersPerDay
        {
            get
            {
                EnsureInitialized();
                int growth = (currentDay - 1) / CustomerGrowthDays;
                int upgradeBonus = shopLevel >= 3 ? 1 : 0;
                return BaseCustomersPerDay + growth + upgradeBonus;
            }
        }

        /// <summary>是否还能升级店铺（未满级且今天未升级过）。</summary>
        public static bool CanUpgradeShop
        {
            get
            {
                EnsureInitialized();
                return shopLevel < MaxShopLevel && !upgradedToday;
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

        /// <summary>本轮游玩中持有过的最大金钱数额。</summary>
        public static int MaxMoney
        {
            get
            {
                EnsureInitialized();
                return maxMoney;
            }
        }

        /// <summary>本轮游玩中累计接待的顾客数。</summary>
        public static int CustomersServed
        {
            get
            {
                EnsureInitialized();
                return customersServed;
            }
        }

        /// <summary>本轮游玩中累计卖出的水果数。</summary>
        public static int FruitsSold
        {
            get
            {
                EnsureInitialized();
                return fruitsSold;
            }
        }

        /// <summary>当前是否已推进到通关天数（第 10 天）。</summary>
        public static bool HasReachedClearDay
        {
            get
            {
                EnsureInitialized();
                return currentDay >= ClearDay;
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
            upgradedToday = false;
            shopLevel = 0;
            dayIncome = 0;
            dayExpense = 0;
            maxMoney = 0;
            customersServed = 0;
            fruitsSold = 0;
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

            if (money > maxMoney)
            {
                maxMoney = money;
            }
        }

        /// <summary>
        /// 记录一次成功接待：顾客数 +1、卖出水果数累加。
        /// </summary>
        /// <param name="fruitCount">本次出餐卖出的水果数量。</param>
        public static void RecordCustomerServed(int fruitCount)
        {
            EnsureInitialized();

            customersServed++;
            if (fruitCount > 0)
            {
                fruitsSold += fruitCount;
            }
        }

        /// <summary>清除自动存档位（槽位 0，即界面上的「存档位 1」）。通关时调用。</summary>
        public static void ClearAutoSave()
        {
            SaveSystem.Delete(SaveSystem.AutoSlotIndex);
        }

        /// <summary>标记今天已营业（同一天不能再次营业）。</summary>
        public static void MarkBusinessDone()
        {
            EnsureInitialized();
            businessDoneToday = true;
        }

        /// <summary>某种水果在当前天数是否已解锁（解锁天 ≤ 当前天数）。</summary>
        public static bool IsFruitUnlocked(FruitDefinition fruit)
        {
            EnsureInitialized();
            return fruit != null && currentDay >= fruit.UnlockDay;
        }

        /// <summary>升到下一级商店所需费用；已满级时返回 0。</summary>
        public static int NextShopUpgradeCost
        {
            get
            {
                EnsureInitialized();
                return shopLevel < MaxShopLevel ? ShopUpgradeCosts[shopLevel] : 0;
            }
        }

        /// <summary>
        /// 尝试升级商店：未满级、今天未升级过且金钱足够时扣款并提升等级（同时写自动存档）。
        /// </summary>
        /// <param name="cost">本次实际花费；失败时为 0。</param>
        /// <returns>是否升级成功。</returns>
        public static bool TryUpgradeShop(out int cost)
        {
            EnsureInitialized();
            cost = 0;

            if (!CanUpgradeShop)
            {
                return false;
            }

            int price = ShopUpgradeCosts[shopLevel];
            if (!TrySpend(price))
            {
                return false;
            }

            cost = price;
            shopLevel++;
            upgradedToday = true;
            SaveSystem.Save(SaveSystem.AutoSlotIndex, CaptureSaveData());
            return true;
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

        /// <summary>把当前玩家状态导出为可落盘的存档数据。</summary>
        public static SaveData CaptureSaveData()
        {
            EnsureInitialized();

            var data = new SaveData
            {
                day = currentDay,
                money = money,
                businessDoneToday = businessDoneToday,
                upgradedToday = upgradedToday,
                shopLevel = shopLevel,
                dayIncome = dayIncome,
                dayExpense = dayExpense,
                maxMoney = maxMoney,
                customersServed = customersServed,
                fruitsSold = fruitsSold,
            };

            var fruits = FruitCatalog.Fruits;
            for (int i = 0; i < fruits.Count; i++)
            {
                FruitDefinition fruit = fruits[i];
                data.inventory.Add(new FruitCount
                {
                    fruitId = fruit.Id,
                    count = inventory.GetCount(fruit),
                });
                data.pendingDeliveries.Add(new FruitCount
                {
                    fruitId = fruit.Id,
                    count = GetPendingCount(fruit),
                });
            }

            return data;
        }

        /// <summary>用存档数据覆盖当前玩家状态（读档）。null 时忽略。</summary>
        public static void ApplySaveData(SaveData data)
        {
            if (data == null)
            {
                return;
            }

            // 先重置为初始状态，避免存档中未记录的水果沿用旧数据。
            Reset();

            money = data.money;
            currentDay = data.day > 0 ? data.day : 1;
            businessDoneToday = data.businessDoneToday;
            upgradedToday = data.upgradedToday;
            shopLevel = data.shopLevel < 0 ? 0 : (data.shopLevel > MaxShopLevel ? MaxShopLevel : data.shopLevel);
            dayIncome = data.dayIncome;
            dayExpense = data.dayExpense;
            maxMoney = data.maxMoney > money ? data.maxMoney : money;
            customersServed = data.customersServed;
            fruitsSold = data.fruitsSold;

            var fruits = FruitCatalog.Fruits;
            for (int i = 0; i < fruits.Count; i++)
            {
                FruitDefinition fruit = fruits[i];
                inventory.SetCount(fruit, FindCount(data.inventory, fruit.Id));
                int pending = FindCount(data.pendingDeliveries, fruit.Id);
                if (pending > 0)
                {
                    pendingDeliveries[fruit.Id] = pending;
                }
            }
        }

        private static int FindCount(List<FruitCount> entries, string fruitId)
        {
            if (entries == null)
            {
                return 0;
            }

            for (int i = 0; i < entries.Count; i++)
            {
                if (entries[i].fruitId == fruitId)
                {
                    return entries[i].count;
                }
            }

            return 0;
        }

        /// <summary>
        /// 进入下一天：待收货水果到货写入物品栏，清空当日收支、重置营业 / 升级标记、天数 +1。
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
            upgradedToday = false;
            dayIncome = 0;
            dayExpense = 0;

            // 推进到第二天即写入自动存档槽（槽位 0）。
            SaveSystem.Save(SaveSystem.AutoSlotIndex, CaptureSaveData());
        }
    }
}
