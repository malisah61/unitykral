using System;
using NexusEternal.Core.Economy;
using NexusEternal.Core.Upgrades;

namespace NexusEternal.Core
{
    /// <summary>
    /// Eski veya bozuk kayıtları güncel sürüme getirir. Her sürüm geçişi ayrı bir adımdır;
    /// en sonda alanlar doğrulanır (eksik dizi, NaN, negatif değer).
    /// </summary>
    public static class SaveMigrator
    {
        public static SaveData Migrate(SaveData data, int fallbackSeed)
        {
            if (data == null) return SaveData.CreateNew(fallbackSeed);

            if (data.version > SaveData.CurrentVersion)
            {
                // Daha yeni bir sürümün kaydı: veriyi kaybetmemek için olduğu gibi kullan, sadece doğrula.
                Sanitize(data, fallbackSeed);
                return data;
            }

            // v0 → v1: sürüm alanı yoktu (0 okunur). Yapı aynı, sadece doğrulama yeterli.
            if (data.version < 1) data.version = 1;

            // Gelecek geçişler buraya: if (data.version == 1) { ...; data.version = 2; }

            Sanitize(data, fallbackSeed);
            data.version = SaveData.CurrentVersion;
            return data;
        }

        private static void Sanitize(SaveData d, int fallbackSeed)
        {
            if (d.worldSeed == 0) d.worldSeed = fallbackSeed == 0 ? 1337 : fallbackSeed;
            d.player ??= new PlayerData();
            d.stats ??= new StatsData();
            d.resources = Resize(d.resources, ResourceTypes.Count);
            d.upgrades = Resize(d.upgrades, UpgradeSystem.Count);
            d.idleCarry = Resize(d.idleCarry, ResourceTypes.Count);

            for (int i = 0; i < d.resources.Length; i++) if (d.resources[i] < 0) d.resources[i] = 0;
            for (int i = 0; i < d.upgrades.Length; i++) if (d.upgrades[i] < 0) d.upgrades[i] = 0;
            for (int i = 0; i < d.idleCarry.Length; i++)
                if (double.IsNaN(d.idleCarry[i]) || d.idleCarry[i] < 0 || d.idleCarry[i] >= 1) d.idleCarry[i] = 0;

            var p = d.player;
            if (p.level < 1) p.level = 1;
            if (p.xp < 0) p.xp = 0;
            p.health = Fix(p.health, 100f);
            p.hunger = Fix(p.hunger, 100f);
            p.oxygen = Fix(p.oxygen, 100f);
            if (!IsFinite(p.posX) || !IsFinite(p.posY) || !IsFinite(p.posZ)) p.hasPosition = false;
            // Ölü kaydedilmişse yeniden doğsun.
            if (p.health <= 0f) { p.health = 100f; p.hasPosition = false; }

            if (d.maxSeenUnix < d.lastSaveUnix) d.maxSeenUnix = d.lastSaveUnix;
            if (double.IsNaN(d.stats.playSeconds) || d.stats.playSeconds < 0) d.stats.playSeconds = 0;
        }

        private static float Fix(float v, float fallback) => IsFinite(v) && v >= 0 ? v : fallback;
        private static bool IsFinite(float v) => !float.IsNaN(v) && !float.IsInfinity(v);

        private static T[] Resize<T>(T[] arr, int size)
        {
            if (arr == null) return new T[size];
            if (arr.Length == size) return arr;
            var n = new T[size];
            Array.Copy(arr, n, Math.Min(arr.Length, size));
            return n;
        }
    }
}
