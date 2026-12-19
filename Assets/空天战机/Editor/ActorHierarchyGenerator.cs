#if UNITY_EDITOR
using KongTian;
using UnityEditor;
using UnityEngine;

namespace KongTian.Editor
{
    /// <summary>
    /// 一键生成角色配置层级：ActorConfigs → Player / Enemies → Chaser/Gunner/Diver/Tank。
    /// 每个子物体挂 ActorConfig，填好默认值；之后可在 Inspector 改数值、拖入 Sprite 换美术。
    /// 菜单：空天战机 → 生成角色配置层级
    /// </summary>
    public static class ActorHierarchyGenerator
    {
        private const string RootName = "ActorConfigs";

        [MenuItem("空天战机/生成角色配置层级")]
        public static void Generate()
        {
            // 已存在则提示，不重复创建
            var existing = GameObject.Find(RootName);
            if (existing != null)
            {
                EditorUtility.DisplayDialog("空天战机", $"场景中已存在「{RootName}」，请先删除再重新生成。", "确定");
                Selection.activeGameObject = existing;
                return;
            }

            var root = new GameObject(RootName);

            // 玩家配置
            var playerGo = new GameObject("Player");
            playerGo.transform.SetParent(root.transform, false);
            var playerCfg = playerGo.AddComponent<ActorConfig>();
            playerCfg.kind = ActorConfig.ActorKind.Player;
            playerCfg.overrideValues = false;
            playerCfg.maxHp = 100f;
            playerCfg.speed = 6f;
            playerCfg.invincible = 0.5f;
            playerCfg.bulletDamage = 10;
            playerCfg.worldScale = 0.7f;
            playerCfg.color = Color.cyan;

            // 敌人配置容器
            var enemiesRoot = new GameObject("Enemies");
            enemiesRoot.transform.SetParent(root.transform, false);

            AddEnemy(enemiesRoot.transform, ActorConfig.ActorKind.Chaser, "追击机 Chaser", 20f, 3.5f, 10, 100, 0f, 0, 0.55f, new Color(1f, 0.42f, 0.42f));
            AddEnemy(enemiesRoot.transform, ActorConfig.ActorKind.Gunner, "炮击机 Gunner", 30f, 2.2f, 10, 150, 1.5f, 10, 0.55f, new Color(1f, 0.7f, 0.3f));
            AddEnemy(enemiesRoot.transform, ActorConfig.ActorKind.Diver,  "俯冲机 Diver",  15f, 7.0f, 15, 120, 0f, 0, 0.42f, new Color(0.9f, 0.4f, 0.9f));
            AddEnemy(enemiesRoot.transform, ActorConfig.ActorKind.Tank,   "重甲机 Tank",   120f, 1.2f, 25, 400, 0f, 0, 0.9f, new Color(0.6f, 0.65f, 0.7f));

            Selection.activeGameObject = root;
            EditorGUIUtility.PingObject(root);
            Debug.Log("[空天战机] 已生成角色配置层级 ActorConfigs（选中状态）。可在各子物体 Inspector 改数值、拖入 Sprite。");
        }

        private static void AddEnemy(Transform parent, ActorConfig.ActorKind kind, string name,
            float hp, float speed, int contactDamage, int score, float fireInterval,
            int bulletDamage, float scale, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var cfg = go.AddComponent<ActorConfig>();
            cfg.kind = kind;
            cfg.overrideValues = false; // 默认用代码值，勾选后才用这里的
            cfg.maxHp = hp;
            cfg.speed = speed;
            cfg.contactDamage = contactDamage;
            cfg.score = score;
            cfg.fireInterval = fireInterval;
            cfg.bulletDamage = bulletDamage;
            cfg.worldScale = scale;
            cfg.color = color;
        }
    }
}
#endif
