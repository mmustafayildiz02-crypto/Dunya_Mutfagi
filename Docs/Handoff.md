# Handoff

Projenin **şu anki durumu, açık işler ve nereden devam edileceği**. Tek dosyadır, her oturum sonunda güncellenir; eski oturumların ayrıntısı git geçmişindedir. Nasıl yapılır sorularının yanıtı `Docs/EkipRehberi.md`'de.

_Son güncelleme: 3 Aralık 2026_

## Durum özeti

- **İçerik:** 6 ülke × 3 yemek = 18 seviye. Ülkeler sırayla açılıyor: Türkiye → İtalya → Hindistan → Fas → Meksika → Arjantin. Okyanusya boş.
- **Engel:** Küf, 11. seviyeden (Harira) itibaren var; ilk 10 seviye engelsiz.
- **Zorluk:** Açılış sırasında sürekli artıyor. Rastgele bot %93'ten (Mantı) %40'a (Milanesa Napolitana) iniyor; Uzman bot her seviyede %99–100 (tablo: `EkipRehberi` 4.2).
- **Akış:** Seviye bitince **Devam** son ülkenin listesini açar ya da uçakla sıradaki ülkeye götürür.
- **Görseller:** Taşlar, tahta, uçak, küf ve arayüz yer tutucu ama tutarlı. Gerçek 3D modeller ve sesler bekleniyor.
- **Testler:** 60 EditMode testinin hepsi geçiyor.

## Son yapılanlar (3 Aralık 2026)

- **Fas dokunma hatası:** Fas'a dokununca Avrupa açılıyordu (Fas, Avrupa merkezine Afrika merkezinden yakın). Artık bir ülke iğnesine yakın dokunuş o ülkenin kıtasını açıyor; kürenin ortasındaki kıtayı parlatma da aynı kuralla çalışıyor (`GlobeController`).
- **Devam + uçak yolculuğu:** Sonuç panelinde TEKRAR / DEVAM / MENÜ. Ülke bittiyse uçak kesik çizgili rotayla sıradaki bitmemiş ülkeye uçar, iğne zıplar, liste açılır (`JourneyPlanner`, `PlaneFlight`).
- **Küf engeli:** Kurallar `MoldRules` (oyun ve simülatör ortak), kaplama ve efektler, ilk karşılaşmada tek satırlık ipucu. Küflü 8 seviyenin hedefleri simülatörle düşürülüp eski eğriye oturtuldu.
- **Kısa metinler:** 18 Bilgi Kartı metni 1–2 cümleye (70–100 karakter) indi.
- **Kayıt:** Kullanıcının isteğiyle sıfırlandı; o anki kaydın yedeği geçici klasöre alındı (kalıcı değil).

## Alınan kararlar

- **İçerik kapsamı:** 6 ülke × 3 yemek. Yalnızca GDD v2.0'daki 8 ortak taş kullanılıyor; ülke başına 10 yemeğe genişleme MVP sonrasına kaldı.
- **Açılış sırası:** Önce Türkiye, sonra Avrupa'daki diğer ülke, sonra diğer kıtalar (`World.asset` listesi).
- **Eski kayıtlar:** İçinde zaten tamamlanmış tarif olan ülke kilitlenmez.
- **Zorluk:** Tek ve sürekli artan eğri. Engeller eğriyi bozmamalı: engel eklenen seviyenin hedefleri, Rastgele bot oranı eskisi kadar kalacak şekilde düşürülür.
- **Küf:** Temizlenince taş normale döner (patlamaz). Yayılma 2–3 hamlede bir; ilk 10 seviyede yok.
- **Devam / Menü:** İkisi de var. Devam akıllı dönüş, Menü ve Pause › Ana Menü düz küre ekranı. Uygulama açılışı her zaman küreyle başlar (son ülke kayda yazılmıyor).
- **Metinler:** Oyuncu okumaz, oynar. Oyun içi metinler 1–2 kısa cümle.
- **Font:** Baloo 2 (Fredoka'da Ş, Ğ, İ yok).
- **Çalışma düzeni:** Her adımdan önce plan sunulup onay alınır. Rehber, handoff ve commit oturum sonunda, kullanıcı isteyince yapılır. Token tasarrufu: test sonucu özetle okunur, az ekran görüntüsü, her iş için yeni oturum.

## Açık işler (öncelik sırasıyla)

1. **Zorluk eğrisi yeniden tasarımı (konuşuldu, karar bekliyor).** Öneri:
   - Testere dişi: her ülkenin 3. yemeği belirgin zor, yeni ülkenin 1. yemeği biraz kolay.
   - Zorluğu hedef yerine hamle sayısıyla ayarlamak ve Uzman botun kalan hamlesini de hedeflemek (iyi oyuncu için gerginlik).
   - İsteğe bağlı: seviye başına deneme sayacı (gerçek oyuncu verisi).
2. **Yeni engeller (konuşuldu, karar bekliyor).** Öneriler: Streç film (kaydırılamaz ama eşleşir), Buz kalıbı (1–2 kat), Kirli tezgâh (zemin + yeni hedef türü), Taşan tencere (sayaçlı, taşarsa −3 hamle), Kavanoz (düşüşü bloklar, en zor). Önerilen yön: her ülke yeni bir engel getirsin; başlangıç Streç film + Taşan tencere. Eğri tasarımıyla birlikte planlanmalı.
3. **Gerçek oyuncu testi.** Denge botlara göre; küflü seviyeler ve uçak akışı cihazda oynanmalı. "Devam" yolu gerçek kazanışla uçtan uca denenmedi (menü "Devam" ile yeniden yüklenerek denendi).
4. **Bilgi Kartı metinleri:** Kısaltılmış metinlerin kartta görünümü ekranda kontrol edilmedi; İtalya, Meksika, Hindistan, Fas, Arjantin metinleri editoryal kontrol bekliyor.
5. **Cihaz testi.** Bloom/DoF'un mobil maliyeti ölçülmedi. TMP'nin ilk karede blok gösterme aksaklığı cihazda kontrol edilmeli.
6. **Gerçek modeller gelince:** hedef ikonları, Samosa tabak katmanı, küre iğne/minyatürleri, uçak modeli (`PlaneFlight.plane`), küf kaplaması; dama deseni yalnızca 8×8'e uyuyor.
7. **Diğer:** Sesler (küf için `MoldClean`/`MoldSpread` yuvaları dahil), şef rig'i, Android build ayarları, Tarifler ve Harita sekmeleri, şirket adı.

## Dikkat

- **Commit dışında bekleyenler:** Repo kökündeki GDD v2.0 PDF'inin ve iki WhatsApp referans görselinin silinmesi; `Dunya_Mutfagi_GDD_v1.2.docx`, `Kıyma.jpeg`, `Yoğurt.jpeg` (takip dışı). Kullanıcının kararı bekleniyor. TMP font atlas değişiklikleri (`Baloo2 SDF`, `NotoSansMath SDF`) dinamik atlas gürültüsü olabilir.
- **Unity AI Assistant paketi** (`com.unity.ai.assistant`) aboneliksiz olduğu için konsola "NoSubscription" yazıyor; kullanılmıyorsa kaldırılabilir (önce bağımlılık kontrolü).
- **Unity CLI** 1.1.0 → 1.3.0 güncellemesi kullanıcı onayı bekliyor.
- **Simülatörün güncelliği:** `BoardController` akışı (takas, kombo, zincirleme, küf) değişirse `BalanceSimulator` da güncellenmeli. Küf kuralları `MoldRules`'ta ortak.
- **Mesh boyutu tuzağı:** `Resources.GetBuiltinResource<Mesh>("Cylinder.fbx")` iki kat büyük silindir döndürür; `GameObject.CreatePrimitive` kullanın.

## Nereden devam edilir

- **Yeni oturumda:** Açık iş 1 ve 2 birlikte planlanacak (eğri + engeller). Önce kullanıcıya hangi engellerle ve hangi eğri yaklaşımıyla başlanacağı sorulmalı.
- **Yeni engel eklerken:** Küfün izlediği yol: kurallar + testler (`MoldRules` gibi saf sınıf) → görsel (`Tile`) → `LevelData` alanları → simülatör → seviyelere dağıtım ve eğriye oturtma (`EkipRehberi` 4.5).
- **Yeni ülke ya da seviye:** `EkipRehberi` 4.1; iğne adı `Pin_<Ülke>` olmalı (uçak inişi bunu arar).
