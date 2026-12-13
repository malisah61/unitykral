using System;
using System.Collections.Generic;
using NexusEternal.Core.Economy;

namespace NexusEternal.Core.Upgrades
{
    /// <summary>Yükseltme kimlikleri. Değer kayıt dizisindeki indekstir: yenisi SADECE sona eklenir.</summary>
    public enum UpgradeId
    {
        PlasmaBlade = 0,   // saldırı gücü
        ExoArmor = 1,      // maksimum can + savunma
        OxygenTank = 2,    // maksimum oksijen
        HarvestDrone = 3,  // idle kaynak üretimi
        Extractor = 4,     // toplama verimi
    }

    [Serializable]
    public sealed class UpgradeDefinition
    {
        public UpgradeId id;
        public string displayName;
        public string description;
        public int maxLevel;
        /// <summary>1. seviyenin bedeli.</summary>
        public ResourceAmount[] baseCost;
        /// <summary>Her seviyede bedelin çarpanı.</summary>
        public double costGrowth;

        public ResourceAmount[] CostForLevel(int currentLevel)
        {
            var result = new ResourceAmount[baseCost.Length];
            double mult = Math.Pow(costGrowth, Math.Max(0, currentLevel));
            for (int i = 0; i < baseCost.Length; i++)
            {
                double v = Math.Ceiling(baseCost[i].amount * mult);
                result[i] = new ResourceAmount(baseCost[i].type, v >= long.MaxValue ? long.MaxValue : (long)v);
            }
            return result;
        }
    }

    /// <summary>Varsayılan denge değerleri. Unity tarafında ScriptableObject ile ezilebilir.</summary>
    public static class UpgradeCatalog
    {
        public static UpgradeDefinition[] CreateDefault()
        {
            return new[]
            {
                new UpgradeDefinition
                {
                    id = UpgradeId.PlasmaBlade, displayName = "Plazma Kılıcı",
                    description = "Saldırı gücü +%20 (seviye başına)", maxLevel = 50, costGrowth = 1.45,
                    baseCost = new[] { new ResourceAmount(ResourceType.Credits, 20), new ResourceAmount(ResourceType.Titanium, 10) },
                },
                new UpgradeDefinition
                {
                    id = UpgradeId.ExoArmor, displayName = "Ekzo Zırh",
                    description = "Maksimum can +25, hasar azaltma +%3", maxLevel = 50, costGrowth = 1.45,
                    baseCost = new[] { new ResourceAmount(ResourceType.Credits, 25), new ResourceAmount(ResourceType.Titanium, 15) },
                },
                new UpgradeDefinition
                {
                    id = UpgradeId.OxygenTank, displayName = "Oksijen Tankı",
                    description = "Maksimum oksijen +30", maxLevel = 30, costGrowth = 1.5,
                    baseCost = new[] { new ResourceAmount(ResourceType.Titanium, 20), new ResourceAmount(ResourceType.Biomass, 10) },
                },
                new UpgradeDefinition
                {
                    id = UpgradeId.HarvestDrone, displayName = "Toplayıcı Drone",
                    description = "Sen yokken bile kaynak toplar (idle üretim)", maxLevel = 40, costGrowth = 1.6,
                    baseCost = new[] { new ResourceAmount(ResourceType.Credits, 60), new ResourceAmount(ResourceType.Titanium, 30), new ResourceAmount(ResourceType.NexusCrystal, 2) },
                },
                new UpgradeDefinition
                {
                    id = UpgradeId.Extractor, displayName = "Kuantum Ekstraktör",
                    description = "Elle toplamada +1 kaynak (seviye başına)", maxLevel = 25, costGrowth = 1.55,
                    baseCost = new[] { new ResourceAmount(ResourceType.Credits, 40), new ResourceAmount(ResourceType.Biomass, 20) },
                },
            };
        }
    }

    public sealed class UpgradeSystem
    {
        private readonly int[] _levels;
        private readonly Dictionary<UpgradeId, UpgradeDefinition> _defs = new Dictionary<UpgradeId, UpgradeDefinition>();
        private readonly List<UpgradeDefinition> _ordered = new List<UpgradeDefinition>();

        public event Action<UpgradeId, int> Upgraded;

        public static int Count => Enum.GetValues(typeof(UpgradeId)).Length;

        public UpgradeSystem(int[] levels, IEnumerable<UpgradeDefinition> definitions)
        {
            _levels = levels ?? throw new ArgumentNullException(nameof(levels));
            if (_levels.Length < Count) throw new ArgumentException("Yükseltme dizisi eksik; önce SaveMigrator çalıştırılmalı.", nameof(levels));
            foreach (var d in definitions)
            {
                if (d == null || _defs.ContainsKey(d.id)) continue;
                _defs[d.id] = d;
                _ordered.Add(d);
            }
        }

        public IReadOnlyList<UpgradeDefinition> Definitions => _ordered;
        public int GetLevel(UpgradeId id) => _levels[(int)id];
        public UpgradeDefinition GetDefinition(UpgradeId id) => _defs.TryGetValue(id, out var d) ? d : null;

        public bool IsMaxed(UpgradeId id)
        {
            var d = GetDefinition(id);
            return d == null || _levels[(int)id] >= d.maxLevel;
        }

        public ResourceAmount[] GetCost(UpgradeId id)
        {
            var d = GetDefinition(id);
            return d == null ? Array.Empty<ResourceAmount>() : d.CostForLevel(_levels[(int)id]);
        }

        public bool CanPurchase(UpgradeId id, ResourceBank bank) => !IsMaxed(id) && bank.CanAfford(GetCost(id));

        public bool TryPurchase(UpgradeId id, ResourceBank bank)
        {
            if (IsMaxed(id)) return false;
            if (!bank.TrySpend(GetCost(id))) return false;
            _levels[(int)id]++;
            Upgraded?.Invoke(id, _levels[(int)id]);
            return true;
        }
    }
}
