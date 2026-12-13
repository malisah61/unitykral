using NexusEternal.Core;
using NexusEternal.Core.Economy;
using NexusEternal.Core.Idle;
using NexusEternal.Core.Progression;
using NexusEternal.Core.Survival;
using NexusEternal.Core.Upgrades;
using NUnit.Framework;

namespace NexusEternal.Tests
{
    // Bu testler Unity'ye bağımlı değildir: hem Unity Test Runner'da hem de
    // ci/CoreTests (dotnet test, lisans gerektirmez) içinde çalışır.

    public class ResourceBankTests
    {
        [Test]
        public void AddAndSpend_UpdatesBalance()
        {
            var bank = new ResourceBank(new long[ResourceTypes.Count]);
            bank.Add(ResourceType.Titanium, 30);
            Assert.IsTrue(bank.TrySpend(ResourceType.Titanium, 20));
            Assert.AreEqual(10, bank.Get(ResourceType.Titanium));
        }

        [Test]
        public void TrySpend_FailsWithoutChangingAnything_WhenOneResourceMissing()
        {
            var bank = new ResourceBank(new long[ResourceTypes.Count]);
            bank.Add(ResourceType.Credits, 100);
            var cost = new[] { new ResourceAmount(ResourceType.Credits, 50), new ResourceAmount(ResourceType.Titanium, 1) };
            Assert.IsFalse(bank.TrySpend(cost));
            Assert.AreEqual(100, bank.Get(ResourceType.Credits));
        }

        [Test]
        public void CanAfford_SumsDuplicateEntries()
        {
            var bank = new ResourceBank(new long[ResourceTypes.Count]);
            bank.Add(ResourceType.Biomass, 15);
            var cost = new[] { new ResourceAmount(ResourceType.Biomass, 10), new ResourceAmount(ResourceType.Biomass, 10) };
            Assert.IsFalse(bank.CanAfford(cost));
        }

        [Test]
        public void Add_ClampsAtMaxValue()
        {
            var bank = new ResourceBank(new long[ResourceTypes.Count]);
            bank.Add(ResourceType.Credits, long.MaxValue - 5);
            bank.Add(ResourceType.Credits, 100);
            Assert.AreEqual(long.MaxValue, bank.Get(ResourceType.Credits));
        }
    }

    public class LevelTests
    {
        [Test]
        public void XpCurve_IsIncreasing()
        {
            for (int lv = 1; lv < 100; lv++)
                Assert.Less(LevelCurve.XpToNext(lv), LevelCurve.XpToNext(lv + 1));
        }

        [Test]
        public void AddXp_CanGainMultipleLevels_AndKeepsRemainder()
        {
            var data = new PlayerData();
            var levels = new LevelSystem(data);
            long need = LevelCurve.XpToNext(1) + LevelCurve.XpToNext(2);
            int gained = levels.AddXp(need + 7);
            Assert.AreEqual(2, gained);
            Assert.AreEqual(3, levels.Level);
            Assert.AreEqual(7, levels.Xp);
        }
    }

    public class UpgradeTests
    {
        [Test]
        public void Purchase_SpendsCost_AndRaisesLevelAndCost()
        {
            var bank = new ResourceBank(new long[ResourceTypes.Count]);
            bank.Add(ResourceType.Credits, 1000);
            bank.Add(ResourceType.Titanium, 1000);
            var ups = new UpgradeSystem(new int[UpgradeSystem.Count], UpgradeCatalog.CreateDefault());

            var firstCost = ups.GetCost(UpgradeId.PlasmaBlade);
            Assert.IsTrue(ups.TryPurchase(UpgradeId.PlasmaBlade, bank));
            Assert.AreEqual(1, ups.GetLevel(UpgradeId.PlasmaBlade));
            Assert.AreEqual(1000 - firstCost[0].amount, bank.Get(firstCost[0].type));
            Assert.Greater(ups.GetCost(UpgradeId.PlasmaBlade)[0].amount, firstCost[0].amount);
        }

        [Test]
        public void Purchase_Fails_WhenPoor()
        {
            var bank = new ResourceBank(new long[ResourceTypes.Count]);
            var ups = new UpgradeSystem(new int[UpgradeSystem.Count], UpgradeCatalog.CreateDefault());
            Assert.IsFalse(ups.TryPurchase(UpgradeId.ExoArmor, bank));
            Assert.AreEqual(0, ups.GetLevel(UpgradeId.ExoArmor));
        }

        [Test]
        public void EveryUpgradeId_HasDefaultDefinition()
        {
            var ups = new UpgradeSystem(new int[UpgradeSystem.Count], UpgradeCatalog.CreateDefault());
            foreach (UpgradeId id in System.Enum.GetValues(typeof(UpgradeId)))
                Assert.IsNotNull(ups.GetDefinition(id), id.ToString());
        }

        [Test]
        public void Upgrades_ImproveStats()
        {
            var before = CharacterStats.Compute(1, _ => 0);
            var after = CharacterStats.Compute(1, id => id == UpgradeId.PlasmaBlade || id == UpgradeId.ExoArmor ? 3 : 0);
            Assert.Greater(after.Attack, before.Attack);
            Assert.Greater(after.MaxHealth, before.MaxHealth);
            Assert.Greater(after.DamageReduction, before.DamageReduction);
        }
    }

    public class SurvivalTests
    {
        [Test]
        public void Oxygen_Drains_OutsideZone_AndRefills_Inside()
        {
            var s = new SurvivalSystem(new PlayerData());
            s.Tick(10f, inOxygenZone: false);
            Assert.Less(s.Oxygen, 100f);
            s.Tick(10f, inOxygenZone: true);
            Assert.AreEqual(100f, s.Oxygen, 0.001f);
        }

        [Test]
        public void NoOxygen_CausesDamage_AndDeathEvent()
        {
            var data = new PlayerData { oxygen = 0f };
            var s = new SurvivalSystem(data);
            bool died = false;
            s.Died += () => died = true;
            for (int i = 0; i < 100 && !s.IsDead; i++) s.Tick(1f, inOxygenZone: false);
            Assert.IsTrue(died);
            s.Respawn();
            Assert.AreEqual(s.MaxHealth, s.Health, 0.001f);
        }

        [Test]
        public void Eating_CostsBiomass_AndFillsHunger()
        {
            var save = SaveData.CreateNew(1);
            save.player.hunger = 20f;
            save.resources[(int)ResourceType.Biomass] = 12;
            var session = new GameSession(save);
            Assert.IsTrue(session.TryEat());
            Assert.AreEqual(50f, session.Survival.Hunger, 0.001f);
            Assert.AreEqual(7, session.Bank.Get(ResourceType.Biomass));
        }
    }

    public class IdleAndOfflineTests
    {
        [Test]
        public void NoDrone_ProducesNothing()
        {
            var idle = new IdleProduction(new double[ResourceTypes.Count]);
            var gains = idle.Produce(3600, IdleProduction.RatesPerSecond(0));
            foreach (var g in gains) Assert.AreEqual(0, g);
        }

        [Test]
        public void FractionalProduction_IsCarriedOver()
        {
            var carry = new double[ResourceTypes.Count];
            var idle = new IdleProduction(carry);
            var rates = new double[ResourceTypes.Count];
            rates[(int)ResourceType.Titanium] = 0.4;
            long total = 0;
            for (int i = 0; i < 10; i++) total += idle.Produce(1, rates)[(int)ResourceType.Titanium];
            Assert.AreEqual(4, total);
        }

        [Test]
        public void Offline_IsCappedAndHalfEfficient()
        {
            var idle = new IdleProduction(new double[ResourceTypes.Count]);
            var rates = new double[ResourceTypes.Count];
            rates[(int)ResourceType.Credits] = 1.0;
            long last = 1_000_000;
            long now = last + 24 * 3600; // 24 saat
            var r = OfflineCalculator.Calculate(last, last, now, idle, rates);
            Assert.IsTrue(r.Capped);
            Assert.AreEqual(OfflineCalculator.DefaultMaxSeconds, r.ElapsedSeconds, 0.001);
            Assert.AreEqual((long)(OfflineCalculator.DefaultMaxSeconds * OfflineCalculator.OfflineEfficiency), r.Gains[(int)ResourceType.Credits]);
        }

        [Test]
        public void ClockSetBackwards_IsDetected_AndGivesNothing()
        {
            var idle = new IdleProduction(new double[ResourceTypes.Count]);
            var rates = IdleProduction.RatesPerSecond(5);
            long maxSeen = 5_000_000;
            var r = OfflineCalculator.Calculate(4_000_000, maxSeen, maxSeen - 3600, idle, rates);
            Assert.IsTrue(r.ClockTampered);
            Assert.IsFalse(r.HasGains);
        }

        [Test]
        public void FirstLaunch_GivesNoOfflineReward()
        {
            var session = new GameSession(SaveData.CreateNew(3));
            var r = session.ApplyOfflineProgress(1_700_000_000);
            Assert.IsFalse(r.HasGains);
            Assert.AreEqual(1_700_000_000, session.Data.lastSaveUnix);
        }
    }

    public class SaveMigrationTests
    {
        [Test]
        public void NullSave_CreatesNew()
        {
            var d = SaveMigrator.Migrate(null, 42);
            Assert.AreEqual(SaveData.CurrentVersion, d.version);
            Assert.AreEqual(42, d.worldSeed);
        }

        [Test]
        public void OldOrBrokenSave_IsRepaired()
        {
            var d = new SaveData
            {
                version = 0,
                resources = new long[] { 5, -3 },
                upgrades = null,
                idleCarry = new double[] { double.NaN },
                player = new PlayerData { level = 0, health = float.NaN, posX = float.PositiveInfinity, hasPosition = true },
                stats = null,
            };
            d = SaveMigrator.Migrate(d, 7);
            Assert.AreEqual(SaveData.CurrentVersion, d.version);
            Assert.AreEqual(ResourceTypes.Count, d.resources.Length);
            Assert.AreEqual(5, d.resources[0]);
            Assert.AreEqual(0, d.resources[1]);
            Assert.AreEqual(UpgradeSystem.Count, d.upgrades.Length);
            Assert.AreEqual(0, d.idleCarry[0]);
            Assert.AreEqual(1, d.player.level);
            Assert.AreEqual(100f, d.player.health);
            Assert.IsFalse(d.player.hasPosition);
            Assert.IsNotNull(d.stats);
        }

        [Test]
        public void KillReward_GivesXpAndCredits()
        {
            var session = new GameSession(SaveData.CreateNew(1));
            long before = session.Bank.Get(ResourceType.Credits);
            session.RewardKill(LevelCurve.XpToNext(1), 15);
            Assert.AreEqual(2, session.Levels.Level);
            Assert.AreEqual(before + 15, session.Bank.Get(ResourceType.Credits));
            Assert.AreEqual(1, session.Data.stats.enemiesKilled);
        }
    }
}
