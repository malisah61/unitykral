using UnityEngine;

namespace NexusEternal.World
{
    /// <summary>
    /// Kaynak noktalarının prototip görselleri (primitive'lerden). Faz 6'da bunlar
    /// gerçek modellerle (prefab) değiştirilecek; mantık aynı kalır.
    /// </summary>
    public static class NodeVisuals
    {
        public static ResourceNode Create(NodeKind kind, Transform parent)
        {
            var root = new GameObject(kind.ToString());
            root.SetActive(false);
            root.transform.SetParent(parent, false);
            var t = root.transform;
            switch (kind)
            {
                case NodeKind.TitaniumRock:
                {
                    var c = new Color(0.62f, 0.68f, 0.76f);
                    MaterialFactory.Part(PrimitiveType.Cube, t, new Vector3(0f, 0.45f, 0f), new Vector3(1.3f, 0.9f, 1.1f), c, 0.6f, 0.8f).transform.localRotation = Quaternion.Euler(12f, 30f, 8f);
                    MaterialFactory.Part(PrimitiveType.Cube, t, new Vector3(0.6f, 0.3f, 0.4f), new Vector3(0.7f, 0.6f, 0.7f), c * 0.85f, 0.6f, 0.8f).transform.localRotation = Quaternion.Euler(-10f, 60f, 15f);
                    MaterialFactory.Part(PrimitiveType.Cube, t, new Vector3(-0.2f, 0.95f, -0.1f), new Vector3(0.25f, 0.25f, 0.25f), Palette.NeonCyan, 0.9f).transform.localRotation = Quaternion.Euler(45f, 45f, 0f);
                    break;
                }
                case NodeKind.AlienPlant:
                {
                    MaterialFactory.Part(PrimitiveType.Cylinder, t, new Vector3(0f, 0.5f, 0f), new Vector3(0.15f, 0.5f, 0.15f), new Color(0.1f, 0.35f, 0.25f));
                    MaterialFactory.Part(PrimitiveType.Sphere, t, new Vector3(0f, 1.15f, 0f), new Vector3(0.7f, 0.55f, 0.7f), new Color(0.45f, 1f, 0.45f), 0.6f);
                    MaterialFactory.Part(PrimitiveType.Sphere, t, new Vector3(0.35f, 0.35f, 0.1f), new Vector3(0.45f, 0.3f, 0.45f), new Color(0.25f, 0.8f, 0.4f), 0.5f);
                    MaterialFactory.Part(PrimitiveType.Sphere, t, new Vector3(-0.3f, 0.3f, -0.2f), new Vector3(0.4f, 0.25f, 0.4f), new Color(0.3f, 0.85f, 0.5f), 0.5f);
                    break;
                }
                default:
                {
                    var c = Palette.NeonPurple;
                    MaterialFactory.Part(PrimitiveType.Cube, t, new Vector3(0f, 1f, 0f), new Vector3(0.5f, 2f, 0.5f), c, 0.95f).transform.localRotation = Quaternion.Euler(0f, 45f, 5f);
                    MaterialFactory.Part(PrimitiveType.Cube, t, new Vector3(0.45f, 0.6f, 0.1f), new Vector3(0.3f, 1.2f, 0.3f), c * 1.15f, 0.95f).transform.localRotation = Quaternion.Euler(0f, 30f, -20f);
                    MaterialFactory.Part(PrimitiveType.Cube, t, new Vector3(-0.35f, 0.5f, -0.2f), new Vector3(0.28f, 1f, 0.28f), new Color(0.9f, 0.6f, 1f), 0.95f).transform.localRotation = Quaternion.Euler(10f, 10f, 22f);
                    break;
                }
            }
            return root.AddComponent<ResourceNode>();
        }
    }
}
