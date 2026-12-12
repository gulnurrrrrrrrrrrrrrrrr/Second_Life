using System;
using UnityEngine;

namespace SecondLife.Managers
{
    [Serializable]
    internal sealed class LifeClock
    {
        public const int Maximum = 5;
        public const int RefillSeconds = 600;
        public int count = Maximum;
        public long nextLife;
        public long nextReward;

        public bool Refresh(long now)
        {
            if (count >= Maximum || now < nextLife) return false;
            long gained = 1 + (now - nextLife) / RefillSeconds;
            count = (int)Math.Min(Maximum, count + gained);
            nextLife = count == Maximum ? 0 : nextLife + gained * RefillSeconds;
            return true;
        }

        public void Lose(long now)
        {
            Refresh(now);
            if (count == Maximum) nextLife = now + RefillSeconds;
            if (count > 0) count--;
        }

        public bool Reward(long now)
        {
            Refresh(now);
            if (now < nextReward) return false;
            nextReward = now + 43200;
            if (count < Maximum && ++count == Maximum) nextLife = 0;
            return true;
        }
    }

    internal static class Lives
    {
        private const string Key = "life-clock-v1";
        private static LifeClock clock;
        public static long Now => DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        public static LifeClock Current
        {
            get
            {
                clock ??= JsonUtility.FromJson<LifeClock>(PlayerPrefs.GetString(Key, "")) ?? new LifeClock();
                if (clock.Refresh(Now)) Save();
                return clock;
            }
        }

        public static void Lose() { Current.Lose(Now); Save(); }
        public static void Reward() { if (Current.Reward(Now)) Save(); }
        private static void Save()
        {
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(clock));
            PlayerPrefs.Save();
        }
    }
}
