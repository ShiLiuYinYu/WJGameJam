using UnityEngine;
using WJ.Levels;

namespace WJ.Gameplay
{
    /// <summary>
    /// 单次营业会话的运行时状态。
    /// 进入营业场景时由场景中的同名物体承载，记录当前关卡等信息。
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

        private void Awake()
        {
            Current = this;
            Inventory = new FruitInventory();
        }

        private void OnDestroy()
        {
            if (Current == this)
            {
                Current = null;
            }
        }
    }
}
