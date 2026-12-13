using System;
using UnityEngine;

namespace NexusEternal
{
    /// <summary>
    /// Sistemler arası gevşek bağlı olaylar. Domain reload kapalıyken eski abonelerin
    /// kalmaması için oyun her başladığında temizlenir.
    /// </summary>
    public static class GameEvents
    {
        /// <summary>Ekranda kısa bildirim: metin + renk.</summary>
        public static event Action<string, Color> Toast;
        /// <summary>Dünyada uçan sayı/yazı: konum, metin, renk, büyüklük.</summary>
        public static event Action<Vector3, string, Color, float> FloatingText;
        public static event Action PlayerDamaged;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Toast = null;
            FloatingText = null;
            PlayerDamaged = null;
        }

        public static void RaiseToast(string message, Color color) => Toast?.Invoke(message, color);
        public static void RaiseFloatingText(Vector3 pos, string text, Color color, float scale = 1f) => FloatingText?.Invoke(pos, text, color, scale);
        public static void RaisePlayerDamaged() => PlayerDamaged?.Invoke();
    }

    /// <summary>Ortak renk paleti (koyu uzay + neon mavi/mor).</summary>
    public static class Palette
    {
        public static readonly Color NeonCyan = new Color(0.20f, 0.90f, 1.00f);
        public static readonly Color NeonPurple = new Color(0.70f, 0.35f, 1.00f);
        public static readonly Color Danger = new Color(1.00f, 0.30f, 0.35f);
        public static readonly Color Warning = new Color(1.00f, 0.70f, 0.20f);
        public static readonly Color Good = new Color(0.40f, 1.00f, 0.55f);
        public static readonly Color Gold = new Color(1.00f, 0.85f, 0.30f);
        public static readonly Color PanelDark = new Color(0.03f, 0.05f, 0.12f, 0.82f);
        public static readonly Color PanelLight = new Color(0.10f, 0.14f, 0.28f, 0.92f);
        public static readonly Color TextMain = new Color(0.90f, 0.95f, 1.00f);
        public static readonly Color TextDim = new Color(0.60f, 0.68f, 0.85f);
        public static readonly Color Fog = new Color(0.16f, 0.09f, 0.26f);

        public static Color ForResource(NexusEternal.Core.Economy.ResourceType t)
        {
            switch (t)
            {
                case NexusEternal.Core.Economy.ResourceType.Credits: return Gold;
                case NexusEternal.Core.Economy.ResourceType.Titanium: return new Color(0.75f, 0.82f, 0.90f);
                case NexusEternal.Core.Economy.ResourceType.Biomass: return Good;
                case NexusEternal.Core.Economy.ResourceType.NexusCrystal: return NeonPurple;
                default: return Color.white;
            }
        }
    }
}
