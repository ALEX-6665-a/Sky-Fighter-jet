using UnityEngine;

namespace KongTian
{
    /// <summary>
    /// 关卡配置的可视化资源（M4 ScriptableObject 资源化）。
    /// 与 LevelConfig 结构等价；在 Editor 菜单「空天战机/生成关卡资源」一键从代码配置生成 .asset。
    /// 运行时由 LevelLibrary 优先加载 Resources/Levels 下的资源，缺失则回退到代码配置。
    /// </summary>
    [CreateAssetMenu(fileName = "Level", menuName = "空天战机/关卡配置")]
    public class LevelConfigAsset : ScriptableObject
    {
        public string levelName;
        public int levelIndex;
        public LevelMode mode;

        [Header("生存型")]
        public float duration = 60f;
        public GameConfig.EnemyType[] enemyPool;
        public float spawnStartInterval = 2.0f;
        public float spawnMinInterval = 0.5f;
        public float spawnCurvePower = 1.5f;

        [Header("波次型")]
        public WaveDef[] waves;

        public LevelConfig ToRuntimeConfig()
        {
            return new LevelConfig
            {
                levelName = levelName,
                levelIndex = levelIndex,
                mode = mode,
                duration = duration,
                enemyPool = enemyPool,
                spawnStartInterval = spawnStartInterval,
                spawnMinInterval = spawnMinInterval,
                spawnCurvePower = spawnCurvePower,
                waves = waves
            };
        }
    }
}
