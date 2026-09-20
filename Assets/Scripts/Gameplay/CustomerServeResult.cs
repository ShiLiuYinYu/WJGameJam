namespace WJ.Gameplay
{
    /// <summary>
    /// 一次出餐对当前顾客的结算结果（供界面展示反馈）。
    /// </summary>
    public sealed class CustomerServeResult
    {
        /// <summary>本次接待的顾客。</summary>
        public CustomerOrder Order { get; }

        /// <summary>果盘命中的偏好数量。</summary>
        public int MatchedCount { get; }

        /// <summary>顾客要求的偏好总数。</summary>
        public int RequiredCount { get; }

        /// <summary>是否满足全部偏好。</summary>
        public bool IsFullySatisfied { get; }

        /// <summary>本次实际收入（果盘原价 × 结算倍率）。</summary>
        public int Revenue { get; }

        /// <summary>果盘原价（未加成前的售价之和）。</summary>
        public int BasePrice { get; }

        public CustomerServeResult(CustomerOrder order, int matchedCount, int requiredCount, bool isFullySatisfied, int basePrice, int revenue)
        {
            Order = order;
            MatchedCount = matchedCount;
            RequiredCount = requiredCount;
            IsFullySatisfied = isFullySatisfied;
            BasePrice = basePrice;
            Revenue = revenue;
        }
    }
}
