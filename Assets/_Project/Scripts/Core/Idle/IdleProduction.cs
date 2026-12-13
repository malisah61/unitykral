using System;
using NexusEternal.Core.Economy;

namespace NexusEternal.Core.Idle
{
    /// <summary>
    /// Toplayıcı drone'ların saniyelik üretimi. Kesirli birikim kayıtta tutulur,
    /// böylece düşük üretim hızları kaybolmaz.
    /// </summary>
    public sealed class IdleProduction
    {
        private readonly double[] _carry;

        public IdleProduction(double[] carryStore)
        {
            _carry = carryStore ?? throw new ArgumentNullException(nameof(carryStore));
            if (_carry.Length < ResourceTypes.Count) throw new ArgumentException("Birikim dizisi eksik.", nameof(carryStore));
        }

        /// <summary>Drone seviyesine göre kaynak/saniye.</summary>
        public static double[] RatesPerSecond(int droneLevel)
        {
            var r = new double[ResourceTypes.Count];
            if (droneLevel <= 0) return r;
            // Seviye başına doğrusal + küçük üstel bonus: yükseltmeler hep anlamlı kalır.
            double scale = droneLevel * Math.Pow(1.08, droneLevel - 1);
            r[(int)ResourceType.Titanium] = 0.20 * scale;
            r[(int)ResourceType.Biomass] = 0.15 * scale;
            r[(int)ResourceType.Credits] = 0.25 * scale;
            r[(int)ResourceType.NexusCrystal] = 0.01 * scale;
            return r;
        }

        /// <summary>Geçen süre için tam sayıya yuvarlanmış kazancı döner, kesirleri biriktirir.</summary>
        public long[] Produce(double seconds, double[] ratesPerSecond, double efficiency = 1.0)
        {
            var gained = new long[ResourceTypes.Count];
            if (seconds <= 0 || ratesPerSecond == null || efficiency <= 0) return gained;
            int n = Math.Min(ratesPerSecond.Length, ResourceTypes.Count);
            for (int i = 0; i < n; i++)
            {
                double total = _carry[i] + ratesPerSecond[i] * seconds * efficiency;
                if (double.IsNaN(total) || double.IsInfinity(total) || total < 0) { _carry[i] = 0; continue; }
                double whole = Math.Floor(total);
                if (whole >= long.MaxValue) { gained[i] = long.MaxValue; _carry[i] = 0; continue; }
                gained[i] = (long)whole;
                _carry[i] = total - whole;
            }
            return gained;
        }
    }

    public struct OfflineResult
    {
        public double ElapsedSeconds;   // ödüllendirilen süre (sınırlanmış)
        public double RawSeconds;       // gerçek fark
        public bool ClockTampered;
        public bool Capped;
        public long[] Gains;

        public bool HasGains
        {
            get
            {
                if (Gains == null) return false;
                for (int i = 0; i < Gains.Length; i++) if (Gains[i] > 0) return true;
                return false;
            }
        }
    }

    /// <summary>Çevrimdışı kazanç hesabı + saat geri/ileri alma koruması.</summary>
    public static class OfflineCalculator
    {
        public const double DefaultMaxSeconds = 8 * 3600;      // en fazla 8 saat
        public const double OfflineEfficiency = 0.5;           // aktif oyun avantajlı kalsın
        public const double MinSecondsForReward = 60;          // 1 dakikadan kısa çıkışlar sayılmaz
        public const double ClockToleranceSeconds = 120;

        /// <param name="lastSaveUnix">Son kayıt zamanı.</param>
        /// <param name="maxSeenUnix">Şimdiye kadar görülen en büyük zaman (geri alma tespiti için).</param>
        /// <param name="nowUnix">Cihazın şimdiki zamanı.</param>
        public static OfflineResult Calculate(long lastSaveUnix, long maxSeenUnix, long nowUnix,
            IdleProduction production, double[] ratesPerSecond, double maxSeconds = DefaultMaxSeconds)
        {
            var result = new OfflineResult { Gains = new long[ResourceTypes.Count] };
            if (lastSaveUnix <= 0) return result; // ilk açılış

            // Saat, daha önce gördüğümüz zamandan belirgin şekilde gerideyse: oyuncu saati geri almış.
            long reference = Math.Max(lastSaveUnix, maxSeenUnix);
            if (nowUnix + ClockToleranceSeconds < reference)
            {
                result.ClockTampered = true;
                return result;
            }

            double raw = nowUnix - lastSaveUnix;
            result.RawSeconds = raw;
            if (raw < MinSecondsForReward) return result;

            double capped = Math.Min(raw, Math.Max(0, maxSeconds));
            result.Capped = raw > capped;
            result.ElapsedSeconds = capped;
            if (production != null) result.Gains = production.Produce(capped, ratesPerSecond, OfflineEfficiency);
            return result;
        }
    }
}
