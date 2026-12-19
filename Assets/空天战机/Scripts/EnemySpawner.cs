using UnityEngine;

namespace KongTian
{
    /// <summary>
    /// 敌人生成器：按关卡配置驱动两种逻辑——生存型（难度曲线持续生成）与波次型（逐波清剿）。
    /// 两种模式共用一套运行时，靠 LevelConfig.mode 切换（GDD §4.5）。
    /// </summary>
    public class EnemySpawner : MonoBehaviour
    {
        private enum WavePhase { Idle, Spawning, WaitingClear, Resting, Done }

        private float _timer;
        private float _elapsed;
        private float _restTimer;
        private int _waveIndex;
        private int _spawnedInWave;
        private WavePhase _phase;

        private LevelConfig _config;
        private GameManager _game;
        private ObjectPool<Enemy> _enemyPool;
        private ObjectPool<Bullet> _bulletPool;
        private Transform _player;
        private Vector2 _bounds;

        public void Init(LevelConfig config, GameManager game, ObjectPool<Enemy> enemyPool,
                         ObjectPool<Bullet> bulletPool, Transform player, Vector2 bounds)
        {
            _config = config;
            _game = game;
            _enemyPool = enemyPool;
            _bulletPool = bulletPool;
            _player = player;
            _bounds = bounds;
            ResetForRestart();
        }

        public void ResetForRestart()
        {
            _timer = _config != null && _config.mode == LevelMode.Survival
                ? _config.spawnStartInterval : 0f;
            _elapsed = 0f;
            _restTimer = 0f;
            _waveIndex = 0;
            _spawnedInWave = 0;
            _phase = (_config != null && _config.mode == LevelMode.Wave) ? WavePhase.Spawning : WavePhase.Idle;
        }

        private void Update()
        {
            if (_game == null || !_game.IsActivelyPlaying || _config == null) return;
            if (_config.mode == LevelMode.Survival) UpdateSurvival();
            else UpdateWave();
        }

        // ---------------- 生存型 ----------------
        private void UpdateSurvival()
        {
            _elapsed += Time.deltaTime;
            float progress = Mathf.Clamp01(_elapsed / _config.duration);
            float interval = Mathf.Lerp(_config.spawnStartInterval, _config.spawnMinInterval,
                                        Mathf.Pow(progress, _config.spawnCurvePower));
            _timer -= Time.deltaTime;
            if (_timer <= 0f)
            {
                _timer = interval;
                if (_game.AliveEnemies < GameConfig.MaxAliveEnemies) SpawnRandomFromPool();
            }
        }

        private void SpawnRandomFromPool()
        {
            var pool = _config.enemyPool;
            if (pool == null || pool.Length == 0) return;
            GameConfig.EnemyType type = pool[Random.Range(0, pool.Length)];
            SpawnEnemy(type);
        }

        // ---------------- 波次型 ----------------
        private void UpdateWave()
        {
            var waves = _config.waves;
            if (waves == null || waves.Length == 0) return;

            switch (_phase)
            {
                case WavePhase.Spawning:
                    var wave = waves[_waveIndex];
                    _timer -= Time.deltaTime;
                    if (_timer <= 0f && _spawnedInWave < wave.enemyTypes.Length)
                    {
                        _timer = wave.spawnInterval;
                        SpawnEnemy(wave.enemyTypes[_spawnedInWave]);
                        _spawnedInWave++;
                    }
                    if (_spawnedInWave >= wave.enemyTypes.Length)
                        _phase = WavePhase.WaitingClear;
                    break;

                case WavePhase.WaitingClear:
                    if (_game.AliveEnemies <= 0)
                    {
                        _restTimer = waves[_waveIndex].restAfter;
                        _phase = WavePhase.Resting;
                    }
                    break;

                case WavePhase.Resting:
                    _restTimer -= Time.deltaTime;
                    if (_restTimer <= 0f)
                    {
                        _waveIndex++;
                        if (_waveIndex >= waves.Length)
                        {
                            _phase = WavePhase.Done;
                            _game.GameOver(true);
                        }
                        else
                        {
                            _spawnedInWave = 0;
                            _timer = 0f;
                            _phase = WavePhase.Spawning;
                        }
                    }
                    break;
            }
        }

        // HUD 用：当前波次（从 1 开始）
        public int CurrentWave => _config != null && _config.mode == LevelMode.Wave ? _waveIndex + 1 : 0;
        public int TotalWaves => _config != null && _config.waves != null ? _config.waves.Length : 0;
        public string CurrentWaveName => _config != null && _config.waves != null && _waveIndex < _config.waves.Length
            ? _config.waves[_waveIndex].name : "";

        // ---------------- 共用生成 ----------------
        private void SpawnEnemy(GameConfig.EnemyType type)
        {
            var enemy = _enemyPool.Get();
            enemy.Init(type, _player, _game, _enemyPool, _bulletPool);
            enemy.transform.position = RandomEdgePosition();
            _game.NotifyEnemySpawned();
        }

        private Vector2 RandomEdgePosition()
        {
            float m = GameConfig.SpawnMargin;
            switch (Random.Range(0, 4))
            {
                case 0: return new Vector2(Random.Range(-_bounds.x, _bounds.x),  _bounds.y + m);
                case 1: return new Vector2(Random.Range(-_bounds.x, _bounds.x), -_bounds.y - m);
                case 2: return new Vector2( _bounds.x + m, Random.Range(-_bounds.y, _bounds.y));
                default:return new Vector2(-_bounds.x - m, Random.Range(-_bounds.y, _bounds.y));
            }
        }
    }
}
