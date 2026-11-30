using System;
using System.IO;
using UnityEngine;
using UnityModManagerNet;

namespace ChartManager
{
    public static class Main
    {
        internal static UnityModManager.ModEntry.ModLogger Logger;
        internal static ModSettings Settings;
        internal static string ModDir;
        internal static string SettingsPath;
        internal const string BuildTag = "2026-11-30-1415";

        private static GameObject _host;
        private static ChartUi _ui;

        public static bool Load(UnityModManager.ModEntry modEntry)
        {
            Logger = modEntry.Logger;
            Logger.Log("[ChartManager] build " + BuildTag);
            ModDir = modEntry.Path;
            SettingsPath = Path.Combine(ModDir, "settings.json");

            try
            {
                Settings = ModSettings.Load(SettingsPath);
                Logger.Log("[ChartManager] settings loaded, roots=" + Settings.Roots.Count);
            }
            catch (Exception e)
            {
                Settings = new ModSettings();
                Logger.Log("[ChartManager] settings load failed: " + e);
            }

            _host = new GameObject("ChartManagerUI");
            UnityEngine.Object.DontDestroyOnLoad(_host);
            _ui = _host.AddComponent<ChartUi>();

            try
            {
                var harmony = new HarmonyLib.Harmony(modEntry.Info.Id);
                harmony.PatchAll(System.Reflection.Assembly.GetExecutingAssembly());
                Logger.Log("[ChartManager] PatchAll ok");
            }
            catch (Exception e)
            {
                Logger.Log("[ChartManager] PatchAll failed: " + e);
            }

            // 离开关卡选择场景时收起入口
            UnityEngine.SceneManagement.SceneManager.activeSceneChanged += (from, to) =>
            {
                if (to.name != "scnLevelSelect")
                {
                    LevelSelectHook.InLevelSelect = false;
                }
            };

            // UMM 菜单（Ctrl+F10）里的备用入口
            modEntry.OnGUI = entry =>
            {
                if (GUILayout.Button("打开谱面管理器窗口  (F8 也可开关)"))
                {
                    if (_ui != null) _ui.ShowFromMenu();
                }
            };

            Logger.Log("[ChartManager] UI host created");
            return true;
        }

        internal static void SaveSettings()
        {
            if (Settings == null) return;
            Settings.Save(SettingsPath);
        }

        internal static void Log(string msg)
        {
            if (Logger != null) Logger.Log("[ChartManager] " + msg);
        }
    }
}
