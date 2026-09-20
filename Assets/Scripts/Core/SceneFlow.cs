using UnityEngine;
using UnityEngine.SceneManagement;

namespace WJ.Core
{
    /// <summary>
    /// 场景流转入口。UI 层只调用这里的方法，不直接依赖 SceneManager。
    /// </summary>
    public static class SceneFlow
    {
        /// <summary>进入封面场景（游戏最外层入口）。</summary>
        public static void GoToCover()
        {
            SceneManager.LoadScene(SceneNames.Cover);
        }

        /// <summary>返回主菜单场景。</summary>
        public static void GoToMainMenu()
        {
            SceneManager.LoadScene(SceneNames.MainMenu);
        }

        /// <summary>进入营业场景。</summary>
        public static void GoToGame()
        {
            SceneManager.LoadScene(SceneNames.Game);
        }

        /// <summary>进入商店场景。</summary>
        public static void GoToShop()
        {
            SceneManager.LoadScene(SceneNames.Shop);
        }

        /// <summary>进入结算场景。</summary>
        public static void GoToSettlement()
        {
            SceneManager.LoadScene(SceneNames.Settlement);
        }

        /// <summary>进入通关场景（进入第 10 天时展示游玩统计）。</summary>
        public static void GoToClear()
        {
            SceneManager.LoadScene(SceneNames.Clear);
        }

        /// <summary>退出游戏（编辑器内停止播放，打包后结束进程）。</summary>
        public static void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
