using UnityEngine;

namespace KongTian
{
    /// <summary>敌人（M2：4 类）——统一行为由 EnemyDef 数据驱动，可插拔新增类型。</summary>
    [RequireComponent(typeof(SpriteRenderer), typeof(CircleCollider2D), typeof(Rigidbody2D))]
    public class Enemy : MonoBehaviour
    {
        private GameConfig.EnemyDef _def;
        private float _hp;
        private float _speedMultiplier;
        private float _flashTimer;
        private float _fireTimer;
        private float _age;                  // 存活时长，用于场外宽限期
        private Vector2 _diveDir;
        private Color _baseColor;            // 正常显示色（自定义贴图为白色，占位图形为类型色）

        private SpriteRenderer _sr;
        private FighterModel _model;
        private Transform _target;
        private GameManager _game;
        private ObjectPool<Enemy> _pool;
        private ObjectPool<Bullet> _bulletPool;

        public GameConfig.EnemyType Type => _def.type;

        public void Init(GameConfig.EnemyType type, Transform target, GameManager game,
                         ObjectPool<Enemy> pool, ObjectPool<Bullet> bulletPool)
        {
            _def = GameConfig.GetEnemyDef(type);
            _target = target;
            _game = game;
            _pool = pool;
            _bulletPool = bulletPool;
            bool hard = game != null && game.HardMode;
            _hp = _def.hp * (hard ? 1.25f : 1f);
            _speedMultiplier = hard ? 1.2f : 1f;
            _flashTimer = 0f;
            _fireTimer = _def.fireInterval;
            _age = 0f;

            // 俯冲机生成时锁定朝玩家方向
            if (type == GameConfig.EnemyType.Diver && _target != null)
            {
                _diveDir = (Vector2)_target.position - (Vector2)transform.position;
                if (_diveDir.sqrMagnitude < 0.0001f) _diveDir = Vector2.down;
                _diveDir.Normalize();
            }

            if (_sr == null) _sr = GetComponent<SpriteRenderer>();
            // 场景指定的 Sprite 优先，否则按敌机类型装配模型。
            var customSprite = GameConfig.GetEnemySprite(type);
            _sr.sprite = customSprite;
            _baseColor = customSprite != null ? Color.white : _def.color; // 自定义贴图不再用颜色染色
            _sr.color = _baseColor;
            _sr.sortingOrder = 8;
            _model = FighterModel.Attach(_sr, type);
            // 缩放：配置物体提供则用，否则按类型默认
            float configuredScale = GameConfig.GetEnemyScale(type);
            float defaultScale = type == GameConfig.EnemyType.Tank ? 0.9f
                               : (type == GameConfig.EnemyType.Diver ? 0.42f : 0.55f);
            transform.localScale = Vector3.one * (configuredScale > 0f ? configuredScale : defaultScale);

            var col = GetComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.5f;
            var rb = GetComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.useFullKinematicContacts = true;
        }

        private void Update()
        {
            if (_game == null || !_game.IsActivelyPlaying) return;
            if (_target == null) return;

            Vector2 toPlayer = (Vector2)_target.position - (Vector2)transform.position;

            switch (_def.type)
            {
                case GameConfig.EnemyType.Chaser:
                    Move(toPlayer, _def.speed);
                    break;

                case GameConfig.EnemyType.Gunner:
                    float dist = toPlayer.magnitude;
                    if (dist > 5f) Move(toPlayer, _def.speed);           // 太远靠近
                    else if (dist < 3.5f) Move(-toPlayer, _def.speed);   // 太近后退
                    _fireTimer -= Time.deltaTime;
                    if (_fireTimer <= 0f)
                    {
                        _fireTimer = _def.fireInterval;
                        FireAtPlayer(toPlayer);
                    }
                    break;

                case GameConfig.EnemyType.Diver:
                    // 俯冲：沿锁定方向高速直线掠过（出界回收由下方统一处理）
                    Move(_diveDir, _def.speed);
                    break;

                case GameConfig.EnemyType.Tank:
                    Move(toPlayer, _def.speed);
                    break;
            }

            if (toPlayer.sqrMagnitude > 0.0001f) transform.up = toPlayer.normalized;

            // 统一场外回收：生成后 1.5s 内为入场宽限，之后飞出边界太远即回收，
            // 防止炮击机后退卡在场外导致波次关无法清零（M5 平衡修复）
            _age += Time.deltaTime;
            if (_age > 1.5f &&
                (Mathf.Abs(transform.position.x) > GameConfig.FieldHalfWidth + 3f ||
                 Mathf.Abs(transform.position.y) > GameConfig.FieldHalfHeight + 3f))
            {
                Recycle();
                return;
            }

            if (_flashTimer > 0f)
            {
                _flashTimer -= Time.deltaTime;
                _sr.color = Mathf.FloorToInt(_flashTimer * 30f) % 2 == 0
                    ? Color.white : new Color(1f, 0.3f, 0.3f);
                if (_flashTimer <= 0f) _sr.color = _baseColor;
                if (_model != null) _model.Flash(_sr.color, _flashTimer > 0f);
            }
        }

        private void Move(Vector2 dir, float speed)
        {
            if (dir.sqrMagnitude > 0.0001f)
                transform.position += (Vector3)(dir.normalized * (speed * _speedMultiplier * Time.deltaTime));
        }

        private void FireAtPlayer(Vector2 toPlayer)
        {
            if (_bulletPool == null || toPlayer.sqrMagnitude < 0.0001f) return;
            Vector2 spawn = (Vector2)transform.position + toPlayer.normalized * 0.5f;
            var bullet = _bulletPool.Get();
            bullet.Init(spawn, toPlayer.normalized, false, _def.bulletDamage);
        }

        public void TakeDamage(int amount)
        {
            if (!isActiveAndEnabled || _hp <= 0 || !_game.IsActivelyPlaying) return;
            _hp -= amount;
            _flashTimer = 0.12f;
            FxManager.SpawnHit(transform.position, _def.color);
            AudioManager.Play(AudioManager.Sfx.Hit);
            GameFeel.Hitstop(0.03f);          // 命中微停顿
            GameFeel.Shake(0.06f, 0.08f);     // 轻微震动
            if (_hp <= 0f) Die();
        }

        private void Die()
        {
            _game.AddScore(_def.score);
            FxManager.SpawnBurst(transform.position, _def.color);
            AudioManager.Play(AudioManager.Sfx.Explode);
            GameFeel.Shake(0.18f, 0.18f);     // 击杀震屏
            GameFeel.Hitstop(0.05f);
            Recycle();
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!isActiveAndEnabled || _game == null || !_game.IsActivelyPlaying) return;
            var player = other.GetComponent<PlayerController>();
            if (player != null)
            {
                player.TakeDamage(_def.contactDamage);
                Recycle(); // 撞击后自毁，避免持续贴脸扣血
            }
        }

        private void Recycle()
        {
            if (_game != null) _game.NotifyEnemyRemoved();
            if (_pool != null) _pool.Release(this);
            else gameObject.SetActive(false);
        }
    }
}
