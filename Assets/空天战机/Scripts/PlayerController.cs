using UnityEngine;

namespace KongTian
{
    /// <summary>玩家战斗机：WASD/方向键移动，机身随鼠标旋转，自动持续射击。</summary>
    [RequireComponent(typeof(SpriteRenderer), typeof(CircleCollider2D), typeof(Rigidbody2D))]
    public class PlayerController : MonoBehaviour, IDamageable
    {
        private float _hp = GameConfig.PlayerMaxHp;
        private readonly WeaponBase[] _weapons = { new Cannon(), new HeavyCannon() };
        private int _equipped;
        public WeaponBase Weapon => _weapons[_equipped];

        public void NextWeapon()
        {
            if (_game.Flow == GameFlow.LevelSelect) _equipped = (_equipped + 1) % _weapons.Length;
        }
        private float _invincibleTimer;
        private Vector2 _bounds;

        private SpriteRenderer _sr;
        private FighterModel _model;
        private ObjectPool<Bullet> _bulletPool;
        private GameManager _game;

        public float Hp => _hp;
        public float MaxHp => GameConfig.PlayerMaxHp;

        /// <summary>重开：恢复满血、回中心、清除无敌闪烁与开火计时。</summary>
        public void ResetForRestart()
        {
            _hp = GameConfig.PlayerMaxHp;
            Weapon.Reset();
            _invincibleTimer = 0f;
            transform.position = Vector3.zero;
            transform.up = Vector3.up;
            if (_sr != null) _sr.enabled = true;
            if (_model != null) _model.ResetPose();
        }

        public void Init(ObjectPool<Bullet> bulletPool, GameManager game, Vector2 bounds)
        {
            _bulletPool = bulletPool;
            _game = game;
            _bounds = bounds;
            _sr = GetComponent<SpriteRenderer>();
            var customSprite = GameConfig.PlayerSprite;
            _sr.sprite = customSprite;
            _sr.sortingOrder = 10;
            _model = FighterModel.Attach(_sr);
            float scale = GameConfig.PlayerScale;
            transform.localScale = Vector3.one * (scale > 0f ? scale : 0.7f);
            var col = GetComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.42f;
            var rb = GetComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.useFullKinematicContacts = true;
        }

        private void Update()
        {
            if (_game == null || !_game.IsActivelyPlaying) return;

            // --- 移动：WASD / 方向键，斜向归一化 ---
            float h = Input.GetAxisRaw("Horizontal");
            float v = Input.GetAxisRaw("Vertical");
            Vector2 move = new Vector2(h, v);
            if (move.sqrMagnitude > 1f) move.Normalize();
            Vector2 pos = transform.position;
            pos += move * (GameConfig.PlayerSpeed * Time.deltaTime);
            pos.x = Mathf.Clamp(pos.x, -_bounds.x, _bounds.x);
            pos.y = Mathf.Clamp(pos.y, -_bounds.y, _bounds.y);
            transform.position = pos;

            // --- 机身随鼠标旋转：机头（+Y）指向鼠标 ---
            Vector3 mouseWorld = Camera.main.ScreenToWorldPoint(Input.mousePosition);
            Vector2 dir = (Vector2)mouseWorld - (Vector2)transform.position;
            if (dir.sqrMagnitude > 0.0001f)
                transform.up = dir.normalized;

            Weapon.Tick(this, Time.deltaTime, Input.GetKeyDown(KeyCode.Q), Input.GetKeyDown(KeyCode.E));

            // --- 受击无敌帧闪烁 ---
            if (_invincibleTimer > 0f)
            {
                _invincibleTimer -= Time.deltaTime;
                _sr.enabled = Mathf.FloorToInt(_invincibleTimer * 20f) % 2 == 0;
                if (_invincibleTimer <= 0f) _sr.enabled = true;
            }
            if (_model != null) _model.Fly(Vector2.Dot(move, transform.right), _sr.enabled);
        }

        public Bullet SpawnShot(Vector2 dir, float offset, int damage)
        {
            Vector2 spawnPos = (Vector2)transform.position + dir * .6f + (Vector2)transform.right * offset;
            var bullet = _bulletPool.Get();
            bullet.Init(spawnPos, dir, true, damage);
            return bullet;
        }

        public void TakeDamage(int amount)
        {
            if (_game == null || !_game.IsActivelyPlaying) return;
            if (_invincibleTimer > 0f) return;

            _hp -= amount;
            _invincibleTimer = GameConfig.PlayerInvincible;
            _game.OnPlayerDamaged();
            AudioManager.Play(AudioManager.Sfx.PlayerHit);
            GameFeel.Shake(0.25f, 0.25f);
            GameFeel.Flash(Color.red, 0.7f);   // 受击红闪
            if (_hp <= 0f)
            {
                _hp = 0f;
                _game.GameOver(false);
            }
        }
    }

    public interface IDamageable
    {
        void TakeDamage(int amount);
    }
}
