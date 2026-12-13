using UnityEngine;

namespace NexusEternal.World
{
    /// <summary>Gece-gündüz döngüsü. Gece daha tehlikeli düşmanlar çıkar.</summary>
    public sealed class DayNightCycle : MonoBehaviour
    {
        public const float DayLengthSeconds = 420f;

        private Light _sun;
        // 0 = gün doğumu, 0.25 = öğlen, 0.5 = gün batımı, 0.75 = gece yarısı.
        private float _time01 = 0.08f;

        public bool IsNight => _time01 > 0.55f && _time01 < 0.97f;
        public float Time01 => _time01;

        public void Init(Light sun) => _sun = sun;

        private void Update()
        {
            if (_sun == null) return;
            _time01 = Mathf.Repeat(_time01 + Time.deltaTime / DayLengthSeconds, 1f);
            _sun.transform.rotation = Quaternion.Euler(_time01 * 360f, 35f, 0f);
            float dayK = Mathf.Clamp01(Vector3.Dot(-_sun.transform.forward, Vector3.up) * 2.5f + 0.15f);
            _sun.intensity = Mathf.Lerp(0.05f, 1.15f, dayK);
            _sun.color = Color.Lerp(new Color(0.55f, 0.45f, 1f), new Color(1f, 0.9f, 0.8f), dayK);
            RenderSettings.ambientLight = Color.Lerp(new Color(0.10f, 0.08f, 0.22f), new Color(0.42f, 0.38f, 0.55f), dayK);
            var fog = Color.Lerp(new Color(0.05f, 0.03f, 0.12f), Palette.Fog * 1.6f, dayK);
            fog.a = 1f;
            RenderSettings.fogColor = fog;
            var cam = Camera.main;
            if (cam != null) cam.backgroundColor = fog;
        }
    }
}
