# Handoff

Projenin **şu anki durumu, açık işler ve nereden devam edileceği**. Tek dosyadır, her oturum sonunda güncellenir; eski oturumların ayrıntısı git geçmişindedir. Nasıl yapılır sorularının yanıtı `Docs/EkipRehberi.md`'de.

_Son güncelleme: 3 Aralık 2026_

## Durum özeti

- **İçerik:** 6 ülke × 3 yemek = 18 seviye. Ülkeler sırayla açılıyor: Türkiye → İtalya → Hindistan → Fas → Meksika → Arjantin. Okyanusya boş.
- **Engeller (ülke başına bir tane):** Türkiye engelsiz · İtalya Kirli tezgâh · Hindistan Streç film · Fas Küf · Meksika Buz kalıbı · Arjantin Taşan tencere. Her ülkenin 1. yemeği engelsiz, sonraki ikisi artan desenle.
- **Zorluk:** Simülatörde Uzman botun kalan hamlesi ve testere dişi hedef tablosu (`DifficultyCurve`) hazır; 18 seviyenin hamle ayarı henüz yapılmadı.
- **Akış:** Seviye bitince **Devam** son ülkenin listesini açar ya da uçakla sıradaki ülkeye götürür.
- **Görseller:** Menü küresi ve Mantı tabağı gerçek 3D model; Yoğurt taşı 3D model; Hamur, Kıyma, Domates(Salça) taşları 2D görsel (deneme). Diğerleri yer tutucu. Sesler bekleniyor.
- **Testler:** 106 EditMode testinin hepsi geçiyor.

## Son yapılanlar (3 Aralık 2026, 2. oturum)

- **Yeni 3D menü küresi:** Referans `Dünya.jpeg` (yalnızca küre ve kıtalar). `Tools/Blender/globe_generator.py` Natural Earth 110m ülke verisinden küreyi kurar: pürüzsüz okyanus, okyanustan kabarık kıtalar, altın kıyı kenarı, biyom renkleri (yeşil, açık yeşil, kum, savan, kar, dağ), dalgalı Sahra sınırı ve Kalahari lekesi. Çıktı `Models/Globe3D/Globe3D.fbx`, malzemeler `Materials/Globe3D/Globe_*` (toon, yansıma kapalı). `MainMenu` sahnesinde eski okyanus ve kıta şekilleri **silinmedi, kapatıldı**; yeni parçalar `New3D_*` adıyla ilgili `Continent_*` objelerinin altında (parlama ve seçim aynen çalışıyor). Antarktika `Continents` altında, kıta objesi yok. Türkiye Avrupa'ya, Rusya/Kazakistan'ın 60°D doğusu Asya'ya sayılır.
- **Mantı tabağı ve Yoğurt taşı (kullanıcının .blend'leri):** `Tools/Blender/export_collection_fbx.py` ile FBX'e çevrildi (`Models/Food3D`). Tabak katmanları `Manti3D_Layer1/2/3`: 40 mantı tanesi Hamur ile tek tek belirir, yoğurt sosu Yoğurt ile büyür, kırmızı sos ve yeşillik kazanınca gelir. Yoğurt taşı `Tile3D_Yogurt`. Mantı hamuru Blender'da gri olduğu için krem renk verildi.
- **2D taş denemesi:** Hamur, Kıyma, Domates (Salça yerine) görsellerinin arka planı silinip taş yapıldı (`Textures/Test2D`, `Prefabs/Test2D`). Taş arkasına renkli kare denendi, kullanıcı beğenmedi, kaldırıldı. Tabakta 2D mantı resmi de denendi, beğenilmedi, 3D modele geçildi.

## Önceki oturum (3 Aralık 2026)

- **Eğri araçları ve dört engel** (commit 808ff04): ayrıntı commit mesajında ve `EkipRehberi`'nde (engeller rehbere henüz eklenmedi).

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
- **Küf:** Temizlenince taş normale döner (patlamaz). Yayılma 2–3 hamlede bir; yalnızca Fas'ta.
- **Eğri ve engeller:** Testere dişi (ülkenin 3. yemeği belirgin zor, yeni ülkenin 1. yemeği biraz kolay); ayar hamle sayısıyla. Her ülke bir engel getirir (dağılım Durum özetinde).
- **Görsel stil:** Taşın arkasında renkli kare istenmiyor. Menü küresi referansı `Dünya.jpeg`: kabarık, belirgin kıtalar ve altın kıyı; okyanus pürüzsüz, parlama yok.
- **Devam / Menü:** İkisi de var. Devam akıllı dönüş, Menü ve Pause › Ana Menü düz küre ekranı. Uygulama açılışı her zaman küreyle başlar (son ülke kayda yazılmıyor).
- **Metinler:** Oyuncu okumaz, oynar. Oyun içi metinler 1–2 kısa cümle.
- **Font:** Baloo 2 (Fredoka'da Ş, Ğ, İ yok).
- **Çalışma düzeni:** Her adımdan önce plan sunulup onay alınır. Rehber, handoff ve commit oturum sonunda, kullanıcı isteyince yapılır. Token tasarrufu: test sonucu özetle okunur, az ekran görüntüsü, her iş için yeni oturum.

## Açık işler (öncelik sırasıyla)

1. **18 seviyenin hamle ayarı.** Testere dişi eğriye göre, hedef yerine hamle sayısıyla; Uzman botun kalan hamlesi de hedeflenir. Bulgu: tablodaki Uzman kalan hamle hedefleri (1–7) gerçekçi değil, bot 9–13 kalanla bitiriyor; ayar sırasında tablo da gözden geçirilmeli.
2. **Görsel işler (bu oturumdan kalan):** Orta Doğu/Arabistan kum sınırları hâlâ düz (Sahra gibi dalgalı yapılabilir). Kıyılar hafif tırtıklı. Kapatılmış eski küre objeleri beğeni kesinleşince silinebilir. Kıyma ve Hamur taşları için de 3D model gelirse 2D denemenin yerine geçer. Mantı tabağı eskisinden biraz küçük. Yeni engeller (buz, tencere, film, leke) oyunda görsel olarak tam denenmedi.
3. **Gerçek oyuncu testi.** Denge botlara göre; küflü seviyeler ve uçak akışı cihazda oynanmalı. "Devam" yolu gerçek kazanışla uçtan uca denenmedi (menü "Devam" ile yeniden yüklenerek denendi).
4. **Bilgi Kartı metinleri:** Kısaltılmış metinlerin kartta görünümü ekranda kontrol edilmedi; İtalya, Meksika, Hindistan, Fas, Arjantin metinleri editoryal kontrol bekliyor.
5. **Cihaz testi.** Bloom/DoF'un mobil maliyeti ölçülmedi. TMP'nin ilk karede blok gösterme aksaklığı cihazda kontrol edilmeli.
6. **Gerçek modeller gelince:** hedef ikonları, Samosa tabak katmanı, küre iğne/minyatürleri, uçak modeli (`PlaneFlight.plane`), küf kaplaması; dama deseni yalnızca 8×8'e uyuyor.
7. **Diğer:** Sesler (küf için `MoldClean`/`MoldSpread` yuvaları dahil), şef rig'i, Android build ayarları, Tarifler ve Harita sekmeleri, şirket adı.

## Dikkat

- **Commit dışında bekleyenler:** Repo kökündeki GDD v2.0 PDF'inin ve iki WhatsApp referans görselinin silinmesi; takip dışı kaynak dosyalar `Dunya_Mutfagi_GDD_v1.2.docx`, `Mantı.blend`, `Yoğurt.blend`, `Dünya.jpeg`, `Domates/Hamur/Kıyma/Mantı/Yoğurt.jpeg`. Kullanıcının kararı bekleniyor (oyunda kullanılan hâlleri `Assets` altında).
- **Blender:** `C:/Program Files/Blender Foundation/Blender 5.3/blender.exe`. Küreyi yeniden üretince Unity'de FBX'i yeniden içe aktarmak yeter; yeni bir malzeme eklenirse `Globe_<Ad>` malzemesi oluşturulup importer'da eşlenmeli ve sahnedeki `New3D_*` renderer'larının malzeme listesi FBX'ten yeniden kopyalanmalı. Python sistemde yok; Blender'ın kendi Python'u kullanılıyor.
- **Küre yönü:** `WorldData.LatLonToDirection` ile eşleşir; betikteki `ux=-v.x` satırı FBX'in X aynalamasını düzeltir, değiştirilmemeli. TMP font atlas değişiklikleri (`Baloo2 SDF`, `NotoSansMath SDF`) dinamik atlas gürültüsü olabilir.
- **Unity AI Assistant paketi** (`com.unity.ai.assistant`) aboneliksiz olduğu için konsola "NoSubscription" yazıyor; kullanılmıyorsa kaldırılabilir (önce bağımlılık kontrolü).
- **Unity CLI** 1.1.0 → 1.3.0 güncellemesi kullanıcı onayı bekliyor.
- **Simülatörün güncelliği:** `BoardController` akışı (takas, kombo, zincirleme, küf) değişirse `BalanceSimulator` da güncellenmeli. Küf kuralları `MoldRules`'ta ortak.
- **Mesh boyutu tuzağı:** `Resources.GetBuiltinResource<Mesh>("Cylinder.fbx")` iki kat büyük silindir döndürür; `GameObject.CreatePrimitive` kullanın.

## Nereden devam edilir

- **Yeni oturumda:** Kullanıcıya önce görsel işlere mi (küre, modeller) yoksa 18 seviyenin hamle ayarına mı devam edileceği sorulmalı. `EkipRehberi` dört yeni engel ve 3D model aktarımı için henüz güncellenmedi.
- **Yeni engel eklerken:** Küfün izlediği yol: kurallar + testler (`MoldRules` gibi saf sınıf) → görsel (`Tile`) → `LevelData` alanları → simülatör → seviyelere dağıtım ve eğriye oturtma (`EkipRehberi` 4.5).
- **Yeni ülke ya da seviye:** `EkipRehberi` 4.1; iğne adı `Pin_<Ülke>` olmalı (uçak inişi bunu arar).
