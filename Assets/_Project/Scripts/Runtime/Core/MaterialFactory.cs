using System.Collections.Generic;
using UnityEngine;

namespace NexusEternal
{
    /// <summary>
    /// Renkli malzemeler üretir. Shader.Find build'de null dönebildiği için temel malzeme,
    /// Unity'nin hazır primitive'inin varsayılan malzemesinden kopyalanır.
    /// Aynı renk için tek malzeme paylaşılır (draw call ve bellek tasarrufu).
    /// </summary>
    public static class MaterialFactory
    {
        private static Material _base;
        private static readonly Dictionary<int, Material> Cache = new Dictionary<int, Material>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _base = null;
            Cache.Clear();
        }

        public static Material Base
        {
            get
            {
                if (_base != null) return _base;
                var probe = GameObject.CreatePrimitive(PrimitiveType.Cube);
                _base = new Material(probe.GetComponent<MeshRenderer>().sharedMaterial) { name = "NE_Base" };
                Object.Destroy(probe);
                return _base;
            }
        }

        public static Material Get(Color color, float smoothness = 0.3f, float metallic = 0f)
        {
            int key = Hash(color, smoothness, metallic);
            if (Cache.TryGetValue(key, out var m) && m != null) return m;
            m = new Material(Base) { name = "NE_" + ColorUtility.ToHtmlStringRGB(color) };
            m.color = color;
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smoothness);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
            Cache[key] = m;
            return m;
        }

        /// <summary>Doku taşıyan, paylaşılmayan malzeme (arazi parçaları için).</summary>
        public static Material CreateTextured(Texture2D tex)
        {
            var m = new Material(Base) { name = "NE_Terrain", mainTexture = tex, color = Color.white };
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", 0.08f);
            return m;
        }

        /// <summary>Primitive'den çarpıştırıcısız görsel parça üretir.</summary>
        public static GameObject Part(PrimitiveType type, Transform parent, Vector3 localPos, Vector3 localScale, Color color,
            float smoothness = 0.3f, float metallic = 0f, bool keepCollider = false)
        {
            var go = GameObject.CreatePrimitive(type);
            if (!keepCollider) Object.DestroyImmediate(go.GetComponent<Collider>()); // hemen: CharacterController kendi parçasına takılmasın
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = Get(color, smoothness, metallic);
            return go;
        }

        private static int Hash(Color c, float s, float m)
        {
            unchecked
            {
                int h = 17;
                h = h * 31 + Mathf.RoundToInt(c.r * 255);
                h = h * 31 + Mathf.RoundToInt(c.g * 255);
                h = h * 31 + Mathf.RoundToInt(c.b * 255);
                h = h * 31 + Mathf.RoundToInt(c.a * 255);
                h = h * 31 + Mathf.RoundToInt(s * 100);
                h = h * 31 + Mathf.RoundToInt(m * 100);
                return h;
            }
        }
    }
}
