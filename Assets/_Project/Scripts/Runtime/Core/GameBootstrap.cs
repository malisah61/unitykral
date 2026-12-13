using UnityEngine;

namespace NexusEternal
{
    /// <summary>
    /// Hangi sahne açılırsa açılsın oyunu kurar. Sahne/prefab bağımlılığı olmadığı için
    /// proje boş bir sahneyle bile çalışır ve sahne dosyası bozulamaz.
    /// </summary>
    public static class GameBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (Object.FindAnyObjectByType<GameManager>() != null) return;
            // Sahnede kalmış eski kamera/ışık varsa çakışmasın.
            foreach (var cam in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None)) Object.Destroy(cam.gameObject);
            foreach (var light in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (light.type == LightType.Directional) Object.Destroy(light.gameObject);

            var root = new GameObject("GameRoot");
            root.AddComponent<GameManager>();
        }
    }
}
