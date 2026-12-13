using UnityEngine;

namespace NexusEternal.World
{
    /// <summary>Kaza yapmış gemi: oyuncunun üssü, oksijen kaynağı ve yeniden doğma noktası.</summary>
    public static class CrashedShip
    {
        public const float OxygenRadius = 14f;
        public static readonly Vector3 SpawnPoint = new Vector3(0f, 0.2f, -9f);

        public static GameObject Build(Transform parent)
        {
            var root = new GameObject("CrashedShip");
            root.transform.SetParent(parent, false);
            var t = root.transform;
            var hull = new Color(0.78f, 0.82f, 0.9f);
            var dark = new Color(0.18f, 0.2f, 0.28f);

            // Gövde (çarpışmalı: oyuncu içinden geçmesin).
            var body = MaterialFactory.Part(PrimitiveType.Capsule, t, new Vector3(0f, 1.6f, 0f), new Vector3(3.2f, 5.5f, 3.2f), hull, 0.6f, 0.5f, keepCollider: true);
            body.transform.localRotation = Quaternion.Euler(84f, 20f, 0f);
            var cockpit = MaterialFactory.Part(PrimitiveType.Sphere, t, new Vector3(1.6f, 2.3f, 4.6f), new Vector3(2.2f, 1.4f, 2.2f), Palette.NeonCyan, 0.95f);
            cockpit.transform.localRotation = Quaternion.Euler(0f, 20f, 0f);
            MaterialFactory.Part(PrimitiveType.Cube, t, new Vector3(-3.6f, 1.2f, -0.6f), new Vector3(5f, 0.3f, 2.4f), dark, 0.4f, 0.6f, keepCollider: true).transform.localRotation = Quaternion.Euler(0f, 20f, -12f);
            MaterialFactory.Part(PrimitiveType.Cube, t, new Vector3(3.4f, 0.5f, 1.8f), new Vector3(4.2f, 0.3f, 2.2f), dark, 0.4f, 0.6f, keepCollider: true).transform.localRotation = Quaternion.Euler(0f, 20f, 25f);
            // Motorlar
            MaterialFactory.Part(PrimitiveType.Cylinder, t, new Vector3(-1.8f, 0.9f, -4.6f), new Vector3(1.2f, 1f, 1.2f), dark).transform.localRotation = Quaternion.Euler(84f, 20f, 0f);
            MaterialFactory.Part(PrimitiveType.Cylinder, t, new Vector3(-0.6f, 0.9f, -4.9f), new Vector3(1.2f, 1f, 1.2f), dark).transform.localRotation = Quaternion.Euler(84f, 20f, 0f);
            // Oksijen istasyonu
            MaterialFactory.Part(PrimitiveType.Cylinder, t, new Vector3(0f, 0.05f, -9f), new Vector3(6f, 0.05f, 6f), new Color(0.1f, 0.35f, 0.45f), 0.8f);
            MaterialFactory.Part(PrimitiveType.Cylinder, t, new Vector3(4f, 1.5f, -8f), new Vector3(0.6f, 1.5f, 0.6f), Palette.NeonCyan, 0.95f);
            MaterialFactory.Part(PrimitiveType.Sphere, t, new Vector3(4f, 3.3f, -8f), new Vector3(1f, 1f, 1f), new Color(0.6f, 1f, 1f), 0.95f);
            // Anten + işaret ışığı
            MaterialFactory.Part(PrimitiveType.Cylinder, t, new Vector3(0.8f, 4.5f, 0.8f), new Vector3(0.1f, 2f, 0.1f), dark);
            MaterialFactory.Part(PrimitiveType.Sphere, t, new Vector3(0.8f, 6.6f, 0.8f), new Vector3(0.4f, 0.4f, 0.4f), Palette.Danger, 0.9f);

            var beacon = new GameObject("BeaconLight").AddComponent<Light>();
            beacon.transform.SetParent(t, false);
            beacon.transform.localPosition = new Vector3(4f, 3.5f, -8f);
            beacon.type = LightType.Point;
            beacon.color = Palette.NeonCyan;
            beacon.range = 14f;
            beacon.intensity = 2f;
            beacon.shadows = LightShadows.None;

            OxygenZones.Add(new Vector3(0f, 0f, -4f), OxygenRadius);
            return root;
        }
    }
}
