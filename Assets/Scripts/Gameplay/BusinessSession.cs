using System.Collections.Generic;
using UnityEngine;
using WJ.Levels;

namespace WJ.Gameplay
{
    /// <summary>
    /// 单次营业会话的运行时状态。
    /// 进入营业场景时由场景中的同名物体承载，记录当前关卡、物品栏与当日收入。
    /// 后续拼盘玩法、售价结算、存档读档在此扩展。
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

        /// <summary>本次营业的物品栏状态（进入场景时按水果目录初始化）。</summary>
        public FruitInventory Inventory { get; private set; }

        /// <summary>当日已获得的金钱（会话级，离开营业场景即清零）。</summary>
        public int DayRevenue { get; private set; }

        private void Awake()
        {
            Current = this;
            Inventory = new FruitInventory();
            DayRevenue = 0;
        }

        private void OnDestroy()
        {
            if (Current == this)
            {
                Current = null;
            }
        }

        /// <summary>
        /// 结算一次出餐：盘上有水果才按价格公式卖出，收入累加到当日金钱。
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
            DayRevenue += revenue;
            return true;
        }
    }
}
