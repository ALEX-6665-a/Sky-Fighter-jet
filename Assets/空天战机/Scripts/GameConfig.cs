using UnityEngine;

namespace KongTian
{
    /// <summary>
    /// 数值门面：所有属性优先读场景中挂载的 GameTuning 组件（可视化调参），
    /// 未挂载时回退到代码默认值——保证不挂脚本也能运行，兼容已验收的行为。
    /// </summary>
    public static class GameConfig
    {
        private static bool HasTuning => GameTuning.Instance != null;
        private static ActorConfig PlayerActor => ActorConfigLibrary.GetPlayer();
        private static bool PlayerOverride => PlayerActor != null && PlayerActor.overrideValues;

        // ---- 玩家（优先级：ActorConfig > GameTuning > 默认值）----
        public static float PlayerMaxHp        => PlayerOverride ? PlayerActor.maxHp : (HasTuning ? GameTuning.Instance.playerMaxHp : 100f);
        public static float PlayerSpeed        => PlayerOverride ? PlayerActor.speed : (HasTuning ? GameTuning.Instance.playerSpeed : 6f);
        public static float PlayerFireInterval => HasTuning ? GameTuning.Instance.playerFireInterval : 0.2f; // 射击间隔仍走 GameTuning
        public static float PlayerInvincible   => PlayerOverride ? PlayerActor.invincible : (HasTuning ? GameTuning.Instance.playerInvincible : 0.5f);
        public static int   PlayerBulletDamage => HasTuning ? GameTuning.Instance.bulletDamage : 10;

        // 美术资源与缩放（ActorConfig 提供，null 表示用占位图形）
        public static Sprite PlayerSprite => PlayerActor != null ? PlayerActor.sprite : null;
        public static float  PlayerScale  => PlayerActor != null ? PlayerActor.worldScale : 1f;

        // ---- 子弹 ----
        public static float BulletSpeed         => HasTuning ? GameTuning.Instance.bulletSpeed : 14f;
        public static float BulletLifetime      => HasTuning ? GameTuning.Instance.bulletLifetime : 2.5f;
        public static int   BulletDamage        => HasTuning ? GameTuning.Instance.bulletDamage : 10;
        public static float EnemyBulletSpeed    => HasTuning ? GameTuning.Instance.enemyBulletSpeed : 8f;
        public static float EnemyBulletLifetime => HasTuning ? GameTuning.Instance.enemyBulletLifetime : 4f;

        // ---- 敌人 ----
        public enum EnemyType { Chaser, Gunner, Diver, Tank }

        [System.Serializable]
        public struct EnemyDef
        {
            public EnemyType type;
            public string name;
            public float hp;
            public float speed;
            public int contactDamage;
            public int score;
            public float fireInterval;
            public int bulletDamage;
            public Color color;
        }

        public static EnemyDef GetEnemyDef(EnemyType type)
        {
            // 最高优先级：场景中的角色配置物体（ActorConfig，需勾选 overrideValues）
            var actor = ActorConfigLibrary.GetEnemy(type);
            if (actor != null && actor.overrideValues)
            {
                return new EnemyDef
                {
                    type = type, name = actor.name, hp = actor.maxHp, speed = actor.speed,
                    contactDamage = actor.contactDamage, score = actor.score,
                    fireInterval = actor.fireInterval, bulletDamage = actor.bulletDamage, color = actor.color
                };
            }

            // 其次：GameTuning 组件
            if (HasTuning)
            {
                var t = GameTuning.Instance.FindEnemy(type);
                if (t != null)
                {
                    return new EnemyDef
                    {
                        type = t.type, name = t.name, hp = t.hp, speed = t.speed,
                        contactDamage = t.contactDamage, score = t.score,
                        fireInterval = t.fireInterval, bulletDamage = t.bulletDamage, color = t.color
                    };
                }
            }
            // 回退默认值
            switch (type)
            {
                case EnemyType.Gunner:
                    return new EnemyDef { type = type, name = "炮击机", hp = 30f, speed = 2.2f,
                        contactDamage = 10, score = 150, fireInterval = 1.5f, bulletDamage = 10,
                        color = new Color(1f, 0.7f, 0.3f) };
                case EnemyType.Diver:
                    return new EnemyDef { type = type, name = "俯冲机", hp = 15f, speed = 7.0f,
                        contactDamage = 15, score = 120, fireInterval = 0f, bulletDamage = 0,
                        color = new Color(0.9f, 0.4f, 0.9f) };
                case EnemyType.Tank:
                    return new EnemyDef { type = type, name = "重甲机", hp = 120f, speed = 1.2f,
                        contactDamage = 25, score = 400, fireInterval = 0f, bulletDamage = 0,
                        color = new Color(0.6f, 0.65f, 0.7f) };
                default:
                    return new EnemyDef { type = type, name = "追击机", hp = 20f, speed = 3.5f,
                        contactDamage = 10, score = 100, fireInterval = 0f, bulletDamage = 0,
                        color = new Color(1f, 0.42f, 0.42f) };
            }
        }

        // ---- 敌人美术资源 ----
        public static Sprite GetEnemySprite(EnemyType type)
        {
            var actor = ActorConfigLibrary.GetEnemy(type);
            return actor != null ? actor.sprite : null;
        }

        public static float GetEnemyScale(EnemyType type)
        {
            var actor = ActorConfigLibrary.GetEnemy(type);
            return actor != null ? actor.worldScale : 1f;
        }

        // ---- 生成限制 ----
        public static int   MaxAliveEnemies => HasTuning ? GameTuning.Instance.maxAliveEnemies : 40;
        public static float SpawnMargin     => HasTuning ? GameTuning.Instance.spawnMargin : 1.2f;

        // ---- 命中粒子 ----
        public static int   HitParticleCount    => HasTuning ? GameTuning.Instance.hitParticleCount : 6;
        public static float HitParticleSpeed    => HasTuning ? GameTuning.Instance.hitParticleSpeed : 3.5f;
        public static float HitParticleLifetime => HasTuning ? GameTuning.Instance.hitParticleLifetime : 0.35f;

        // ---- 场地 ----
        public static float FieldHalfWidth  => HasTuning ? GameTuning.Instance.fieldHalfWidth : 9f;
        public static float FieldHalfHeight => HasTuning ? GameTuning.Instance.fieldHalfHeight : 5f;
    }
}
