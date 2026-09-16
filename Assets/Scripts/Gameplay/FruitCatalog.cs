using System.Collections.Generic;
using UnityEngine;

namespace WJ.Gameplay
{
    /// <summary>
    /// 水果目录。
    /// 当前为代码内置的占位数据（3 种测试水果，每种默认 10 个），
    /// 后续接入配置表（ScriptableObject / JSON）后替换实现，对外接口保持不变。
    /// </summary>
    public static class FruitCatalog
    {
        private static readonly List<FruitDefinition> fruits = new List<FruitDefinition>
        {
            new FruitDefinition("apple", "苹果", new Color(0.85f, 0.27f, 0.27f, 1f), 10),
            new FruitDefinition("banana", "香蕉", new Color(0.95f, 0.82f, 0.30f, 1f), 10),
            new FruitDefinition("orange", "橘子", new Color(0.95f, 0.55f, 0.16f, 1f), 10),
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
