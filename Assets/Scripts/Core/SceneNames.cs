namespace WJ.Core
{
    /// <summary>
    /// 场景名称常量。所有场景切换都必须通过这里引用，避免散落的字符串字面量。
    /// 新增场景时，需同步在 Build Settings 的场景列表与本文档中登记。
    /// </summary>
    public static class SceneNames
    {
        /// <summary>主菜单场景：开始营业 / 游戏设置。</summary>
        public const string MainMenu = "MainMenu";

        /// <summary>营业场景：实际经营玩法。</summary>
        public const string Game = "Game";
    }
}
