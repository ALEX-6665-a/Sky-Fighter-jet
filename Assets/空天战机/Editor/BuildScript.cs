#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace KongTian.Editor
{
    /// <summary>
    /// Windows 构建工具（M5 交付）。菜单：空天战机 → 构建 Windows 版本
    /// 输出到项目根目录 Builds/Windows/空天战机.exe
    /// </summary>
    public static class BuildScript
    {
        private const string ProductName = "空天战机";
        private const string CompanyName = "KongTian";
        private const string OutputDir = "Builds/Windows";

        [MenuItem("空天战机/构建 Windows 版本")]
        public static void BuildWindows()
        {
            // 1. 玩家设置
            PlayerSettings.productName = ProductName;
            PlayerSettings.companyName = CompanyName;
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = true;

            // 2. 收集启用的场景
            string[] scenes = EditorBuildSettings.scenes
                .Where(s => s.enabled)
                .Select(s => s.path)
                .ToArray();
            if (scenes.Length == 0)
            {
                Debug.LogError("[空天战机] 没有启用的构建场景，请检查 Build Settings");
                return;
            }

            // 3. 输出路径
            string projectRoot = Directory.GetParent(Application.dataPath).FullName;
            string outDir = Path.Combine(projectRoot, OutputDir);
            if (!Directory.Exists(outDir)) Directory.CreateDirectory(outDir);
            string exePath = Path.Combine(outDir, ProductName + ".exe");

            // 4. 执行构建
            Debug.Log($"[空天战机] 开始构建：{exePath}");
            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = exePath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;

            if (summary.result == BuildResult.Succeeded)
                Debug.Log($"[空天战机] 构建成功：{exePath}（{summary.totalSize / 1024 / 1024} MB，耗时 {summary.totalTime.TotalSeconds:0.0}s）");
            else
                Debug.LogError($"[空天战机] 构建失败：{summary.result}，错误 {summary.totalErrors} 条，请查看 Console");
        }
    }
}
#endif
