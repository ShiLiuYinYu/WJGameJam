using System.Collections.Generic;

namespace WJ.Levels
{
    /// <summary>
    /// 关卡目录。
    /// 当前为代码内置的占位数据，后续接入配置表（ScriptableObject / JSON）后替换实现，
    /// 对外接口保持不变。
    /// </summary>
    public static class LevelCatalog
    {
        private static readonly List<LevelDefinition> levels = new List<LevelDefinition>
        {
            new LevelDefinition(1, "第 1 天"),
            new LevelDefinition(2, "第 2 天"),
            new LevelDefinition(3, "第 3 天"),
        };

        /// <summary>全部关卡。</summary>
        public static IReadOnlyList<LevelDefinition> Levels => levels;

        /// <summary>关卡总数。</summary>
        public static int Count => levels.Count;

        /// <summary>按序号取关卡，找不到返回 null。</summary>
        public static LevelDefinition Get(int id)
        {
            for (int i = 0; i < levels.Count; i++)
            {
                if (levels[i].Id == id)
                {
                    return levels[i];
                }
            }

            return null;
        }
    }
}
