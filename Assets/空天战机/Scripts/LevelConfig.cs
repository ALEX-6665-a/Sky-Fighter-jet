using UnityEngine;

namespace KongTian
{
    public enum LevelMode { Survival, Wave }

    /// <summary>一波的配置：各类型敌人数量 + 波间隔。</summary>
    [System.Serializable]
    public class WaveDef
    {
        public string name;
        public GameConfig.EnemyType[] enemyTypes; // 逐个列出，重复项=多只
        public float spawnInterval = 0.6f;        // 波内生成间隔
        public float restAfter = 1.5f;            // 本波清空后的喘息时间
    }

    /// <summary>
    /// 关卡配置（数据驱动）。M3 用代码定义；结构与 ScriptableObject 等价，
    /// M4 可在 Editor 里一键转成 .asset 资源，不影响运行时代码。
    /// </summary>
    [System.Serializable]
    public class LevelConfig
    {
        public string levelName;
        public int levelIndex;
        public LevelMode mode;

        // 生存型
        public float duration = 60f;
        public GameConfig.EnemyType[] enemyPool; // 重复项=权重
        public float spawnStartInterval = 2.0f;
        public float spawnMinInterval = 0.5f;
        public float spawnCurvePower = 1.5f;

        // 波次型
        public WaveDef[] waves;

        public static LevelConfig[] BuildAll()
        {
            return new[]
            {
                new LevelConfig
                {
                    levelName = "关卡 1 · 突袭", levelIndex = 0, mode = LevelMode.Survival,
                    duration = 60f,
                    enemyPool = new[] { GameConfig.EnemyType.Chaser },
                    spawnStartInterval = 2.0f, spawnMinInterval = 0.6f, spawnCurvePower = 1.5f
                },
                new LevelConfig
                {
                    levelName = "关卡 2 · 伏击", levelIndex = 1, mode = LevelMode.Survival,
                    duration = 90f,
                    enemyPool = new[] { GameConfig.EnemyType.Chaser, GameConfig.EnemyType.Chaser,
                                        GameConfig.EnemyType.Gunner, GameConfig.EnemyType.Diver },
                    spawnStartInterval = 1.7f, spawnMinInterval = 0.5f, spawnCurvePower = 1.6f
                },
                new LevelConfig
                {
                    levelName = "关卡 3 · 决战", levelIndex = 2, mode = LevelMode.Wave,
                    waves = new[]
                    {
                        new WaveDef { name = "第 1 波 · 侦察", spawnInterval = 0.8f, restAfter = 2f,
                            enemyTypes = new[] { GameConfig.EnemyType.Chaser, GameConfig.EnemyType.Chaser,
                                                 GameConfig.EnemyType.Chaser, GameConfig.EnemyType.Chaser } },
                        new WaveDef { name = "第 2 波 · 火力", spawnInterval = 0.7f, restAfter = 2f,
                            enemyTypes = new[] { GameConfig.EnemyType.Chaser, GameConfig.EnemyType.Gunner,
                                                 GameConfig.EnemyType.Gunner, GameConfig.EnemyType.Diver,
                                                 GameConfig.EnemyType.Chaser } },
                        new WaveDef { name = "第 3 波 · 重甲", spawnInterval = 0.6f, restAfter = 0f,
                            enemyTypes = new[] { GameConfig.EnemyType.Tank, GameConfig.EnemyType.Chaser,
                                                 GameConfig.EnemyType.Gunner, GameConfig.EnemyType.Diver,
                                                 GameConfig.EnemyType.Tank, GameConfig.EnemyType.Chaser } }
                    }
                }
            };
        }
    }
}
