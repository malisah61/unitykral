using System;
using System.Collections.Generic;

namespace NexusEternal.Core.Economy
{
    /// <summary>
    /// Oyuncunun kaynak cüzdanı. Veriyi kayıt dosyasındaki diziye doğrudan yazar,
    /// böylece kaydetme sırasında kopyalama gerekmez.
    /// </summary>
    public sealed class ResourceBank
    {
        private readonly long[] _amounts;

        /// <summary>Bir kaynak değiştiğinde: tür, yeni toplam, değişim miktarı.</summary>
        public event Action<ResourceType, long, long> Changed;

        public ResourceBank(long[] backingStore)
        {
            if (backingStore == null) throw new ArgumentNullException(nameof(backingStore));
            if (backingStore.Length < ResourceTypes.Count)
                throw new ArgumentException("Kaynak dizisi eksik; önce SaveMigrator çalıştırılmalı.", nameof(backingStore));
            _amounts = backingStore;
        }

        public long Get(ResourceType type) => _amounts[(int)type];

        public void Add(ResourceType type, long amount)
        {
            if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount), "Negatif ekleme yerine TrySpend kullan.");
            if (amount == 0) return;
            int i = (int)type;
            // Taşmaya karşı koruma: idle oyunlarda sayılar çok büyüyebilir.
            _amounts[i] = amount > long.MaxValue - _amounts[i] ? long.MaxValue : _amounts[i] + amount;
            Changed?.Invoke(type, _amounts[i], amount);
        }

        public void AddAll(long[] amounts)
        {
            if (amounts == null) return;
            int n = Math.Min(amounts.Length, ResourceTypes.Count);
            for (int i = 0; i < n; i++)
            {
                if (amounts[i] > 0) Add((ResourceType)i, amounts[i]);
            }
        }

        public bool CanAfford(IReadOnlyList<ResourceAmount> cost)
        {
            if (cost == null) return true;
            // Aynı tür birden fazla kez geçebilir; toplayarak kontrol et.
            var need = new long[ResourceTypes.Count];
            for (int i = 0; i < cost.Count; i++)
            {
                if (cost[i].amount < 0) return false;
                need[(int)cost[i].type] += cost[i].amount;
            }
            for (int i = 0; i < need.Length; i++)
            {
                if (_amounts[i] < need[i]) return false;
            }
            return true;
        }

        public bool TrySpend(IReadOnlyList<ResourceAmount> cost)
        {
            if (!CanAfford(cost)) return false;
            if (cost == null) return true;
            for (int i = 0; i < cost.Count; i++)
            {
                if (cost[i].amount == 0) continue;
                int t = (int)cost[i].type;
                _amounts[t] -= cost[i].amount;
                Changed?.Invoke(cost[i].type, _amounts[t], -cost[i].amount);
            }
            return true;
        }

        public bool TrySpend(ResourceType type, long amount)
        {
            return TrySpend(new[] { new ResourceAmount(type, amount) });
        }
    }
}
