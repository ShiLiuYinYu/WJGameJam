namespace WJ.Gameplay
{
    /// <summary>顾客种类（年龄 / 肤色组）；第 2 次商店升级后解锁全部种类。</summary>
    public enum CustomerKind
    {
        /// <summary>小孩（初始解锁）。</summary>
        Child = 0,

        /// <summary>青年。</summary>
        Young = 1,

        /// <summary>老人。</summary>
        Old = 2,

        /// <summary>深肤色组。</summary>
        Dark = 3,
    }

    /// <summary>顾客性别，决定取哪张立绘。</summary>
    public enum CustomerGender
    {
        /// <summary>男孩 / 男性。</summary>
        Boy = 0,

        /// <summary>女孩 / 女性。</summary>
        Girl = 1,
    }
}
