using UnityEngine;

namespace KongTian
{
    /// <summary>关卡资源库：优先加载 Resources/Levels 下的可视化资源，缺失回退代码配置。</summary>
    public static class LevelLibrary
    {
        private const string ResourceFolder = "Levels";

        public static LevelConfig[] LoadAll()
        {
            var assets = Resources.LoadAll<LevelConfigAsset>(ResourceFolder);
            if (assets != null && assets.Length > 0)
            {
                var result = new LevelConfig[assets.Length];
                for (int i = 0; i < assets.Length; i++) result[i] = assets[i].ToRuntimeConfig();
                Debug.Log($"[空天战机] 从 Resources 加载了 {result.Length} 个关卡资源");
                System.Array.Sort(result, (a, b) => a.levelIndex.CompareTo(b.levelIndex));
                return result;
            }
            Debug.Log("[空天战机] 未找到关卡资源，使用代码内置配置");
            return LevelConfig.BuildAll();
        }
    }
}
