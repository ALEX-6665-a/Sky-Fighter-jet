using UnityEngine;

namespace KongTian
{
    /// <summary>
    /// 可视化调参组件：在场景里创建空物体并挂上本脚本，即可在 Inspector 修改战斗数值。
    /// 不挂也能运行——GameConfig 会自动使用代码里的默认值。
    /// </summary>
    public class GameTuning : MonoBehaviour
    {
        public static GameTuning Instance { get; private set; }

        [System.Serializable]
        public class EnemyTuning
        {
            public GameConfig.EnemyType type;
            public string name;
            public float hp;
            public float speed;
            public int contactDamage;
            public int score;
            public float fireInterval;
            public int bulletDamage;
            public Color color;
        }

        [Header("玩家")]
        [Tooltip("玩家最大血量")] public float playerMaxHp = 100f;
        [Tooltip("移动速度（单位/秒）")] public float playerSpeed = 6f;
        [Tooltip("射击间隔（秒），越小射速越快")] public float playerFireInterval = 0.2f;
        [Tooltip("受击后无敌时间（秒）")] public float playerInvincible = 0.5f;

        [Header("玩家子弹")]
        [Tooltip("子弹速度")] public float bulletSpeed = 14f;
        [Tooltip("子弹存活时间（秒）")] public float bulletLifetime = 2.5f;
        [Tooltip("子弹伤害")] public int bulletDamage = 10;

        [Header("E 过载")]
        [Min(0.1f), Tooltip("双发持续秒数")] public float overloadDuration = 5f;
        [Min(0.1f), Tooltip("过载结束后开始冷却（秒）")] public float overloadCooldown = 12f;
        [Min(1.01f), Tooltip("过载期间的射速倍率")] public float overloadFireRate = 1.6f;

        [Header("Q 范围导弹")]
        [Min(0.1f)] public float missileCooldown = 7f;
        [Min(1)] public int missileDamage = 65;
        [Min(0.1f)] public float missileRadius = 2.2f;
        [Min(1f)] public float missileSpeed = 16f;
        [Min(0.5f), Tooltip("达到射程后自动引爆")] public float missileRange = 10f;
        [Min(0.1f), Tooltip("重炮三枚齐射的冷却时间")] public float salvoCooldown = 10f;

        [Header("敌方子弹")]
        public float enemyBulletSpeed = 8f;
        public float enemyBulletLifetime = 4f;

        [Header("敌人属性（逐类调整）")]
        public EnemyTuning[] enemies = DefaultEnemies();

        [Header("生成限制")]
        [Tooltip("同屏敌人数量上限")] public int maxAliveEnemies = 40;
        [Tooltip("敌人从场外多远处出现")] public float spawnMargin = 1.2f;

        [Header("命中粒子")]
        public int hitParticleCount = 6;
        public float hitParticleSpeed = 3.5f;
        public float hitParticleLifetime = 0.35f;

        [Header("场地边界")]
        public float fieldHalfWidth = 9f;
        public float fieldHalfHeight = 5f;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Debug.LogWarning("[空天战机] 场景中有多个 GameTuning，仅第一个生效");
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public EnemyTuning FindEnemy(GameConfig.EnemyType type)
        {
            if (enemies == null) return null;
            for (int i = 0; i < enemies.Length; i++)
                if (enemies[i].type == type) return enemies[i];
            return null;
        }

        private static EnemyTuning[] DefaultEnemies()
        {
            return new[]
            {
                new EnemyTuning { type = GameConfig.EnemyType.Chaser, name = "追击机",
                    hp = 20f, speed = 3.5f, contactDamage = 10, score = 100,
                    fireInterval = 0f, bulletDamage = 0, color = new Color(1f, 0.42f, 0.42f) },
                new EnemyTuning { type = GameConfig.EnemyType.Gunner, name = "炮击机",
                    hp = 30f, speed = 2.2f, contactDamage = 10, score = 150,
                    fireInterval = 1.5f, bulletDamage = 10, color = new Color(1f, 0.7f, 0.3f) },
                new EnemyTuning { type = GameConfig.EnemyType.Diver, name = "俯冲机",
                    hp = 15f, speed = 7f, contactDamage = 15, score = 120,
                    fireInterval = 0f, bulletDamage = 0, color = new Color(0.9f, 0.4f, 0.9f) },
                new EnemyTuning { type = GameConfig.EnemyType.Tank, name = "重甲机",
                    hp = 120f, speed = 1.2f, contactDamage = 25, score = 400,
                    fireInterval = 0f, bulletDamage = 0, color = new Color(0.6f, 0.65f, 0.7f) }
            };
        }
    }
}
