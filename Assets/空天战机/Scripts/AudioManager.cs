using UnityEngine;

namespace KongTian
{
    /// <summary>
    /// 程序化音效（M4）：用代码合成波形，无需外部素材（D12 的占位方案升级为真实可听音效）。
    /// 所有音效由 AudioClip.Create 生成，运行时生成一次缓存。
    /// </summary>
    public static class AudioManager
    {
        private static AudioSource _sfx;
        private static AudioClip _shoot, _hit, _explode, _playerHit, _win, _lose;

        public enum Sfx { Shoot, Hit, Explode, PlayerHit, Win, Lose }

        public static void Init(GameObject host)
        {
            if (host.GetComponent<AudioSource>() == null)
            {
                var src = host.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.volume = 0.6f;
            }
            _sfx = host.GetComponent<AudioSource>();

            _shoot    = Tone("Shoot", 880f, 0.06f, 0.25f, true);
            _hit      = Tone("Hit", 320f, 0.08f, 0.35f, true);
            _explode  = Noise("Explode", 0.28f, 0.5f);
            _playerHit= Tone("PlayerHit", 140f, 0.18f, 0.5f, true);
            _win      = Chord("Win", new[] { 523f, 659f, 784f }, 0.5f, 0.3f);
            _lose     = Chord("Lose", new[] { 300f, 240f, 180f }, 0.6f, 0.3f);
        }

        public static void Play(Sfx sfx)
        {
            if (_sfx == null) return;
            AudioClip clip = sfx switch
            {
                Sfx.Shoot => _shoot,
                Sfx.Hit => _hit,
                Sfx.Explode => _explode,
                Sfx.PlayerHit => _playerHit,
                Sfx.Win => _win,
                Sfx.Lose => _lose,
                _ => null
            };
            if (clip != null) _sfx.PlayOneShot(clip);
        }

        // ---- 波形合成工具 ----

        /// <summary>带频率下滑的短音（激光/命中感）。</summary>
        private static AudioClip Tone(string name, float freq, float duration, float volume, bool slide)
        {
            int rate = 44100;
            int len = Mathf.CeilToInt(rate * duration);
            var data = new float[len];
            float phase = 0f;
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)rate;
                float f = slide ? Mathf.Lerp(freq, freq * 0.5f, t / duration) : freq;
                phase += 2f * Mathf.PI * f / rate;
                float env = 1f - t / duration; // 线性衰减包络
                data[i] = Mathf.Sin(phase) * env * volume;
            }
            var clip = AudioClip.Create(name, len, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        /// <summary>白噪声衰减（爆炸）。</summary>
        private static AudioClip Noise(string name, float duration, float volume)
        {
            int rate = 44100;
            int len = Mathf.CeilToInt(rate * duration);
            var data = new float[len];
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)rate;
                float env = Mathf.Pow(1f - t / duration, 2f);
                data[i] = (Random.value * 2f - 1f) * env * volume;
            }
            var clip = AudioClip.Create(name, len, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        /// <summary>和弦（胜利/失败提示音）。</summary>
        private static AudioClip Chord(string name, float[] freqs, float duration, float volume)
        {
            int rate = 44100;
            int len = Mathf.CeilToInt(rate * duration);
            var data = new float[len];
            var phases = new float[freqs.Length];
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)rate;
                float env = Mathf.Sin(Mathf.PI * t / duration); // 淡入淡出
                float sum = 0f;
                for (int k = 0; k < freqs.Length; k++)
                {
                    phases[k] += 2f * Mathf.PI * freqs[k] / rate;
                    sum += Mathf.Sin(phases[k]);
                }
                data[i] = sum / freqs.Length * env * volume;
            }
            var clip = AudioClip.Create(name, len, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
