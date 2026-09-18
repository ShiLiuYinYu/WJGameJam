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
            // 前 5 种为玩家初始持有的水果（各 2 个）
            new FruitDefinition("apple", "苹果", new Color(0.85f, 0.27f, 0.27f, 1f), 2, 23, 11),
            new FruitDefinition("strawberry", "草莓", new Color(0.90f, 0.24f, 0.33f, 1f), 2, 7, 3),
            new FruitDefinition("cherry", "樱桃", new Color(0.72f, 0.10f, 0.20f, 1f), 2, 13, 6),
            new FruitDefinition("grape", "葡萄", new Color(0.55f, 0.32f, 0.72f, 1f), 2, 32, 16),
            new FruitDefinition("pear", "梨子", new Color(0.62f, 0.78f, 0.30f, 1f), 2, 18, 9),

            // 后 5 种需要通过商店进货获得
            new FruitDefinition("banana", "香蕉", new Color(0.95f, 0.82f, 0.30f, 1f), 0, 22, 11),
            new FruitDefinition("orange", "橙子", new Color(0.95f, 0.55f, 0.16f, 1f), 0, 28, 14),
            new FruitDefinition("peach", "桃子", new Color(0.96f, 0.62f, 0.55f, 1f), 0, 30, 15),
            new FruitDefinition("blueberry", "蓝莓", new Color(0.30f, 0.42f, 0.78f, 1f), 0, 8, 4),
            new FruitDefinition("durian", "榴莲", new Color(0.78f, 0.70f, 0.30f, 1f), 0, 88, 44),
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
    }
}
