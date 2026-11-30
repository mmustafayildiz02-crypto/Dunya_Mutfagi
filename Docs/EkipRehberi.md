# Dünya Mutfağı Match-3: Ekip Rehberi

Bu rehber, oyunun mevcut halini (6 ülke × 3 yemek, 3D küre ve menü) ve her ekip üyesinin kendi işini projeye nasıl bağlayacağını anlatır. Tasarımın kaynağı GDD v2.0'dır; içerik kapsamı için `Dunya_Mutfagi_GDD_v1.2.docx`. Son oturumun özeti: `Docs/Handoff_2026-11-30.md`.

> **Kısaca:** Kod tarafı hazır, görsel ve ses tarafı yer tutucu. Gerçek içerik çoğunlukla **Inspector'dan, kod yazmadan** takılır: model prefab'ları, efekt prefab'ları, ses klipleri ve denge değerleri.

---

## 1. Genel bakış

### Sahneler ve akış

| Sahne | Build sırası | İçerik |
|---|---|---|
| `Assets/_Project/Scenes/MainMenu.unity` | 0 | 3D küre, kıta → ülke (pasaport) → yemek → Bilgi Kartı → OYNA, mağaza, ayarlar |
| `Assets/_Project/Scenes/Game.unity` | 1 | Şef + aşamalı tabak (üst), 8×8 kesme tahtası (alt), üst bar, paneller |

Akış: `MainMenu` → (OYNA) → `Game` → (sonuç paneli MENÜ veya Pause → ANA MENÜ) → `MainMenu`.
`Game` sahnesi doğrudan açılırsa, `Board` objesindeki Inspector seviyesiyle (Mantı) oynanır.

### Klasör yapısı

```
Assets/_Project/
  Scenes/            MainMenu, Game
  Scripts/           Oyun kodu (DunyaMutfagi.asmdef)
    Core/            Board, eşleşme, güçlendiriciler, taşlar, ipucu (saf mantık + görsel)
    Data/            ScriptableObject tanımları (Ingredient, Level, Dish, World, Economy, Audio, Vfx)
    Gameplay/        Seviye oturumu, pause, ipucu, eğitim
    Kitchen/         Şef, tabak, tabağa uçan parçalar
    Menu/            Küre, ana menü arayüzü, mağaza
    UI/              Oyun içi arayüz, safe area, pause/ayarlar
    Audio/ Vfx/      Ses ve efekt yöneticileri
    Economy/ Save/   Altın, can, ilerleme ve JSON kayıt
    Flow/            Sahne geçişleri
    Editor/          Editör menüsü (DunyaMutfagi.Editor.asmdef)
  ScriptableObjects/ Ingredients/, Levels/, Dishes/, World.asset
  Resources/         EconomyConfig, AudioLibrary, VfxLibrary, PowerUpLibrary  (kodun yüklediği global ayarlar)
  Animations/Chef/   Chef.controller ve şef klipleri
  Prefabs/           Dishes/ (tabak katmanları), Tiles/ (taş yer tutucuları), Vfx/ (yer tutucu efektler)
  Materials/         Placeholders/ (yer tutucu materyaller), Toon/ (taş materyalleri), tahta, gölge, gökyüzü
  Models/Placeholders/  Kodla üretilmiş mesh'ler (taşlar, Mesh_LowSphere, Mesh_CuttingBoard)
  Shaders/           ToonRim.shader (URP)
  Textures/          T_CuttingBoard.png (ahşap + 8×8 dama)
  Fonts/             Baloo 2 + Noto Sans Math (OFL), TMP font asset'leri, Presets/ (kenar çizgili materyaller)
  UI/                Sprites/RoundedRect.png, Icons/Icon_<malzeme>.png
  Rendering/         VP_Game.asset, VP_Menu.asset (post-processing)
  Tests/EditMode/    Birim testleri (DunyaMutfagi.Tests.asmdef)
```

### Kim neyi değiştirir?

| Ne | Nerede | Kim |
|---|---|---|
| 3D modeller | `IngredientData.modelPrefab`, `DishData` katmanları, sahnedeki yer tutucular | 3D Artist |
| Efektler, UI görselleri, ışık | `Resources/VfxLibrary`, sahnedeki UI objeleri, `Rendering/VP_Game` | UI/Tech Artist |
| Denge, seviyeler, metinler, sesler | `LevelData`, `World.asset`, `Resources/EconomyConfig`, `Resources/AudioLibrary` | Game Designer |
| Kod | `Scripts/` | Programcı |

---

## 2. 3D Artist

Genel kurallar (GDD 2 ve 8):
- Stil chunky, parlak, yarı çizgi film. Mümkün olduğunca ortak bir renk paleti ya da doku atlası kullanın (draw call sayısı düşük kalsın).
- Ölçek: **1 Unity birimi = 1 tahta hücresi.**
- Kamera tahtaya **−Z tarafından** bakar. Modelin ön yüzü kameraya, yani −Z'ye dönük olmalı. FBX'te ön yüz +Z ise prefab'da Y ekseninde 180° döndürün.

### 2.1 Malzeme taşları (Hamur, Kıyma, Yoğurt, Salça…)
- Model **1×1×1 kutuya sığmalı**, pivot **geometrik merkezde** olmalı (GDD 8.B). Tahta hücreleri 1 birim; taşlar arasında boşluk kalsın diye ~0,8 genişlik iyi durur.
- Taşın arka yüzü tahta yüzeyine dayanır: yerel **z = +0,2** (`Tile.SurfaceZ`). Derinliği ~0,4 olan bir model tam oturur.
- **Bağlama:** `ScriptableObjects/Ingredients/Ingredient_*.asset` dosyasındaki `modelPrefab` alanına prefab'ı sürükleyin. Doluysa renkli küp yerine model kullanılır. Gölge, patlama ve düşme animasyonları kendiliğinden uygulanır.
- `placeholderColor` alanı, model yokken küpün rengi olarak ve **taş patlama efektinin rengi** olarak kullanılır. Model gelince de malzemeye uygun bir renk bırakın.
- **Bugünkü yer tutucular:** 8 taşın hepsinin basit bir prefab'ı var: `Prefabs/Tiles/Tile_*.prefab` (Hamur = bohça, Kıyma ve Yoğurt = kâse, Salça = domates, Yeşillik = biber, Peynir = delikli dilim, Lavaş = dürüm, Mısır = koçan). Mesh'ler `Models/Placeholders/`, materyaller `Materials/Toon/` altında. Gerçek model gelince `modelPrefab` alanındaki prefab'ı değiştirmek yeterli; yer tutucu dosyalar silinebilir.
- **Gölgelendirme:** Yer tutucular `Shaders/ToonRim.shader` (URP) kullanıyor: iki tonlu ışık, kenar parlaması (rim) ve parlama noktası. Gerçek modellerde de bu shader kullanılırsa tahtadaki görünüm tutarlı kalır. Ayarlar materyalde: `_BaseColor`, gölge tonu, rim rengi ve genişliği, parlama.
- **Siluet:** Taşlar yalnızca renkle değil **şekille de** ayırt edilmeli (renk körlüğü ve küçük ekran). Aynı şekli paylaşan taşlar (bugün Kıyma ve Yoğurt kâsesi) içerikleriyle belirgin biçimde ayrılmalı.
- **Üçgen bütçesi:** Tahtada 64 taş aynı anda görünür. Taş başına **~1.500 üçgeni** ve **en fazla 3–4 materyali** aşmayın. Küçük detaylarda Unity'nin hazır `Sphere`'ini (768 üçgen) kullanmayın; `Models/Placeholders/Mesh_LowSphere` (168 üçgen) yeterli.
- **Hedef ikonları:** Üst bardaki hedef ikonları (`UI/Icons/Icon_<malzeme>.png`, `IngredientData.icon`) taş prefab'larından çizilmiş resimlerdir. Gerçek model gelince ikonlar **yeniden üretilmeli** (256×256, şeffaf arka plan, tahtadaki gibi 12° üstten bakış). İkon boşsa yerine malzeme renginde kare gösterilir.

### 2.2 Güçlendiriciler (Bıçak, Tencere, Şapka)
- **Bağlama:** `Resources/PowerUpLibrary` dosyasında `knife`, `pot` ve `hat` yuvalarına prefab'ı sürükleyin. Yuva boşsa kod bugünkü yer tutucu şekli çizer (`Core/Tile.cs`). Gölge, patlama ve düşme animasyonları kendiliğinden uygulanır.
- Ölçü ve pivot kuralları malzeme taşlarıyla aynı: 1×1×1 kutuya sığar, pivot geometrik merkezde, ön yüz −Z'ye bakar.
- Bıçak **yatay** modellenmeli (yerel X ekseni boyunca). Dikey bıçak için kod 90° döndürür.
- Bıçak ve Tencere hangi malzemeyle eşleşeceğini göstermeli. Bunun iki yolu var, birlikte de kullanılabilir:
  - **`Tint` çocuğu:** Modelde adı tam olarak `Tint` olan bir çocuk objenin altındaki bütün mesh'ler oyunda malzeme rengine boyanır (ör. tencerenin içindeki yemek, bıçak sapındaki şerit). Bu parçaların materyali beyaz ya da açık gri olsun; renk üstüne çarpılır.
  - **`ingredientBase`:** Açıksa (varsayılan) modelin arkasına, tahtaya dayalı ince bir malzeme renginde plaka konur. Model malzemeyi `Tint` ile yeterince gösteriyorsa kapatın.
- Şapkanın rengi yoktur; `Tint` ve `ingredientBase` şapkada yok sayılır.
- `placeholderMaterial` alanı (bugün `Materials/Toon/Toon_Base`), kodla çizilen yer tutucu şekillerin materyalidir: boş yuvalar, model yokken malzeme küpü ve `ingredientBase` plakası. Renk parça başına `_BaseColor` ile verilir. Boş bırakılırsa Unity'nin varsayılan materyali kullanılır.

### 2.3 Aşamalı bitmiş yemekler (üst ekran tabağı)
- GDD 8.D'ye göre her yemek **3 ayrı prefab katmanı** olarak teslim edilir. Örnek: `Prefabs/Dishes/Manti_Layer1_Pieces`, `_Layer2_Yogurt`, `_Layer3_SauceMint`.
- Katmanın pivotu **tabağın üst yüzeyinin merkezinde** olmalı. Yerel **+Y**, tabak yüzeyinden yukarıyı gösterir. Tabağın çapı 3,5 birim; kullanılabilir yarıçap ~1,3 birim.
- Yer tutucular Unity primitiflerinden yapılmıştır. Kodla primitif mesh alırken dikkat: `Resources.GetBuiltinResource<Mesh>("Cylinder.fbx")` standart silindirin **iki katı çaplı** `pCylinder1`'i döndürür; standart boyut için `GameObject.CreatePrimitive` kullanın.
- `ScriptableObjects/Dishes/Dish_*.asset` dosyasında her katmanın **dolma şekli** seçilir:
  - `CountUp`: Prefab'ın **çocukları birer birer** belirir (ör. 20 mantı tanesi = 20 çocuk). Belirme sırası, Hierarchy'deki çocuk sırasıdır; alttan üste dizin.
  - `Grow`: Katmanın tamamı 0'dan tam boyuta büyür (ör. yoğurt).
  - `OnWin`: Seviye kazanılınca yerleşir (ör. salça + nane). Buhar efekti de bu anda başlar.
- Porselen tabağın kendisi şu an sahnede: `Game › Kitchen/Chef/Body/Plate` (`Plate_Base`, `Plate_Rim`). Ortak tabak modeli gelince bu iki obje değiştirilir; `LayerRoot`, `FlyTarget` ve `Steam` aynı yerde kalmalı.

### 2.4 Şef
- Yer tutucu: `Game › Kitchen/Chef/Body`, ilkel şekillerden oluşuyor. Tabak `Body`'nin çocuğu, yani şefle birlikte hareket ediyor.
- **Animasyon:** `Kitchen/Chef` objesinde bir Animator var; controller'ı `Animations/Chef/Chef.controller`.
  - `Idle`: varsayılan durum, döngüde çalışır.
  - `Sevinc`: seviye kazanılınca `ChefView` tarafından `Sevinc` trigger'ıyla tetiklenir, bitince Idle'a döner.
  - Seviye yeniden başlayınca şef Idle'a döner.
- Şimdiki `Chef_Idle` ve `Chef_Sevinc` klipleri yer tutucu; yalnızca `Body`'yi nefes aldırıp zıplatıyorlar.
- **Rig'li model gelince:**
  1. Modeli `Body`'nin yerine koyun. Tabağı (`Plate`, içindeki `LayerRoot`, `FlyTarget` ve `Steam` ile birlikte) modelin el kemiğine taşıyın ki tabak elle birlikte hareket etsin.
  2. Rig humanoid ya da generic olabilir; Animator'ın `Avatar` alanını modelinkine ayarlayın.
  3. `Chef.controller` içindeki `Idle` ve `Sevinc` durumlarının `Motion` alanına kendi kliplerinizi verin. Durum ve trigger adlarını **değiştirmeyin**; kod bu adları kullanıyor.
- Bel üstü modellenecek (GDD 8.A). Kamera şefi yaklaşık göğüs hizasından görür. Kompozisyon için `KitchenAnchor` grubu ekranın %74 yüksekliğine yerleşir.

### 2.5 Ana menü küresi
- Yer tutucu: `MainMenu › Globe/GlobeBody`. Okyanus küresinin yarıçapı **1,7**.
- Kıtalar `GlobeBody/Continents/Continent_<Ad>` gruplarında durur ve her grupta bir `ContinentView` bileşeni vardır. Gerçek modelde **kıtalar ayrı mesh ya da materyal** olmalı (GDD 8.A), her kıta kendi grubunun altına konmalı.
- Kıta materyalinde **Emission açık** olmalı ve emission rengi tam siyah olmamalı (ör. 0,004). Aksi halde URP emission'ı kapatır ve odaktaki kıtanın parlaması görünmez.
- Minyatür simgeler (`CountryPins/MiniDish_*`, `Landmark_Eyfel`, `Landmark_Piramit`) ve bulutlar (`Globe/Clouds`) da yer tutucu; yerlerine modeller konur.
- Kıta merkezleri ve ülke konumları `World.asset` içinde enlem/boylam olarak tutulur.
- **Ülke simgeleri elle eklenir:** Her ülke için `CountryPins` altında bir `Pin_<Ülke>` (iğne) ve ülkenin ilk yemeğinin `MiniDish_<Yemek>` minyatürü var. Bunlar `World.asset`'ten otomatik oluşmaz; yeni ülke eklenince ikisi de elle eklenmeli. Konum: ülkenin enlem/boylamı, küre merkezinden 1,72 birim uzakta, yerel +Y yüzeyden dışarı bakar (`WorldData.LatLonToDirection`). Minyatür, iğneden ~6–7° uzağa konur. Bugün 6 ülkenin hepsinde var.

### 2.6 Diğer
- Kesme tahtası: `Game › Board/CuttingBoard` (8,6 × 8,6 birim, 12° geriye yatık). Yer tutucu: yuvarlak köşeli, ön kenarı pahlı `Models/Placeholders/Mesh_CuttingBoard` ve `Textures/T_CuttingBoard.png` (ahşap damarı, 8×8 açık-koyu dama, hücre arası oluklar, koyu kenar). Ön yüz yerel z = −0,15'te; bu, taşların oturduğu yüzeydir.
  - Dama deseni dokuya gömülüdür, yalnızca **8×8** tahtaya uyar. Farklı boyutlu seviye gelirse desen kodla (hücre başına) çizilmeli.
  - Sap eklenmedi: tahta ekran genişliğini dolduruyor ve üstünde şef var. Gerçek modelde sap düşünülürse kamera yerleşimi (`BoardCameraFitter`) gözden geçirilmeli.
- Restoran arka planı: `Game › Kitchen/Background`. Depth of Field ile bulanıklaşır; detay seviyesi düşük tutulabilir.

---

## 3. UI / Tech Artist

### 3.1 Efektler: `Resources/VfxLibrary`
`VfxSpawner` (`Game › VFX`) oyun olaylarına göre efektleri doğru yerde çıkarır ve havuzda tekrar kullanır. Her yuvada prefab, süre (`lifetime`), `tintWithIngredient` ve `prewarm` ayarları var.

| Yuva | Ne zaman | Notlar |
|---|---|---|
| `TilePop` | Her taş patlayınca | `tintWithIngredient` açıksa partiküllerin başlangıç rengi malzeme rengine boyanır. Bir hamlede onlarca kez çalışır, hafif tutun (`prewarm` 24). |
| `KnifeSlash` | Bıçak tetiklenince | **Yatay** hazırlayın (yerel X boyunca, tahta genişliği ~8,2 birim). Dikeyde kod döndürür. |
| `PotBurst` | Tencere tetiklenince | Etki alanı 3×3 hücre (~1,5 birim yarıçap). Buhar ve patlama dalgası. |
| `HatVortex` | Şapka tetiklenince | Işık girdabı; tahta geneline yayılabilir. |
| `Combo` | İki güçlendirici birleşince | Birleşme hücresinde çıkar. |
| `SpecialCreated` | Yeni güçlendirici oluşunca | Küçük parlama. |
| `WinConfetti` | Seviye kazanılınca | Tabağın konumunda çıkar. |

Kurallar:
- Efektler taşların içinde kalmasın diye kameraya doğru 0,5 birim öne alınır (`towardsCamera`).
- Prefab **kendini yok etmemeli** (Stop Action: None). `lifetime` dolunca havuza döner, bir sonraki kullanımda baştan oynatılır.
- Mevcut `Prefabs/Vfx/VFX_*` dosyaları yalnızca yer tutucu; serbestçe değiştirin.
- Tabağın buharı ayrıca `Kitchen/Chef/Body/Plate/Steam` partikülüdür.

### 3.2 Arayüz
- Canvas'lar 1080×1920 referans çözünürlükte, ekran genişliğine göre ölçekleniyor (Match = 0).
- **Safe area:** Çentikten etkilenebilecek her şey (üst bar, alt menü, paneller) `UI/SafeArea` objesinin içinde durmalı. Karartma katmanları (`Overlay`) tam ekran kalır.
- Butonlar ve kartlar `UI/Sprites/RoundedRect.png` (96 piksel, 32 piksel köşe yarıçapı, 9-slice) sprite'ını ve düz renkleri kullanıyor. Köşeleri küçültmek için Image'daki `Pixels Per Unit Multiplier` değerini büyütün. Görseller doğrudan sahnedeki Image bileşenlerinde değiştirilir; kod sadece metinleri ve aktif/pasif durumunu yönetir.
- Önemli objeler:
  - **Game:** `UI/SafeArea/TopBar` (PauseButton, MovesPanel, GoalsPanel, SettingsButton), `ExtraMovesPanel`, `ResultPanel`, `PausePanel`, `SettingsPanel`, `TutorialOverlay` (`Hand` = el işareti yer tutucusu).
  - **MainMenu:** `UI/SafeArea/TopBar`, `HomePanel` (KEŞFET), `BottomNav`, `CountryPanel` (pasaport), `DishPanel`, `InfoPanel`, ayrıca `ShopPanel` ve `SettingsPanel`.
- Hedef panelindeki ikonlar `IngredientData.icon` alanından gelir (bkz. 2.1). Boşsa malzeme rengi gösterilir.
- **Yazılar TextMeshPro'dur** (`TextMeshProUGUI`; kodda alanlar `TMP_Text`). Eski `UI.Text` kullanmayın; eksik harfleri sistem fontundan alır ve telefonda bozulabilir.
  - **Font:** **Baloo 2** (`Fonts/Baloo2.ttf`, SIL Open Font License, lisans `Fonts/Baloo2_OFL.txt`). TMP asset'i `Fonts/Baloo2 SDF` (dinamik atlas) ve `TextMesh Pro/Resources/TMP Settings`'te varsayılan font. Türkçe karakterlerin hepsi var.
  - **Semboller:** ♥ ≡ ✓ Baloo 2'de yok; `Fonts/NotoSansMath SDF (Symbols)` yedek (fallback) font olarak bunları çizer (Noto Sans Math, OFL). Yeni bir sembol kullanırsanız iki fontta da yoksa TMP konsola uyarı yazar ve boşluk koyar.
  - Fredoka denendi ama Ş, Ğ ve İ harfleri olmadığı için bırakıldı.
  - **Kenar çizgisi ve gölge:** TMP materyal presetleri `Fonts/Presets/` altında (`Outline 000000`, `Outline 401F05`, `Outline 59260D Shadow`). Bir yazıya kenar çizgisi vermek için `Material Preset` alanından seçin; `Outline`/`Shadow` UI bileşenleri TMP ile çalışmaz.
  - **Çok satırlı metinler** (Bilgi Kartı, panel alt yazıları) `Auto Size` açık (en küçük %70) ve satır aralığı −18. Baloo 2'nin satır yüksekliği büyük; yeni uzun metin alanlarında da böyle ayarlayın.
- **Liste satırları** (`MenuListItemUI`): Kilitli satır saydamlaştırılmaz; opak açık gri zemin, koyu gri-kahve yazı ve soldurulmuş renk işaretiyle gösterilir. Renkler bileşenin "Kilitli satır" alanlarında.
- Panel metinlerinin çoğu (ör. "KAZANDIN!", "HAMLE BİTTİ") bileşenlerin Inspector alanlarında; kod değiştirmeden düzenlenebilir.
- **Canlandırmalar (juice):** Hepsi koddan yapılır, paket gerektirmez; ayarları Inspector'da.
  - `UI/ComboText` (`ComboTextUI`): Zincirleme patlamalarda "Güzel!", "Harika!", "Muhteşem!", "Şef İşi!", iki güçlendirici birleşince "Süper Kombo!" yazar. Yazılar, renkler ve süreler bileşende.
  - `Main Camera` (`CameraShake`): Bıçak, Tencere, Şapka ve birleşimlerde sarsıntı. Ayarlardaki **Titreşim** kapalıysa sarsmaz.
  - `TopBarUI`: Kalan hamle 5 ve altına inince HAMLE paneli kırmızı nabız atar (`lowMovesThreshold`); her hamlede sayı zıplar. `GoalItemUI`: Hedef sayısı azalınca ikon, hedef bitince tik işareti zıplar.
  - `PanelPop`: Bileşenin bulunduğu kart her açılışta büyüyerek gelir (Game'deki 4 panel, MainMenu'deki Mağaza ve Ayarlar). Yeni bir panele eklemek için `Card` objesine `PanelPop` ekleyin (`CanvasGroup` kendiliğinden gelir).
  - `ButtonPress`: Butona basınca küçülüp yaylanarak döner. Yeni butonlara da eklenmeli.
  - Sahne geçişlerinde kısa kararma `Flow/SceneFader` ile yapılır; sahneye bir şey eklemek gerekmez. Sahne değiştirmek için `SceneManager` yerine `GameFlow`'u kullanın.

### 3.3 Işık ve post-processing
- `Game › PostProcess` (Global Volume) → `Rendering/VP_Game.asset`: Gaussian Depth of Field.
  - Başlangıç ~29,9, bitiş ~34,4 birim (kameraya uzaklık). Tahta ve şef keskin, arka duvar bulanık.
  - Kamera konumu `BoardCameraFitter` ile ekran oranına göre değişir. Kamera ayarları değişirse bu iki değeri de güncelleyin.
- Aynı profilde ayrıca: **Bloom** (eşik 1, yoğunluk 0,35; yalnızca parlama noktaları), **Color Adjustments** (doygunluk +12, pozlama +0,05), **Vignette** (0,2) ve **Tonemapping: Neutral**.
- `MainMenu › PostProcess` → `Rendering/VP_Menu.asset`: Aynı efektler, DoF yok (doygunluk +12, vinyet 0,15).
- **Işık:** İki sahnede de ortam ışığı gökyüzünden değil renk geçişinden geliyor (Lighting › Environment › Source: Gradient). Oyun sahnesinde sıcak krem/kahve, menüde açık mavi/krem. Directional Light sıcak beyaz, şiddeti 1,15. Tonu fazla turuncuya kaydırmayın; Kıyma kâsesi gibi sıcak renkli taşlar tahtayla karışır.
- Projenin varsayılan Volume profili (`Assets/Settings/DefaultVolumeProfile`) nötr; sahne profilleri üstüne yazar.
- **Mobil kontrol:** Android, "Mobile" kalite seviyesini (`Settings/Mobile_RPAsset`, render ölçeği 0,8) kullanır. Bloom ve DoF'un cihazdaki maliyeti henüz ölçülmedi (bilinen açıklar).
- Gaussian DoF'un mobilde maliyeti var. Performans sorunu olursa önceden bulanıklaştırılmış bir arka plan görseli daha ucuz bir alternatif.
- Yer tutucu materyaller `Materials/Placeholders/` altında. Gerçek modeller kendi materyalleri ya da atlasıyla gelir.

---

## 4. Game Designer

### 4.1 Yeni seviye (yemek) ekleme
1. **Malzemeler:** Gerekirse yeni `IngredientData` oluşturun (`Create › Dunya Mutfagi › Ingredient`). GDD 8.B'deki ortak taşları paylaşın.
2. **Yemek:** `Create › Dunya Mutfagi › Dish` ile bir yemek dosyası açın ve 3 katmanı ekleyin (bkz. 2.3). `drivenBy`, o katmanı dolduran hedef malzemedir.
3. **Seviye:** `Create › Dunya Mutfagi › Level` ile bir seviye dosyası açın.
   - `id`: **kalıcı ve benzersiz** olmalı (ör. `TR_Lahmacun`). Kayıt bu kimlikle tutulur; yayından sonra değiştirmeyin.
   - `ingredients`: tahtaya düşecek malzemeler, **en az 3**.
   - `width`/`height`: şimdilik 8×8. `moves` ve `goals` ile hedefleri ayarlayın.
   - `dish`: 2. adımdaki yemek dosyası.
   - `history` ve `keyIngredients`: Bilgi Kartı metinleri.
4. **Dünyaya ekle:** `ScriptableObjects/World.asset` dosyasında ilgili ülkenin yemek satırının `level` alanına seviyeyi verin. `level` boş olan yemekler "Yakında" görünür.
   - **Ülke sırası:** Ülkeler `World.asset`'teki sırayla açılır: önce kıta sırası, sonra kıtadaki ülke sırası. Bugün: **Türkiye → İtalya → Hindistan → Fas → Meksika → Arjantin.** İlk ülke hep açıktır; bir ülke, bir öncekinin hazır olan bütün tarifleri bitince açılır (`PlayerProgress.IsCountryUnlocked`). Sırayı değiştirmek için listedeki sırayı değiştirmek yeterli.
   - İstisna: İçinde zaten tamamlanmış tarif olan ülke (eski kayıtlar) kilitlenmez.
   - **Tarif sırası:** Bir ülkenin ilk yemeği (ülke açıksa) hep açıktır; sonrakiler, bir öncekinin kazanılmasıyla açılır.
5. Seviyeyi denemek için `Game` sahnesindeki `Board` objesinin `level` alanına geçici olarak verip doğrudan Play'e basabilirsiniz.

### 4.2 Ekonomi: `Resources/EconomyConfig`

| Alan | Varsayılan | Anlamı |
|---|---|---|
| `startingCoins` | 200 | İlk açılışta verilen altın |
| `winBaseReward` / `rewardPerMoveLeft` | 50 / 10 | Kazanınca: taban + kalan hamle başına altın |
| `maxHearts` / `heartRefillMinutes` | 5 / 20 | Can üst sınırı ve 1 canın dolma süresi |
| `heartRefillPrice` | 150 | Mağazada canları doldurma fiyatı |
| `extraMovesAmount` / `extraMovesPrice` | 5 / 100 | Hamle bitince teklif edilen ek hamle |
| `knifeBoosterPrice` / `potBoosterPrice` / `hatBoosterPrice` | 50 / 75 / 120 | Başlangıç güçlendiricileri |

Kurallar (kodda sabit):
- Kaybedince 1 can gider.
- Seviye ortasında **en az bir hamle yapıldıktan sonra** yeniden başlamak ya da menüye dönmek de 1 can götürür.
- Kazanınca kalan hamleler Bıçak ya da Tencereye dönüşüp patlar (GDD 6).

> **Denge (simülasyonla ayarlandı):** Türkiye seviyeleri, iki botla her biri yüzlerce kez oynatılarak ayarlandı. "Uzman" bot ipucu sisteminin en iyi hamlesini, "Rastgele" bot ise herhangi bir geçerli hamleyi oynar. Gerçek oyuncu ikisinin arasında bir yerdedir. Hedef eğri, Rastgele bot için kazanma oranının seviyeden seviyeye azalmasıdır:
>
> | Seviye | Hamle | Hedefler | Rastgele bot kazanır |
> |---|---|---|---|
> | Mantı | 20 | 45 Hamur, 35 Yoğurt | ~%89 |
> | Lahmacun | 21 | 55 Kıyma, 45 Lavaş | ~%82 |
> | Menemen | 19 | 50 Salça (domates), 45 Yeşil Biber, 30 Peynir | ~%72 |
> | Pizza | 22 | 55 Hamur, 45 Peynir | ~%87 |
> | Spagetti Bolonez | 19 | 50 Hamur, 45 Kıyma, 40 Salça | ~%76 |
> | Lazanya | 19 | 55 Hamur, 50 Kıyma, 45 Yoğurt/Krema (beşamel) | ~%65 |
> | Taco | 22 | 55 Tortilla, 45 Kıyma | ~%87 |
> | Burrito | 19 | 50 Kıyma, 45 Tortilla, 40 Mısır | ~%76 |
> | Nachos | 19 | 55 Tortilla, 50 Peynir, 45 Yeşil Biber (jalapeño) | ~%65 |
>
> Meksika, İtalya'nın eşdeğer ayarlarını kullanır. 4 taş türüyle tahta simetrik olduğundan simülasyon sonucu aynıdır.
>
> 4 taş türlü 8×8 tahtada zincirleme patlamalar çok sık olduğundan hedef adetleri yüksektir. Her ülkenin ilk yemeği hep açık olduğundan eğri her ülkede yeniden başlar. Cihazda oynanınca yeniden gözden geçirin.
>
> **İtalya ve Meksika Bilgi Kartı metinleri** Programcı tarafından yazıldı (GDD v1.2'de bu ülkelerin kaydı yoktu); editoryal kontrol gerekiyor.
>
> **Hindistan, Fas ve Arjantin (simülasyonsuz):** Bu ülkelerin değerleri, mevcut ülkelerde aynı sırada duran yemeklerden kopyalandı; simülasyonla doğrulanmadı. Taş karışımları farklı olduğundan zorluk sapabilir; oynanarak ya da simülasyonla kontrol edilmeli. Bilgi Kartı metinleri de editoryal kontrol bekliyor (Milanesa Napolitana'nın adının bir restorandan geldiği bilgisi "anlatılır" düzeyinde).
>
> | Ülke | Yemek | Hamle | Taşlar | Hedefler |
> |---|---|---|---|---|
> | Hindistan | Samosa | 20 | Hamur, Baharat, Yeşillik, Yoğurt | 45 Hamur, 35 Baharat |
> | | Tikka Masala | 19 | Yoğurt, Salça, Baharat, Lavaş (naan) | 50 Salça, 45 Yoğurt, 30 Baharat |
> | | Palak Paneer | 19 | Yeşillik (ıspanak), Peynir, Yoğurt, Baharat | 55 Yeşillik, 50 Peynir, 45 Yoğurt |
> | Fas | Kefta Tajin | 21 | Kıyma, Salça, Baharat, Yeşillik | 55 Kıyma, 45 Salça |
> | | Harira | 19 | Salça, Baharat, Yeşillik, Hamur (şehriye) | 50 Salça, 45 Yeşillik, 40 Baharat |
> | | Bastilla | 19 | Hamur (yufka), Kıyma, Baharat, Yeşillik | 55 Hamur, 50 Kıyma, 45 Baharat |
> | Arjantin | Empanada | 22 | Hamur, Kıyma, Yeşillik, Baharat | 55 Hamur, 45 Kıyma |
> | | Provoleta | 19 | Peynir, Baharat, Yeşillik, Lavaş (ekmek) | 50 Peynir, 45 Yeşillik, 40 Baharat |
> | | Milanesa Napolitana | 19 | Kıyma, Salça, Peynir, Hamur | 55 Kıyma, 50 Salça, 45 Peynir |

### 4.3 Sesler: `Resources/AudioLibrary`
Bütün yuvalar şu an **boş**; boş yuvalar sessizce atlanır. Her yuvada birden fazla klip, ses seviyesi ve perde sapması ayarlanabilir.

- **Müzik:** `Menu`, `Game`.
- **Efektler:** `Swap`, `InvalidSwap`, `Match`, `Knife`, `Pot`, `Hat`, `Combo`, `SpecialCreated`, `CollectArrive`, `Win`, `Lose`, `OutOfMoves`, `Coin`, `Button`.
- `Match` zincirleme patlamalarda her adımda biraz daha tiz çalar. Kısa ve tonlu bir klip seçin, `pitchVariance` değeri 0 kalsın.
- Bütün butonlara tıklama sesi otomatik eklenir.

### 4.4 Diğer metinler
- Eğitim metinleri: `Game › GameSystems › TutorialController`.
- Panel metinleri: ilgili panelin bileşeninde (`ResultPanelUI`, `ExtraMovesPanelUI`, `PausePanelUI`, `ShopPanelUI`…).
- Kıta ve ülke adları, bayrak renkleri: `World.asset`.

---

## 5. Programcı notları

### 5.1 Mimari
- **`Board`** (saf C#): Hücre tipleri ve güçlendiriciler; düşme, doldurma ve takas geçerliliği. Görselden bağımsız, birim testli.
- **`MatchFinder` / `SpecialResolver` / `HintFinder`** (saf C#): Eşleşmeler, güçlendirici şekilleri, etki alanları, kombolar, zincirleme tetikleme, ipucu.
- **`BoardController`**: Girdi, animasyon ve zincirleme akış. Olayları:
  - `SwapStarted`, `SwapRejected`, `MoveUsed`
  - `CellsCleared(step)`, `TileCollected(ingredient, pos, delay)`, `IngredientsCollected`
  - `SpecialCreated`, `SpecialActivated`, `ComboTriggered(cell)`
  - `BoardSettled`
- **`LevelSession`**: Hamle ve hedefler; `Playing / OutOfMoves / Won / Lost` durumları. Olayları: `Changed`, `StateChanged`, `Restarted`, `ResultReady`. Karar, tahta tamamen durulunca verilir.
- **Dinleyiciler:** Arayüz, tabak, şef, ses (`GameAudio`), efekt (`VfxSpawner`), ipucu ve eğitim yalnızca bu olayları dinler. `BoardController` hiçbirini tanımaz.
- **`PlayerProgress`** (static): Altın, can (gerçek zamanlı), tamamlanan tarifler, ülke ve tarif kilitleri (`IsCountryUnlocked`, `IsDishUnlocked`), ayarlar. Her değişiklik `SaveSystem` ile JSON'a yazılır. Ülke sırası `WorldData.CountriesInOrder()` / `PreviousCountry()`'den gelir.
- **`GameFlow`**: Sahne geçişleri; seçilen seviye ve başlangıç güçlendiricilerini taşır.
- **`AudioManager`**: Oyun açılınca kendiliğinden oluşur (`RuntimeInitializeOnLoadMethod`), sahneler arası kalıcıdır.

### 5.2 Araçlar
- **Testler:** `Window › General › Test Runner › EditMode`. Şu an 38 test var (`CountryUnlockChain_FollowsWorldOrder` ülke sırasını doğrular). `PowerUpModelTests` güçlendirici yuvalarını (prefab, `Tint` boyaması, yer tutucuya düşme) doğrular. `ContentTests`, `World.asset`'e bağlı her seviyeyi doğrular: en az 3 taş, hedefler tahtada, tabak katmanları hedeflere bağlı, kimlikler benzersiz. Yeni yemek eklenince kendiliğinden kapsanır.
  - Testler gerçek kayda ve saate dokunmaz. Bunun için `PlayerProgress.Clock` / `ConfigOverride` / `ResetForTests` ve `SaveSystem.DirectoryOverride` kancaları var; bunlar `internal`'dır ve yalnızca `DunyaMutfagi.Tests` erişebilir.
- **Editör menüsü:** `Dunya Mutfagi › Kaydı Sil` ve `Dunya Mutfagi › Kayıt Klasörünü Aç`.
- **Kayıt dosyası:** `Application.persistentDataPath/save.json`. Windows'ta: `%USERPROFILE%\AppData\LocalLow\<Şirket>\Dünya_Mutfağı\`.
- **Assembly'ler:** `DunyaMutfagi` (oyun; Input System, uGUI ve TextMeshPro'ya bağlı), `DunyaMutfagi.Editor`, `DunyaMutfagi.Tests`. Yeni kod `Scripts/` altına konur. Editör kodu `Scripts/Editor/` altına konmalı; asmdef olduğu için klasör adı tek başına yetmez.
- **Çentik testi:** Editörde `SafeAreaFitter.EditorOverride` ile sahte bir güvenli alan verilebilir. Asıl test Device Simulator ya da cihazda yapılmalı.

---

## 6. Bilinen açıklar ve yapılacaklar

| Konu | Durum | Kim |
|---|---|---|
| Güçlendirici modelleri | Yuvalar hazır (`Resources/PowerUpLibrary`, bkz. 2.2); modeller bekleniyor | 3D Artist |
| Şef rig'i ve animasyonları | Animator hazır, klipler yer tutucu (bkz. 2.4); rig'li model bekleniyor | 3D Artist |
| Ses klipleri | `AudioLibrary` yuvaları boş | Game Designer |
| Gerçek efektler | `VfxLibrary`'de yer tutucular var | Tech Artist |
| TextMeshPro ilk kare | TMP'ye geçişten hemen sonra editörde bir kez yazı bir kare boyunca renkli bloklar olarak göründü, sonra düzeldi. Cihazda tekrar edip etmediği kontrol edilmeli | Programcı |
| Post-processing'in mobil maliyeti | Bloom + DoF cihazda ölçülmedi (bkz. 3.3) | Programcı |
| İçerik: 6 ülke × 3 yemek (18 seviye) | Hepsi oynanabilir; tabak katmanları ve taşlar yer tutucu. Hindistan, Fas, Arjantin dengesi simülasyonsuz (bkz. 4.2). Okyanusya boş | 3D Artist + Game Designer |
| Samosa tabak katmanı | Yer tutucuda oval; gerçek modelde üçgen olmalı | 3D Artist |
| Hedef ikonları | Taş yer tutucularından çizildi; gerçek modellerle yeniden üretilmeli (bkz. 2.1) | 3D Artist + Programcı |
| Ülke başına 10 yemeğe genişleme (GDD v1.2) | Kapsam dışı bırakıldı; MVP sonrası | Ekip kararı |
| Hamur ve Yoğurt taşlarının ayırt edilmesi | Yer tutucu modellerle çözüldü (bohça ve mavi kâse, bkz. 2.1); gerçek modellerde de siluet farkı korunmalı | 3D Artist |
| Taş modelleri | 8 taşın toon shader'lı yer tutucu modeli var (bkz. 2.1); gerçek modeller bekleniyor | 3D Artist |
| Seviye dengesi | Simülasyonla ayarlandı (bkz. 4.2); cihazda doğrulanmalı | Game Designer |
| Ortak taşlar | GDD v2.0'daki 8 taşın hepsi var (Lavaş, Yeşil Biber, Peynir, Mısır yeni). Menemen'deki yumurta taş değil, yalnızca kazanma katmanında | 3D Artist |
| Tarifler ve Harita sekmeleri | Alt menüde görünüyor, işlevsiz | Tasarım kararı gerekli |
| Şirket adı / paket kimliği | Player Settings'te hâlâ `DefaultCompany`; değişince kayıt yolu da değişir | Ekip kararı |
| Android build ayarları | IL2CPP/ARM64, hedef FPS, kalite ayarları yapılmadı | Programcı |
| Gerçek parayla satın alma (IAP) ve dil desteği | Kapsam dışı; metinler yalnızca Türkçe | Sonraki aşama |
