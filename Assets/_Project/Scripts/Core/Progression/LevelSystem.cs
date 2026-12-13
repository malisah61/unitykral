using System;

namespace NexusEternal.Core.Progression
{
    /// <summary>Seviye/XP eğrisi ve XP ekleme mantığı.</summary>
    public static class LevelCurve
    {
        public const int MaxLevel = 200;

        /// <summary>Verilen seviyeden bir sonrakine geçmek için gereken XP.</summary>
        public static long XpToNext(int level)
        {
            if (level < 1) level = 1;
            // 1→2: 60 XP, sonra yumuşak üstel artış.
            return (long)Math.Round(60.0 * Math.Pow(level, 1.55));
        }
    }

    public sealed class LevelSystem
    {
        private readonly PlayerData _data;

        /// <summary>Yeni seviye değeri ile tetiklenir.</summary>
        public event Action<int> LeveledUp;
        public event Action<long, long> XpChanged; // mevcut xp, gereken xp

        public LevelSystem(PlayerData data)
        {
            _data = data ?? throw new ArgumentNullException(nameof(data));
            if (_data.level < 1) _data.level = 1;
            if (_data.xp < 0) _data.xp = 0;
        }

        public int Level => _data.level;
        public long Xp => _data.xp;
        public long XpToNext => LevelCurve.XpToNext(_data.level);

        /// <summary>XP ekler, kazanılan seviye sayısını döner.</summary>
        public int AddXp(long amount)
        {
            if (amount <= 0) return 0;
            int gained = 0;
            _data.xp += amount;
            while (_data.level < LevelCurve.MaxLevel && _data.xp >= LevelCurve.XpToNext(_data.level))
            {
                _data.xp -= LevelCurve.XpToNext(_data.level);
                _data.level++;
                gained++;
                LeveledUp?.Invoke(_data.level);
            }
            if (_data.level >= LevelCurve.MaxLevel) _data.xp = Math.Min(_data.xp, LevelCurve.XpToNext(_data.level));
            XpChanged?.Invoke(_data.xp, XpToNext);
            return gained;
        }
    }
}
