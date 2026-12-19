using UnityEngine;

namespace KongTian
{
    /// <summary>
    /// 运行时自举：进入 Play 时自动搭建一局所需的对象，无需手工编辑场景。
    /// M4：接入星空背景 / 程序化音效 / 游戏手感系统。
    /// </summary>
    public static class GameBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (Object.FindFirstObjectByType<GameManager>() != null) return;

            // 先扫描场景中的角色配置物体（玩家/四类敌人的数值与 Sprite）
            ActorConfigLibrary.Scan();

            var bounds = new Vector2(GameConfig.FieldHalfWidth, GameConfig.FieldHalfHeight);

            // --- 相机：正交，固定视野覆盖场地 ---
            Camera cam = Camera.main;
            if (cam == null)
            {
                var camGo = new GameObject("Main Camera");
                cam = camGo.AddComponent<Camera>();
                camGo.tag = "MainCamera";
            }
            cam.orthographic = true;
            cam.orthographicSize = GameConfig.FieldHalfHeight + 0.5f;
            cam.transform.position = new Vector3(0f, 0f, -10f);
            cam.backgroundColor = new Color(0.04f, 0.07f, 0.13f);
            cam.clearFlags = CameraClearFlags.SolidColor;

            // --- 星空背景 ---
            var starfieldGo = new GameObject("Starfield");
            var starfield = starfieldGo.AddComponent<Starfield>();
            starfield.Init();

            // --- 游戏手感 + 音效（常驻对象）---
            var systemsGo = new GameObject("Systems");
            systemsGo.AddComponent<GameFeelUpdater>();
            GameFeel.Init(cam);
            AudioManager.Init(systemsGo);

            // --- 游戏管理器 ---
            var gameGo = new GameObject("GameManager");
            var game = gameGo.AddComponent<GameManager>();

            // --- 粒子对象池 + 特效管理 ---
            ObjectPool<HitParticle> particlePool = null;
            particlePool = new ObjectPool<HitParticle>(() =>
            {
                var go = new GameObject("HitParticle");
                go.AddComponent<SpriteRenderer>();
                var p = go.AddComponent<HitParticle>();
                p.Bind(particlePool);
                return p;
            });
            FxManager.Init(particlePool);

            // --- 子弹对象池 ---
            ObjectPool<Bullet> bulletPool = null;
            bulletPool = new ObjectPool<Bullet>(() =>
            {
                var go = new GameObject("Bullet");
                go.AddComponent<SpriteRenderer>();
                go.AddComponent<CircleCollider2D>();
                var b = go.AddComponent<Bullet>();
                b.Bind(bulletPool, bounds, game);
                return b;
            });

            // --- 敌人对象池 ---
            var enemyPool = new ObjectPool<Enemy>(() =>
            {
                var go = new GameObject("Enemy");
                go.AddComponent<SpriteRenderer>();
                go.AddComponent<CircleCollider2D>();
                return go.AddComponent<Enemy>();
            });

            // --- 玩家（菜单期间隐藏，进关后由 GameManager 启用）---
            var playerGo = new GameObject("Player");
            playerGo.transform.position = Vector3.zero;
            playerGo.AddComponent<SpriteRenderer>();
            playerGo.AddComponent<CircleCollider2D>();
            var player = playerGo.AddComponent<PlayerController>();
            player.Init(bulletPool, game, bounds);
            playerGo.SetActive(false);

            // --- 敌人生成器（配置由 GameManager.StartLevel 注入）---
            var spawnerGo = new GameObject("EnemySpawner");
            var spawner = spawnerGo.AddComponent<EnemySpawner>();

            // --- 游戏管理器最后初始化 ---
            game.Init(player, spawner, enemyPool, bulletPool);
            game.PlayerObject = playerGo;

            Debug.Log("[空天战机] M4 自举完成：星空 + 音效 + 手感打磨 + 选关/双关卡逻辑。");
        }
    }
}
