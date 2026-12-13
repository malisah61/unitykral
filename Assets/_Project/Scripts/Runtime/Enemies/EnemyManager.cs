using System;
using System.Collections.Generic;
using NexusEternal.World;
using UnityEngine;

namespace NexusEternal.Enemies
{
    /// <summary>
    /// Düşman doğurma, havuzlama ve yapay zekâ. Gemi çevresi güvenli bölgedir: düşmanlar
    /// içeri giremez ve oyuncu oradayken peşini bırakır.
    /// </summary>
    public sealed class EnemyManager : MonoBehaviour
    {
        private const float SpawnInterval = 3.2f;
        private const float SpawnMin = 20f;
        private const float SpawnMax = 32f;
        private const float DespawnDistance = 60f;
        private const float SafeZoneRadius = 21f;

        private readonly List<Enemy> _active = new List<Enemy>();
        private readonly Dictionary<EnemyKind, Stack<Enemy>> _pool = new Dictionary<EnemyKind, Stack<Enemy>>();
        private Transform _player;
        private DayNightCycle _dayNight;
        private Func<bool> _playerAlive;
        private Action<Enemy> _onAttack;
        private Action<Enemy> _onKilled;
        private float _nextSpawn;

        public IReadOnlyList<Enemy> Active => _active;

        public void Init(Transform player, DayNightCycle dayNight, Func<bool> playerAlive, Action<Enemy> onAttack, Action<Enemy> onKilled)
        {
            _player = player;
            _dayNight = dayNight;
            _playerAlive = playerAlive;
            _onAttack = onAttack;
            _onKilled = onKilled;
            _nextSpawn = Time.time + 2f;
        }

        public Enemy FindNearest(Vector3 pos, float maxDistance)
        {
            Enemy best = null;
            float bestD = maxDistance * maxDistance;
            for (int i = 0; i < _active.Count; i++)
            {
                var e = _active[i];
                if (!e.IsAlive) continue;
                var d = e.transform.position - pos;
                d.y = 0f;
                float r = e.Archetype.Radius * e.transform.localScale.x;
                float sq = Mathf.Max(0f, d.magnitude - r);
                sq *= sq;
                if (sq < bestD) { bestD = sq; best = e; }
            }
            return best;
        }

        /// <summary>Hasar verir; ölürse ödül çağrısı yapar ve havuza geri koyar.</summary>
        public void Damage(Enemy e, float amount)
        {
            if (e == null || !e.IsAlive) return;
            if (e.TakeDamage(amount))
            {
                _onKilled?.Invoke(e);
                Despawn(e);
            }
        }

        public void DespawnAll()
        {
            for (int i = _active.Count - 1; i >= 0; i--) Despawn(_active[i]);
        }

        private void Despawn(Enemy e)
        {
            _active.Remove(e);
            e.gameObject.SetActive(false);
            if (!_pool.TryGetValue(e.Archetype.Kind, out var s)) _pool[e.Archetype.Kind] = s = new Stack<Enemy>();
            s.Push(e);
        }

        private void Update()
        {
            if (_player == null) return;
            float dt = Time.deltaTime;
            bool alive = _playerAlive == null || _playerAlive();
            Vector3 pp = _player.position;
            bool playerSafe = new Vector2(pp.x, pp.z).magnitude < SafeZoneRadius;

            if (Time.time >= _nextSpawn)
            {
                _nextSpawn = Time.time + SpawnInterval;
                TrySpawn(pp);
            }

            for (int i = _active.Count - 1; i >= 0; i--)
            {
                var e = _active[i];
                Vector3 pos = e.transform.position;
                Vector3 toPlayer = pp - pos;
                toPlayer.y = 0f;
                float dist = toPlayer.magnitude;

                if (dist > DespawnDistance) { Despawn(e); continue; }

                var a = e.Archetype;
                float reach = a.AttackRange * e.transform.localScale.x * 0.8f + 0.4f;
                Vector3 move = Vector3.zero;
                Vector3 face = Vector3.zero;

                if (alive && !playerSafe && dist < a.AggroRange)
                {
                    face = toPlayer;
                    if (dist > reach * 0.85f) move = toPlayer / Mathf.Max(0.001f, dist) * a.Speed;
                    else if (Time.time >= e.NextAttackTime)
                    {
                        e.NextAttackTime = Time.time + a.AttackInterval;
                        _onAttack?.Invoke(e);
                    }
                }
                else
                {
                    if (Time.time >= e.NextWanderTime || (e.WanderTarget - pos).sqrMagnitude < 1f)
                    {
                        e.NextWanderTime = Time.time + UnityEngine.Random.Range(3f, 7f);
                        var r = UnityEngine.Random.insideUnitCircle * 8f;
                        e.WanderTarget = e.Home + new Vector3(r.x, 0f, r.y);
                    }
                    var w = e.WanderTarget - pos;
                    w.y = 0f;
                    if (w.sqrMagnitude > 0.5f) move = w.normalized * a.Speed * 0.4f;
                    face = move;
                }

                // Diğer düşmanlardan ayrış (n küçük, O(n²) sorun değil).
                for (int j = 0; j < _active.Count; j++)
                {
                    if (j == i) continue;
                    var o = pos - _active[j].transform.position;
                    o.y = 0f;
                    float sq = o.sqrMagnitude;
                    if (sq > 0.0001f && sq < 2.25f) move += o / sq * 1.5f;
                }

                pos += move * dt;
                // Güvenli bölgeye girme.
                var flat = new Vector2(pos.x, pos.z);
                if (flat.magnitude < SafeZoneRadius) { flat = flat.normalized * SafeZoneRadius; pos.x = flat.x; pos.z = flat.y; }

                e.BobPhase += dt;
                float bob = a.HoverHeight > 0f ? Mathf.Sin(e.BobPhase * 3f) * 0.2f : 0f;
                pos.y = WorldGen.HeightAt(pos.x, pos.z) + a.HoverHeight + bob;
                e.transform.position = pos;

                face.y = 0f;
                if (face.sqrMagnitude > 0.01f)
                    e.transform.rotation = Quaternion.RotateTowards(e.transform.rotation, Quaternion.LookRotation(face), 360f * dt);
                e.TickVisual();
            }
        }

        private void TrySpawn(Vector3 playerPos)
        {
            bool night = _dayNight != null && _dayNight.IsNight;
            float playerTier = WorldGen.DangerTier(playerPos);
            int max = 4 + (night ? 4 : 0) + Mathf.Min(6, Mathf.FloorToInt((playerTier - 1f) * 2f));
            if (_active.Count >= max) return;

            for (int attempt = 0; attempt < 6; attempt++)
            {
                var dir = UnityEngine.Random.insideUnitCircle.normalized;
                if (dir.sqrMagnitude < 0.01f) dir = Vector2.right;
                float dist = UnityEngine.Random.Range(SpawnMin, SpawnMax);
                var p = playerPos + new Vector3(dir.x, 0f, dir.y) * dist;
                if (new Vector2(p.x, p.z).magnitude < SafeZoneRadius + 6f) continue;
                p.y = WorldGen.HeightAt(p.x, p.z);

                float tier = WorldGen.DangerTier(p);
                var kind = PickKind(tier, night);
                if (!_pool.TryGetValue(kind, out var s)) _pool[kind] = s = new Stack<Enemy>();
                var e = s.Count > 0 ? s.Pop() : Enemy.Create(kind, transform);
                e.Spawn(p + Vector3.up * e.Archetype.HoverHeight, tier);
                _active.Add(e);
                return;
            }
        }

        private static EnemyKind PickKind(float tier, bool night)
        {
            float r = UnityEngine.Random.value;
            if (night && tier > 1.2f && r < 0.22f) return EnemyKind.PlasmaBeast;
            if (night && r < 0.1f) return EnemyKind.PlasmaBeast;
            float hunterChance = Mathf.Clamp(0.2f + (tier - 1f) * 0.35f, 0.2f, 0.6f);
            return UnityEngine.Random.value < hunterChance ? EnemyKind.AlienHunter : EnemyKind.ScoutDrone;
        }
    }
}
