using HarmonyLib;

namespace ChartManager
{
    /// <summary>
    /// 只在关卡选择场景里挂入口按钮，启动/打歌时完全不画。
    /// 进入靠 patch scnLevelSelect.Start，离开靠 SceneManager.activeSceneChanged。
    /// </summary>
    internal static class LevelSelectHook
    {
        internal static volatile bool InLevelSelect;
    }

    [HarmonyPatch(typeof(scnLevelSelect), "Start")]
    internal static class LevelSelectStartPatch
    {
        private static void Postfix()
        {
            LevelSelectHook.InLevelSelect = true;
            Main.Log("LevelSelect entered");
        }
    }
}
