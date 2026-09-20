namespace WJ.Gameplay
{
    /// <summary>
    /// 单个顾客的外观定义：种类 + 性别，进店时 roll 一次，整单不变。
    /// </summary>
    public sealed class CustomerDefinition
    {
        /// <summary>顾客种类。</summary>
        public CustomerKind Kind { get; }

        /// <summary>顾客性别。</summary>
        public CustomerGender Gender { get; }

        public CustomerDefinition(CustomerKind kind, CustomerGender gender)
        {
            Kind = kind;
            Gender = gender;
        }

        /// <summary>立绘在顾客立绘数组中的下标（<c>种类 × 2 + 性别</c>），与构建代码的排列一致。</summary>
        public int PortraitIndex
        {
            get { return (int)Kind * 2 + (int)Gender; }
        }

        /// <summary>立绘文件名（不含扩展名）。</summary>
        public string PortraitKey
        {
            get { return CustomerCatalog.GetPortraitKey(Kind, Gender); }
        }

        /// <summary>顾客显示名（如「小孩 · 男孩」）。</summary>
        public string DisplayName
        {
            get { return CustomerCatalog.GetKindName(Kind) + " · " + CustomerCatalog.GetGenderName(Gender); }
        }
    }
}
