using System.IO;
using TMPro;
using TMPro.EditorUtilities;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace WJ.EditorTools
{
    /// <summary>
    /// 项目基础资源初始化菜单。
    /// 骨架阶段的中文 UI 依赖 TMP 基础资源与一份可动态扩充的中文字体资源。
    /// </summary>
    public static class WjSetupMenus
    {
        /// <summary>编辑器菜单根路径。</summary>
        public const string MenuRoot = "WJ/Setup";

        /// <summary>源字体路径（站酷庆科黄油体，SIL OFL 1.1，可商用，许可证见同目录 OFL 文本）。</summary>
        public const string SourceFontPath = "Assets/Art/Fonts/ZCOOLQingKeHuangYou-Regular.ttf";

        /// <summary>生成的 TMP 字体资源路径。</summary>
        public const string FontAssetPath = "Assets/Art/Fonts/ZCOOLQingKeHuangYou SDF.asset";

        /// <summary>导入 TMP 基础资源（TMP Settings / 默认字体 / 着色器等）。</summary>
        [MenuItem(MenuRoot + "/1. 导入 TMP 基础资源")]
        public static void ImportTmpEssentials()
        {
            if (AssetDatabase.FindAssets("t:TMP_Settings").Length > 0)
            {
                Debug.Log("[WJ] TMP 基础资源已存在，跳过导入。");
                return;
            }

            string packageFile = Path.Combine(
                TMP_EditorUtility.packageFullPath,
                "Package Resources",
                "TMP Essential Resources.unitypackage");

            if (!File.Exists(packageFile))
            {
                Debug.LogError($"[WJ] 未找到 TMP 基础资源包：{packageFile}");
                return;
            }

            AssetDatabase.ImportPackage(packageFile, false);
            AssetDatabase.Refresh();
            Debug.Log("[WJ] TMP 基础资源导入完成。");
        }

        /// <summary>用中文字体生成动态 TMP 字体资源（仅在使用到字形时才写入图集）。</summary>
        [MenuItem(MenuRoot + "/2. 生成中文字体资源")]
        public static void CreateCjkFontAsset()
        {
            if (AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPath) != null)
            {
                Debug.Log("[WJ] 中文字体资源已存在，跳过生成。");
                return;
            }

            if (AssetDatabase.FindAssets("t:TMP_Settings").Length == 0)
            {
                Debug.LogError("[WJ] 缺少 TMP 基础资源，请先执行「1. 导入 TMP 基础资源」。");
                return;
            }

            var font = AssetDatabase.LoadAssetAtPath<Font>(SourceFontPath);
            if (font == null)
            {
                Debug.LogError($"[WJ] 未找到源字体：{SourceFontPath}");
                return;
            }

            var fontAsset = TMP_FontAsset.CreateFontAsset(
                font,
                90,
                9,
                GlyphRenderMode.SDFAA,
                1024,
                1024,
                AtlasPopulationMode.Dynamic,
                true);

            if (fontAsset == null)
            {
                Debug.LogError("[WJ] 生成中文字体资源失败。");
                return;
            }

            fontAsset.name = Path.GetFileNameWithoutExtension(FontAssetPath);
            AssetDatabase.CreateAsset(fontAsset, FontAssetPath);

            if (fontAsset.atlasTextures != null)
            {
                for (int i = 0; i < fontAsset.atlasTextures.Length; i++)
                {
                    var texture = fontAsset.atlasTextures[i];
                    if (texture == null || AssetDatabase.Contains(texture))
                    {
                        continue;
                    }

                    AssetDatabase.AddObjectToAsset(texture, fontAsset);
                }
            }

            if (fontAsset.material != null && !AssetDatabase.Contains(fontAsset.material))
            {
                AssetDatabase.AddObjectToAsset(fontAsset.material, fontAsset);
            }

            EditorUtility.SetDirty(fontAsset);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[WJ] 中文字体资源已生成：{FontAssetPath}");
        }
    }
}
