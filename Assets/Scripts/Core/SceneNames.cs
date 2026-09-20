namespace WJ.Core
{
    /// <summary>
    /// 场景名称常量。所有场景切换都必须通过这里引用，避免散落的字符串字面量。
    /// 新增场景时，需同步在 Build Settings 的场景列表与本文档中登记。
    /// </summary>
    public static class SceneNames
    {
        /// <summary>封面场景（游戏启动入口）：开始游戏 / 读取存档 / 游戏设置 / 退出游戏。</summary>
        public const string Cover = "Cover";

        /// <summary>主菜单场景（游戏内枢纽）：开始营业 / 进货 / 游戏设置 / 店铺升级 / 存档读档。</summary>
        public const string MainMenu = "MainMenu";

        /// <summary>营业场景：拼果盘出餐经营玩法。</summary>
        public const string Game = "Game";

        /// <summary>商店场景：从果摊拖动水果到购物车进货。</summary>
        public const string Shop = "Shop";

        /// <summary>结算场景：展示当日收支，按任意键进入下一天。</summary>
        public const string Settlement = "Settlement";

        /// <summary>通关场景：进入第 10 天时展示本轮游玩统计，并清除自动存档。</summary>
        public const string Clear = "Clear";
    }
}
