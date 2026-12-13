# NEXUS ETERNAL

Unity ile yapılan **açık dünya hayatta kalma + idle RPG** mobil oyunu (Android). Gemin yabancı bir gezegene
çakıldı: oksijenini ve tokluğunu koru, kaynak topla, uzaylılarla savaş, gemini yükselt. Drone'ların sen
yokken bile çalışır.

- Tasarım: [docs/GDD.md](docs/GDD.md) · Durum: [docs/DURUM.md](docs/DURUM.md) · Claude kuralları: [CLAUDE.md](CLAUDE.md)

## Oynanış (prototip v0.1)
| Kontrol (telefon) | Klavye (editör) | İşlev |
|---|---|---|
| Sol joystick | WASD | Yürü |
| Sağda parmak kaydır | Q/E, sağ fare | Kamerayı döndür |
| SALDIR / TOPLA (basılı tut) | Space | Yakındaki düşmana saldır, yoksa kaynağı topla |
| ATIL | Shift | Dash, kısa süre hasar almazsın |
| YE | F | 5 Biyokütle → +30 tokluk |
| OTO | T | Otomatik savaş/toplama (idle mod) |
| ATÖLYE | — | Yükseltmeler |

## Proje yapısı
```
Assets/_Project/
  Scripts/Core/      saf C# oyun mantığı (Unity'siz test edilir)
  Scripts/Runtime/   dünya, oyuncu, düşman, arayüz (MonoBehaviour)
  Scripts/Editor/    sahne/ayar hazırlama + Android build script
  Tests/EditMode/    NUnit testleri
ci/CoreTests/        Core'u Unity lisansı olmadan derleyip test eden .NET projesi
.claude/             Unity becerileri ve oyun stüdyosu ajanları (Claude için)
.github/workflows/   CI: testler + Android APK
```

## Bilgisayarda açmak
1. Unity Hub → Unity **6000.3.29f1** kur (Android Build Support + OpenJDK + SDK/NDK ile).
2. Hub → Add → bu klasör. İlk açılışta `Main.unity` sahnesi ve ayarlar otomatik hazırlanır
   (elle: menü **Nexus Eternal → Projeyi Hazırla**).
3. Play'e bas. APK için: **Nexus Eternal → Android APK Build**.

## APK build için Unity lisansı (GitHub Actions)
Bulutta Unity ancak lisansla çalışır. Repo → Settings → Secrets and variables → Actions → şu secret'lar:

| Secret | Değer |
|---|---|
| `UNITY_EMAIL` | Unity hesabı e-postası |
| `UNITY_PASSWORD` | Unity hesabı şifresi |
| `UNITY_LICENSE` | Unity Personal: `Unity_lic.ulf` dosyasının **içeriği** (bir kez Unity Hub ile giriş yapılan bilgisayarda oluşur: Windows `C:\ProgramData\Unity\Unity_lic.ulf`) |
| `UNITY_SERIAL` | Sadece Pro/Plus lisans varsa (o zaman `UNITY_LICENSE` gerekmez) |

Secret'lar yokken CI yine çalışır: oyun mantığı testleri + proje kontrolü yeşil olur, Unity adımları uyarıyla atlanır.
Secret'lar eklenince her push'ta APK, Actions sayfasında **NexusEternal-Android** artifact'ı olarak çıkar.

## Entegre edilen yapay zekâ repoları
| Repo | Durum |
|---|---|
| gamedev-skills/awesome-gamedev-agent-skills | 8 Unity becerisi `.claude/skills/` altında; proje kontrol script'i CI'da çalışıyor |
| Donchitos/Claude-Code-Game-Studios | 11 ajan `.claude/agents/` altında (Unity uzmanı, oynanış/AI programcısı, ekonomi/sistem tasarımcısı, QA…) |
| CoplayDev/unity-mcp | Bilgisayarında Unity editörü açıkken işe yarar; bulut ortamında kullanılamaz |
| ahujasid/mcp-for-blender, arjun988/blender-skills, microsoft/TRELLIS.2 | Faz 6 (gerçek 3D modeller) için aday; TRELLIS 24 GB GPU ister |
| ACE-Music/ACE-Step-1.5 | Faz 6 (müzik) için aday |
| godot, godogen, godot-ai, three.js, phaser, rapier, threejs-game-skills, Unreal skills, playwright | Başka motor/web için; Unity projesinde kullanılmadı |

Lisanslar: becerilerin Apache-2.0, ajanların MIT lisans dosyaları kendi klasörlerinde.
