using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace NexusEternal.EditorTools
{
    /// <summary>
    /// Proje ilk açıldığında (veya CI'da build öncesinde) ana sahneyi ve oyuncu ayarlarını hazırlar.
    /// Böylece depoda elle düzenlenmiş sahne/ayar dosyası gerekmez.
    /// </summary>
    [InitializeOnLoad]
    public static class ProjectSetup
    {
        public const string ScenePath = "Assets/_Project/Scenes/Main.unity";
        public const string AppId = "com.malisah61.nexuseternal";

        static ProjectSetup()
        {
            // Batch modda build script kendisi çağırır; editörde bir kare sonra çalıştır.
            if (Application.isBatchMode) return;
            EditorApplication.delayCall += () =>
            {
                if (!File.Exists(ScenePath) || EditorBuildSettings.scenes.All(s => s.path != ScenePath))
                    EnsureAll();
            };
        }

        [MenuItem("Nexus Eternal/Projeyi Hazırla (sahne + ayarlar)")]
        public static void EnsureAll()
        {
            EnsureScene();
            ApplyPlayerSettings();
            EnsureAlwaysIncludedShaders();
            AssetDatabase.SaveAssets();
            Debug.Log("[NexusEternal] Proje hazır: " + ScenePath);
        }

        public static void EnsureScene()
        {
            if (!File.Exists(ScenePath))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                // Sis ayarı sahneye kaydedilir; böylece build sis shader varyantlarını atmaz.
                RenderSettings.fog = true;
                RenderSettings.fogMode = FogMode.Linear;
                RenderSettings.fogStartDistance = 38f;
                RenderSettings.fogEndDistance = 95f;
                RenderSettings.ambientMode = AmbientMode.Flat;
                EditorSceneManager.SaveScene(scene, ScenePath);
                AssetDatabase.Refresh();
            }

            var scenes = EditorBuildSettings.scenes.Where(s => s.path != ScenePath).ToList();
            scenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        public static void ApplyPlayerSettings()
        {
            PlayerSettings.companyName = "malisah61";
            PlayerSettings.productName = "NEXUS ETERNAL";
            PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android, AppId);
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64; // Google Play 64-bit şartı
            PlayerSettings.runInBackground = false;
            if (string.IsNullOrEmpty(PlayerSettings.bundleVersion) || PlayerSettings.bundleVersion == "0.1")
                PlayerSettings.bundleVersion = "0.1.0";
            EnsureLegacyInputHandler();
        }

        /// <summary>
        /// Oyun şimdilik klasik Input Manager kullanıyor (ek paket yok). Proje ayarı "yalnız yeni
        /// Input System"e dönmüşse 0'a (Input Manager) çek; değişiklik editör yeniden açılınca geçerli olur.
        /// </summary>
        private static void EnsureLegacyInputHandler()
        {
            var ps = Resources.FindObjectsOfTypeAll<PlayerSettings>().FirstOrDefault();
            if (ps == null) return;
            var so = new SerializedObject(ps);
            var prop = so.FindProperty("activeInputHandler");
            if (prop == null || prop.intValue == 0 || prop.intValue == 2) return; // 2 = ikisi birden, sorun yok
            prop.intValue = 0;
            so.ApplyModifiedProperties();
            Debug.LogWarning("[NexusEternal] Aktif input ayarı Input Manager'a çekildi. Editörü yeniden başlat.");
        }

        /// <summary>Kodla oluşturulan malzemeler Standard shader kullanır; build'den atılmasın.</summary>
        public static void EnsureAlwaysIncludedShaders()
        {
            var shader = Shader.Find("Standard");
            if (shader == null) return;
            var gs = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset").FirstOrDefault();
            if (gs == null) return;
            var so = new SerializedObject(gs);
            var arr = so.FindProperty("m_AlwaysIncludedShaders");
            if (arr == null) return;
            for (int i = 0; i < arr.arraySize; i++)
                if (arr.GetArrayElementAtIndex(i).objectReferenceValue == shader) return;
            arr.InsertArrayElementAtIndex(arr.arraySize);
            arr.GetArrayElementAtIndex(arr.arraySize - 1).objectReferenceValue = shader;
            so.ApplyModifiedProperties();
        }
    }
}
