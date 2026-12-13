using System;

namespace NexusEternal.Core.Survival
{
    /// <summary>
    /// Can, açlık ve oksijen. Yabancı gezegende oksijen sadece gemi ve oksijen
    /// kaynaklarının yakınında dolar; açlık biyokütle yiyerek giderilir.
    /// </summary>
    public sealed class SurvivalSystem
    {
        public const float HungerDrainPerSecond = 100f / 600f;   // dolu tok → 10 dakikada aç
        public const float OxygenDrainPerSecond = 100f / 150f;   // 100 oksijen → 2.5 dakika
        public const float OxygenRefillPerSecond = 35f;
        public const float StarveDamagePerSecond = 2f;
        public const float SuffocateDamagePerSecond = 6f;
        public const float RegenPerSecond = 1.5f;                // tok ve oksijen varken can yenilenir
        public const float RegenHungerThreshold = 0.5f;

        private readonly PlayerData _data;

        public float MaxHealth { get; private set; } = 100f;
        public float MaxOxygen { get; private set; } = 100f;
        public float MaxHunger { get; private set; } = 100f;

        public float Health => _data.health;
        public float Oxygen => _data.oxygen;
        public float Hunger => _data.hunger;
        public bool IsDead => _data.health <= 0f;

        public event Action Died;

        public SurvivalSystem(PlayerData data)
        {
            _data = data ?? throw new ArgumentNullException(nameof(data));
        }

        public void SetMaxima(float maxHealth, float maxOxygen, float maxHunger)
        {
            MaxHealth = Math.Max(1f, maxHealth);
            MaxOxygen = Math.Max(1f, maxOxygen);
            MaxHunger = Math.Max(1f, maxHunger);
            _data.health = Clamp(_data.health, 0f, MaxHealth);
            _data.oxygen = Clamp(_data.oxygen, 0f, MaxOxygen);
            _data.hunger = Clamp(_data.hunger, 0f, MaxHunger);
        }

        /// <summary>Hayatta kalma değerlerini ilerletir. Bu karede alınan çevresel hasarı döner.</summary>
        public float Tick(float dt, bool inOxygenZone)
        {
            if (dt <= 0f || IsDead) return 0f;

            _data.hunger = Clamp(_data.hunger - HungerDrainPerSecond * dt, 0f, MaxHunger);
            _data.oxygen = inOxygenZone
                ? Clamp(_data.oxygen + OxygenRefillPerSecond * dt, 0f, MaxOxygen)
                : Clamp(_data.oxygen - OxygenDrainPerSecond * dt, 0f, MaxOxygen);

            float damage = 0f;
            if (_data.hunger <= 0f) damage += StarveDamagePerSecond * dt;
            if (_data.oxygen <= 0f) damage += SuffocateDamagePerSecond * dt;

            if (damage > 0f)
            {
                ApplyDamage(damage);
            }
            else if (_data.hunger >= MaxHunger * RegenHungerThreshold && _data.oxygen > 0f)
            {
                Heal(RegenPerSecond * dt);
            }
            return damage;
        }

        /// <summary>Hasar uygular (zırh azaltması çağıran tarafından hesaplanmış olmalı). Ölünce true.</summary>
        public bool ApplyDamage(float amount)
        {
            if (amount <= 0f || IsDead) return false;
            _data.health = Math.Max(0f, _data.health - amount);
            if (_data.health <= 0f)
            {
                Died?.Invoke();
                return true;
            }
            return false;
        }

        public void Heal(float amount)
        {
            if (amount <= 0f || IsDead) return;
            _data.health = Math.Min(MaxHealth, _data.health + amount);
        }

        public void Eat(float nutrition)
        {
            if (nutrition <= 0f) return;
            _data.hunger = Math.Min(MaxHunger, _data.hunger + nutrition);
        }

        /// <summary>Ölümden sonra gemide yeniden doğuş.</summary>
        public void Respawn()
        {
            _data.health = MaxHealth;
            _data.oxygen = MaxOxygen;
            _data.hunger = Math.Max(_data.hunger, MaxHunger * 0.5f);
        }

        private static float Clamp(float v, float min, float max)
        {
            if (float.IsNaN(v)) return max;
            return v < min ? min : (v > max ? max : v);
        }
    }
}
