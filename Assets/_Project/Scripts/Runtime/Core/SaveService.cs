using System;
using System.IO;
using NexusEternal.Core;
using UnityEngine;

namespace NexusEternal
{
    /// <summary>
    /// JSON kayıt. Yazma önce geçici dosyaya yapılır, sonra yerine taşınır; önceki kayıt
    /// .bak olarak saklanır. Böylece kayıt anında uygulama kapansa bile dosya bozulmaz.
    /// </summary>
    public sealed class SaveService
    {
        private readonly string _path;
        private readonly string _tmpPath;
        private readonly string _bakPath;

        public SaveService(string fileName = "nexus_save.json")
        {
            _path = Path.Combine(Application.persistentDataPath, fileName);
            _tmpPath = _path + ".tmp";
            _bakPath = _path + ".bak";
        }

        public string FilePath => _path;

        public SaveData Load(int newGameSeed)
        {
            var data = TryRead(_path) ?? TryRead(_bakPath);
            if (data == null)
            {
                Debug.Log("[Save] Kayıt yok, yeni oyun başlıyor.");
                return SaveData.CreateNew(newGameSeed);
            }
            return SaveMigrator.Migrate(data, newGameSeed);
        }

        public bool Save(SaveData data)
        {
            try
            {
                string json = JsonUtility.ToJson(data);
                File.WriteAllText(_tmpPath, json);
                if (File.Exists(_path))
                {
                    if (File.Exists(_bakPath)) File.Delete(_bakPath);
                    File.Move(_path, _bakPath);
                }
                File.Move(_tmpPath, _path);
                return true;
            }
            catch (Exception e)
            {
                Debug.LogError($"[Save] Kayıt başarısız: {e}");
                return false;
            }
        }

        public void DeleteAll()
        {
            foreach (var p in new[] { _path, _tmpPath, _bakPath })
            {
                try { if (File.Exists(p)) File.Delete(p); }
                catch (Exception e) { Debug.LogWarning($"[Save] Silinemedi {p}: {e.Message}"); }
            }
        }

        private static SaveData TryRead(string path)
        {
            try
            {
                if (!File.Exists(path)) return null;
                string json = File.ReadAllText(path);
                if (string.IsNullOrWhiteSpace(json)) return null;
                return JsonUtility.FromJson<SaveData>(json);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[Save] {Path.GetFileName(path)} okunamadı: {e.Message}");
                return null;
            }
        }
    }
}
