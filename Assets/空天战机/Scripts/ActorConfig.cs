using System.Collections.Generic;
using UnityEngine;

namespace KongTian
{
    /// <summary>
    /// 角色配置组件：挂到场景中的配置物体上。
    /// 每个物体代表一个角色（玩家或某类敌人），可在 Inspector 改数值、拖入 Sprite 替换占位美术。
    /// 建议层级：ActorConfigs → Player / Enemies → Chaser、Gunner、Diver、Tank。
    /// </summary>
    public class ActorConfig : MonoBehaviour
    {
        public enum ActorKind { Player, Chaser, Gunner, Diver, Tank }

        [Tooltip("这个配置对应哪个角色")]
        public ActorKind kind;

        [Header("美术资源（拖入图片即可替换占位图形）")]
        [Tooltip("留空则使用代码生成的占位图形")]
        public Sprite sprite;
        [Tooltip("缩放倍率，1 = 原始大小")]
        public float worldScale = 1f;

        [Header("数值覆盖")]
        [Tooltip("勾选后使用下方数值；不勾选则用 GameTuning / 代码默认值")]
        public bool overrideValues = false;

        [Header("生命 / 移动")]
        public float maxHp = 100f;
        public float speed = 6f;
        [Tooltip("撞到玩家造成的伤害（敌人）/ 无意义（玩家）")]
        public int contactDamage = 10;
        public int score = 100;

        [Header("攻击")]
        [Tooltip("0 = 不主动射击（射击间隔，秒）")]
        public float fireInterval = 0f;
        public int bulletDamage = 10;
        [Tooltip("玩家受击无敌时间（秒）")]
        public float invincible = 0.5f;

        [Header("显示")]
        public Color color = Color.white;
    }

    /// <summary>配置库：扫描场景中所有 ActorConfig，供运行时按类型取用。</summary>
    public static class ActorConfigLibrary
    {
        private static readonly Dictionary<ActorConfig.ActorKind, ActorConfig> Map =
            new Dictionary<ActorConfig.ActorKind, ActorConfig>();

        /// <summary>扫描场景中的配置物体（含未激活的）。由 GameBootstrap 启动时调用。</summary>
        public static void Scan()
        {
            Map.Clear();
            var all = Object.FindObjectsByType<ActorConfig>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var c in all)
            {
                if (c == null) continue;
                if (!Map.ContainsKey(c.kind)) Map[c.kind] = c;
                else Debug.LogWarning($"[空天战机] ActorConfig 类型重复：{c.kind}，只使用第一个");
            }
            if (Map.Count > 0)
                Debug.Log($"[空天战机] 已扫描到 {Map.Count} 个角色配置物体");
        }

        public static ActorConfig Get(ActorConfig.ActorKind kind)
        {
            return Map.TryGetValue(kind, out var c) ? c : null;
        }

        public static ActorConfig GetPlayer() => Get(ActorConfig.ActorKind.Player);

        public static ActorConfig GetEnemy(GameConfig.EnemyType type)
        {
            ActorConfig.ActorKind kind = type switch
            {
                GameConfig.EnemyType.Chaser => ActorConfig.ActorKind.Chaser,
                GameConfig.EnemyType.Gunner => ActorConfig.ActorKind.Gunner,
                GameConfig.EnemyType.Diver  => ActorConfig.ActorKind.Diver,
                GameConfig.EnemyType.Tank   => ActorConfig.ActorKind.Tank,
                _ => ActorConfig.ActorKind.Chaser
            };
            return Get(kind);
        }
    }
}
