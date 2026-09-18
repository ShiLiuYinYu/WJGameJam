using UnityEngine;

namespace WJ.Gameplay
{
    /// <summary>
    /// 单个水果种类的静态定义。
    /// 骨架阶段没有美术资源，用颜色块占位；后续替换为精灵图，接口保持不变。
    /// </summary>
    public sealed class FruitDefinition
    {
        /// <summary>水果标识（如 "apple"），用于配置表与存档的稳定键。</summary>
        public string Id { get; }

        /// <summary>水果显示名（如「苹果」）。</summary>
        public string DisplayName { get; }

        /// <summary>占位美术颜色（后续替换为精灵图）。</summary>
        public Color Color { get; }

        /// <summary>玩家初始持有的数量。</summary>
        public int InitialCount { get; }

        /// <summary>果盘出售时单个水果的价格（金币）。</summary>
        public int Price { get; }

        /// <summary>商店进货单价（= 果盘出售价格的一半）。</summary>
        public int BuyPrice { get; }

        public FruitDefinition(string id, string displayName, Color color, int initialCount, int price, int buyPrice)
        {
            Id = id;
            DisplayName = displayName;
            Color = color;
            InitialCount = initialCount;
            Price = price;
            BuyPrice = buyPrice;
        }
    }
}
