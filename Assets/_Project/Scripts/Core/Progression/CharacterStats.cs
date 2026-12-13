using System;
using NexusEternal.Core.Upgrades;

namespace NexusEternal.Core.Progression
{
    /// <summary>Seviye + yükseltmelerden türetilen anlık karakter istatistikleri. Saf hesap, durum tutmaz.</summary>
    public readonly struct CharacterStats
    {
        public readonly float MaxHealth;
        public readonly float Attack;
        public readonly float DamageReduction; // 0..0.75
        public readonly float CritChance;      // 0..1
        public readonly float CritMultiplier;
        public readonly float AttackInterval;  // saniye
        public readonly float MoveSpeed;
        public readonly float MaxOxygen;
        public readonly float MaxHunger;
        public readonly int HarvestBonus;

        public CharacterStats(float maxHealth, float attack, float damageReduction, float critChance, float critMultiplier,
            float attackInterval, float moveSpeed, float maxOxygen, float maxHunger, int harvestBonus)
        {
            MaxHealth = maxHealth; Attack = attack; DamageReduction = damageReduction; CritChance = critChance;
            CritMultiplier = critMultiplier; AttackInterval = attackInterval; MoveSpeed = moveSpeed;
            MaxOxygen = maxOxygen; MaxHunger = maxHunger; HarvestBonus = harvestBonus;
        }

        public static CharacterStats Compute(int level, Func<UpgradeId, int> upgradeLevel)
        {
            int lv = Math.Max(1, level);
            int blade = upgradeLevel(UpgradeId.PlasmaBlade);
            int armor = upgradeLevel(UpgradeId.ExoArmor);
            int tank = upgradeLevel(UpgradeId.OxygenTank);
            int extractor = upgradeLevel(UpgradeId.Extractor);

            float baseAttack = 10f + 2.5f * (lv - 1);
            return new CharacterStats(
                maxHealth: 100f + 12f * (lv - 1) + 25f * armor,
                attack: baseAttack * (1f + 0.20f * blade),
                damageReduction: Math.Min(0.75f, 0.03f * armor),
                critChance: Math.Min(0.5f, 0.05f + 0.005f * (lv - 1)),
                critMultiplier: 1.75f,
                attackInterval: Math.Max(0.35f, 0.75f - 0.005f * (lv - 1)),
                moveSpeed: 5.5f,
                maxOxygen: 100f + 30f * tank,
                maxHunger: 100f,
                harvestBonus: extractor);
        }
    }
}
