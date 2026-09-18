using System.Collections.Generic;
using UnityEngine;
using WJ.Levels;

namespace WJ.Gameplay
{
    /// <summary>
    /// 单次营业会话的运行时状态。
    /// 进入营业场景时由场景中的同名物体承载，提供当前关卡与玩家物品栏的访问入口。
    /// 金钱与物品栏等跨场景数据由 <see cref="PlayerProfile"/> 统一持有。
    /// </summary>
    public class BusinessSession : MonoBehaviour
    {
        /// <summary>当前营业会话实例，未进入营业场景时为 null。</summary>
        public static BusinessSession Current { get; private set; }

        [SerializeField] private int currentLevelId = 1;

        /// <summary>当前关卡序号。</summary>
        public int CurrentLevelId => currentLevelId;

        /// <summary>当前关卡定义，未配置时返回 null。</summary>
        public LevelDefinition CurrentLevel => LevelCatalog.Get(currentLevelId);

        /// <summary>本次营业的物品栏状态（跨场景共享 <see cref="PlayerProfile.Inventory"/>）。</summary>
        public FruitInventory Inventory { get; private set; }

        private void Awake()
        {
            Current = this;
            Inventory = PlayerProfile.Inventory;
        }

        private void OnDestroy()
        {
            if (Current == this)
            {
                Current = null;
            }
        }

        /// <summary>
        /// 结算一次出餐：盘上有水果才按价格公式卖出，收入即时计入玩家钱包与当日收入。
        /// </summary>
        /// <param name="fruits">果盘上的水果（空盘不结算）。</param>
        /// <param name="revenue">本次出餐获得的金钱；未结算时为 0。</param>
        /// <returns>是否完成了一次结算。</returns>
        public bool TryServePlatter(IReadOnlyList<FruitDefinition> fruits, out int revenue)
        {
            revenue = 0;

            if (fruits == null || fruits.Count == 0)
            {
                return false;
            }

            revenue = PlatterPricing.Calculate(fruits);
            PlayerProfile.CreditIncome(revenue);
            return true;
        }
    }
}
