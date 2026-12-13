# NEXUS ETERNAL — Claude çalışma kuralları

Mehmet Ali'nin Unity mobil oyunu. Tür: **açık dünya hayatta kalma + idle RPG**, yabancı gezegen,
üçüncü şahıs 3D, Android (Google Play hedefi). Tam tasarım: `docs/GDD.md`, ilk istem: `docs/ORIJINAL_ISTEM.md`,
güncel durum: `docs/DURUM.md`.

## İletişim ve iş akışı
- Kullanıcıyla her zaman **Türkçe** konuş.
- Pull request açma, PR inceleme/merge isteme. İşi bitir, test et, doğrudan `main`'e commit + push et.
- Kullanıcı genelde telefondan takip eder: raporlar kısa olsun (tamamlananlar, dosyalar, test sonucu,
  bilinen hatalar, commit, sonraki hedef).
- Her aşamada `docs/DURUM.md` ve gerekiyorsa `README.md` güncellenir.

## Teknik çerçeve
- Unity **6000.3.29f1** (6.3 LTS), Built-in Render Pipeline, klasik Input Manager, uGUI (TextMeshPro yok).
- Assembly'ler:
  - `NexusEternal.Core` (`Assets/_Project/Scripts/Core`) — **saf C#, UnityEngine referansı yok**
    (`noEngineReferences: true`). Ekonomi, seviye, yükseltme, hayatta kalma, idle/offline, kayıt+migration.
  - `NexusEternal.Runtime` (`Scripts/Runtime`) — MonoBehaviour'lar; dünya, oyuncu, düşman, UI.
  - `NexusEternal.Editor` (`Scripts/Editor`) — sahne/ayar hazırlama, Android build (`BuildScript.BuildAndroid`).
  - `NexusEternal.Tests.EditMode` (`Assets/_Project/Tests/EditMode`) — sadece Core'u test eder.
- Sahne/prefab yok: `GameBootstrap` her şeyi koddan kurar. Sahne dosyasını build script üretir.
- Malzemeler `MaterialFactory` ile (Shader.Find kullanma; build'de null dönebilir).
- Kayıt: `SaveData` (JsonUtility uyumlu, sadece public alan). Yeni alan → `SaveData.CurrentVersion++`
  ve `SaveMigrator`'a geçiş adımı + test.
- Enum'lar (`ResourceType`, `UpgradeId`) kayıt dizisi indeksi: **yeni değer sadece sona eklenir.**
- Her MonoBehaviour kendi adını taşıyan dosyada olmalı (Unity kuralı).
- Gereksiz `Update` yok: düşmanlar `EnemyManager`'da tek döngü, UI 0.12 sn'de bir yenilenir, havuzlama var.

## Bu ortamda doğrulama (bulutta Unity editörü yok)
1. Oyun mantığı: `dotnet test ci/CoreTests/CoreTests.csproj` (CI'da otomatik; LangVersion 9 = Unity'nin C#'ı).
2. Proje bütünlüğü: `python3 .claude/skills/unity-csharp-scripting/scripts/check_unity_project.py . --strict`
3. Unity derlemesi + EditMode testleri + APK: GitHub Actions (`.github/workflows/ci.yml`), Unity lisans
   secret'ları tanımlıysa çalışır. Lisans/secret değerlerini asla uydurma veya dosyaya yazma.
4. Runtime koduna dokunduysan Unity API imzalarını `.claude/skills/*` ve Unity 6000.3 dokümanından kontrol et.

## Yapay zekâ araçları (depoya entegre)
- `.claude/skills/unity-*` — awesome-gamedev-agent-skills'ten Unity 6.3 becerileri (Apache-2.0).
- `.claude/agents/*.md` — Claude-Code-Game-Studios ajanları (MIT). Bu ajanlardaki "her dosya için
  kullanıcı onayı al" adımı bu depoda geçerli değil: kullanıcı otonom çalışılmasını istiyor; yalnızca geri
  alınamaz veya gerçekten belirsiz kararlarda sor.

## Kalite kuralları (kullanıcının istemi)
Sahte/işlevsiz buton yok, derlenmeyen kod yok, placeholder'ı bitmiş özellik gibi sunma, değişiklikte
ilişkili sistemleri kontrol et, performansı (60 FPS, düşük-orta Android) gözet, gereksiz bağımlılık ekleme.
