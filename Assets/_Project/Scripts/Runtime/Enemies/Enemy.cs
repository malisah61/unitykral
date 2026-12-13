using UnityEngine;

namespace NexusEternal.Enemies
{
    /// <summary>
    /// Tek düşman. Kendi Update'i yoktur: tüm düşmanlar EnemyManager tarafından tek döngüde
    /// ilerletilir (mobilde yüzlerce Update çağrısından kaçınmak için).
    /// </summary>
    public sealed class Enemy : MonoBehaviour
    {
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        public EnemyArchetype Archetype { get; private set; }
        public float MaxHealth { get; private set; }
        public float Health { get; private set; }
        public float Damage { get; private set; }
        public float Tier { get; private set; }
        public bool IsAlive => Health > 0f;

        internal Vector3 Home;
        internal Vector3 WanderTarget;
        internal float NextAttackTime;
        internal float NextWanderTime;
        internal float BobPhase;

        private Renderer[] _renderers;
        private MaterialPropertyBlock _mpb;
        private float _flashUntil = -1f;

        public static Enemy Create(EnemyKind kind, Transform parent)
        {
            var a = EnemyArchetype.Get(kind);
            var root = new GameObject(a.DisplayName);
            root.SetActive(false);
            root.transform.SetParent(parent, false);
            var t = root.transform;
            switch (kind)
            {
                case EnemyKind.ScoutDrone:
                    MaterialFactory.Part(PrimitiveType.Sphere, t, Vector3.zero, new Vector3(0.9f, 0.7f, 0.9f), a.MainColor, 0.7f, 0.6f);
                    MaterialFactory.Part(PrimitiveType.Cylinder, t, Vector3.zero, new Vector3(1.5f, 0.04f, 1.5f), new Color(0.2f, 0.22f, 0.3f), 0.5f, 0.6f);
                    MaterialFactory.Part(PrimitiveType.Sphere, t, new Vector3(0f, 0.05f, 0.4f), new Vector3(0.3f, 0.3f, 0.2f), a.GlowColor, 0.95f);
                    break;
                case EnemyKind.AlienHunter:
                    MaterialFactory.Part(PrimitiveType.Capsule, t, new Vector3(0f, 1.0f, 0f), new Vector3(0.7f, 0.65f, 0.8f), a.MainColor, 0.5f).transform.localRotation = Quaternion.Euler(20f, 0f, 0f);
                    MaterialFactory.Part(PrimitiveType.Sphere, t, new Vector3(0f, 1.6f, 0.45f), new Vector3(0.5f, 0.42f, 0.6f), a.MainColor * 1.2f, 0.5f);
                    MaterialFactory.Part(PrimitiveType.Sphere, t, new Vector3(-0.12f, 1.66f, 0.72f), new Vector3(0.12f, 0.12f, 0.08f), a.GlowColor, 0.95f);
                    MaterialFactory.Part(PrimitiveType.Sphere, t, new Vector3(0.12f, 1.66f, 0.72f), new Vector3(0.12f, 0.12f, 0.08f), a.GlowColor, 0.95f);
                    MaterialFactory.Part(PrimitiveType.Cube, t, new Vector3(-0.25f, 0.3f, 0f), new Vector3(0.15f, 0.6f, 0.15f), a.MainColor * 0.7f);
                    MaterialFactory.Part(PrimitiveType.Cube, t, new Vector3(0.25f, 0.3f, 0f), new Vector3(0.15f, 0.6f, 0.15f), a.MainColor * 0.7f);
                    MaterialFactory.Part(PrimitiveType.Cube, t, new Vector3(-0.5f, 1.0f, 0.4f), new Vector3(0.1f, 0.1f, 0.8f), a.GlowColor * 0.8f, 0.8f);
                    MaterialFactory.Part(PrimitiveType.Cube, t, new Vector3(0.5f, 1.0f, 0.4f), new Vector3(0.1f, 0.1f, 0.8f), a.GlowColor * 0.8f, 0.8f);
                    break;
                default:
                    MaterialFactory.Part(PrimitiveType.Sphere, t, new Vector3(0f, 1.3f, 0f), new Vector3(2.4f, 2f, 2.8f), a.MainColor, 0.6f);
                    MaterialFactory.Part(PrimitiveType.Sphere, t, new Vector3(0f, 1.6f, 1.3f), new Vector3(1.2f, 1f, 1f), a.MainColor * 1.3f, 0.6f);
                    MaterialFactory.Part(PrimitiveType.Sphere, t, new Vector3(-0.3f, 1.8f, 1.75f), new Vector3(0.25f, 0.25f, 0.15f), a.GlowColor, 0.95f);
                    MaterialFactory.Part(PrimitiveType.Sphere, t, new Vector3(0.3f, 1.8f, 1.75f), new Vector3(0.25f, 0.25f, 0.15f), a.GlowColor, 0.95f);
                    for (int i = 0; i < 4; i++)
                    {
                        var s = MaterialFactory.Part(PrimitiveType.Cube, t, new Vector3(0f, 2.3f, -0.6f + i * 0.45f), new Vector3(0.25f, 0.8f, 0.25f), a.GlowColor, 0.95f);
                        s.transform.localRotation = Quaternion.Euler(-20f, 45f, 0f);
                    }
                    for (int i = 0; i < 4; i++)
                    {
                        float x = i % 2 == 0 ? -0.8f : 0.8f, z = i < 2 ? -0.7f : 0.7f;
                        MaterialFactory.Part(PrimitiveType.Cylinder, t, new Vector3(x, 0.35f, z), new Vector3(0.45f, 0.35f, 0.45f), a.MainColor * 0.6f);
                    }
                    break;
            }
            var e = root.AddComponent<Enemy>();
            e.Archetype = a;
            e._renderers = root.GetComponentsInChildren<Renderer>(true);
            e._mpb = new MaterialPropertyBlock();
            return e;
        }

        public void Spawn(Vector3 position, float tier)
        {
            Tier = Mathf.Max(1f, tier);
            MaxHealth = Archetype.Health * Tier;
            Health = MaxHealth;
            Damage = Archetype.Damage * Mathf.Pow(Tier, 0.8f);
            Home = position;
            WanderTarget = position;
            NextAttackTime = Time.time + 1f;
            NextWanderTime = 0f;
            BobPhase = Random.value * 10f;
            float size = Mathf.Lerp(1f, 1.35f, Mathf.InverseLerp(1f, 4f, Tier)); // güçlüler biraz daha iri
            transform.localScale = Vector3.one * size;
            transform.position = position;
            ClearFlash();
            gameObject.SetActive(true);
        }

        public long XpReward => Mathf.Max(1, Mathf.RoundToInt(Archetype.Xp * Tier));
        public long CreditReward => Mathf.Max(1, Mathf.RoundToInt(Archetype.Credits * Tier));

        /// <summary>Hasar uygular; öldüyse true.</summary>
        public bool TakeDamage(float amount)
        {
            if (!IsAlive) return false;
            Health = Mathf.Max(0f, Health - amount);
            Flash();
            return Health <= 0f;
        }

        private void Flash()
        {
            _flashUntil = Time.time + 0.1f;
            _mpb.SetColor(ColorId, Color.white);
            foreach (var r in _renderers) r.SetPropertyBlock(_mpb);
        }

        private void ClearFlash()
        {
            _flashUntil = -1f;
            _mpb.Clear();
            foreach (var r in _renderers) r.SetPropertyBlock(_mpb);
        }

        /// <summary>Yönetici her karede çağırır.</summary>
        internal void TickVisual()
        {
            if (_flashUntil > 0f && Time.time >= _flashUntil) ClearFlash();
        }
    }
}
