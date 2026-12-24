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
        private float _blastRadius;
        private bool _exploding;
        private const float BlastDuration = .26f;
        private static readonly System.Collections.Generic.List<RaycastHit2D> Hits =
            new System.Collections.Generic.List<RaycastHit2D>();

        public void Init(Vector2 pos, Vector2 dir, bool isPlayer, int damage)
        {
            _dir = dir;
            _blastRadius = 0;
            _exploding = false;
            transform.localScale = Vector3.one;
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
            col.enabled = true;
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

        public void ArmMissile(float radius, float speed, float range)
        {
            // Path sweep replaces trigger callbacks so one missile can only detonate once.
            GetComponent<CircleCollider2D>().enabled = false;
            _blastRadius = radius;
            _speed = speed;
            _life = range / speed;
            var sr = GetComponent<SpriteRenderer>();
            sr.sprite = ShapeFactory.Missile;
            sr.color = Color.white;
            sr.sortingOrder = 12;
        }

        private void FlyMissile()
        {
            float step = _speed * Mathf.Min(_life, Time.deltaTime);
            Vector2 start = transform.position;
            var filter = new ContactFilter2D { useTriggers = true };
            Physics2D.CircleCast(start, .16f, _dir, filter, Hits, step);
            foreach (var hit in Hits)
            {
                if (!hit.collider.TryGetComponent<Enemy>(out var enemy) || !enemy.isActiveAndEnabled) continue;
                Detonate(hit.point);
                return;
            }
            Vector2 end = start + _dir * step;
            transform.position = end;
            _life -= Time.deltaTime;
            if (_life <= 0 || Mathf.Abs(end.x) > _bounds.x + .4f || Mathf.Abs(end.y) > _bounds.y + .4f)
                Detonate(end);
        }

        private void Detonate(Vector2 center)
        {
            _exploding = true;
            _life = BlastDuration;
            transform.position = center;
            foreach (var col in Physics2D.OverlapCircleAll(center, _blastRadius))
            {
                if (col.TryGetComponent<Enemy>(out var enemy) && enemy.isActiveAndEnabled)
                    enemy.TakeDamage(_damage);
            }
            FxManager.SpawnBurst(center, new Color(1f, .65f, .18f));
            AudioManager.Play(AudioManager.Sfx.Explode);
            GameFeel.Shake(.22f, .16f);
            var sr = GetComponent<SpriteRenderer>();
            sr.sprite = ShapeFactory.Blast;
            transform.localScale = Vector3.one * (_blastRadius * 2);
        }

        private void Update()
        {
            if (_game == null || !_game.IsActivelyPlaying) return;
            if (_exploding)
            {
                _life -= Time.deltaTime;
                if (_life <= 0) { Recycle(); return; }
                GetComponent<SpriteRenderer>().color = new Color(1, 1, 1, _life / BlastDuration);
                return;
            }
            if (_blastRadius > 0) { FlyMissile(); return; }

            transform.position += (Vector3)(_dir * (_speed * Time.deltaTime));
            _life -= Time.deltaTime;

            Vector2 p = transform.position;
            bool outside = Mathf.Abs(p.x) > _bounds.x + 1f || Mathf.Abs(p.y) > _bounds.y + 1f;
            if (_life <= 0f || outside) Recycle();
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!isActiveAndEnabled || _blastRadius > 0 || _game == null || !_game.IsActivelyPlaying) return;

            if (_isPlayer)
            {
                var enemy = other.GetComponent<Enemy>();
                if (enemy != null && enemy.isActiveAndEnabled)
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
