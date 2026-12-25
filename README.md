<div align="center">

# 🦉 Avian Bastion

**Lineless Geometric Flat-Vector 2D Roguelite Merge Tower Defense • Çizgisiz Geometrik Düz Vektör 2D Roguelite Birleştirme & Kule Savunma**

[![Play on itch.io](https://img.shields.io/badge/Play%20on-itch.io-FA5C5C?style=for-the-badge&logo=itch.io&logoColor=white)](https://tarikmirza.itch.io/avian-bastion)
[![Unity](https://img.shields.io/badge/Unity-6%20(6000.6.5f1)-000000?style=for-the-badge&logo=unity&logoColor=white)](https://unity.com/)
[![Language](https://img.shields.io/badge/C%23-Scripting-239120?style=for-the-badge&logo=csharp&logoColor=white)](https://learn.microsoft.com/dotnet/csharp/)
[![Localization](https://img.shields.io/badge/Languages-EN%20%2F%20TR-F59E0B?style=for-the-badge)](#-overview)
[![UI](https://img.shields.io/badge/TextMeshPro-Dynamic%20SDFAA-FF9900?style=for-the-badge)](https://docs.unity3d.com/Packages/com.unity.textmeshpro@latest)
[![Art Style](https://img.shields.io/badge/Art-Geometric%20Flat%202D-2E8B57?style=for-the-badge)](#visual-gallery--görsel-galeri)
[![Orientation](https://img.shields.io/badge/Target-9%3A16%20Portrait-3B82F6?style=for-the-badge)](#getting-started--kurulum)

<p>
  <strong>🕹️ <a href="https://tarikmirza.itch.io/avian-bastion">Play in Browser on itch.io (PC &amp; Mobile, EN/TR)</a> • <a href="https://tarikmirza.itch.io/avian-bastion">Tarayıcıda Doğrudan Oyna</a></strong>
</p>

<p>
  <img src="Docs/Media/UI_HubSanctuaryBG.png" alt="Avian Bastion - Sacred Tree & Aviary Hub" width="320" />
</p>

[🕹️ Play on itch.io](https://tarikmirza.itch.io/avian-bastion) • [🇬🇧 English](#-overview) • [🇹🇷 Türkçe](#-genel-bakış) • [🖼️ Gallery](#-visual-gallery--görsel-galeri) • [🏗️ Architecture](#️-architecture--mimari) • [🚀 Getting Started](#-getting-started--kurulum)

</div>

---

## 🇬🇧 Overview

> **🕹️ Play in Browser (PC & Mobile, EN/TR):** **[https://tarikmirza.itch.io/avian-bastion](https://tarikmirza.itch.io/avian-bastion)**

**Avian Bastion** is a vertical **9:16 portrait 2D Roguelite Merge Tower Defense** game built in **Unity 6 (`6000.6.5f1`)** with a crisp, **Lineless Geometric Flat-Vector 2D** aesthetic (inspired by *Monument Valley*, *Alto's Odyssey*, and *Kurzgesagt*). Defend the **Sacred Tree (Kutsal Ağaç)** by hatching elemental birds onto a tactical nest grid, dragging them in **0.1× tactical slow-motion** to level up or fuse into **elemental hybrid evolutions**, drafting roguelite level-up cards mid-battle, and expanding your permanent sanctuary defenses across a **30-stage, 3-biome campaign**.

### Key Gameplay Features

- **Dynamic Grid Merge & Elemental Hybrid System (`3×3` → `4×4`):**
  - **6 Base Elemental Birds:** Fire (*Kızılgerdan*), Ice (*Kar Baykuşu*), Lightning (*Şimşek İspinozu*), Earth (*Kaya Ağaçkakanı*), Venom (*Zehirli Sinekkuşu*), and Solar (*Güneş Turnası*).
  - **15 Dual-Element Hybrid Recipes:** Drag two identical birds to upgrade levels (`Lv.1 → Lv.2 → Lv.3+`) or combine two different elements to forge powerful hybrids (*Plazma Şahini*, *Magma Akbabası*, *Fırtına Kartalı*, *Zehirli Şahin*, *Yıldız Şahini*, *Buhar Anka*, and more).
- **0.1× Tactical Slow-Motion Positioning:** Dragging a bird triggers smooth tactical bullet-time (`Time.timeScale = 0.1f`) while highlighting valid moves, level-ups, and hybrid fusions across the nest grid.
- **Pre-Match 2-Bird Tactical Squad Loadout:** Choose up to **2 unlocked base birds** in the Sacred Aviary Hub before battle to tailor your hatch pool and guarantee your favorite elemental hybrid synergy.
- **30-Stage, 3-Biome Campaign & Stage Replay:**
  - Progress through **Kadim Orman (Ancient Forest, Stages 1–10)**, **Sisli Bataklık (Misty Swamp, Stages 11–20)**, and **Kristal Zirve (Crystal Peak, Stages 21–30)** on the scrollable **Forest Road Map**, with full replay support for every cleared stage (`stage <= MaxUnlockedStage`).
- **13 Distinct Enemies & 4 Stage Bosses:**
  - Armored shells requiring Earth armor-shatter, flying units requiring Anti-Air Lightning chains, splitting leeches, stun-spiking porcupines, spore debuffers, and 4 multi-mechanic shielded bosses (*Kadim Orman Golemi*, *Kızıl Kraliçe Eşekarısı*, *Buzul Ejderhası*, *Kadim Spor Lordu*).
- **7 Permanent Meta-Progression Upgrades & Physical Base Defenses:**
  - Spend earned **Amber (Kehribar)** in the Sacred Tree Hub on **4 physical battlefield structures** (**Auto-Beehive**, **Thorn Root Barricade**, **Amber Crystal Spire**, **Wind Totem**) plus **Tree Trunk HP**, **Fast Hatch Energy**, and **Era Evolutions** (*Çalı Yuvası → Rünlü Meşe → Gök Tapınağı*).
- **In-Run Roguelite Level-Ups & Procedural 16-Bit Audio:**
  - Collect dropped **XP Feathers** to trigger 3-card upgrade drafts (grid expansion, elemental damage, multishot, crit, knockback), accompanied by **23 procedurally synthesized PCM `.wav` sound effects & woodland BGM**.
- **Live Bilingual Localization (`EN / TR`) & WebGL (itch.io) Release:**
  - Instant runtime **English / Turkish** language switching from both the Main Hub top bar and the in-game Pause modal (`LocalizationManager.cs`), defaulting automatically to **English** for non-Turkish browsers.
  - Published as a **PC & Mobile WebGL** build on [itch.io](https://tarikmirza.itch.io/avian-bastion) using a custom `9:16` full-viewport `ItchPortrait` template with native Gzip compression, touch-scroll prevention, and WebGL haptic feedback.
- **Automated Balance Engineering (`BalanceSimulator.cs`):**
  - Validated via headless C# simulation across **5,436 simulated matches** covering all **15 2-bird squad combinations**, replacing binary air immunity with tactical resistance modifiers, fixing a hybrid beam AoE/chain defect, and tuning **13/15 squads** into a healthy **40%–58% win-rate band**.

---

## 🇹🇷 Genel Bakış

> **🕹️ Tarayıcıda Doğrudan Oyna (PC & Mobil, EN/TR):** **[https://tarikmirza.itch.io/avian-bastion](https://tarikmirza.itch.io/avian-bastion)**

**Avian Bastion**, **Unity 6 (`6000.6.5f1`)** ile geliştirilmiş, **çizgisiz geometrik düz vektör (Lineless Geometric Flat-Vector 2D)** estetiğine sahip dikey **9:16 2D Roguelite Birleştirme & Kule Savunma** oyunudur. **Kutsal Ağaç**'ı korumak için ızgara üzerindeki yuvalardan element kuşları kuluçkalayın, **0.1× taktiksel ağır çekimde** kuşları sürükleyip seviye atlatın veya farklı elementleri birleştirerek **hibrit evrimler** keşfedin, savaş içi roguelite kartlar seçin ve **30 bölümlük, 3 biyomlu** sefer boyunca üssünüzü kalıcı yapılarla güçlendirin.

### Öne Çıkan Oynanış Özellikleri

- **3×3 Izgara Birleştirme & Element Hibrit Sistemi (4×4'e Genişleyebilir):**
  - **6 Temel Kuş:** *Kızılgerdan* (Ateş), *Kar Baykuşu* (Buz), *Şimşek İspinozu* (Yıldırım), *Kaya Ağaçkakanı* (Toprak), *Zehirli Sinekkuşu* (Zehir) ve *Güneş Turnası* (Işık).
  - **15 İkili Hibrit Tarifi:** Aynı kuşları birleştirerek seviye atlatın (`Lv.1 → Lv.2 → Lv.3+`) veya farklı elementleri birleştirerek özel hibrit kuşları (*Plazma Şahini*, *Magma Akbabası*, *Fırtına Kartalı*, *Zehirli Şahin*, *Güneş Turnası/Yıldız Şahini*, *Buhar Anka* vb.) üretin.
- **0.1× Taktiksel Ağır Çekim Konumlandırma:** Kuşu sürüklerken zaman yavaşlar, hedef yuvalar renk kodlu olarak (Boş Yuva / Seviye Atlama / Hibrit Karışım) vurgulanır.
- **2 Kuşluk Savaş Kadrosu Seçimi (Squad Loadout):** Maça girmeden önce Kuşhane'de açtığınız kuşlardan **en fazla 2 tanesini** aktif kadro olarak seçin ve istediğiniz hibrit sinerjisini garantileyin.
- **3 Biyomlu 30 Bölümlük Sefer & Tekrar Oynama:** **Kadim Orman (1–10)**, **Sisli Bataklık (11–20)** ve **Kristal Zirve (21–30)** haritalarında ilerleyin; Yol Haritası üzerinden geçilmiş tüm eski bölümleri istediğiniz zaman tekrar oynayın.
- **13 Düşman Türü & 4 Bölüm Sonu Boss'u:** Zırhlı, uçan, bölünen, sersemleten ve spor yayan düşmanlara karşı stratejik savunma kurun; kalkanlı 4 büyük boss ile savaşın.
- **Fiziksel & Sesli 7 Kalıcı Üs Geliştirmesi:** Savaşlardan (ve yenilgi teselli ödülünden) kazanılan **Kehribar** ile sahada fiziksel olarak görünen ve ateşleyen **Otomatik Arı Kovanı**, **Dikenli Kök Barikatı**, **Kehribar Kristal Kulesi**, **Rüzgâr Totemi**, ayrıca **Yuva Gövdesi**, **Hızlı Kuluçka** ve **Çağ Atlama** geliştirmelerini açın.
- **Canlı Çift Dil Desteği (`EN / TR`) & WebGL (itch.io) Yayını:** Ana Üs üst barından veya oyun içi Duraklatma ekranından anında **İngilizce / Türkçe** dil geçişi (`LocalizationManager.cs`); özel `ItchPortrait` dikey şablonu ve native Gzip sıkıştırmayla [itch.io](https://tarikmirza.itch.io/avian-bastion) üzerinden PC ve mobilde doğrudan tarayıcıda oynanabilir.
- **Otomatik Denge Mühendisliği (`BalanceSimulator.cs`):** Tüm **15 ikili kuş kadrosu** için **5.436 simülasyon maçı** çalıştıran başsız (headless) C# denge simülatörü ile ikili hava bağışıklığı yerine taktiksel direnç çarpanları getirilmiş, hibrit ışın AoE/zincir hatası giderilmiş ve **13/15 kadro %40–%58 kazanma oranı bandına** oturtulmuştur.

---

## 🖼️ Visual Gallery / Görsel Galeri

### 🗺️ 3 Biomes / 3 Savaş Biyomu

| Kadim Orman (Ancient Forest) | Sisli Bataklık (Misty Swamp) | Kristal Zirve (Crystal Peak) |
| :---: | :---: | :---: |
| <img src="Docs/Media/BG_ForestLane.png" alt="Ancient Forest Biome" width="230" /> | <img src="Docs/Media/BG_SwampLane.png" alt="Misty Swamp Biome" width="230" /> | <img src="Docs/Media/BG_SnowMountainLane.png" alt="Crystal Peak Biome" width="230" /> |
| *Stages 1–10 • Woodland Breach* | *Stages 11–20 • Venomous Marsh* | *Stages 21–30 • Frozen Summit* |

### 🐦 6 Base Elemental Guardians / 6 Temel Element Kuşu

| Kızılgerdan (Fire) | Kar Baykuşu (Ice) | Şimşek İspinozu (Volt) | Kaya Ağaçkakanı (Earth) | Zehirli Sinekkuşu (Venom) | Güneş Turnası (Solar) |
| :---: | :---: | :---: | :---: | :---: | :---: |
| <img src="Docs/Media/Bird_Pyro.png" alt="Pyro Bird" width="110" /> | <img src="Docs/Media/Bird_Frost.png" alt="Frost Bird" width="110" /> | <img src="Docs/Media/Bird_Volt.png" alt="Volt Bird" width="110" /> | <img src="Docs/Media/Bird_Terra.png" alt="Terra Bird" width="110" /> | <img src="Docs/Media/Bird_Venom.png" alt="Venom Bird" width="110" /> | <img src="Docs/Media/Bird_Solar.png" alt="Solar Bird" width="110" /> |

### ✨ 15 Unique Elemental Hybrid Evolutions / 15 Benzersiz Element Hibrit Evrimi

| Buhar Anka (Fire + Ice) | Plazma Şahini (Fire + Volt) | Magma Akbabası (Fire + Earth) | Asit Anka (Fire + Venom) | Güneş Anka (Fire + Solar) |
| :---: | :---: | :---: | :---: | :---: |
| <img src="Docs/Media/Hybrid_SteamPhoenix.png" alt="Steam Phoenix" width="110" /> | <img src="Docs/Media/Hybrid_PlasmaFalcon.png" alt="Plasma Falcon" width="110" /> | <img src="Docs/Media/Hybrid_MagmaGolem.png" alt="Magma Vulture" width="110" /> | <img src="Docs/Media/Hybrid_AcidPhoenix.png" alt="Acid Phoenix" width="110" /> | <img src="Docs/Media/Hybrid_SolarPhoenix.png" alt="Solar Phoenix" width="110" /> |

| Fırtına Kartalı (Ice + Volt) | Buzul Pelikanı (Ice + Earth) | Buzul Engerek (Ice + Venom) | Kutup Turnası (Ice + Solar) | Sismik Kuzgun (Volt + Earth) |
| :---: | :---: | :---: | :---: | :---: |
| <img src="Docs/Media/Hybrid_StormOwl.png" alt="Storm Eagle" width="110" /> | <img src="Docs/Media/Hybrid_GlacierPelican.png" alt="Glacier Pelican" width="110" /> | <img src="Docs/Media/Hybrid_FrostViper.png" alt="Frost Viper" width="110" /> | <img src="Docs/Media/Hybrid_SolarCrane.png" alt="Aurora Crane" width="110" /> | <img src="Docs/Media/Hybrid_SeismicRaven.png" alt="Seismic Raven" width="110" /> |

| Zehirli Şahin (Volt + Venom) | Yıldız Şahini (Volt + Solar) | Bataklık Akbabası (Earth + Venom) | Güneş Akbabası (Earth + Solar) | Tutulma Turnası (Venom + Solar) |
| :---: | :---: | :---: | :---: | :---: |
| <img src="Docs/Media/Hybrid_ToxicThunder.png" alt="Toxic Falcon" width="110" /> | <img src="Docs/Media/Hybrid_StarFalcon.png" alt="Star Falcon" width="110" /> | <img src="Docs/Media/Hybrid_SwampVulture.png" alt="Swamp Vulture" width="110" /> | <img src="Docs/Media/Hybrid_SunVulture.png" alt="Sun Vulture" width="110" /> | <img src="Docs/Media/Hybrid_EclipseCrane.png" alt="Eclipse Crane" width="110" /> |

### 👹 4 Stage Bosses & Key Enemies / 4 Bölüm Sonu Boss'u & Düşmanlar

| Kadim Orman Golemi (Stage 10 Boss) | Kızıl Kraliçe Eşekarısı (Stage 20 Boss) | Buzul Ejderhası (Stage 25 Boss) | Kadim Spor Lordu (Stage 30 Boss) |
| :---: | :---: | :---: | :---: |
| <img src="Docs/Media/Enemy_ForestGolem.png" alt="Forest Golem Boss" width="145" /> | <img src="Docs/Media/Enemy_QueenHornet.png" alt="Queen Hornet Boss" width="145" /> | <img src="Docs/Media/Enemy_FrostWyvern.png" alt="Frost Wyvern Boss" width="145" /> | <img src="Docs/Media/Enemy_MushroomOverlord.png" alt="Mushroom Overlord Boss" width="145" /> |

| Zırhlı Böcek (Armored) | Gece Kargası (Flying) | Kristal Kaplumbağa (Snow) | Gölge Şamanı (Debuffer) | Vampir Yarasa (Swarm) | Spor Püskürtücü (Spore) |
| :---: | :---: | :---: | :---: | :---: | :---: |
| <img src="Docs/Media/Enemy_ArmoredBug.png" alt="Armored Bug" width="105" /> | <img src="Docs/Media/Enemy_NightCrow.png" alt="Night Crow" width="105" /> | <img src="Docs/Media/Enemy_CrystalTortoise.png" alt="Crystal Tortoise" width="105" /> | <img src="Docs/Media/Enemy_ShadowShaman.png" alt="Shadow Shaman" width="105" /> | <img src="Docs/Media/Enemy_VampireBat.png" alt="Vampire Bat" width="105" /> | <img src="Docs/Media/Enemy_SporePuffer.png" alt="Spore Puffer" width="105" /> |

### 🏰 Base Defense Structures & Geometric 9-Slice UI / Üs Savunma Yapıları & Arayüz

| Arı Kovanı (Beehive) | Dikenli Kök Barikatı (Thorn Barricade) | Kehribar Kristal Kulesi (Amber Crystal) | Rüzgâr Totemi (Wind Totem) |
| :---: | :---: | :---: | :---: |
| <img src="Docs/Media/Structure_Beehive.png" alt="Beehive Structure" width="145" /> | <img src="Docs/Media/Structure_ThornBarricade.png" alt="Thorn Barricade Structure" width="185" /> | <img src="Docs/Media/Structure_AmberCrystal.png" alt="Amber Crystal Spire" width="145" /> | <img src="Docs/Media/Structure_WindTotem.png" alt="Wind Totem Structure" width="145" /> |

| Parchment Panel (9-Slice `64,64,64,64`) | Wooden Button (9-Slice `48,32,48,32`) |
| :---: | :---: |
| <img src="Docs/Media/UI_ParchmentPanel.png" alt="Geometric Parchment Panel" width="240" /> | <img src="Docs/Media/UI_WoodButton.png" alt="Geometric Wood Button" width="240" /> |

---

## 🏗️ Architecture / Mimari

Avian Bastion follows a modular, **data-driven Unity C# architecture** designed for maintainability and zero-manual-setup reproducibility:

```text
Assets/_Project/
├── Art/
│   ├── Birds/            # Clean 512x512 RGBA Style 2 Geometric Flat Base & Hybrid bird sprites
│   ├── Enemies/          # Clean 512x512 RGBA Style 2 enemy & boss sprites
│   ├── Environment/      # 3 vertical 1080x1920 Style 2 biome battlefields
│   ├── Structures/       # 4 physical Sacred Tree defense structure sprites
│   ├── UI/               # 9-slice geometric UI & Dynamic Turkish SDFAA TMP Font
│   └── Raw/              # Raw source artwork processed automatically by RawArtConverter
├── Audio/                # 23 procedurally generated 16-bit PCM .wav SFX & woodland BGM
├── Data/
│   ├── Birds/            # BirdDataSO ScriptableObjects (6 Base + 15 Hybrids)
│   ├── Enemies/          # EnemyDataSO ScriptableObjects (13 Archetypes & Bosses)
│   └── Recipes/          # RecipeDataSO ScriptableObjects (Complete C(6,2) Hybrid Matrix)
├── Editor/
│   └── BalanceSimulator.cs # Headless 5,436-match telemetry & squad balance simulator
├── Prefabs/              # BirdUnit, NestSlot, EnemyBase, Projectile, XPFeather, FloatingCombatText
├── Scenes/
│   └── Phase1_Prototype.unity
└── Scripts/
    ├── Combat/           # BaseDefenseController, EnemyBase, Projectile, SacredTree, WaveManager, CombatVFX
    ├── Core/             # StageManager, MetaProgressionManager, ExperienceManager, RogueliteModifierManager, GameEvents, SoundManager
    ├── Data/             # BirdDataSO, EnemyDataSO, RecipeDataSO, UpgradeCardData, BirdEnums
    ├── Grid/             # GridManager, BirdUnit, BirdDragHandler, MergeResolver, NestSlot
    ├── UI/               # MainHubUI, Phase1HUDController, LevelUpUI, StageVictoryUI
    └── Editor/           # ProjectBuilder, RawArtConverter, UIArtGenerator, AudioGenerator
```

### Engineering Highlights

- **ScriptableObject-Driven Data Layer:** Every bird (`BirdDataSO`), enemy (`EnemyDataSO`), and hybrid fusion recipe (`RecipeDataSO`) is cleanly decoupled from runtime logic.
- **Event-Driven Communication (`GameEvents`):** Combat, XP collection, merging, meta-progression, and UI updates communicate through static strongly-typed C# events without tight coupling.
- **Automated Balance Engineering (`BalanceSimulator.cs`):**
  - Headless C# combat simulator executing **5,436 matches** across all **15 2-bird squad combinations** (`C(6,2)`) to quantify DPS, wave clear rates, and boss lethality.
  - Replaced binary air immunity with tactical resistance modifiers, resolved a hybrid beam AoE/chain targeting defect, and tuned **13/15 squads** into a balanced **40%–58% win-rate band**.
- **Automated Editor Asset Pipeline:**
  - `RawArtConverter.cs`: Scans `Assets/_Project/Art/Raw/`, classifies artwork automatically via timestamp, aspect ratio, and color-signature analysis, performs 4-connected BFS Flood-Fill transparency removal & halo de-fringing, and configures exact Sprite PPU & 9-Slice borders.
  - `UIArtGenerator.cs`: Generates a Dynamic SDFAA `TMP_FontAsset` supporting full Turkish glyphs (`Ç, Ğ, İ, Ö, Ş, Ü`) and clean geometric fallback UI sprites.
  - `AudioGenerator.cs`: Synthesizes 23 crisp 16-bit PCM `.wav` SFX & BGM assets in-editor with zero external audio dependencies.
  - `ProjectBuilder.cs`: Rebuilds all ScriptableObjects, Prefabs, and the complete `Phase1_Prototype.unity` scene in a single click via **`AvianBastion > Build Full Game Loop`**.

---

## 🚀 Getting Started / Kurulum

### Requirements / Gereksinimler
- **Unity Hub** & **Unity 6 (`6000.6.5f1`)** (2D URP Template)

### Local Setup / Yerel Çalıştırma
1. **Clone the repository / Depoyu klonlayın:**
   ```bash
   git clone https://github.com/tarikmirzaomerli/AvianBastion.git
   ```
2. **Open in Unity 6:** Add the cloned project folder in **Unity Hub** and open it with **Unity `6000.6.5f1`**.
3. **Open the main scene:** Navigate to `Assets/_Project/Scenes/Phase1_Prototype.unity`.
4. **Set Portrait Aspect Ratio:** In the **Game** view, select **`9:16` Portrait** (or `1080×1920`).
5. **Press Play ▶** — You start cleanly at **Stage 1, 0 Amber, Kızılgerdan unlocked** in the Sacred Tree Hub.
6. *(Optional)* **One-Click Full Rebuild:** Run **`AvianBastion > Build Full Game Loop`** from the top Unity menu bar at any time to re-process `Raw/` art, regenerate procedural audio/UI assets, and rebuild/save the scene automatically.

---

<div align="center">
  <sub>Built with Unity 6 & C# • Crafted for Portfolio Showcase</sub>
</div>
