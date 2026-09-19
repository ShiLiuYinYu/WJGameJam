namespace WJ.Data
{
    /// <summary>
    /// 存档槽位的展示信息，供存档读档界面读取。
    /// 由 <see cref="SaveSystem.GetSlotInfo"/> 生成，不是落盘结构。
    /// </summary>
    public sealed class SaveSlotInfo
    {
        /// <summary>槽位序号（从 0 开始）。</summary>
        public int SlotIndex;

        /// <summary>是否为自动存档槽位。</summary>
        public bool IsAuto;

        /// <summary>槽位是否为空（无存档）。</summary>
        public bool IsEmpty;

        /// <summary>保存时刻的现实系统时间，格式 <c>yyyy-MM-dd HH:mm</c>；空槽为 null。</summary>
        public string SavedAt;

        /// <summary>游戏内天数；空槽为 0。</summary>
        public int Day;
    }
}
