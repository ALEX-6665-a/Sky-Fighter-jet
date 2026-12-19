using UnityEngine;

namespace KongTian
{
    /// <summary>关卡进度：顺序解锁，存 PlayerPrefs（D9 + 用户确认的顺序解锁）。</summary>
    public static class ProgressManager
    {
        private const string Key = "KongTian_UnlockedLevel";

        /// <summary>已解锁到的最大关卡索引（0 表示只解锁第 1 关）。</summary>
        public static int UnlockedIndex
        {
            get => Mathf.Clamp(PlayerPrefs.GetInt(Key, 0), 0, LevelCount - 1);
            private set => PlayerPrefs.SetInt(Key, Mathf.Clamp(value, 0, LevelCount - 1));
        }

        public static int LevelCount => 3;

        public static bool IsUnlocked(int index) => index <= UnlockedIndex;

        /// <summary>通关某关后解锁下一关。</summary>
        public static void CompleteLevel(int index)
        {
            if (index + 1 > UnlockedIndex)
            {
                UnlockedIndex = index + 1;
                PlayerPrefs.Save();
            }
        }

        public static void ResetProgress()
        {
            UnlockedIndex = 0;
            PlayerPrefs.Save();
        }
    }
}
