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

        /// <summary>进入营业时的默认数量。</summary>
        public int InitialCount { get; }

        /// <summary>单个售价（金币）。骨架阶段统一为 2，后续按种类分别配置。</summary>
        public int Price { get; }

        public FruitDefinition(string id, string displayName, Color color, int initialCount, int price)
        {
            Id = id;
            DisplayName = displayName;
            Color = color;
            InitialCount = initialCount;
            Price = price;
        }
    }
}
