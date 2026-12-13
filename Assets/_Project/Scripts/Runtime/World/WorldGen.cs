using UnityEngine;

namespace NexusEternal.World
{
    public enum Biome
    {
        CrystalDesert = 0,   // Kristal Çölü
        GlowForest = 1,      // Işıldayan Orman
        CrimsonRidges = 2,   // Kızıl Sırtlar
    }

    /// <summary>
    /// Tohum tabanlı, deterministik dünya fonksiyonları. Aynı tohum her cihazda aynı
    /// gezegeni üretir; bu yüzden dünya kaydedilmez, sadece tohum kaydedilir.
    /// </summary>
    public static class WorldGen
    {
        public const float ShipSafeRadius = 22f;
        private const float ShipBlendRadius = 60f;

        private static float _ox, _oz, _bx, _bz;
        public static int Seed { get; private set; }

        public static void Init(int seed)
        {
            Seed = seed;
            var rng = new System.Random(seed);
            _ox = 1000f + (float)rng.NextDouble() * 5000f;
            _oz = 1000f + (float)rng.NextDouble() * 5000f;
            _bx = 1000f + (float)rng.NextDouble() * 5000f;
            _bz = 1000f + (float)rng.NextDouble() * 5000f;
        }

        public static float HeightAt(float x, float z)
        {
            float n = Fbm((x + _ox) * 0.006f, (z + _oz) * 0.006f, 4);          // 0..1 büyük tepeler
            float ridge = 1f - Mathf.Abs(Fbm((x + _oz) * 0.015f, (z + _ox) * 0.015f, 2) * 2f - 1f); // keskin sırtlar
            float biomeW = Mathf.InverseLerp(0.55f, 0.85f, BiomeNoise(x, z));
            float h = (n - 0.45f) * 22f + ridge * ridge * 6f * (0.3f + biomeW);

            // Gemi etrafını düzleştir: kamp alanı.
            float d = Mathf.Sqrt(x * x + z * z);
            float t = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(ShipSafeRadius, ShipBlendRadius, d));
            return Mathf.Lerp(0f, h, t);
        }

        public static float BiomeNoise(float x, float z) => Mathf.PerlinNoise((x + _bx) * 0.0028f, (z + _bz) * 0.0028f);

        public static Biome BiomeAt(float x, float z)
        {
            float b = BiomeNoise(x, z);
            if (b < 0.38f) return Biome.CrystalDesert;
            if (b < 0.62f) return Biome.GlowForest;
            return Biome.CrimsonRidges;
        }

        public static string BiomeName(Biome b)
        {
            switch (b)
            {
                case Biome.CrystalDesert: return "Kristal Çölü";
                case Biome.GlowForest: return "Işıldayan Orman";
                default: return "Kızıl Sırtlar";
            }
        }

        /// <summary>Arazi rengi: biyomlar arasında yumuşak geçiş + küçük ayrıntı gürültüsü.</summary>
        public static Color GroundColor(float x, float z, float height)
        {
            var desert = new Color(0.55f, 0.42f, 0.70f);
            var forest = new Color(0.12f, 0.42f, 0.42f);
            var ridge = new Color(0.52f, 0.20f, 0.18f);
            float b = BiomeNoise(x, z);
            Color c = b < 0.5f
                ? Color.Lerp(desert, forest, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.30f, 0.46f, b)))
                : Color.Lerp(forest, ridge, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.54f, 0.70f, b)));
            float detail = Mathf.PerlinNoise(x * 0.12f + 300f, z * 0.12f + 300f) * 0.18f - 0.09f;
            float heightTint = Mathf.Clamp01(height / 25f) * 0.15f;
            c = new Color(c.r + detail + heightTint, c.g + detail + heightTint * 0.8f, c.b + detail + heightTint);

            // Kamp alanı: metalik iniş zemini.
            float d = Mathf.Sqrt(x * x + z * z);
            if (d < ShipSafeRadius) c = Color.Lerp(new Color(0.22f, 0.25f, 0.32f), c, Mathf.InverseLerp(ShipSafeRadius - 6f, ShipSafeRadius, d));
            return c;
        }

        /// <summary>Gemiden uzaklığa göre tehlike kademesi (1 = güvenli bölge).</summary>
        public static float DangerTier(Vector3 pos)
        {
            float d = new Vector2(pos.x, pos.z).magnitude;
            return 1f + Mathf.Max(0f, d - 40f) / 140f;
        }

        private static float Fbm(float x, float z, int octaves)
        {
            float sum = 0f, amp = 0.5f, freq = 1f, norm = 0f;
            for (int i = 0; i < octaves; i++)
            {
                sum += Mathf.PerlinNoise(x * freq, z * freq) * amp;
                norm += amp;
                amp *= 0.5f;
                freq *= 2.03f;
            }
            return sum / norm;
        }
    }
}
