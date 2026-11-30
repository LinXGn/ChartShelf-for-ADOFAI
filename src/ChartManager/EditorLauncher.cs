using System;
using UnityEngine.SceneManagement;

namespace ChartManager
{
    /// <summary>
    /// 在游戏编辑器里打开指定 .adofai。
    /// 编辑器已在当前场景就直接 OpenLevel；否则记下路径、切到 scnEditor，
    /// 由 Tick() 每帧检查 scnEditor.instance 是否就绪（不依赖 Harmony patch，
    /// 避免别的 mod 在 Start 上抛异常把整条 patch 链打断）。
    /// </summary>
    internal static class EditorLauncher
    {
        internal static string PendingOpenPath;

        public static bool Open(string path)
        {
            if (string.IsNullOrEmpty(path)) return false;
            Main.Log("OpenInEditor: " + path);

            try
            {
                if (scnEditor.instance != null)
                {
                    scnEditor.instance.OpenLevel(path);
                    return true;
                }
            }
            catch (Exception e)
            {
                Main.Log("直接 OpenLevel 失败: " + e.Message);
            }

            PendingOpenPath = path;
            try
            {
                SceneManager.LoadScene("scnEditor");
                Main.Log("切换到 scnEditor 场景");
                return true;
            }
            catch (Exception e)
            {
                Main.Log("LoadScene(scnEditor) 失败: " + e);
                PendingOpenPath = null;
                return false;
            }
        }

        /// <summary>
        /// 每帧调用。编辑器实例出现后把挂起的路径打开。
        /// </summary>
        public static void Tick()
        {
            if (string.IsNullOrEmpty(PendingOpenPath)) return;
            if (scnEditor.instance == null) return;

            var path = PendingOpenPath;
            PendingOpenPath = null;

            Main.Log("编辑器已就绪，打开: " + path);
            try
            {
                scnEditor.instance.OpenLevel(path);
            }
            catch (Exception e)
            {
                Main.Log("编辑器内 OpenLevel 失败: " + e);
            }
        }
    }
}
