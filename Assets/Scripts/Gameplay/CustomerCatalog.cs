using System.Collections.Generic;
using UnityEngine;

namespace WJ.Gameplay
{
    /// <summary>
    /// 顾客目录：顾客种类的解锁规则、立绘键与显示名。
    /// 立绘资源位于 <c>Assets/Art/Sprites/customer/</c>（<see cref="GetPortraitKey"/> 对应文件名）。
    /// </summary>
    public static class CustomerCatalog
    {
        private static readonly CustomerKind[] EarlyKinds = { CustomerKind.Child };
        private static readonly CustomerKind[] AllKinds = { CustomerKind.Child, CustomerKind.Young, CustomerKind.Old, CustomerKind.Dark };

        /// <summary>某个商店等级下可出现的顾客种类：第 2 次升级（等级 ≥ 2）后解锁全部。</summary>
        public static IReadOnlyList<CustomerKind> GetUnlockedKinds(int shopLevel)
        {
            return shopLevel >= 2 ? AllKinds : EarlyKinds;
        }

        /// <summary>顾客立绘文件名（不含扩展名），如 <c>small_boy</c>。</summary>
        public static string GetPortraitKey(CustomerKind kind, CustomerGender gender)
        {
            string prefix;
            switch (kind)
            {
                case CustomerKind.Young:
                    prefix = "middle";
                    break;
                case CustomerKind.Old:
                    prefix = "old";
                    break;
                case CustomerKind.Dark:
                    prefix = "dark";
                    break;
                default:
                    prefix = "small";
                    break;
            }

            return prefix + (gender == CustomerGender.Girl ? "_girl" : "_boy");
        }

        /// <summary>顾客种类中文名。</summary>
        public static string GetKindName(CustomerKind kind)
        {
            switch (kind)
            {
                case CustomerKind.Young:
                    return "青年";
                case CustomerKind.Old:
                    return "老人";
                case CustomerKind.Dark:
                    return "深肤色";
                default:
                    return "小孩";
            }
        }

        /// <summary>顾客性别中文名。</summary>
        public static string GetGenderName(CustomerGender gender)
        {
            return gender == CustomerGender.Girl ? "女孩" : "男孩";
        }

        /// <summary>立绘缺失时的占位色。</summary>
        public static Color GetFallbackColor(CustomerKind kind)
        {
            switch (kind)
            {
                case CustomerKind.Young:
                    return new Color(0.36f, 0.55f, 0.78f, 1f);
                case CustomerKind.Old:
                    return new Color(0.62f, 0.58f, 0.52f, 1f);
                case CustomerKind.Dark:
                    return new Color(0.42f, 0.30f, 0.24f, 1f);
                default:
                    return new Color(0.85f, 0.66f, 0.42f, 1f);
            }
        }
    }
}
