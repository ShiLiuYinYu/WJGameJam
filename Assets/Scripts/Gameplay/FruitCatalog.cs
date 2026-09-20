using System.Collections.Generic;
using UnityEngine;

namespace WJ.Gameplay
{
    /// <summary>
    /// 水果目录。
    /// 当前为代码内置的占位数据（10 种水果，进货价 = 出售价的一半），
    /// 后续接入配置表（ScriptableObject / JSON）后替换实现，对外接口保持不变。
    /// </summary>
    public static class FruitCatalog
    {
        private static readonly List<FruitDefinition> fruits = new List<FruitDefinition>
        {
            // 第 1 天解锁的 4 种，也是玩家开局的初始库存（各 2 个）
            new FruitDefinition("apple", "苹果", new Color(0.85f, 0.27f, 0.27f, 1f), 2, 28, 14, 4, 1),
            new FruitDefinition("strawberry", "草莓", new Color(0.90f, 0.24f, 0.33f, 1f), 2, 7, 3, 1, 1),
            new FruitDefinition("cherry", "樱桃", new Color(0.72f, 0.10f, 0.20f, 1f), 2, 16, 8, 2, 1),
            new FruitDefinition("grape", "葡萄", new Color(0.55f, 0.32f, 0.72f, 1f), 2, 48, 24, 6, 1),

            // 第 2 天起逐日解锁，通过商店进货获得
            new FruitDefinition("pear", "梨子", new Color(0.62f, 0.78f, 0.30f, 1f), 0, 20, 10, 2, 2),
            new FruitDefinition("banana", "香蕉", new Color(0.95f, 0.82f, 0.30f, 1f), 0, 33, 17, 3, 3),
            new FruitDefinition("orange", "橙子", new Color(0.95f, 0.55f, 0.16f, 1f), 0, 40, 20, 4, 4),
            new FruitDefinition("peach", "桃子", new Color(0.96f, 0.62f, 0.55f, 1f), 0, 44, 22, 4, 5),
            new FruitDefinition("blueberry", "蓝莓", new Color(0.30f, 0.42f, 0.78f, 1f), 0, 10, 5, 1, 6),
            new FruitDefinition("durian", "榴莲", new Color(0.78f, 0.70f, 0.30f, 1f), 0, 144, 72, 9, 7),
        };

        /// <summary>全部水果种类。</summary>
        public static IReadOnlyList<FruitDefinition> Fruits => fruits;

        /// <summary>水果种类数量。</summary>
        public static int Count => fruits.Count;

        /// <summary>按序号取水果，越界返回 null。</summary>
        public static FruitDefinition GetAt(int index)
        {
            return index >= 0 && index < fruits.Count ? fruits[index] : null;
        }

        /// <summary>按标识取水果，找不到返回 null。</summary>
        public static FruitDefinition Get(string id)
        {
            for (int i = 0; i < fruits.Count; i++)
            {
                if (fruits[i].Id == id)
                {
                    return fruits[i];
                }
            }

            return null;
        }

        /// <summary>取当前天数已解锁的全部水果（解锁天 ≤ <paramref name="day"/>）。</summary>
        public static List<FruitDefinition> GetUnlocked(int day)
        {
            var result = new List<FruitDefinition>();
            for (int i = 0; i < fruits.Count; i++)
            {
                if (day >= fruits[i].UnlockDay)
                {
                    result.Add(fruits[i]);
                }
            }

            return result;
        }

        /// <summary>
        /// 取顾客点单可用的水果：玩家当天**实际可能持有**的种类。
        /// = 开局就持有的水果（<see cref="FruitDefinition.InitialCount"/> &gt; 0）∪ 在「昨天及更早」解锁的水果。
        /// 当天解锁的水果要等次日才能在商店进货时买到、再等一天到货，故当天不参与点单。
        /// </summary>
        public static List<FruitDefinition> GetAvailableForCustomers(int day)
        {
            var result = new List<FruitDefinition>();
            for (int i = 0; i < fruits.Count; i++)
            {
                FruitDefinition fruit = fruits[i];
                if (fruit.InitialCount > 0 || day - 1 >= fruit.UnlockDay)
                {
                    result.Add(fruit);
                }
            }

            return result;
        }
    }
}
