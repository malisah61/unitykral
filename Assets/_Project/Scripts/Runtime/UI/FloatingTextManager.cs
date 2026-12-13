using System.Collections.Generic;
using UnityEngine;

namespace NexusEternal.UI
{
    /// <summary>Dünyada yükselip kaybolan hasar/ödül yazıları. Havuzlu, tek Update.</summary>
    public sealed class FloatingTextManager : MonoBehaviour
    {
        private const float Lifetime = 0.9f;
        private const int MaxActive = 40;

        private struct Item
        {
            public TextMesh Text;
            public Vector3 Start;
            public float Born;
            public Color Color;
        }

        private readonly List<Item> _active = new List<Item>();
        private readonly Stack<TextMesh> _pool = new Stack<TextMesh>();
        private Camera _cam;

        public void Init(Camera cam)
        {
            _cam = cam;
            GameEvents.FloatingText += Show;
        }

        private void OnDestroy() => GameEvents.FloatingText -= Show;

        private void Show(Vector3 pos, string text, Color color, float scale)
        {
            if (_active.Count >= MaxActive) Recycle(0);
            var tm = _pool.Count > 0 ? _pool.Pop() : CreateText();
            tm.text = text;
            tm.color = color;
            tm.characterSize = 0.09f * scale;
            var jitter = new Vector3(Random.Range(-0.3f, 0.3f), 0f, Random.Range(-0.3f, 0.3f));
            tm.transform.position = pos + jitter;
            tm.gameObject.SetActive(true);
            _active.Add(new Item { Text = tm, Start = pos + jitter, Born = Time.time, Color = color });
        }

        private TextMesh CreateText()
        {
            var go = new GameObject("FloatingText");
            go.transform.SetParent(transform, false);
            var tm = go.AddComponent<TextMesh>();
            tm.font = UIFactory.Font;
            tm.fontSize = 64;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.fontStyle = FontStyle.Bold;
            go.GetComponent<MeshRenderer>().sharedMaterial = UIFactory.Font.material;
            return tm;
        }

        private void Recycle(int index)
        {
            var tm = _active[index].Text;
            tm.gameObject.SetActive(false);
            _pool.Push(tm);
            _active.RemoveAt(index);
        }

        private void LateUpdate()
        {
            if (_cam == null) return;
            var camRot = _cam.transform.rotation;
            for (int i = _active.Count - 1; i >= 0; i--)
            {
                var it = _active[i];
                float t = (Time.time - it.Born) / Lifetime;
                if (t >= 1f) { Recycle(i); continue; }
                it.Text.transform.position = it.Start + Vector3.up * (t * 1.4f);
                it.Text.transform.rotation = camRot;
                var c = it.Color;
                c.a = t < 0.6f ? 1f : 1f - (t - 0.6f) / 0.4f;
                it.Text.color = c;
            }
        }
    }
}
