using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace NexusEternal.World
{
    /// <summary>
    /// Açık dünya: oyuncunun etrafındaki arazi parçalarını (chunk) üretir, uzaklaşanları
    /// havuza geri koyar. Kaynak noktaları ve süsler parça tohumundan deterministik üretilir.
    /// </summary>
    public sealed class WorldStreamer : MonoBehaviour
    {
        public const float ChunkSize = 32f;
        public const int Resolution = 16;        // parça başına kare sayısı (kenar)
        public const int ViewRadius = 2;         // 5x5 parça görünür
        public const float NodeRespawnSeconds = 150f;

        private enum DecorKind { GlowTree = 0, Spire = 1, Boulder = 2, Vent = 3 }

        private sealed class Chunk
        {
            public Vector2Int Coord;
            public GameObject Go;
            public Mesh Mesh;
            public MeshCollider Collider;
            public MeshRenderer Renderer;
            public Texture2D Texture;
            public readonly List<ResourceNode> Nodes = new List<ResourceNode>();
            public readonly List<KeyValuePair<DecorKind, GameObject>> Decor = new List<KeyValuePair<DecorKind, GameObject>>();
            public readonly List<int> Zones = new List<int>();
        }

        private readonly Dictionary<Vector2Int, Chunk> _loaded = new Dictionary<Vector2Int, Chunk>();
        private readonly Stack<Chunk> _chunkPool = new Stack<Chunk>();
        private readonly Dictionary<NodeKind, Stack<ResourceNode>> _nodePool = new Dictionary<NodeKind, Stack<ResourceNode>>();
        private readonly Dictionary<DecorKind, Stack<GameObject>> _decorPool = new Dictionary<DecorKind, Stack<GameObject>>();
        private readonly Dictionary<long, float> _respawnAt = new Dictionary<long, float>();
        private readonly List<Vector2Int> _tmpCoords = new List<Vector2Int>();

        private Transform _target;
        private Vector2Int _center = new Vector2Int(int.MinValue, int.MinValue);
        private Vector3[] _verts;
        private Vector3[] _normals;
        private Vector2[] _uvs;
        private int[] _tris;
        private Color32[] _pixels;

        public void Init(Transform target)
        {
            _target = target;
            AllocateBuffers();
            StartCoroutine(StreamLoop());
        }

        /// <summary>Başlangıçta oyuncu düşmesin diye çevreyi hemen üretir.</summary>
        public void BuildAroundNow(Vector3 pos)
        {
            AllocateBuffers();
            var c = ToChunk(pos);
            for (int dz = -ViewRadius; dz <= ViewRadius; dz++)
                for (int dx = -ViewRadius; dx <= ViewRadius; dx++)
                    EnsureChunk(new Vector2Int(c.x + dx, c.y + dz));
            _center = c;
        }

        public static Vector2Int ToChunk(Vector3 p) =>
            new Vector2Int(Mathf.FloorToInt(p.x / ChunkSize), Mathf.FloorToInt(p.z / ChunkSize));

        private void AllocateBuffers()
        {
            if (_verts != null) return;
            int vc = (Resolution + 1) * (Resolution + 1);
            _verts = new Vector3[vc];
            _normals = new Vector3[vc];
            _uvs = new Vector2[vc];
            _pixels = new Color32[vc];
            _tris = new int[Resolution * Resolution * 6];
            int t = 0;
            for (int z = 0; z < Resolution; z++)
            {
                for (int x = 0; x < Resolution; x++)
                {
                    int i = z * (Resolution + 1) + x;
                    _tris[t++] = i;
                    _tris[t++] = i + Resolution + 1;
                    _tris[t++] = i + 1;
                    _tris[t++] = i + 1;
                    _tris[t++] = i + Resolution + 1;
                    _tris[t++] = i + Resolution + 2;
                }
            }
        }

        private IEnumerator StreamLoop()
        {
            var wait = new WaitForSeconds(0.35f);
            while (true)
            {
                if (_target != null)
                {
                    var c = ToChunk(_target.position);
                    if (c != _center)
                    {
                        _center = c;
                        UnloadFar(c);
                        // Yeni parçaları karelere yay: tek karede takılma olmasın.
                        _tmpCoords.Clear();
                        for (int dz = -ViewRadius; dz <= ViewRadius; dz++)
                            for (int dx = -ViewRadius; dx <= ViewRadius; dx++)
                            {
                                var cc = new Vector2Int(c.x + dx, c.y + dz);
                                if (!_loaded.ContainsKey(cc)) _tmpCoords.Add(cc);
                            }
                        _tmpCoords.Sort((a, b) => (a - c).sqrMagnitude.CompareTo((b - c).sqrMagnitude));
                        var toBuild = new List<Vector2Int>(_tmpCoords);
                        for (int i = 0; i < toBuild.Count; i++)
                        {
                            EnsureChunk(toBuild[i]);
                            if (i % 2 == 1) yield return null;
                        }
                    }
                }
                yield return wait;
            }
        }

        private void UnloadFar(Vector2Int c)
        {
            _tmpCoords.Clear();
            foreach (var kv in _loaded)
            {
                var d = kv.Key - c;
                if (Mathf.Abs(d.x) > ViewRadius + 1 || Mathf.Abs(d.y) > ViewRadius + 1) _tmpCoords.Add(kv.Key);
            }
            foreach (var coord in _tmpCoords)
            {
                var ch = _loaded[coord];
                _loaded.Remove(coord);
                ReleaseContents(ch);
                ch.Go.SetActive(false);
                _chunkPool.Push(ch);
            }
        }

        private void EnsureChunk(Vector2Int coord)
        {
            if (_loaded.ContainsKey(coord)) return;
            var ch = _chunkPool.Count > 0 ? _chunkPool.Pop() : CreateChunkObject();
            ch.Coord = coord;
            BuildTerrain(ch);
            ch.Go.SetActive(true);
            PopulateChunk(ch);
            _loaded[coord] = ch;
        }

        private Chunk CreateChunkObject()
        {
            var go = new GameObject("Chunk");
            go.transform.SetParent(transform, false);
            go.layer = 0;
            var ch = new Chunk
            {
                Go = go,
                Mesh = new Mesh { name = "ChunkMesh" },
                Texture = new Texture2D(Resolution + 1, Resolution + 1, TextureFormat.RGBA32, false)
                {
                    wrapMode = TextureWrapMode.Clamp,
                    filterMode = FilterMode.Bilinear,
                },
            };
            ch.Mesh.MarkDynamic();
            go.AddComponent<MeshFilter>().sharedMesh = ch.Mesh;
            ch.Renderer = go.AddComponent<MeshRenderer>();
            ch.Renderer.sharedMaterial = MaterialFactory.CreateTextured(ch.Texture);
            ch.Collider = go.AddComponent<MeshCollider>();
            return ch;
        }

        private void BuildTerrain(Chunk ch)
        {
            float step = ChunkSize / Resolution;
            float ox = ch.Coord.x * ChunkSize;
            float oz = ch.Coord.y * ChunkSize;
            ch.Go.name = $"Chunk {ch.Coord.x},{ch.Coord.y}";
            ch.Go.transform.position = new Vector3(ox, 0f, oz);

            int w = Resolution + 1;
            for (int z = 0; z <= Resolution; z++)
            {
                for (int x = 0; x <= Resolution; x++)
                {
                    int i = z * w + x;
                    float wx = ox + x * step, wz = oz + z * step;
                    float h = WorldGen.HeightAt(wx, wz);
                    _verts[i] = new Vector3(x * step, h, z * step);
                    // Normal, sınırlarda dikiş olmasın diye dünya fonksiyonundan hesaplanır.
                    float hx = WorldGen.HeightAt(wx + step, wz) - WorldGen.HeightAt(wx - step, wz);
                    float hz = WorldGen.HeightAt(wx, wz + step) - WorldGen.HeightAt(wx, wz - step);
                    _normals[i] = new Vector3(-hx, 2f * step, -hz).normalized;
                    _uvs[i] = new Vector2((x + 0.5f) / w, (z + 0.5f) / w);
                    _pixels[i] = WorldGen.GroundColor(wx, wz, h);
                }
            }

            ch.Mesh.Clear();
            ch.Mesh.vertices = _verts;
            ch.Mesh.normals = _normals;
            ch.Mesh.uv = _uvs;
            ch.Mesh.triangles = _tris;
            ch.Mesh.RecalculateBounds();
            ch.Texture.SetPixels32(_pixels);
            ch.Texture.Apply(false);
            ch.Collider.sharedMesh = null; // yeniden pişirmeye zorla
            ch.Collider.sharedMesh = ch.Mesh;
        }

        private void PopulateChunk(Chunk ch)
        {
            int seed = unchecked(WorldGen.Seed * 73856093 ^ ch.Coord.x * 19349663 ^ ch.Coord.y * 83492791);
            var rng = new System.Random(seed);
            float ox = ch.Coord.x * ChunkSize, oz = ch.Coord.y * ChunkSize;
            var center = new Vector3(ox + ChunkSize * 0.5f, 0f, oz + ChunkSize * 0.5f);
            var biome = WorldGen.BiomeAt(center.x, center.z);
            float tier = WorldGen.DangerTier(center);

            int rocks = rng.Next(2, 5) + (biome == Biome.CrimsonRidges ? 2 : 0);
            int plants = rng.Next(2, 5) + (biome == Biome.GlowForest ? 3 : 0);
            int crystals = (rng.NextDouble() < (biome == Biome.CrystalDesert ? 0.8 : 0.3) ? 1 : 0) + (tier > 2f && rng.NextDouble() < 0.4 ? 1 : 0);

            int index = 0;
            for (int i = 0; i < rocks; i++) SpawnNode(ch, NodeKind.TitaniumRock, rng, ox, oz, tier, index++);
            for (int i = 0; i < plants; i++) SpawnNode(ch, NodeKind.AlienPlant, rng, ox, oz, tier, index++);
            for (int i = 0; i < crystals; i++) SpawnNode(ch, NodeKind.NexusCrystal, rng, ox, oz, tier, index++);

            int decor = biome == Biome.GlowForest ? rng.Next(4, 8) : rng.Next(1, 4);
            for (int i = 0; i < decor; i++)
            {
                var kind = biome == Biome.GlowForest ? DecorKind.GlowTree : (biome == Biome.CrystalDesert ? DecorKind.Spire : DecorKind.Boulder);
                if (TryRandomPoint(rng, ox, oz, out var p)) PlaceDecor(ch, kind, p, rng);
            }

            // Oksijen gayzeri: hayatta kalma rotası planlamayı ödüllendirir.
            if (rng.NextDouble() < 0.22 && TryRandomPoint(rng, ox, oz, out var vp))
            {
                PlaceDecor(ch, DecorKind.Vent, vp, rng);
                ch.Zones.Add(OxygenZones.Add(vp, 4.5f));
            }
        }

        private static bool TryRandomPoint(System.Random rng, float ox, float oz, out Vector3 p)
        {
            float x = ox + 1.5f + (float)rng.NextDouble() * (ChunkSize - 3f);
            float z = oz + 1.5f + (float)rng.NextDouble() * (ChunkSize - 3f);
            p = new Vector3(x, WorldGen.HeightAt(x, z), z);
            return x * x + z * z > WorldGen.ShipSafeRadius * WorldGen.ShipSafeRadius;
        }

        private void SpawnNode(Chunk ch, NodeKind kind, System.Random rng, float ox, float oz, float tier, int index)
        {
            // Rastgele sayılar her durumda tüketilir ki diğer nesnelerin yeri değişmesin.
            bool ok = TryRandomPoint(rng, ox, oz, out var p);
            float yaw = (float)rng.NextDouble() * 360f;
            float scale = 0.8f + (float)rng.NextDouble() * 0.5f;
            if (!ok) return;

            long key = ((long)(ch.Coord.x & 0xFFFFF) << 28) | ((long)(ch.Coord.y & 0xFFFFF) << 8) | (long)(index & 0xFF);
            if (_respawnAt.TryGetValue(key, out float t))
            {
                if (Time.time < t) return;
                _respawnAt.Remove(key);
            }

            if (!_nodePool.TryGetValue(kind, out var pool)) _nodePool[kind] = pool = new Stack<ResourceNode>();
            var node = pool.Count > 0 ? pool.Pop() : NodeVisuals.Create(kind, transform);
            node.transform.SetPositionAndRotation(p, Quaternion.Euler(0f, yaw, 0f));
            node.transform.localScale = Vector3.one * scale;
            node.Setup(kind, key, tier, OnNodeDepleted);
            node.gameObject.SetActive(true);
            ch.Nodes.Add(node);
        }

        private void OnNodeDepleted(ResourceNode node)
        {
            _respawnAt[node.Key] = Time.time + NodeRespawnSeconds;
        }

        private void PlaceDecor(Chunk ch, DecorKind kind, Vector3 p, System.Random rng)
        {
            if (!_decorPool.TryGetValue(kind, out var pool)) _decorPool[kind] = pool = new Stack<GameObject>();
            var go = pool.Count > 0 ? pool.Pop() : CreateDecor(kind);
            go.transform.SetPositionAndRotation(p, Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f));
            go.transform.localScale = Vector3.one * (0.8f + (float)rng.NextDouble() * 0.7f);
            go.SetActive(true);
            ch.Decor.Add(new KeyValuePair<DecorKind, GameObject>(kind, go));
        }

        private GameObject CreateDecor(DecorKind kind)
        {
            var root = new GameObject(kind.ToString());
            root.transform.SetParent(transform, false);
            var t = root.transform;
            switch (kind)
            {
                case DecorKind.GlowTree:
                    MaterialFactory.Part(PrimitiveType.Cylinder, t, new Vector3(0f, 2.2f, 0f), new Vector3(0.35f, 2.2f, 0.35f), new Color(0.15f, 0.12f, 0.25f));
                    MaterialFactory.Part(PrimitiveType.Sphere, t, new Vector3(0f, 4.8f, 0f), new Vector3(2.4f, 1.6f, 2.4f), new Color(0.25f, 0.95f, 0.85f), 0.7f);
                    MaterialFactory.Part(PrimitiveType.Sphere, t, new Vector3(0.6f, 3.6f, 0.2f), new Vector3(0.9f, 0.7f, 0.9f), new Color(0.45f, 1f, 0.9f), 0.7f);
                    break;
                case DecorKind.Spire:
                    MaterialFactory.Part(PrimitiveType.Cube, t, new Vector3(0f, 1.8f, 0f), new Vector3(0.6f, 3.6f, 0.6f), new Color(0.75f, 0.6f, 1f), 0.9f).transform.localRotation = Quaternion.Euler(0f, 45f, 8f);
                    MaterialFactory.Part(PrimitiveType.Cube, t, new Vector3(0.7f, 0.9f, 0.3f), new Vector3(0.4f, 1.8f, 0.4f), new Color(0.6f, 0.5f, 0.95f), 0.9f).transform.localRotation = Quaternion.Euler(0f, 20f, -15f);
                    break;
                case DecorKind.Boulder:
                    MaterialFactory.Part(PrimitiveType.Sphere, t, new Vector3(0f, 0.6f, 0f), new Vector3(2.6f, 1.6f, 2.1f), new Color(0.38f, 0.16f, 0.15f));
                    MaterialFactory.Part(PrimitiveType.Sphere, t, new Vector3(1.1f, 0.4f, 0.6f), new Vector3(1.3f, 0.9f, 1.1f), new Color(0.45f, 0.2f, 0.18f));
                    break;
                case DecorKind.Vent:
                    MaterialFactory.Part(PrimitiveType.Cylinder, t, new Vector3(0f, 0.15f, 0f), new Vector3(2.2f, 0.15f, 2.2f), new Color(0.12f, 0.2f, 0.28f));
                    MaterialFactory.Part(PrimitiveType.Cylinder, t, new Vector3(0f, 1.4f, 0f), new Vector3(0.5f, 1.4f, 0.5f), Palette.NeonCyan, 0.95f);
                    MaterialFactory.Part(PrimitiveType.Sphere, t, new Vector3(0f, 3f, 0f), new Vector3(1.1f, 1.1f, 1.1f), new Color(0.6f, 1f, 1f), 0.95f);
                    break;
            }
            return root;
        }

        private void ReleaseContents(Chunk ch)
        {
            foreach (var n in ch.Nodes)
            {
                if (n == null) continue;
                n.gameObject.SetActive(false);
                _nodePool[n.Kind].Push(n);
            }
            ch.Nodes.Clear();
            foreach (var kv in ch.Decor)
            {
                if (kv.Value == null) continue;
                kv.Value.SetActive(false);
                _decorPool[kv.Key].Push(kv.Value);
            }
            ch.Decor.Clear();
            foreach (int id in ch.Zones) OxygenZones.Remove(id);
            ch.Zones.Clear();
        }
    }
}
