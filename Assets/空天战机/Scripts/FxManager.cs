using UnityEngine;

namespace KongTian
{
    /// <summary>特效管理：集中生成命中粒子（D5 闪烁+粒子+音效中的粒子部分；音效 D12 先静音占位）。</summary>
    public static class FxManager
    {
        private static ObjectPool<HitParticle> _pool;

        public static void Init(ObjectPool<HitParticle> pool) { _pool = pool; }

        /// <summary>在指定位置炸出一圈粒子。</summary>
        public static void SpawnHit(Vector2 pos, Color color, int count = -1)
        {
            if (_pool == null) return;
            int n = count > 0 ? count : GameConfig.HitParticleCount;
            for (int i = 0; i < n; i++)
            {
                float angle = (360f / n) * i + Random.Range(-15f, 15f);
                Vector2 dir = Quaternion.Euler(0f, 0f, angle) * Vector2.up;
                var p = _pool.Get();
                p.Init(pos, dir, color);
            }
        }

        /// <summary>敌人死亡时更密集的爆散粒子。</summary>
        public static void SpawnBurst(Vector2 pos, Color color)
        {
            SpawnHit(pos, color, GameConfig.HitParticleCount * 2);
        }

        public static void Clear()
        {
            if (_pool != null) _pool.Reset();
        }
    }
}
