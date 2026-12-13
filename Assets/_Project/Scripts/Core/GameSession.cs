using System;
using System.Collections.Generic;
using NexusEternal.Core.Economy;
using NexusEternal.Core.Idle;
using NexusEternal.Core.Progression;
using NexusEternal.Core.Survival;
using NexusEternal.Core.Upgrades;

namespace NexusEternal.Core
{
    /// <summary>
    /// Bir oyun oturumunun tüm saf mantığı. Unity'ye bağımlı değildir; MonoBehaviour'lar
    /// bunu kullanır ve test projesi doğrudan test eder.
    /// </summary>
    public sealed class GameSession
    {
        public const float FoodNutrition = 30f;
        public const long FoodBiomassCost = 5;

        public SaveData Data { get; }
        public ResourceBank Bank { get; }
        public LevelSystem Levels { get; }
        public UpgradeSystem Upgrades { get; }
        public SurvivalSystem Survival { get; }
        public IdleProduction Idle { get; }
        public CharacterStats Stats { get; private set; }

        public event Action<CharacterStats> StatsChanged;

        public GameSession(SaveData data, IEnumerable<UpgradeDefinition> upgradeDefinitions = null)
        {
            Data = SaveMigrator.Migrate(data, 1337);
            Bank = new ResourceBank(Data.resources);
            Levels = new LevelSystem(Data.player);
            Upgrades = new UpgradeSystem(Data.upgrades, upgradeDefinitions ?? UpgradeCatalog.CreateDefault());
            Survival = new SurvivalSystem(Data.player);
            Idle = new IdleProduction(Data.idleCarry);

            Levels.LeveledUp += _ => RecalculateStats(healToFull: true);
            Upgrades.Upgraded += (_, __) => RecalculateStats(healToFull: false);
            RecalculateStats(healToFull: false);
        }

        public double[] IdleRates => IdleProduction.RatesPerSecond(Upgrades.GetLevel(UpgradeId.HarvestDrone));

        public void RecalculateStats(bool healToFull)
        {
            Stats = CharacterStats.Compute(Levels.Level, Upgrades.GetLevel);
            Survival.SetMaxima(Stats.MaxHealth, Stats.MaxOxygen, Stats.MaxHunger);
            if (healToFull) Survival.Heal(Stats.MaxHealth);
            StatsChanged?.Invoke(Stats);
        }

        /// <summary>Oyun açıkken idle üretimi (tam verim).</summary>
        public long[] TickIdle(double seconds)
        {
            var gains = Idle.Produce(seconds, IdleRates);
            Bank.AddAll(gains);
            return gains;
        }

        public OfflineResult ApplyOfflineProgress(long nowUnix)
        {
            var r = OfflineCalculator.Calculate(Data.lastSaveUnix, Data.maxSeenUnix, nowUnix, Idle, IdleRates);
            if (r.HasGains) Bank.AddAll(r.Gains);
            MarkTime(nowUnix);
            return r;
        }

        /// <summary>Kayıttan hemen önce çağrılır.</summary>
        public void MarkTime(long nowUnix)
        {
            Data.lastSaveUnix = nowUnix;
            if (nowUnix > Data.maxSeenUnix) Data.maxSeenUnix = nowUnix;
        }

        public void RewardKill(long xp, long credits)
        {
            Data.stats.enemiesKilled++;
            if (credits > 0) Bank.Add(ResourceType.Credits, credits);
            Levels.AddXp(xp);
        }

        /// <summary>Elle toplama: temel miktar + ekstraktör bonusu. Toplanan miktarı döner.</summary>
        public long RewardHarvest(ResourceType type, long baseAmount)
        {
            long amount = Math.Max(1, baseAmount + Stats.HarvestBonus);
            Bank.Add(type, amount);
            Data.stats.nodesHarvested++;
            Levels.AddXp(2);
            return amount;
        }

        public bool TryEat()
        {
            if (Survival.Hunger >= Survival.MaxHunger - 1f) return false;
            if (!Bank.TrySpend(ResourceType.Biomass, FoodBiomassCost)) return false;
            Survival.Eat(FoodNutrition);
            return true;
        }

        /// <summary>Oyuncunun aldığı hasar, zırh azaltması uygulanmış hâli.</summary>
        public float MitigateDamage(float raw) => raw * (1f - Stats.DamageReduction);
    }
}
