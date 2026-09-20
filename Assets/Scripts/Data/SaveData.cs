using System;
using System.Collections.Generic;

namespace WJ.Data
{
    /// <summary>
    /// 单个存档槽位的可序列化数据（纯数据，不含场景对象引用）。
    /// 由 <see cref="WJ.Gameplay.PlayerProfile"/> 写入与还原，<see cref="SaveSystem"/> 负责 JSON 落盘。
    /// </summary>
    [Serializable]
    public class SaveData
    {
        /// <summary>存档格式版本号，便于后续结构迁移。</summary>
        public int version = SaveSystem.CurrentVersion;

        /// <summary>保存时刻的现实系统时间，格式 <c>yyyy-MM-dd HH:mm</c>。</summary>
        public string savedAt;

        /// <summary>游戏内天数（从 1 开始）。</summary>
        public int day;

        /// <summary>玩家持有的金钱。</summary>
        public int money;

        /// <summary>当天是否已经营业过。</summary>
        public bool businessDoneToday;

        /// <summary>当天是否已经升级过店铺。</summary>
        public bool upgradedToday;

        /// <summary>商店升级等级（0 ~ 3）。</summary>
        public int shopLevel;

        /// <summary>当日累计收入。</summary>
        public int dayIncome;

        /// <summary>当日累计支出。</summary>
        public int dayExpense;

        /// <summary>物品栏各水果数量。</summary>
        public List<FruitCount> inventory = new List<FruitCount>();

        /// <summary>待收货队列各水果数量。</summary>
        public List<FruitCount> pendingDeliveries = new List<FruitCount>();

        /// <summary>本轮游玩中持有过的最大金钱数额。</summary>
        public int maxMoney;

        /// <summary>本轮游玩中累计接待的顾客数。</summary>
        public int customersServed;

        /// <summary>本轮游玩中累计卖出的水果数。</summary>
        public int fruitsSold;
    }

    /// <summary>水果标识与数量的键值对，用于存档中的物品栏与待收货队列。</summary>
    [Serializable]
    public class FruitCount
    {
        /// <summary>水果标识（对应 <see cref="WJ.Gameplay.FruitDefinition.Id"/>）。</summary>
        public string fruitId;

        /// <summary>数量。</summary>
        public int count;
    }
}
