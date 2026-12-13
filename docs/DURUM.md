# Proje durumu

## v0.1 — Faz 1: Temel (2026-12-13)

### Tamamlanan
- Unity 6000.3.29f1 proje iskeleti, 4 assembly (Core / Runtime / Editor / Tests)
- Prosedürel açık dünya: sonsuz arazi parçaları, 3 biyom, tehlike kademesi, sis, gece-gündüz
- Kaza yapmış gemi üssü: oksijen bölgesi, güvenli bölge, yeniden doğma
- Üçüncü şahıs karakter: joystick, kamera döndürme, dash
- Savaş: tek aksiyon butonu, kritik vuruş, hasar sayıları; 3 düşman türü ve yapay zekâsı (havuzlu)
- Toplama: Titanyum kayası, uzaylı bitkisi, Nexus kristali (150 sn sonra yeniden çıkar)
- Hayatta kalma: oksijen, tokluk, can; ölüm cezası
- XP/seviye, 5 yükseltmeli atölye, toplayıcı drone (idle), OTO savaş modu
- Çevrimdışı kazanç (8 saat sınır, %50 verim, saat geri alma koruması)
- Güvenli JSON kayıt (geçici dosya + yedek), sürümleme ve migration, arka plana geçince kayıt
- CI: lisanssız Core testleri, proje bütünlüğü kontrolü, lisans varsa Unity testleri + Android APK

### Test
- 21 NUnit testi (Core). Unity'siz CI işinde koşar.
- Unity derlemesi ve APK: Unity lisans secret'ları eklenene kadar doğrulanamadı.

### Bilinen eksikler / riskler
- Görseller primitive (kutu/küre) tabanlı prototip; gerçek modeller Faz 6'da.
- Unity runtime kodu bu ortamda derlenemedi (bulutta Unity editörü yok) — ilk lisanslı CI çalışmasında kontrol edilecek.
- Saati ileri alma hilesi sadece 8 saat sınırıyla sınırlanıyor (sunucu saati yok).
- Ana menü ve ayarlar ekranı henüz yok (oyun doğrudan açılır).

### Sonraki hedef (Faz 2 — Savaş)
4 aktif yetenek + ultimate, menzilli Plazma Tüfeği, element hasarı, düşman zırhı, ilk boss.
