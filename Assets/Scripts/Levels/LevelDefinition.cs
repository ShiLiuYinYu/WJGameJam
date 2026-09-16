namespace WJ.Levels
{
    /// <summary>
    /// 单个关卡（营业日）的静态定义。
    /// 后续扩展目标：目标营业额、顾客数量、可用水果种类、限时等配置。
    /// </summary>
    public sealed class LevelDefinition
    {
        /// <summary>关卡序号（从 1 开始）。</summary>
        public int Id { get; }

        /// <summary>关卡显示名（如「第 1 天」）。</summary>
        public string DisplayName { get; }

        public LevelDefinition(int id, string displayName)
        {
            Id = id;
            DisplayName = displayName;
        }
    }
}
