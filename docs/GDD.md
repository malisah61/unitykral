# NEXUS ETERNAL — Oyun Tasarım Belgesi (özet)

## Fikir
Nexus enerjisinin peşindeki bir sibernetik kaşifin gemisi bilinmeyen bir gezegene çakılır.
Oyuncu **hayatta kalır** (oksijen, açlık, can), **açık dünyayı keşfeder**, uzaylılarla **gerçek zamanlı
savaşır**, kaynak toplayıp gemisini **yükseltir**. Toplayıcı drone'lar oyuncu yokken bile çalışır (**idle**).

## Çekirdek döngü
Keşfet → topla/savaş → gemiye dön (oksijen, güvenli bölge) → atölyede yükselt → daha uzağa, daha tehlikeli
bölgelere git → daha değerli kaynak → ...

## Hayatta kalma
| Değer | Azalma | Dolma | Sıfırsa |
|---|---|---|---|
| Oksijen | ~2.5 dk'da biter | Gemi (14 m) ve oksijen gayzerleri (4.5 m) | 6 can/sn |
| Tokluk | ~10 dk'da biter | "YE": 5 Biyokütle → +30 | 2 can/sn |
| Can | Düşman + çevre | Tok ve oksijen varken yavaş yenilenir; seviye atlayınca dolar | Gemide yeniden doğ, taşınan Titanyum/Biyokütlenin %15'i kaybolur |

## Dünya
- Tohumdan prosedürel, sonsuz arazi (32 m parçalar, 5×5 görünür, havuzlu).
- Biyomlar: **Kristal Çölü** (kristal bol), **Işıldayan Orman** (bitki bol), **Kızıl Sırtlar** (titanyum bol).
- Gemiden uzaklaştıkça **tehlike kademesi** artar: düşmanlar güçlenir, kaynaklar cömertleşir.
- Gece-gündüz (7 dk): gece daha çok düşman ve Plazma Canavarı çıkar.
- Gemi çevresi güvenli bölge: düşman giremez.

## Savaş
- Tek aksiyon butonu: yakında düşman varsa saldırır, yoksa kaynağı toplar (basılı tutulabilir).
- Kritik vuruş, saldırı hızı seviyeyle artar. **Atıl** (dash): kısa süre hasar almaz.
- **OTO** modu (idle savaş): joystick boşken en yakın düşmana/kaynağa kendi gider.
- Düşmanlar: Gözcü Drone, Uzaylı Avcı, Plazma Canavarı (gece). Sonraki fazlarda: Cyber Soldier,
  Heavy Mech, Elite Commander, Galactic Overlord (boss).

## İlerleme
- Seviye/XP (1–200), seviye başına can/saldırı/kritik artışı.
- Atölye yükseltmeleri: Plazma Kılıcı, Ekzo Zırh, Oksijen Tankı, Toplayıcı Drone (idle), Kuantum Ekstraktör.
- Kaynaklar: Kredi, Titanyum, Biyokütle, Nexus Kristali.
- Çevrimdışı kazanç: en fazla 8 saat, %50 verim, saat geri alma koruması.

## Yol haritası (istemdeki fazların uyarlaması)
1. **Temel (bu sürüm):** proje, mimari, açık dünya, hareket, savaş, toplama, hayatta kalma, XP, yükseltme, idle, kayıt, CI.
2. **Savaş:** 4 aktif yetenek + ultimate, menzilli silah, element hasarı, düşman zırhı, boss (Galactic Overlord).
3. **RPG:** ekipman (8 yuva, 7 nadirlik), rastgele özellikli loot, envanter, birleştirme.
4. **Hayatta kalma+:** üretim (crafting), üs kurma, oksijen boruları, sıcaklık/fırtına olayları.
5. **İlerleme:** teknoloji ağacı (8 dal), galaksiler/gezegenler, görevler ve başarımlar, Nexus Rebirth (prestige).
6. **Cila:** gerçek 3D modeller/animasyonlar, VFX, ses ve müzik, grafik kalite ayarı, ana menü ve ayarlar.
7. **Yayın:** imzalı AAB, Google Play hazırlığı.
