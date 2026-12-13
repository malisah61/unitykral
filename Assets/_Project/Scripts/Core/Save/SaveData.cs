using System;
using NexusEternal.Core.Economy;
using NexusEternal.Core.Upgrades;

namespace NexusEternal.Core
{
    /// <summary>Oyuncu karakterinin kalıcı verisi. Unity JsonUtility uyumlu: sadece public alanlar.</summary>
    [Serializable]
    public sealed class PlayerData
    {
        public int level = 1;
        public long xp;
        public float health = 100f;
        public float hunger = 100f;
        public float oxygen = 100f;
        public float posX;
        public float posY;
        public float posZ;
        public bool hasPosition;
    }

    [Serializable]
    public sealed class StatsData
    {
        public long enemiesKilled;
        public long nodesHarvested;
        public long deaths;
        public double playSeconds;
    }

    /// <summary>Kayıt dosyasının tamamı. Alan eklerken CurrentVersion artırılır ve SaveMigrator güncellenir.</summary>
    [Serializable]
    public sealed class SaveData
    {
        public const int CurrentVersion = 1;

        public int version = CurrentVersion;
        public long lastSaveUnix;
        public long maxSeenUnix;
        public int worldSeed;
        public PlayerData player = new PlayerData();
        public long[] resources = new long[ResourceTypes.Count];
        public int[] upgrades = new int[UpgradeSystem.Count];
        public double[] idleCarry = new double[ResourceTypes.Count];
        public StatsData stats = new StatsData();

        public static SaveData CreateNew(int seed)
        {
            var d = new SaveData { worldSeed = seed };
            // Başlangıç paketi: ilk yükseltmeye yakın, hemen hedef versin.
            d.resources[(int)ResourceType.Credits] = 10;
            return d;
        }
    }
}
