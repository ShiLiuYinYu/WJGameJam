using System.Collections.Generic;

namespace WJ.Gameplay
{
    /// <summary>
    /// 果盘价格公式。
    /// 骨架阶段为「盘中所有水果的单价之和」，后续加入形状/顾客需求等影响，
    /// 只改这里，出餐结算链路不变。
    /// </summary>
    public static class PlatterPricing
    {
        /// <summary>按果盘中的水果计算售价（空盘为 0）。</summary>
        public static int Calculate(IReadOnlyList<FruitDefinition> fruits)
        {
            if (fruits == null)
            {
                return 0;
            }

            int total = 0;
            for (int i = 0; i < fruits.Count; i++)
            {
                if (fruits[i] != null)
                {
                    total += fruits[i].Price;
                }
            }

            return total;
        }
    }
}
