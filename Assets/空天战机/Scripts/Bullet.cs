using UnityEngine;

namespace KongTian
{
    /// <summary>子弹：直线匀速，飞出边界/超时回收。带 isPlayer 标记区分敌我。</summary>
    [RequireComponent(typeof(SpriteRenderer), typeof(CircleCollider2D), typeof(Rigidbody2D))]
    public class Bullet : MonoBehaviour
    {
        private Vector2 _dir;
        private float _life;
        private float _speed;
        private int _damage;
        private bool _isPlayer;
        private Vector2 _bounds;
        private ObjectPool<Bullet> _pool;
        private GameManager _game;

        public void Init(Vector2 pos, Vector2 dir, bool isPlayer, int damage)
        {
            _dir = dir;
            _isPlayer = isPlayer;
            _damage = damage;
            _speed = isPlayer ? GameConfig.BulletSpeed : GameConfig.EnemyBulletSpeed;
            _life = isPlayer ? GameConfig.BulletLifetime : GameConfig.EnemyBulletLifetime;
            transform.position = pos;
            transform.up = dir;
            var sr = GetComponent<SpriteRenderer>();
            sr.sprite = ShapeFactory.Bullet;
            sr.color = isPlayer ? Color.yellow : new Color(1f, 0.45f, 0.2f);
            sr.sortingOrder = 5;
            var col = GetComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.18f;
            var rb = GetComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.useFullKinematicContacts = true;
        }

        public void Bind(ObjectPool<Bullet> pool, Vector2 bounds, GameManager game)
        {
            _pool = pool;
            _bounds = bounds;
            _game = game;
        }

        private void Update()
        {
            if (_game == null || !_game.IsActivelyPlaying) return;

            transform.position += (Vector3)(_dir * (_speed * Time.deltaTime));
            _life -= Time.deltaTime;

            Vector2 p = transform.position;
            bool outside = Mathf.Abs(p.x) > _bounds.x + 1f || Mathf.Abs(p.y) > _bounds.y + 1f;
            if (_life <= 0f || outside) Recycle();
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_game == null || !_game.IsActivelyPlaying) return;

            if (_isPlayer)
            {
                var enemy = other.GetComponent<Enemy>();
                if (enemy != null)
                {
                    enemy.TakeDamage(_damage);
                    Recycle();
                }
            }
            else
            {
                var player = other.GetComponent<PlayerController>();
                if (player != null)
                {
                    player.TakeDamage(_damage);
                    FxManager.SpawnHit(transform.position, new Color(1f, 0.5f, 0.2f));
                    Recycle();
                }
            }
        }

        private void Recycle()
        {
            if (_pool != null) _pool.Release(this);
            else gameObject.SetActive(false);
        }
    }
}
