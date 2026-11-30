# Handoff

Projenin **şu anki durumu, açık işler ve nereden devam edileceği**. Tek dosyadır, her oturum sonunda güncellenir; eski oturumların ayrıntısı git geçmişindedir. Nasıl yapılır sorularının yanıtı `Docs/EkipRehberi.md`'de.

_Son güncelleme: 1 Aralık 2026_

## Durum özeti

- **İçerik:** 6 ülke × 3 yemek = 18 seviye. Ülkeler sırayla açılıyor: Türkiye → İtalya → Hindistan → Fas → Meksika → Arjantin. Okyanusya boş.
- **Zorluk:** Açılış sırasında sürekli artıyor. Rastgele bot %93'ten (Mantı) %40'a (Milanesa Napolitana) iniyor; Uzman bot her seviyede %99–100 (tablo: `EkipRehberi` 4.2).
- **Görseller:** Taşlar, tahta, ışık ve arayüz yer tutucu ama tutarlı bir çizgi film görünümünde. Gerçek 3D modeller, sesler ve efektler bekleniyor.
- **Testler:** 40 EditMode testinin hepsi geçiyor.

## Son yapılanlar (30 Kasım – 1 Aralık 2026)

| Commit | İçerik |
|---|---|
| `e5f846f` | **Taş görünümü.** `ToonRim` shader, 8 taşın yer tutucu prefab'ı, `Mesh_LowSphere` (tahta ~172 binden ~53 bin üçgene). |
| `797a32c` | **Juice.** Kombo yazıları, ekran sarsıntısı, sayaç zıplamaları, son 5 hamlede nabız, panel ve buton animasyonları, sahne kararması. |
| `c2bb443` | **Arayüz, ışık, içerik.** Ayrıntılar aşağıda. |
| `bbbe76b` | **Küre simgeleri.** Hindistan, Fas ve Arjantin için kürede iğne ve minyatür yemek (Samosa, tajin, Empanada). |
| `3e632bf` | **Denge.** Simülatör aracı ve 18 seviyelik tek zorluk eğrisi. |

`c2bb443` içeriği:
- **Yazılar:** TextMeshPro ve Baloo 2; sembol yedeği Noto Sans Math (ikisi de OFL).
- **Arayüz ve ışık:** Yuvarlak köşeli arayüz, sıcak ortam ışığı ve post-processing.
- **Tahta ve ikonlar:** Yuvarlak köşeli ahşap tahta (8×8 dama deseni). Hedef ikonları taşların kendi şekliyle.
- **İçerik:** Hindistan, Fas ve Arjantin (3'er yemek).
- **İlerleme:** Ülke kilidi; kilitli satırlar okunur hale geldi.

`3e632bf` içeriği:
- **Simülatör:** `Dunya Mutfagi › Denge Simülasyonu` editör aracı, `BoardController` akışının kopyası.
- **Eğri:** 18 seviyenin yalnızca hedef adetleri yeniden ayarlandı, hamleler aynı.

## Alınan kararlar

- **İçerik kapsamı:** 6 ülke × 3 yemek. Yeni ülkeleri ve yemekleri Claude seçti, kullanıcı onayladı. Yalnızca GDD v2.0'daki 8 ortak taş kullanılıyor; ülke başına 10 yemeğe genişleme MVP sonrasına kaldı.
- **Açılış sırası:** Kullanıcının isteğiyle önce Türkiye, sonra Avrupa'daki diğer ülke, sonra diğer kıtalar. Kıta sırası `World.asset`'teki listeden gelir ve değiştirilebilir.
- **Eski kayıtlar:** İçinde zaten tamamlanmış tarif olan ülke kilitlenmez. Kural kesin olsun istenirse bu istisna kaldırılabilir.
- **Zorluk:** Her ülkede baştan başlayan eğri yerine, oyun boyunca tek ve sürekli artan bir eğri. Uçlar ve 22 hamleli seviyelerde hamle azaltmak ileride tartışılabilir.
- **Font:** Fredoka bırakıldı, çünkü Ş, Ğ ve İ harfleri yok; yerine Baloo 2 geldi.
- **Tahta sapı:** Eklenmedi; ekranda yer yok.
- **Simülatör repoda kalacak:** Önceki simülatör geçici klasörde kaybolmuştu.
- **Çalışma düzeni:** Her adımdan önce plan sunulup onay alınır. Rehber, handoff ve commit oturum sonunda, kullanıcı isteyince topluca yapılır.

## Açık işler (öncelik sırasıyla)

1. **Gerçek oyuncu testi.** Denge botlara göre ayarlandı. Uzman bot her seviyeyi 8–13 hamle artırarak kazanıyor; iyi oyuncu için oyun kolay kalabilir. Cihazda oynanarak eğrinin uçları gözden geçirilmeli.
2. **Bilgi Kartı metinleri.** İtalya, Meksika, Hindistan, Fas ve Arjantin metinleri editoryal kontrol bekliyor. Milanesa Napolitana'nın adının kökeni "anlatılır" düzeyinde.
3. **Cihaz testi.** Bloom ve DoF'un mobil maliyeti ölçülmedi. TMP'nin ilk karede blok gösterme aksaklığı editörde bir kez görüldü; cihazda kontrol edilmeli.
4. **Gerçek modeller gelince.**
   - Hedef ikonları yeniden üretilmeli.
   - Samosa tabak katmanı üçgen olmalı.
   - Kürede iğne ve minyatürler elle eklenmeli.
   - Tahtanın dama deseni yalnızca 8×8 tahtaya uyuyor.
5. **Diğer:** `EkipRehberi` 6. bölüm. Sesler, efektler, şef rig'i, Android build ayarları, Tarifler ve Harita sekmeleri, şirket adı.

## Dikkat

- **`Assets/_Project/Fonts/Fredoka.ttf` ve `.meta`:** Repoda değil ve kullanılmıyor. Unity kilitlediği için silinemedi; Unity kapatıldıktan sonra silinmeli.
- **Commit dışında bekleyenler:** Repo kökündeki GDD v2.0 PDF'inin silinmesi ve `Dunya_Mutfagi_GDD_v1.2.docx`. Kullanıcının kararı bekleniyor.
- **Kayıt:** Oyun kaydı kullanıcının isteğiyle sıfırlandı (200 altın, eğitim baştan). Eski kaydın kalıcı bir yedeği yok.
- **Simülatörün güncelliği:** `BoardController` akışı değişirse (takas, kombo, zincirleme, toplama sayımı) `BalanceSimulator` da güncellenmeli.
- **Mesh boyutu tuzağı:** `Resources.GetBuiltinResource<Mesh>("Cylinder.fbx")` iki kat büyük silindir döndürür. Kodla primitif üretirken `GameObject.CreatePrimitive` kullanın.

## Nereden devam edilir

- **Denge:** Oyunu baştan oynayıp eğrinin hissini kontrol edin. Gerekirse simülatör penceresinde hamle değerlerini deneyip `LevelData` hedeflerini ayarlayın.
- **Yeni ülke ya da seviye:** `EkipRehberi` 4.1'i izleyin.
  - Seviyeyi `World.asset`'te açılmasını istediğiniz sıraya koyun.
  - Simülatörle bir önceki seviyeden kolay olmadığını kontrol edin.
  - Kürede iğne ve minyatürü elle ekleyin (`EkipRehberi` 2.5).
- **Sıradaki büyük işler:** 3D artist modellerinin bağlanması (`EkipRehberi` 2. bölüm), sesler ve efektler, Android build ayarları.
