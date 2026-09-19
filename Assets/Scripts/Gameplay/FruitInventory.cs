using System.Collections.Generic;

namespace WJ.Gameplay
{
    /// <summary>
    /// 物品栏运行时状态：记录每种水果的当前数量。
    /// 纯逻辑，不含场景对象引用；结束营业回收拼盘水果时，数量写回这里。
    /// </summary>
    public sealed class FruitInventory
    {
        private readonly Dictionary<string, int> counts = new Dictionary<string, int>();

        /// <summary>创建物品栏，并按水果目录恢复默认数量。</summary>
        public FruitInventory()
        {
            ResetToDefault();
        }

        /// <summary>把每种水果的数量重置为目录中的默认值。</summary>
        public void ResetToDefault()
        {
            counts.Clear();

            var fruits = FruitCatalog.Fruits;
            for (int i = 0; i < fruits.Count; i++)
            {
                counts[fruits[i].Id] = fruits[i].InitialCount;
            }
        }

        /// <summary>取某种水果的当前数量，未记录时返回 0。</summary>
        public int GetCount(FruitDefinition fruit)
        {
            if (fruit == null)
            {
                return 0;
            }

            return counts.TryGetValue(fruit.Id, out int count) ? count : 0;
        }

        /// <summary>尝试取出 1 个水果；数量不足时返回 false 且不改变数量。</summary>
        public bool TryTake(FruitDefinition fruit)
        {
            if (fruit == null)
            {
                return false;
            }

            int count = GetCount(fruit);
            if (count <= 0)
            {
                return false;
            }

            counts[fruit.Id] = count - 1;
            return true;
        }

        /// <summary>放回 1 个水果。</summary>
        public void Put(FruitDefinition fruit)
        {
            Put(fruit, 1);
        }

        /// <summary>放回指定数量的水果。</summary>
        public void Put(FruitDefinition fruit, int amount)
        {
            if (fruit == null || amount <= 0)
            {
                return;
            }

            counts[fruit.Id] = GetCount(fruit) + amount;
        }

        /// <summary>直接设置某种水果的数量（读档还原时使用），负数按 0 处理。</summary>
        public void SetCount(FruitDefinition fruit, int amount)
        {
            if (fruit == null)
            {
                return;
            }

            counts[fruit.Id] = amount > 0 ? amount : 0;
        }
    }
}
