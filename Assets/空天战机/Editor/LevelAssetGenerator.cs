#if UNITY_EDITOR
using System.IO;
using KongTian;
using UnityEditor;
using UnityEngine;

namespace KongTian.Editor
{
    /// <summary>
    /// Editor 工具：一键把代码内置的关卡配置转成可视化 ScriptableObject 资源。
    /// 菜单：空天战机 → 生成关卡资源
    /// </summary>
    public static class LevelAssetGenerator
    {
        private const string Folder = "Assets/空天战机/Resources/Levels";

        [MenuItem("空天战机/生成关卡资源")]
        public static void Generate()
        {
            if (!AssetDatabase.IsValidFolder("Assets/空天战机/Resources"))
                AssetDatabase.CreateFolder("Assets/空天战机", "Resources");
            if (!AssetDatabase.IsValidFolder(Folder))
                AssetDatabase.CreateFolder("Assets/空天战机/Resources", "Levels");

            LevelConfig[] configs = LevelConfig.BuildAll();
            int created = 0;
            for (int i = 0; i < configs.Length; i++)
            {
                var c = configs[i];
                string path = $"{Folder}/Level_{i + 1}_{Sanitize(c.levelName)}.asset";
                var existing = AssetDatabase.LoadAssetAtPath<LevelConfigAsset>(path);
                var asset = existing != null ? existing : ScriptableObject.CreateInstance<LevelConfigAsset>();

                asset.levelName = c.levelName;
                asset.levelIndex = c.levelIndex;
                asset.mode = c.mode;
                asset.duration = c.duration;
                asset.enemyPool = c.enemyPool;
                asset.spawnStartInterval = c.spawnStartInterval;
                asset.spawnMinInterval = c.spawnMinInterval;
                asset.spawnCurvePower = c.spawnCurvePower;
                asset.waves = c.waves;

                if (existing == null)
                {
                    AssetDatabase.CreateAsset(asset, path);
                    created++;
                }
                else
                {
                    EditorUtility.SetDirty(asset);
                }
            }
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[空天战机] 关卡资源已生成/更新：{configs.Length} 个（新建 {created}），路径 {Folder}");
        }

        private static string Sanitize(string name)
        {
            foreach (char c in Path.GetInvalidFileNameChars()) name = name.Replace(c, '_');
            return name.Replace(' ', '_');
        }
    }
}
#endif
