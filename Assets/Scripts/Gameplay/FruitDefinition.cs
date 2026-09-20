using UnityEngine;

namespace WJ.Gameplay
{
    /// <summary>
    /// 单个水果种类的静态定义。
    /// 显示优先使用 <c>Assets/Art/Sprites/fruit/&lt;Id&gt;.png</c> 精灵图，
    /// 缺图时回退到 <see cref="Color"/> 色块占位。
    /// </summary>
    public sealed class FruitDefinition
    {
        /// <summary>水果标识（如 "apple"），用于配置表与存档的稳定键。</summary>
        public string Id { get; }

        /// <summary>水果显示名（如「苹果」）。</summary>
        public string DisplayName { get; }

        /// <summary>缺图时的占位颜色（有精灵图时不再使用）。</summary>
        public Color Color { get; }

        /// <summary>玩家初始持有的数量。</summary>
        public int InitialCount { get; }

        /// <summary>果盘出售时单个水果的价格（金币）。</summary>
        public int Price { get; }

        /// <summary>商店进货单价（= 果盘出售价格的一半）。</summary>
        public int BuyPrice { get; }

        /// <summary>果盘占用体积（格）；果盘容量也以格计。</summary>
        public int Volume { get; }

        /// <summary>解锁所需天数：<see cref="WJ.Gameplay.PlayerProfile.CurrentDay"/> 达到该天才可购买 / 点单。</summary>
        public int UnlockDay { get; }

        public FruitDefinition(string id, string displayName, Color color, int initialCount, int price, int buyPrice, int volume, int unlockDay)
        {
            Id = id;
            DisplayName = displayName;
            Color = color;
            InitialCount = initialCount;
            Price = price;
            BuyPrice = buyPrice;
            Volume = volume;
            UnlockDay = unlockDay;
        }
    }
}
