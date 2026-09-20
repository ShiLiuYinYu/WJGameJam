using System.Collections.Generic;
using UnityEngine;

namespace WJ.Gameplay
{
    /// <summary>
    /// 一位顾客的点单：外观 + 1~2 种偏好水果，以及「果盘是否满足」的判定。
    /// 偏好数量由顾客种类决定（小孩固定 1、老人固定 2、青年 / 深肤色 1~2 随机）；
    /// 偏好组合的体积之和不超过果盘容量，保证订单一定可满足。
    /// </summary>
    public sealed class CustomerOrder
    {
        /// <summary>最多尝试凑出 2 种偏好组合的次数（受容量约束时可能退化为 1 种）。</summary>
        private const int PairAttempts = 60;

        private readonly List<FruitDefinition> preferences = new List<FruitDefinition>();

        /// <summary>顾客外观。</summary>
        public CustomerDefinition Customer { get; }

        /// <summary>本单的偏好水果（1~2 种，互不相同）。</summary>
        public IReadOnlyList<FruitDefinition> Preferences
        {
            get { return preferences; }
        }

        public CustomerOrder(CustomerDefinition customer)
        {
            Customer = customer;
        }

        /// <summary>对话文案：1 种「我想要苹果」，2 种「我想要苹果和葡萄」。</summary>
        public string DialogueText
        {
            get
            {
                if (preferences.Count == 0)
                {
                    return "我想要…";
                }

                if (preferences.Count == 1)
                {
                    return "我想要" + preferences[0].DisplayName;
                }

                return "我想要" + preferences[0].DisplayName + "和" + preferences[1].DisplayName;
            }
        }

        /// <summary>果盘中命中的偏好数量（偏好互不相同，故按「是否包含」计数）。</summary>
        public int CountMatched(IReadOnlyList<FruitDefinition> platter)
        {
            if (platter == null)
            {
                return 0;
            }

            int matched = 0;
            for (int i = 0; i < preferences.Count; i++)
            {
                for (int j = 0; j < platter.Count; j++)
                {
                    if (platter[j] == preferences[i])
                    {
                        matched++;
                        break;
                    }
                }
            }

            return matched;
        }

        /// <summary>满足比例（命中数 / 偏好数），无偏好时为 0。</summary>
        public float SatisfactionRatio(IReadOnlyList<FruitDefinition> platter)
        {
            if (preferences.Count == 0)
            {
                return 0f;
            }

            return (float)CountMatched(platter) / preferences.Count;
        }

        /// <summary>是否满足全部偏好。</summary>
        public bool IsFullySatisfied(IReadOnlyList<FruitDefinition> platter)
        {
            return preferences.Count > 0 && CountMatched(platter) == preferences.Count;
        }

        /// <summary>结算倍率 = 0.5 + 满足比例（全满足 1.5×，满足一半 1.0×，全不满足 0.5×）。</summary>
        public float GetSatisfactionMultiplier(IReadOnlyList<FruitDefinition> platter)
        {
            return 0.5f + SatisfactionRatio(platter);
        }

        /// <summary>
        /// 生成一位顾客及其点单。
        /// </summary>
        /// <param name="day">当前天数（决定可点水果池）。</param>
        /// <param name="shopLevel">商店等级（决定顾客种类池）。</param>
        /// <param name="capacity">当前果盘容量（格），约束偏好组合体积。</param>
        public static CustomerOrder Create(int day, int shopLevel, int capacity)
        {
            var kinds = CustomerCatalog.GetUnlockedKinds(shopLevel);
            CustomerKind kind = kinds[Random.Range(0, kinds.Count)];
            CustomerGender gender = Random.value < 0.5f ? CustomerGender.Boy : CustomerGender.Girl;

            var order = new CustomerOrder(new CustomerDefinition(kind, gender));

            int wanted;
            switch (kind)
            {
                case CustomerKind.Child:
                    wanted = 1;
                    break;
                case CustomerKind.Old:
                    wanted = 2;
                    break;
                default:
                    wanted = Random.Range(1, 3);
                    break;
            }

            // 只保留玩家当天实际可能持有、且单个体积不超过容量的水果（保证偏好一定可满足）。
            var unlocked = FruitCatalog.GetAvailableForCustomers(day);
            var fit = new List<FruitDefinition>();
            for (int i = 0; i < unlocked.Count; i++)
            {
                if (unlocked[i].Volume <= capacity)
                {
                    fit.Add(unlocked[i]);
                }
            }

            if (fit.Count == 0)
            {
                return order;
            }

            if (wanted <= 1)
            {
                order.preferences.Add(fit[Random.Range(0, fit.Count)]);
                return order;
            }

            // 随机凑 2 种；凑不出（如只剩榴莲占满果盘）则退化为 1 种。
            for (int attempt = 0; attempt < PairAttempts; attempt++)
            {
                int a = Random.Range(0, fit.Count);
                int b = Random.Range(0, fit.Count);
                if (a == b)
                {
                    continue;
                }

                if (fit[a].Volume + fit[b].Volume <= capacity)
                {
                    order.preferences.Add(fit[a]);
                    order.preferences.Add(fit[b]);
                    return order;
                }
            }

            order.preferences.Add(fit[Random.Range(0, fit.Count)]);
            return order;
        }
    }
}
