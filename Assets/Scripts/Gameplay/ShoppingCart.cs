using System.Collections.Generic;

namespace WJ.Gameplay
{
    /// <summary>
    /// 商店购物车：记录本次选购的每种水果数量与费用。
    /// 纯逻辑，不含场景对象引用；结算成本按 <see cref="FruitDefinition.BuyPrice"/> 计算，不含运费。
    /// </summary>
    public sealed class ShoppingCart
    {
        private readonly Dictionary<string, int> counts = new Dictionary<string, int>();

        /// <summary>购物车中的水果总数量。</summary>
        public int ItemCount
        {
            get
            {
                int total = 0;
                foreach (int count in counts.Values)
                {
                    total += count;
                }

                return total;
            }
        }

        /// <summary>取某种水果已选购的数量。</summary>
        public int GetCount(FruitDefinition fruit)
        {
            if (fruit == null)
            {
                return 0;
            }

            return counts.TryGetValue(fruit.Id, out int count) ? count : 0;
        }

        /// <summary>向购物车加入指定数量的水果（每次拖动为 1）。</summary>
        public void Add(FruitDefinition fruit, int amount = 1)
        {
            if (fruit == null || amount <= 0)
            {
                return;
            }

            counts[fruit.Id] = GetCount(fruit) + amount;
        }

        /// <summary>从购物车移除 1 个水果。</summary>
        /// <returns>购物车中没有该水果时返回 false。</returns>
        public bool TryRemove(FruitDefinition fruit)
        {
            int count = GetCount(fruit);
            if (count <= 0)
            {
                return false;
            }

            if (count == 1)
            {
                counts.Remove(fruit.Id);
            }
            else
            {
                counts[fruit.Id] = count - 1;
            }

            return true;
        }

        /// <summary>清空购物车。</summary>
        public void Clear()
        {
            counts.Clear();
        }

        /// <summary>计算购物车内水果的进货总价（不含运费）。</summary>
        public int CalculateCost()
        {
            int total = 0;
            var fruits = FruitCatalog.Fruits;

            for (int i = 0; i < fruits.Count; i++)
            {
                FruitDefinition fruit = fruits[i];
                total += fruit.BuyPrice * GetCount(fruit);
            }

            return total;
        }
    }
}
