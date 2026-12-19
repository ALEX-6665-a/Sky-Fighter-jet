using UnityEngine;

namespace KongTian
{
    /// <summary>
    /// 游戏手感（M4）：屏幕震动、命中停顿(hitstop)、受击红闪、击杀闪光。
    /// 集中管理，供战斗事件触发。
    /// </summary>
    public static class GameFeel
    {
        private static Camera _cam;
        private static Vector3 _camBasePos;
        private static float _shakeTime, _shakeMag;
        private static float _hitstopTime;
        private static float _flashAmount;
        private static Color _flashColor;
        private static bool _pausedByHitstop;

        public static void Init(Camera cam)
        {
            _cam = cam;
            if (cam != null) _camBasePos = cam.transform.position;
            _shakeTime = _shakeMag = _hitstopTime = _flashAmount = 0f;
            _pausedByHitstop = false;
            Time.timeScale = 1f;
        }

        /// <summary>屏幕震动。mag 为偏移幅度，duration 为时长。</summary>
        public static void Shake(float mag, float duration)
        {
            if (mag > _shakeMag || _shakeTime <= 0f)
            {
                _shakeMag = mag;
                _shakeTime = duration;
            }
        }

        /// <summary>命中停顿：短暂放慢时间，强化打击感。</summary>
        public static void Hitstop(float duration)
        {
            _hitstopTime = Mathf.Max(_hitstopTime, duration);
        }

        /// <summary>全屏闪光（受击红 / 击杀白）。</summary>
        public static void Flash(Color color, float amount)
        {
            _flashColor = color;
            _flashAmount = Mathf.Max(_flashAmount, amount);
        }

        /// <summary>每帧更新（由 GameFeelUpdater 调用，使用 unscaledDeltaTime）。</summary>
        public static void Tick()
        {
            float dt = Time.unscaledDeltaTime;

            // hitstop：暂停/恢复 timeScale
            if (_hitstopTime > 0f)
            {
                _hitstopTime -= dt;
                if (!_pausedByHitstop) { Time.timeScale = 0.02f; _pausedByHitstop = true; }
                if (_hitstopTime <= 0f) { Time.timeScale = 1f; _pausedByHitstop = false; }
            }

            // 屏幕震动
            if (_shakeTime > 0f)
            {
                _shakeTime -= dt;
                if (_cam != null)
                {
                    Vector2 off = Random.insideUnitCircle * _shakeMag;
                    _cam.transform.position = _camBasePos + new Vector3(off.x, off.y, 0f);
                    if (_shakeTime <= 0f) { _cam.transform.position = _camBasePos; _shakeMag = 0f; }
                }
            }

            // 闪光衰减
            if (_flashAmount > 0f)
                _flashAmount = Mathf.Max(0f, _flashAmount - dt * 3f);
        }

        /// <summary>由 UI 层绘制全屏闪光。</summary>
        public static void DrawFlash()
        {
            if (_flashAmount <= 0f) return;
            Color c = _flashColor;
            c.a = _flashAmount * 0.5f;
            GUI.color = c;
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        public static void Clear()
        {
            _shakeTime = _shakeMag = _hitstopTime = _flashAmount = 0f;
            if (_pausedByHitstop) { Time.timeScale = 1f; _pausedByHitstop = false; }
            if (_cam != null) _cam.transform.position = _camBasePos;
        }
    }

    /// <summary>驱动 GameFeel.Tick 的组件（挂在一个常驻对象上）。</summary>
    public class GameFeelUpdater : MonoBehaviour
    {
        private void Update() { GameFeel.Tick(); }
    }
}
