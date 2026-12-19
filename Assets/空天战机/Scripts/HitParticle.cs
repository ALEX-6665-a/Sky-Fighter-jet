using UnityEngine;

namespace KongTian
{
    /// <summary>命中火花粒子：一个小色块，短生命周期、向外飞散并淡出。由对象池复用。</summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class HitParticle : MonoBehaviour
    {
        private Vector2 _velocity;
        private float _life;
        private SpriteRenderer _sr;
        private ObjectPool<HitParticle> _pool;
        private bool _bound;

        public void Bind(ObjectPool<HitParticle> pool)
        {
            _pool = pool;
            _bound = true;
        }

        public void Init(Vector2 pos, Vector2 dir, Color color)
        {
            if (_sr == null) _sr = GetComponent<SpriteRenderer>();
            transform.position = pos;
            _sr.sprite = ShapeFactory.Square;
            _sr.color = color;
            _sr.sortingOrder = 20;
            transform.localScale = Vector3.one * 0.35f;
            _velocity = dir.normalized * (GameConfig.HitParticleSpeed * Random.Range(0.5f, 1.2f));
            _life = GameConfig.HitParticleLifetime * Random.Range(0.7f, 1.1f);
        }

        private void Update()
        {
            transform.position += (Vector3)(_velocity * Time.deltaTime);
            _life -= Time.deltaTime;
            if (_sr != null)
            {
                Color c = _sr.color;
                c.a = Mathf.Clamp01(_life / GameConfig.HitParticleLifetime);
                _sr.color = c;
            }
            if (_life <= 0f)
            {
                if (_bound && _pool != null) _pool.Release(this);
                else gameObject.SetActive(false);
            }
        }
    }
}
