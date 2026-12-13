using System;

namespace NexusEternal.Core.Economy
{
    /// <summary>Oyundaki tüm kaynak türleri. Sıra kayıt dosyasındaki dizi indeksidir: yeni tür SADECE sona eklenir.</summary>
    public enum ResourceType
    {
        Credits = 0,
        Titanium = 1,
        Biomass = 2,
        NexusCrystal = 3,
    }

    public static class ResourceTypes
    {
        public static readonly int Count = Enum.GetValues(typeof(ResourceType)).Length;

        public static string DisplayName(ResourceType type)
        {
            switch (type)
            {
                case ResourceType.Credits: return "Kredi";
                case ResourceType.Titanium: return "Titanyum";
                case ResourceType.Biomass: return "Biyokütle";
                case ResourceType.NexusCrystal: return "Nexus Kristali";
                default: return type.ToString();
            }
        }
    }

    /// <summary>Bir bedelin tek kalemi: tür + miktar.</summary>
    [Serializable]
    public struct ResourceAmount
    {
        public ResourceType type;
        public long amount;

        public ResourceAmount(ResourceType type, long amount)
        {
            this.type = type;
            this.amount = amount;
        }

        public override string ToString() => $"{amount} {ResourceTypes.DisplayName(type)}";
    }
}
