using System.Collections;
using System.Collections.Generic;
using NexusEternal.Core.Economy;
using UnityEngine;

namespace NexusEternal.World
{
    public enum NodeKind
    {
        TitaniumRock = 0,
        AlienPlant = 1,
        NexusCrystal = 2,
    }

    /// <summary>Toplanabilir kaynak noktası (kaya, bitki, kristal). Aktif olanlar statik listede tutulur.</summary>
    public sealed class ResourceNode : MonoBehaviour
    {
        public static readonly List<ResourceNode> Active = new List<ResourceNode>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Active.Clear();

        public NodeKind Kind { get; private set; }
        public ResourceType Resource { get; private set; }
        public long Key { get; private set; }
        public float Radius { get; private set; } = 1f;

        private int _hitsLeft;
        private long _yieldPerHit;
        private Vector3 _baseScale;
        private Coroutine _punch;
        private System.Action<ResourceNode> _onDepleted;

        public void Setup(NodeKind kind, long key, float tier, System.Action<ResourceNode> onDepleted)
        {
            Kind = kind;
            Key = key;
            _onDepleted = onDepleted;
            _baseScale = transform.localScale;
            switch (kind)
            {
                case NodeKind.TitaniumRock:
                    Resource = ResourceType.Titanium; _hitsLeft = 4; _yieldPerHit = 2; Radius = 1.2f; break;
                case NodeKind.AlienPlant:
                    Resource = ResourceType.Biomass; _hitsLeft = 3; _yieldPerHit = 2; Radius = 0.9f; break;
                default:
                    Resource = ResourceType.NexusCrystal; _hitsLeft = 3; _yieldPerHit = 1; Radius = 1f; break;
            }
            // Uzak (tehlikeli) bölgelerde kaynaklar daha cömert.
            _yieldPerHit = Mathf.Max(1, Mathf.RoundToInt(_yieldPerHit * Mathf.Sqrt(tier)));
        }

        private void OnEnable() => Active.Add(this);
        private void OnDisable() => Active.Remove(this);

        public bool IsDepleted => _hitsLeft <= 0;

        /// <summary>Bir vuruş: verilecek temel miktarı döner (bonuslar GameSession'da eklenir).</summary>
        public long Hit()
        {
            if (_hitsLeft <= 0) return 0;
            _hitsLeft--;
            if (_punch != null) StopCoroutine(_punch);
            if (_hitsLeft <= 0)
            {
                _onDepleted?.Invoke(this);
                gameObject.SetActive(false);
            }
            else
            {
                _punch = StartCoroutine(Punch());
            }
            return _yieldPerHit;
        }

        private IEnumerator Punch()
        {
            const float duration = 0.18f;
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                float k = 1f - 0.18f * Mathf.Sin(t / duration * Mathf.PI);
                transform.localScale = _baseScale * k;
                yield return null;
            }
            transform.localScale = _baseScale;
            _punch = null;
        }
    }

    /// <summary>Oksijen dolduran bölgeler (gemi + oksijen gayzerleri).</summary>
    public static class OxygenZones
    {
        private struct Zone { public int Id; public Vector3 Pos; public float Radius; }
        private static readonly List<Zone> Zones = new List<Zone>();
        private static int _nextId;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { Zones.Clear(); _nextId = 0; }

        public static int Add(Vector3 pos, float radius)
        {
            int id = ++_nextId;
            Zones.Add(new Zone { Id = id, Pos = pos, Radius = radius });
            return id;
        }

        public static void Remove(int id)
        {
            for (int i = Zones.Count - 1; i >= 0; i--) if (Zones[i].Id == id) Zones.RemoveAt(i);
        }

        public static bool Contains(Vector3 p)
        {
            for (int i = 0; i < Zones.Count; i++)
            {
                var z = Zones[i];
                float dx = p.x - z.Pos.x, dz = p.z - z.Pos.z;
                if (dx * dx + dz * dz <= z.Radius * z.Radius) return true;
            }
            return false;
        }
    }
}
