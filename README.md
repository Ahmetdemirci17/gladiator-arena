# Gladiator Arena (Unity URP)

**Unity `6000.6.7f1`** ve **Universal Render Pipeline (URP)** üzerinde geliştirilmiş, prosedürel animasyon + motion-capture hibrit dövüş sistemine sahip üçüncü şahıs 3D gladyatör arenası oyunu.

Ana sahne: `Assets/Scenes/GladiatorArena.unity`

---

## Özellikler

- **10 Oynanabilir Gladyatör & AI Kadrosu:**
  - **Marcus** *(Kılıç & Kalkan)* · **Bora** *(Çift El Savaş Çekici)* · **Lina** *(Çift Hançer — Bıçak Kasırgası)*
  - **Torg** *(Çivili Savaş Sopası)* · **Bram** *(Dev Balta — 3 yönlü ağır savurma: Sağ→Sol, Sol→Sağ, Yukarı→Aşağı)*
  - **Sera** *(Savaş Asası)* · **Koda** *(Dikenli Gürz & Kalkan)* · **Vex** *(Eğri Kılıç)*
  - **Kenji** *(Çift El Katana — düşük can, yüksek çeviklik)* · **Ronan** *(Kancalı Orak & Yere Kapan Tuzağı — rakipleri sabitleyip kanatır/hasar verir)*
- **Dövüş & Stamina Sistemi (`GladiatorCombat`):**
  - Silah ağırlığına göre ölçeklenen ağır saldırı (`Q`) stamina tüketimi (Bora/Torg `40`, Bram `36`, Koda `31`, Marcus/Ronan `27`, Sera/Vex/Kenji `24`, Lina `22`).
  - Kusursuz savuşturma (*Parry*) sonrası saldırganda ağır stamina kaybı (`55` / ağır darbede `65`) ve kısa sendeleme.
  - Staminası tükenen karakterlerin (`<= 2`) oyuncu ve AI ayrımı olmaksızın blok yapamaması; normal bloklarda stamina harcaması ve kalkan kırılması (*Guard Break*).
  - Free-for-all çoklu gladyatör dövüşü, dalga sistemi, kanama/yanma/sabitleme etkileri, yükseltme kartları ve prosedürel ses/VFX katmanı.

---

## Ekran Görüntüleri

### 1. Ana Menü ve 10 Gladyatör Seçim Ekranı
Canlı Colosseum arenasında **10 farklı gladyatörün** silah, istatistik ve özel yeteneklerini önizleyerek seçim yapılabilen başlangıç ekranı.
![Ana Menü ve 10 Karakter Seçimi](docs/screenshots/01_title_character_select.png)

| 2. Serbest Arena (Free-for-All) Çatışması | 3. Savuşturma (Parry) ve Karşı Darbe |
| --- | --- |
| Tüm rakiplerin hem oyuncuyla hem birbirleriyle savaştığı canlı arena HUD'u, can/stamina barları ve dalga sayacı.<br>![Serbest Arena Çatışması](docs/screenshots/02_arena_ffa_combat.png) | Zamanında kalkan/blok (`Sağ Tık`) açıldığında **SAVUŞTURMA!** tetiklenir; hasarı sıfırlar, saldırganı sersemletir ve staminasını ağır şekilde düşürür.<br>![Savuşturma ve Karşı Darbe](docs/screenshots/03_parry_counter.png) |

| 4. Ağır Saldırı ve Zırh Kırma (`Q`) | 5. Ronan — Demir Kapan Tuzağı (`R`) |
| --- | --- |
| Bram gibi ağır karakterlerin dev silahlarıyla yaptığı, yüksek stamina harcayan ama zırh ve omuzluk koparan güçlü darbeler.<br>![Bram Ağır Yarma](docs/screenshots/04_bram_heavy_cleave.png) | Ronan yere **Demir Kapan** bırakır; basan rakipler **SABİTLENDİ!** durumuna girer ve kanama hasarı alır.<br>![Ronan Kapan Tuzağı](docs/screenshots/05_ronan_snare_trap.png) |

| 6. Lina — Bıçak Kasırgası (`R`) | 7. Dalga Sonu Yükseltme Kartları |
| --- | --- |
| Lina'nın çift hançerle 360° dönerek yakındaki rakiplere çoklu vuruş ve **KANAMA** uyguladığı özel yeteneği.<br>![Lina Bıçak Kasırgası](docs/screenshots/06_lina_special_whirlwind.png) | Her dalga tamamlandığında 6 seçenekli havuzdan rastgele sunulan 3 güçlendirme kartından biri (`1`, `2`, `3`) seçilir.<br>![Dalga Sonu Yükseltme Kartları](docs/screenshots/07_wave_upgrade_cards.png) |

---

## Kontroller

| Eylem | Tuş |
| --- | --- |
| Başlat | `Space` / `Enter` veya **ARENAYA GİR** |
| Hareket | `WASD` / Yön Tuşları |
| Kamera Bakışı | Fare |
| Hafif Saldırı Kombosu | `Sol Tık` (veya `J`) |
| Ağır Saldırı / Kalkan Kırma | `Q` |
| Özel Yetenek / Tuzak | `R` |
| Kalkan / Blok (erken basış: Parry) | `Sağ Tık` basılı tut (veya `K`) |
| Kaçınma (Dodge) | `Space` |
| Koşma (Sprint) | `Left Shift` |
| Hedefe Kilitleme | `Tab` |
| Duraklatma / Ses Ayarları | `Esc` (veya `P`) |

---

## Harici Asset Store Paketleri (Depoya Dahil Edilmedi)

Bu depo yalnızca proje kodlarını, ayarlarını ve özel sahne/UI varlıklarını içerir. Üçüncü taraf Unity Asset Store paketleri `.gitignore` ile hariç tutulmuştur. Projeyi açtığınızda **hangi paketin ne işe yaradığı** ve **eksikliğinde ne olduğu** aşağıdadır:

### 1. `3D Medieval Weaponry` → `Assets/AdobeMano/Medieval Weaponry/`
- **Asset Store Linki:** https://assetstore.unity.com/packages/3d/props/3d-medieval-weaponry-308065 *(AdobeMano — Ücretsiz)*
- **Bağlı Olduğu Yer:** `Assets/GladiatorArena/Resources/GladiatorWeaponAssetLibrary.asset`, `GladiatorRigBuilder.cs`, `ArenaGameLoop.cs`
- **Olmadan Çalışır mı?** Evet — proje **derlenir ve çalışır**, ancak aşağıdaki görsel özellikler devre dışı kalır:
  - **Marcus** (`Sword_02`, `Shield_04`), **Koda** (`Shield_02`), **Vex** (`Sword_01` benzeri kılıç modeli) ve **Lina** (`Sword_03` çift hançer) için 3D model yerine `GladiatorRigBuilder` tarafından üretilen prosedürel silah/kalkan geometrilerine düşülür.
  - Colosseum duvarındaki silah/kalkan ganimet sergileri (`ArenaArmoryTrophies`) oluşmaz.
- **Not:** Paketi içe aktardıktan sonra URP projesinde pembe materyal görünmemesi için `Assets/AdobeMano/Medieval Weaponry/` materyallerini **Universal Render Pipeline/Lit** shader'ına dönüştürmeniz gerekir.

### 2. `Human Melee Animations FREE` → `Assets/Kevin Iglesias/` & `FREE - 32 RPG Animations` → `Assets/Blink/`
- **Asset Store Linkleri:**
  - **Human Melee Animations FREE** *(Kevin Iglesias — Ücretsiz)*: https://assetstore.unity.com/packages/3d/animations/human-melee-animations-free-165785
  - **FREE - 32 RPG Animations** *(Blink — Ücretsiz)*: https://assetstore.unity.com/packages/3d/animations/free-32-rpg-animations-215058
- **Bağlı Olduğu Yer:** `Assets/GladiatorArena/Resources/GladiatorAnimationLibrary.asset`, `GladiatorHumanoidDriver.cs`
- **Olmadan Çalışır mı?** Evet — proje **derlenir ve oynanır**, ancak:
  - Motion-capture animasyon klipleri (`AnimationClip` referansları) boş (`Missing`) geleceği için karakterler mocap yerine tamamen prosedürel `GladiatorMotion` hareket sistemine düşer.
  - Tüm yürüme, savurma, blok ve darbe animasyonları prosedürel olarak oynamaya devam eder; ancak mocap tabanlı geçiş detayları görülmez.


### 3. Unity Package Manager (UPM) Paketleri (`Packages/manifest.json`)
- `com.unity.cinemachine`, `com.unity.render-pipelines.universal`, `com.unity.inputsystem`, `com.unity.ugui` gibi paketler `Packages/manifest.json` üzerinden projeyi Unity `6000.6.7f1` ile açtığınızda otomatik olarak indirilir; ekstra manuel kurulum gerekmez.

---

## Kurulum ve Çalıştırma

1. Depoyu klonlayın ve Unity Hub üzerinden **Unity `6000.6.7f1`** ile açın (UPM paketleri otomatik yüklenir).
2. *(İsteğe bağlı ama görsel/animasyon bütünlüğü için önerilen)* Yukarıdaki bağlantılardan [3D Medieval Weaponry](https://assetstore.unity.com/packages/3d/props/3d-medieval-weaponry-308065), [Human Melee Animations FREE](https://assetstore.unity.com/packages/3d/animations/human-melee-animations-free-165785) ve [FREE - 32 RPG Animations](https://assetstore.unity.com/packages/3d/animations/free-32-rpg-animations-215058) paketlerini Asset Store'dan projeye içe aktarın.
3. `Assets/Scenes/GladiatorArena.unity` sahnesini açıp **Play** tuşuna basın.
