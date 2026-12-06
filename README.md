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

| Arena Genel Bakış | 10 Karakter Kadrosu |
| --- | --- |
| ![Arena Genel Bakış](docs/screenshots/01_arena_overview.png) | ![10 Karakter Kadrosu](docs/screenshots/02_all10_roster.png) |

| Marcus — Kalkan Savunması | Koda — Dikenli Gürz & Kalkan |
| --- | --- |
| ![Marcus Kalkan](docs/screenshots/03_marcus_guard.png) | ![Koda Kalkan](docs/screenshots/04_koda_guard.png) |

| Lina — Bıçak Kasırgası | Kenji — Çift El Katana |
| --- | --- |
| ![Lina Ulti](docs/screenshots/05_lina_ult_whirlwind.png) | ![Kenji Katana](docs/screenshots/06_kenji_katana.png) |

| Ronan — Kapan Tuzağı | Torg — Çivili Savaş Sopası |
| --- | --- |
| ![Ronan Kapan](docs/screenshots/07_ronan_bear_trap.png) | ![Torg Sopa](docs/screenshots/08_torg_warclub.png) |

| Bram — Yatay Ağır Savurma | Bram — Yukarıdan Aşağı Yarma |
| --- | --- |
| ![Bram Sağdan Sola](docs/screenshots/09_bram_heavy_r2l.png) | ![Bram Yukarıdan Aşağı](docs/screenshots/10_bram_heavy_overhead.png) |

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

### 3. `YughuesFreeManmadeMaterials` (`Assets/YughuesFreeManmadeMaterials/`) & `FurnishedCabin` (`Assets/FurnishedCabin/`)
- **Bağlı Olduğu Yer:** `GladiatorArena` sahnesi veya script'leri tarafından **referans verilmiyor**.
- **Olmadan Çalışır mı?** Evet — eksiklikleri **hiçbir etki yaratmaz**.

### 4. Unity Package Manager (UPM) Paketleri (`Packages/manifest.json`)
- `com.unity.cinemachine`, `com.unity.render-pipelines.universal`, `com.unity.inputsystem`, `com.unity.ugui` gibi paketler `Packages/manifest.json` üzerinden projeyi Unity `6000.6.7f1` ile açtığınızda otomatik olarak indirilir; ekstra manuel kurulum gerekmez.

---

## Kurulum ve Çalıştırma

1. Depoyu klonlayın ve Unity Hub üzerinden **Unity `6000.6.7f1`** ile açın (UPM paketleri otomatik yüklenir).
2. *(İsteğe bağlı ama görsel/animasyon bütünlüğü için önerilen)* Yukarıdaki bağlantılardan [3D Medieval Weaponry](https://assetstore.unity.com/packages/3d/props/3d-medieval-weaponry-308065), [Human Melee Animations FREE](https://assetstore.unity.com/packages/3d/animations/human-melee-animations-free-165785) ve [FREE - 32 RPG Animations](https://assetstore.unity.com/packages/3d/animations/free-32-rpg-animations-215058) paketlerini Asset Store'dan projeye içe aktarın.
3. `Assets/Scenes/GladiatorArena.unity` sahnesini açıp **Play** tuşuna basın.
