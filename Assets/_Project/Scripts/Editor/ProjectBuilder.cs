using System.Collections.Generic;
using System.IO;
using AvianBastion.Combat;
using AvianBastion.Core;
using AvianBastion.Data;
using AvianBastion.Grid;
using AvianBastion.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

namespace AvianBastion.EditorTools
{
    /// <summary>
    /// One-click Full Game Loop builder for Avian Bastion.
    /// - Converts Assets/_Project/Art/Raw/*.jfif into flood-fill transparent PNG sprites.
    /// - Generates 9-slice Indie Doodle UI sprites (WoodPanel, ParchmentCard, 3D Buttons, ProgressBars)
    ///   and a saved Turkish-ready Dynamic SDFAA TMP_FontAsset via UIArtGenerator.
    /// - Builds a razor-sharp 100% TextMeshProUGUI 9:16 Portrait interface with zero legacy Text/Outline.
    /// </summary>
    public static class ProjectBuilder
    {
        private const string ProjectRoot = "Assets/_Project";
        private const string ArtFolder = ProjectRoot + "/Art/Placeholders";
        private const string BirdsDataFolder = ProjectRoot + "/Data/Birds";
        private const string RecipesDataFolder = ProjectRoot + "/Data/Recipes";
        private const string EnemiesDataFolder = ProjectRoot + "/Data/Enemies";
        private const string PrefabsFolder = ProjectRoot + "/Prefabs";
        private const string ScenesFolder = ProjectRoot + "/Scenes";
        private const string PrototypeScenePath = ScenesFolder + "/Phase1_Prototype.unity";

        private const float DefenseBreachLineY = -0.75f;
        private const float GridCenterY = -2.35f;

        // Crisp Indie Doodle Ink & Parchment Typography Palette
        private static readonly Color InkBlack = new Color(0.08f, 0.05f, 0.03f, 1f);
        private static readonly Color InkBrown = new Color32(0x2B, 0x18, 0x10, 0xFF);           // #2B1810
        private static readonly Color WoodTextMid = new Color32(0x2B, 0x18, 0x10, 0xFF);        // #2B1810
        private static readonly Color CreamLight = new Color(1.00f, 0.973f, 0.906f, 1f);        // #FFF8E7
        private static readonly Color ParchmentFill = new Color(0.961f, 0.902f, 0.784f, 1f);    // #F5E6C8
        private static readonly Color GoldBright = new Color(1.00f, 0.824f, 0.298f, 1f);        // #FFD24C
        private static readonly Color AmberDeep = new Color(0.95f, 0.66f, 0.12f, 1f);

        private enum HybridArtStyle
        {
            SteamPhoenix,
            PlasmaFalcon,
            MagmaVulture,
            StormEagle,
            GlacierPelican,
            SeismicRaven
        }

        [MenuItem("AvianBastion/Build Phase 1 Prototype")]
        public static void BuildPhase1Prototype() => BuildFullGameLoop();

        [MenuItem("AvianBastion/Build Combat Loop")]
        public static void BuildCombatLoopPrototype() => BuildFullGameLoop();

        [MenuItem("AvianBastion/Build Phase 2 Roguelite")]
        public static void BuildPhase2Roguelite() => BuildFullGameLoop();

        [MenuItem("AvianBastion/Reset All Progress (Start From 0)")]
        public static void ResetAllProgressFromZero()
        {
            PlayerPrefs.DeleteAll();
            PlayerPrefs.Save();
            SpeciesDiscoveryBook.ResetAll();

            MetaProgressionManager meta = Object.FindAnyObjectByType<MetaProgressionManager>();
            if (meta != null)
            {
                meta.ResetAllMetaProgress();
            }

            StageManager stage = Object.FindAnyObjectByType<StageManager>();
            if (stage != null && Application.isPlaying)
            {
                stage.EnterMainHub();
            }

            Debug.Log("[AvianBastion] Tüm ilerleme 0'dan başlatılmak üzere sıfırlandı! (Bölüm 1 • 0 Kehribar • Yalnızca Kızılgerdan açık)");
        }

        [MenuItem("AvianBastion/Build Full Game Loop")]
        public static void BuildFullGameLoop()
        {
            EnsureDirectories();

            // 0. Convert raw .jfif/.jpg/.png artwork into transparent PNG sprites
            ConvertedArtBundle rawArt = RawArtConverter.ConvertAndLoadAllRawArt();

            // 1. Generate 9-slice Indie Doodle UI sprites + Dynamic SDFAA TMP FontAsset (preserving hand-drawn Hub BG, Parchment Panel & Wood Button!)
            DoodleUIArtBundle uiArt = UIArtGenerator.GenerateAndLoadAll(
                rawArt.HubSanctuaryBg,
                rawArt.UiParchmentPanel,
                rawArt.UiWoodButton);

            // 1b. Generate procedural 16-bit PCM .wav SFX & seamless woodland BGM loop
            ProceduralAudioBundle audioBundle = AudioGenerator.GenerateAndLoadAll();

            // 2. Gameplay World Sprites (using converted Raw hand-drawn Structure_*.png with thick-ink fallback)
            Sprite nestSprite = CreateOrUpdateRealBirdNestSprite(ArtFolder + "/Nest_Sprite.png");
            Sprite highlightSprite = CreateOrUpdateSolidRoundedSprite(ArtFolder + "/Placeholder_SlotHighlight.png", Color.white, drawOutline: false);
            Sprite solidWhiteSprite = CreateOrUpdateSolidSquareSprite(ArtFolder + "/Placeholder_SolidWhite.png");
            Sprite projectileSprite = CreateOrUpdateProjectileSprite(ArtFolder + "/Placeholder_Projectile.png");
            Sprite xpFeatherSprite = CreateOrUpdateXPFeatherSprite(ArtFolder + "/Placeholder_XPFeather.png");
            Sprite beehiveStructureSprite = rawArt.StructureBeehive != null
                ? rawArt.StructureBeehive
                : CreateOrUpdateBeehiveSprite(RawArtConverter.StructureBeehivePath);
            Sprite thornBarricadeSprite = rawArt.StructureThornBarricade != null
                ? rawArt.StructureThornBarricade
                : CreateOrUpdateThornBarricadeSprite(RawArtConverter.StructureThornBarricadePath);
            Sprite amberCrystalSprite = rawArt.StructureAmberCrystal != null
                ? rawArt.StructureAmberCrystal
                : CreateOrUpdateAmberCrystalSprite(RawArtConverter.StructureAmberCrystalPath);
            Sprite windTotemBaseSprite = rawArt.StructureWindTotem != null
                ? rawArt.StructureWindTotem
                : CreateOrUpdateWindTotemBaseSprite(RawArtConverter.StructureWindTotemPath);
            Sprite windTotemBladesSprite = rawArt.StructureWindTotem != null
                ? null
                : CreateOrUpdateWindTotemBladesSprite(ArtFolder + "/Structure_WindTotemBlades.png");

            // Enemy & Boss Sprites
            Sprite fastBugSprite = rawArt.EnemyShadowBug != null ? rawArt.EnemyShadowBug : CreateOrUpdateFastBugSprite(ArtFolder + "/Enemy_HizliBocek.png");
            Sprite armoredBugSprite = rawArt.EnemyArmoredBug != null ? rawArt.EnemyArmoredBug : CreateOrUpdateArmoredBugSprite(ArtFolder + "/Enemy_ZirhliBocek.png");
            Sprite flyingCrowSprite = rawArt.EnemyNightCrow != null ? rawArt.EnemyNightCrow : CreateOrUpdateFlyingCrowSprite(ArtFolder + "/Enemy_UcanKarga.png");
            Sprite forestGolemSprite = rawArt.EnemyForestGolem != null ? rawArt.EnemyForestGolem : CreateOrUpdateForestGolemBossSprite(ArtFolder + "/Enemy_KadimOrmanGolemi.png");
            Sprite swampLeechSprite = rawArt.EnemySwampLeech != null ? rawArt.EnemySwampLeech : CreateOrUpdateFastBugSprite(ArtFolder + "/Enemy_SwampLeech.png");
            Sprite porcupineBugSprite = rawArt.EnemyPorcupineBug != null ? rawArt.EnemyPorcupineBug : CreateOrUpdateArmoredBugSprite(ArtFolder + "/Enemy_PorcupineBug.png");
            Sprite shadowShamanSprite = rawArt.EnemyShadowShaman != null ? rawArt.EnemyShadowShaman : CreateOrUpdateFastBugSprite(ArtFolder + "/Enemy_ShadowShaman.png");
            Sprite queenHornetSprite = rawArt.EnemyQueenHornet != null ? rawArt.EnemyQueenHornet : CreateOrUpdateQueenHornetBossSprite(ArtFolder + "/Enemy_QueenHornet.png");
            Sprite crystalTortoiseSprite = rawArt.EnemyCrystalTortoise != null ? rawArt.EnemyCrystalTortoise : CreateOrUpdateArmoredBugSprite(ArtFolder + "/Enemy_CrystalTortoise.png");
            Sprite vampireBatSprite = rawArt.EnemyVampireBat != null ? rawArt.EnemyVampireBat : CreateOrUpdateFlyingCrowSprite(ArtFolder + "/Enemy_VampireBat.png");
            Sprite sporePufferSprite = rawArt.EnemySporePuffer != null ? rawArt.EnemySporePuffer : CreateOrUpdateFastBugSprite(ArtFolder + "/Enemy_SporePuffer.png");
            Sprite frostWyvernSprite = rawArt.EnemyFrostWyvern != null ? rawArt.EnemyFrostWyvern : CreateOrUpdateFrostWyvernBossSprite(ArtFolder + "/Enemy_FrostWyvern.png");
            Sprite mushroomOverlordSprite = rawArt.EnemyMushroomOverlord != null ? rawArt.EnemyMushroomOverlord : CreateOrUpdateForestGolemBossSprite(ArtFolder + "/Enemy_MushroomOverlord.png");

            // Base Bird Colors
            Color fireColor = new Color(0.92f, 0.25f, 0.22f, 1f);
            Color iceColor = new Color(0.42f, 0.85f, 0.98f, 1f);
            Color lightningColor = new Color(1.00f, 0.84f, 0.14f, 1f);
            Color earthColor = new Color(0.62f, 0.44f, 0.26f, 1f);
            Color venomColor = new Color(0.24f, 0.86f, 0.36f, 1f);
            Color solarColor = new Color(1.00f, 0.86f, 0.34f, 1f);

            // Base Bird Sprites
            Sprite robinSprite = rawArt.BirdPyro != null ? rawArt.BirdPyro : CreateOrUpdateDetailedHybridSprite(ArtFolder + "/Bird_Kizilgerdan.png", fireColor, GoldBright, HybridArtStyle.SteamPhoenix);
            Sprite owlSprite = rawArt.BirdFrost != null ? rawArt.BirdFrost : CreateOrUpdateDetailedHybridSprite(ArtFolder + "/Bird_KarBaykusu.png", iceColor, Color.white, HybridArtStyle.GlacierPelican);
            Sprite finchSprite = rawArt.BirdVolt != null ? rawArt.BirdVolt : CreateOrUpdateDetailedHybridSprite(ArtFolder + "/Bird_SimsekIspinozu.png", lightningColor, GoldBright, HybridArtStyle.PlasmaFalcon);
            Sprite woodpeckerSprite = rawArt.BirdTerra != null ? rawArt.BirdTerra : CreateOrUpdateDetailedHybridSprite(ArtFolder + "/Bird_KayaAgackakani.png", earthColor, new Color(0.38f, 0.62f, 0.26f, 1f), HybridArtStyle.SeismicRaven);
            Sprite venomSprite = rawArt.BirdVenom != null ? rawArt.BirdVenom : CreateOrUpdateDetailedHybridSprite(ArtFolder + "/Bird_ZehirliSinekKusu.png", venomColor, new Color(0.56f, 0.22f, 0.78f, 1f), HybridArtStyle.StormEagle);
            Sprite solarSprite = rawArt.BirdSolar != null ? rawArt.BirdSolar : CreateOrUpdateDetailedHybridSprite(ArtFolder + "/Bird_GunesTurnasi.png", solarColor, Color.white, HybridArtStyle.SteamPhoenix);

            // Hand-Drawn Hybrid Bird Sprites directly from Assets/_Project/Art/Birds/Hybrid_*.png (zero old color-blend placeholders!)
            Sprite hybridSteam = rawArt.HybridSteamPhoenix != null
                ? rawArt.HybridSteamPhoenix
                : CreateOrUpdateDetailedHybridSprite(RawArtConverter.HybridSteamPhoenixPath, fireColor, iceColor, HybridArtStyle.SteamPhoenix);
            Sprite hybridPlasma = rawArt.HybridPlasmaFalcon != null
                ? rawArt.HybridPlasmaFalcon
                : CreateOrUpdateDetailedHybridSprite(RawArtConverter.HybridPlasmaFalconPath, fireColor, lightningColor, HybridArtStyle.PlasmaFalcon);
            Sprite hybridMagma = rawArt.HybridMagmaGolem != null
                ? rawArt.HybridMagmaGolem
                : CreateOrUpdateDetailedHybridSprite(RawArtConverter.HybridMagmaGolemPath, fireColor, earthColor, HybridArtStyle.MagmaVulture);
            Sprite hybridStorm = rawArt.HybridStormOwl != null
                ? rawArt.HybridStormOwl
                : CreateOrUpdateDetailedHybridSprite(RawArtConverter.HybridStormOwlPath, iceColor, lightningColor, HybridArtStyle.StormEagle);
            Sprite hybridToxic = rawArt.HybridToxicThunder != null
                ? rawArt.HybridToxicThunder
                : CreateOrUpdateDetailedHybridSprite(RawArtConverter.HybridToxicThunderPath, venomColor, lightningColor, HybridArtStyle.StormEagle);
            Sprite hybridSolar = rawArt.HybridSolarCrane != null
                ? rawArt.HybridSolarCrane
                : CreateOrUpdateDetailedHybridSprite(RawArtConverter.HybridSolarCranePath, solarColor, Color.white, HybridArtStyle.SteamPhoenix);

            Sprite steamSprite = hybridSteam;
            Sprite plasmaSprite = hybridPlasma;
            Sprite magmaSprite = hybridMagma;
            Sprite stormSprite = hybridStorm;
            Sprite glacierSprite = hybridStorm;
            Sprite seismicSprite = hybridMagma;
            Sprite acidPhoenixSprite = hybridToxic;
            Sprite frostViperSprite = hybridToxic;
            Sprite starFalconSprite = hybridSolar;
            Sprite sunVultureSprite = hybridSolar;
            Sprite eclipseCraneSprite = hybridToxic;
            Sprite solarPhoenixSprite = hybridPlasma;
            Sprite auroraCraneSprite = hybridSolar;
            Sprite voltViperSprite = hybridToxic;
            Sprite swampCondorSprite = hybridToxic;

            // 3. Create/Update 6 Base BirdDataSO Assets (Lv.1 base damage -20% so Merging Lv.2=2.3x, Lv.3=5.0x & Hybrids matter!)
            BirdDataSO robin = CreateOrUpdateBirdData(
                BirdsDataFolder + "/Bird_Kizilgerdan.asset",
                "base_kizilgerdan",
                "Kızılgerdan",
                "Yüksek tekil hedefli ateş atışları yapan çevik muhafız.",
                BirdElement.Fire,
                BirdAttackTag.SingleTarget,
                9.6f,
                1.30f,
                new Color(1f, 0.32f, 0.18f, 1f),
                fireColor,
                robinSprite);

            BirdDataSO owl = CreateOrUpdateBirdData(
                BirdsDataFolder + "/Bird_KarBaykusu.asset",
                "base_kar_baykusu",
                "Kar Baykuşu",
                "Delici buz mızrağı fırlatır; her 4. atışta yerde %40 yavaşlatan Buz Alanı bırakır.",
                BirdElement.Ice,
                BirdAttackTag.PiercingSlow,
                9.2f,
                1.14f,
                new Color(0.45f, 0.88f, 1f, 1f),
                iceColor,
                owlSprite);

            BirdDataSO finch = CreateOrUpdateBirdData(
                BirdsDataFolder + "/Bird_SimsekIspinozu.asset",
                "base_simsek_ispinozu",
                "Şimşek İspinozu",
                "Hava Savunması: Uçan hedeflere +%35 bonus hasar verir, hızlı ateş eder ve 2 hedefe yıldırım sektirir.",
                BirdElement.Lightning,
                BirdAttackTag.AntiAirChain,
                7.8f,
                1.85f,
                new Color(1f, 0.90f, 0.20f, 1f),
                lightningColor,
                finchSprite);

            BirdDataSO woodpecker = CreateOrUpdateBirdData(
                BirdsDataFolder + "/Bird_KayaAgackakani.asset",
                "base_kaya_agackakani",
                "Kaya Ağaçkakanı",
                "Zırh Kırma: Zırhlı böceklerin ağır kabuklarını parçalar.",
                BirdElement.Earth,
                BirdAttackTag.ArmorShatter,
                13.6f,
                0.92f,
                new Color(0.76f, 0.54f, 0.30f, 1f),
                earthColor,
                woodpeckerSprite);

            BirdDataSO venomBird = CreateOrUpdateBirdData(
                BirdsDataFolder + "/Bird_ZehirliSinekKusu.asset",
                "base_zehirli_sinek_kusu",
                "Zehirli Sinekkuşu",
                "Çok hızlı zehir iğneleri atar ve 4 kata kadar biriken gerçek zehir hasarı (DoT) verir.",
                BirdElement.Venom,
                BirdAttackTag.VenomDoT,
                7.4f,
                2.40f,
                new Color(0.32f, 0.96f, 0.36f, 1f),
                venomColor,
                venomSprite);

            BirdDataSO solarBird = CreateOrUpdateBirdData(
                BirdsDataFolder + "/Bird_GunesTurnasi.asset",
                "base_gunes_turnasi",
                "Güneş Turnası",
                "Şerit boyunca delici ışık huzmesi atar; her 5. atışta Kritik Patlama (FLASH!).",
                BirdElement.Solar,
                BirdAttackTag.SolarBeamCrit,
                15.6f,
                1.15f,
                new Color(1.00f, 0.90f, 0.32f, 1f),
                solarColor,
                solarSprite);

            List<BirdDataSO> baseBirds = new List<BirdDataSO> { robin, owl, finch, woodpecker, venomBird, solarBird };

            // 4. Create/Update 11 Hybrid BirdDataSO Assets (6 classic + 5 Venom/Solar hybrids!)
            BirdDataSO steamPhoenix = CreateOrUpdateBirdData(
                BirdsDataFolder + "/Bird_BuharAlbatrosu.asset",
                "hybrid_buhar_albatrosu",
                "Buhar Anka",
                "Ateş + Buz: Kaynar buhar dalgasıyla geniş alanda yavaşlatır.",
                BirdElement.Hybrid,
                BirdAttackTag.AoE | BirdAttackTag.PiercingSlow,
                22.5f,
                1.28f,
                new Color(0.95f, 0.72f, 0.88f, 1f),
                new Color(0.88f, 0.58f, 0.78f, 1f),
                steamSprite);

            BirdDataSO plasmaFalcon = CreateOrUpdateBirdData(
                BirdsDataFolder + "/Bird_PlazmaSahini.asset",
                "hybrid_plazma_sahini",
                "Plazma Şahini",
                "Ateş + Şimşek: Patlayıcı plazma darbesiyle hava hedeflerine bonus hasar ve yıldırım zinciri atar.",
                BirdElement.Hybrid,
                BirdAttackTag.AoE | BirdAttackTag.AntiAirChain,
                17.5f,
                1.40f,
                new Color(1f, 0.62f, 0.12f, 1f),
                new Color(1f, 0.55f, 0.15f, 1f),
                plasmaSprite);

            BirdDataSO magmaVulture = CreateOrUpdateBirdData(
                BirdsDataFolder + "/Bird_MagmaAkbabasi.asset",
                "hybrid_magma_akbabasi",
                "Magma Akbabası",
                "Ateş + Toprak: Zırhları eriten lav bombaları yağdırır.",
                BirdElement.Hybrid,
                BirdAttackTag.AoE | BirdAttackTag.ArmorShatter,
                28f,
                0.95f,
                new Color(0.92f, 0.28f, 0.08f, 1f),
                new Color(0.82f, 0.30f, 0.14f, 1f),
                magmaSprite);

            BirdDataSO stormEagle = CreateOrUpdateBirdData(
                BirdsDataFolder + "/Bird_FirtinaKartali.asset",
                "hybrid_firtina_kartali",
                "Fırtına Kartalı",
                "Buz + Şimşek: Dondurucu fırtına ve zincirleme yıldırım çağırır.",
                BirdElement.Hybrid,
                BirdAttackTag.PiercingSlow | BirdAttackTag.AntiAirChain,
                22f,
                1.62f,
                new Color(0.36f, 0.90f, 0.92f, 1f),
                new Color(0.38f, 0.86f, 0.88f, 1f),
                stormSprite);

            BirdDataSO glacierPelican = CreateOrUpdateBirdData(
                BirdsDataFolder + "/Bird_BuzulPelikani.asset",
                "hybrid_buzul_pelikani",
                "Buzul Pelikanı",
                "Buz + Toprak: Dev buzul kayalarıyla zırh kırar ve dondurur.",
                BirdElement.Hybrid,
                BirdAttackTag.PiercingSlow | BirdAttackTag.ArmorShatter | BirdAttackTag.AoE,
                21.5f,
                0.94f,
                new Color(0.50f, 0.72f, 0.86f, 1f),
                new Color(0.54f, 0.70f, 0.80f, 1f),
                glacierSprite);

            BirdDataSO seismicRaven = CreateOrUpdateBirdData(
                BirdsDataFolder + "/Bird_SismikKuzgun.asset",
                "hybrid_sismik_kuzgun",
                "Sismik Kuzgun",
                "Şimşek + Toprak: Tektonik şok dalgalarıyla zırhlı sürüleri sarsar.",
                BirdElement.Hybrid,
                BirdAttackTag.AntiAirChain | BirdAttackTag.ArmorShatter,
                21.5f,
                1.35f,
                new Color(0.86f, 0.70f, 0.14f, 1f),
                new Color(0.82f, 0.68f, 0.18f, 1f),
                seismicSprite);

            BirdDataSO acidPhoenix = CreateOrUpdateBirdData(
                BirdsDataFolder + "/Bird_AsitAnka.asset",
                "hybrid_asit_anka",
                "Asit Anka",
                "Ateş + Zehir: Patlayıcı asit bulutuyla geniş alanda zehirler.",
                BirdElement.Hybrid,
                BirdAttackTag.AoE | BirdAttackTag.VenomDoT,
                18.5f,
                1.55f,
                new Color(0.62f, 0.96f, 0.24f, 1f),
                new Color(0.75f, 0.45f, 0.20f, 1f),
                acidPhoenixSprite);

            BirdDataSO frostViper = CreateOrUpdateBirdData(
                BirdsDataFolder + "/Bird_BuzulEngerek.asset",
                "hybrid_buzul_engerek",
                "Buzul Engerek",
                "Buz + Zehir: Donduran ve eriten delici zehir mızrakları.",
                BirdElement.Hybrid,
                BirdAttackTag.PiercingSlow | BirdAttackTag.VenomDoT,
                22f,
                1.80f,
                new Color(0.28f, 0.94f, 0.72f, 1f),
                new Color(0.30f, 0.86f, 0.70f, 1f),
                frostViperSprite);

            BirdDataSO starFalcon = CreateOrUpdateBirdData(
                BirdsDataFolder + "/Bird_YildizSahini.asset",
                "hybrid_yildiz_sahini",
                "Yıldız Şahini",
                "Şimşek + Işık: Hava hedeflerini de delen yıldız huzmesi.",
                BirdElement.Hybrid,
                BirdAttackTag.AntiAirChain | BirdAttackTag.SolarBeamCrit,
                26f,
                1.45f,
                new Color(1.00f, 0.94f, 0.45f, 1f),
                new Color(1.00f, 0.88f, 0.24f, 1f),
                starFalconSprite);

            BirdDataSO sunVulture = CreateOrUpdateBirdData(
                BirdsDataFolder + "/Bird_GunesAkbabasi.asset",
                "hybrid_gunes_akbabasi",
                "Güneş Akbabası",
                "Toprak + Işık: Zırh parçalayan kavurucu güneş sütunu.",
                BirdElement.Hybrid,
                BirdAttackTag.ArmorShatter | BirdAttackTag.SolarBeamCrit,
                32f,
                1.05f,
                new Color(1.00f, 0.78f, 0.22f, 1f),
                new Color(0.92f, 0.64f, 0.18f, 1f),
                sunVultureSprite);

            BirdDataSO eclipseCrane = CreateOrUpdateBirdData(
                BirdsDataFolder + "/Bird_TutulmaTurnasi.asset",
                "hybrid_tutulma_turnasi",
                "Tutulma Turnası",
                "Zehir + Işık: Tüm şeridi zehirleyen kritik tutulma huzmesi!",
                BirdElement.Hybrid,
                BirdAttackTag.VenomDoT | BirdAttackTag.SolarBeamCrit,
                29f,
                1.65f,
                new Color(0.76f, 1.00f, 0.36f, 1f),
                new Color(0.60f, 0.90f, 0.42f, 1f),
                eclipseCraneSprite);

            BirdDataSO solarPhoenix = CreateOrUpdateBirdData(
                BirdsDataFolder + "/Bird_GunesAnka.asset",
                "hybrid_gunes_anka",
                "Güneş Anka",
                "Ateş + Işık: Patlayıcı güneş huzmesiyle şeritteki tüm hedefleri kavurur!",
                BirdElement.Hybrid,
                BirdAttackTag.AoE | BirdAttackTag.SolarBeamCrit,
                29f,
                1.32f,
                new Color(1.00f, 0.68f, 0.18f, 1f),
                new Color(1.00f, 0.52f, 0.16f, 1f),
                solarPhoenixSprite);

            BirdDataSO auroraCrane = CreateOrUpdateBirdData(
                BirdsDataFolder + "/Bird_KutupTurnasi.asset",
                "hybrid_kutup_turnasi",
                "Kutup Turnası",
                "Buz + Işık: Şerit boyunca dondurucu kutup ışığı ve Buz Alanı yayar!",
                BirdElement.Hybrid,
                BirdAttackTag.PiercingSlow | BirdAttackTag.SolarBeamCrit,
                29f,
                1.40f,
                new Color(0.64f, 0.96f, 1.00f, 1f),
                new Color(0.54f, 0.90f, 0.96f, 1f),
                auroraCraneSprite);

            BirdDataSO voltViper = CreateOrUpdateBirdData(
                BirdsDataFolder + "/Bird_ZehirliSahin.asset",
                "hybrid_zehirli_sahin",
                "Zehirli Şahin",
                "Şimşek + Zehir: Hava hedeflerine bonus hasarlı zehirli şimşek zinciri atar!",
                BirdElement.Hybrid,
                BirdAttackTag.AntiAirChain | BirdAttackTag.VenomDoT,
                22f,
                2.00f,
                new Color(0.72f, 0.98f, 0.22f, 1f),
                new Color(0.54f, 0.92f, 0.28f, 1f),
                voltViperSprite);

            BirdDataSO swampCondor = CreateOrUpdateBirdData(
                BirdsDataFolder + "/Bird_BataklikAkbabasi.asset",
                "hybrid_bataklik_akbabasi",
                "Bataklık Akbabası",
                "Toprak + Zehir: Zırhları parçalayan asitli kaya parçaları fırlatır!",
                BirdElement.Hybrid,
                BirdAttackTag.ArmorShatter | BirdAttackTag.VenomDoT,
                28f,
                1.42f,
                new Color(0.46f, 0.78f, 0.26f, 1f),
                new Color(0.42f, 0.66f, 0.24f, 1f),
                swampCondorSprite);

            // 5. Create/Update All 15 Dual-Hybrid RecipeDataSO Assets (Complete C(6,2) matrix!)
            List<RecipeDataSO> recipes = new List<RecipeDataSO>
            {
                CreateOrUpdateRecipe(RecipesDataFolder + "/Recipe_Fire_Ice.asset", robin, owl, steamPhoenix),
                CreateOrUpdateRecipe(RecipesDataFolder + "/Recipe_Fire_Lightning.asset", robin, finch, plasmaFalcon),
                CreateOrUpdateRecipe(RecipesDataFolder + "/Recipe_Fire_Earth.asset", robin, woodpecker, magmaVulture),
                CreateOrUpdateRecipe(RecipesDataFolder + "/Recipe_Ice_Lightning.asset", owl, finch, stormEagle),
                CreateOrUpdateRecipe(RecipesDataFolder + "/Recipe_Ice_Earth.asset", owl, woodpecker, glacierPelican),
                CreateOrUpdateRecipe(RecipesDataFolder + "/Recipe_Lightning_Earth.asset", finch, woodpecker, seismicRaven),
                CreateOrUpdateRecipe(RecipesDataFolder + "/Recipe_Fire_Venom.asset", robin, venomBird, acidPhoenix),
                CreateOrUpdateRecipe(RecipesDataFolder + "/Recipe_Ice_Venom.asset", owl, venomBird, frostViper),
                CreateOrUpdateRecipe(RecipesDataFolder + "/Recipe_Lightning_Solar.asset", finch, solarBird, starFalcon),
                CreateOrUpdateRecipe(RecipesDataFolder + "/Recipe_Earth_Solar.asset", woodpecker, solarBird, sunVulture),
                CreateOrUpdateRecipe(RecipesDataFolder + "/Recipe_Venom_Solar.asset", venomBird, solarBird, eclipseCrane),
                CreateOrUpdateRecipe(RecipesDataFolder + "/Recipe_Fire_Solar.asset", robin, solarBird, solarPhoenix),
                CreateOrUpdateRecipe(RecipesDataFolder + "/Recipe_Ice_Solar.asset", owl, solarBird, auroraCrane),
                CreateOrUpdateRecipe(RecipesDataFolder + "/Recipe_Lightning_Venom.asset", finch, venomBird, voltViper),
                CreateOrUpdateRecipe(RecipesDataFolder + "/Recipe_Earth_Venom.asset", woodpecker, venomBird, swampCondor)
            };

            // 6. Create/Update All 13 EnemyDataSO Assets (Golden Sweet Spot HP, 6-Hit Boss Shields & 40 Boss Base Damage!)
            EnemyDataSO fastBug = CreateOrUpdateEnemyData(
                EnemiesDataFolder + "/Enemy_HizliBocek.asset",
                "enemy_hizli_bocek",
                "Gölge Böceği",
                EnemyArchetype.FastBug,
                hp: 52f,
                speed: 1.21f,
                damage: 8,
                energyReward: 4,
                xpValue: 5,
                boss: false,
                flying: false,
                armored: false,
                damageReduction: 0f,
                shatterHits: 0,
                shieldHits: 0,
                fastBugSprite,
                new Vector3(0.86f, 0.86f, 1f));

            EnemyDataSO armoredBug = CreateOrUpdateEnemyData(
                EnemiesDataFolder + "/Enemy_ZirhliBocek.asset",
                "enemy_zirhli_bocek",
                "Zırhlı Gergedan",
                EnemyArchetype.ArmoredBug,
                hp: 115f,
                speed: 0.60f,
                damage: 15,
                energyReward: 7,
                xpValue: 12,
                boss: false,
                flying: false,
                armored: true,
                damageReduction: 0.60f,
                shatterHits: 3,
                shieldHits: 0,
                armoredBugSprite,
                new Vector3(1.05f, 1.05f, 1f));

            EnemyDataSO flyingCrow = CreateOrUpdateEnemyData(
                EnemiesDataFolder + "/Enemy_UcanKarga.asset",
                "enemy_ucan_karga",
                "Gece Kargası",
                EnemyArchetype.FlyingCrow,
                hp: 60f,
                speed: 0.99f,
                damage: 12,
                energyReward: 6,
                xpValue: 7,
                boss: false,
                flying: true,
                armored: false,
                damageReduction: 0f,
                shatterHits: 0,
                shieldHits: 0,
                flyingCrowSprite,
                new Vector3(0.98f, 0.98f, 1f));

            EnemyDataSO forestGolemBoss = CreateOrUpdateEnemyData(
                EnemiesDataFolder + "/Enemy_KadimOrmanGolemi.asset",
                "boss_kadim_orman_golemi",
                "Kadim Orman Golemi",
                EnemyArchetype.ForestGolemBoss,
                hp: 440f,
                speed: 0.33f,
                damage: 40,
                energyReward: 20,
                xpValue: 45,
                boss: true,
                flying: false,
                armored: false,
                damageReduction: 0f,
                shatterHits: 0,
                shieldHits: 6,
                forestGolemSprite,
                new Vector3(1.55f, 1.55f, 1f));

            EnemyDataSO swampLeech = CreateOrUpdateEnemyData(
                EnemiesDataFolder + "/Enemy_BataklikSulugu.asset",
                "enemy_bataklik_sulugu",
                "Bataklık Sülüğü",
                EnemyArchetype.SwampLeech,
                hp: 90f,
                speed: 0.81f,
                damage: 12,
                energyReward: 6,
                xpValue: 8,
                boss: false,
                flying: false,
                armored: false,
                damageReduction: 0f,
                shatterHits: 0,
                shieldHits: 0,
                swampLeechSprite,
                new Vector3(1.00f, 1.00f, 1f));

            EnemyDataSO queenHornetBoss = CreateOrUpdateEnemyData(
                EnemiesDataFolder + "/Enemy_KraliceEsekarisi.asset",
                "boss_kralice_esekarisi",
                "Kızıl Kraliçe Eşekarısı",
                EnemyArchetype.QueenHornetBoss,
                hp: 660f,
                speed: 0.49f,
                damage: 40,
                energyReward: 25,
                xpValue: 60,
                boss: true,
                flying: true,
                armored: false,
                damageReduction: 0f,
                shatterHits: 0,
                shieldHits: 6,
                queenHornetSprite,
                new Vector3(1.55f, 1.55f, 1f));

            EnemyDataSO porcupineBug = CreateOrUpdateEnemyData(
                EnemiesDataFolder + "/Enemy_DikenliKirpiBocegi.asset",
                "enemy_dikenli_kirpi",
                "Dikenli Kirpi Böceği",
                EnemyArchetype.PorcupineBug,
                hp: 115f,
                speed: 0.77f,
                damage: 14,
                energyReward: 7,
                xpValue: 10,
                boss: false,
                flying: false,
                armored: false,
                damageReduction: 0f,
                shatterHits: 0,
                shieldHits: 0,
                porcupineBugSprite,
                new Vector3(1.02f, 1.02f, 1f));

            EnemyDataSO shadowShaman = CreateOrUpdateEnemyData(
                EnemiesDataFolder + "/Enemy_GolgeSamani.asset",
                "enemy_golge_samani",
                "Gölge Şamanı",
                EnemyArchetype.ShadowShaman,
                hp: 125f,
                speed: 0.67f,
                damage: 16,
                energyReward: 8,
                xpValue: 12,
                boss: false,
                flying: false,
                armored: false,
                damageReduction: 0f,
                shatterHits: 0,
                shieldHits: 0,
                shadowShamanSprite,
                new Vector3(1.08f, 1.08f, 1f));

            EnemyDataSO crystalTortoise = CreateOrUpdateEnemyData(
                EnemiesDataFolder + "/Enemy_KristalKaplumbaga.asset",
                "enemy_kristal_kaplumbaga",
                "Kristal Kaplumbağa",
                EnemyArchetype.CrystalTortoise,
                hp: 200f,
                speed: 0.48f,
                damage: 22,
                energyReward: 10,
                xpValue: 16,
                boss: false,
                flying: false,
                armored: false,
                damageReduction: 0f,
                shatterHits: 0,
                shieldHits: 0,
                crystalTortoiseSprite,
                new Vector3(1.14f, 1.14f, 1f),
                elemResistance: 0.30f);

            EnemyDataSO vampireBat = CreateOrUpdateEnemyData(
                EnemiesDataFolder + "/Enemy_VampirYarasa.asset",
                "enemy_vampir_yarasa",
                "Vampir Yarasa",
                EnemyArchetype.VampireBat,
                hp: 95f,
                speed: 1.18f,
                damage: 16,
                energyReward: 8,
                xpValue: 12,
                boss: false,
                flying: true,
                armored: false,
                damageReduction: 0f,
                shatterHits: 0,
                shieldHits: 0,
                vampireBatSprite,
                new Vector3(1.00f, 1.00f, 1f));

            EnemyDataSO sporePuffer = CreateOrUpdateEnemyData(
                EnemiesDataFolder + "/Enemy_SporMantari.asset",
                "enemy_spor_mantari",
                "Spor Mantarı",
                EnemyArchetype.SporePuffer,
                hp: 130f,
                speed: 0.68f,
                damage: 18,
                energyReward: 9,
                xpValue: 14,
                boss: false,
                flying: false,
                armored: false,
                damageReduction: 0f,
                shatterHits: 0,
                shieldHits: 0,
                sporePufferSprite,
                new Vector3(1.06f, 1.06f, 1f));

            EnemyDataSO frostWyvernBoss = CreateOrUpdateEnemyData(
                EnemiesDataFolder + "/Enemy_BuzulEjderhasi.asset",
                "boss_buzul_ejderhasi",
                "Buzul Ejderhası",
                EnemyArchetype.FrostWyvernBoss,
                hp: 800f,
                speed: 0.44f,
                damage: 40,
                energyReward: 30,
                xpValue: 70,
                boss: true,
                flying: true,
                armored: false,
                damageReduction: 0f,
                shatterHits: 0,
                shieldHits: 6,
                frostWyvernSprite,
                new Vector3(1.62f, 1.62f, 1f));

            EnemyDataSO mushroomOverlordBoss = CreateOrUpdateEnemyData(
                EnemiesDataFolder + "/Enemy_KadimSporLordu.asset",
                "boss_kadim_spor_lordu",
                "Kadim Spor Lordu",
                EnemyArchetype.MushroomOverlordBoss,
                hp: 960f,
                speed: 0.31f,
                damage: 40,
                energyReward: 35,
                xpValue: 80,
                boss: true,
                flying: false,
                armored: false,
                damageReduction: 0f,
                shatterHits: 0,
                shieldHits: 6,
                mushroomOverlordSprite,
                new Vector3(1.68f, 1.68f, 1f));

            // 7. Build Prefabs (100% TextMeshProUGUI)
            TMP_FontAsset tmpFont = uiArt.ComicFontAsset;
            Projectile projectilePrefab = BuildProjectilePrefab(PrefabsFolder + "/Projectile.prefab", projectileSprite);
            EnemyBase enemyPrefab = BuildEnemyPrefab(PrefabsFolder + "/EnemyBase.prefab", fastBugSprite, solidWhiteSprite, tmpFont);
            NestSlot nestSlotPrefab = BuildNestSlotPrefab(PrefabsFolder + "/NestSlot.prefab", nestSprite, highlightSprite);
            BirdUnit birdUnitPrefab = BuildBirdUnitPrefab(PrefabsFolder + "/BirdUnit.prefab", robinSprite, projectilePrefab, tmpFont);
            XPFeather xpFeatherPrefab = BuildXPFeatherPrefab(PrefabsFolder + "/XPFeather.prefab", xpFeatherSprite);
            FloatingCombatText floatingTextPrefab = BuildFloatingCombatTextPrefab(PrefabsFolder + "/FloatingCombatText.prefab", tmpFont);

            // 8. Build and Save the Portrait 9:16 Scene
            BuildPrototypeScene(
                nestSlotPrefab,
                birdUnitPrefab,
                enemyPrefab,
                projectilePrefab,
                xpFeatherPrefab,
                floatingTextPrefab,
                baseBirds,
                recipes,
                fastBug,
                armoredBug,
                flyingCrow,
                forestGolemBoss,
                swampLeech,
                queenHornetBoss,
                porcupineBug,
                shadowShaman,
                crystalTortoise,
                vampireBat,
                sporePuffer,
                frostWyvernBoss,
                mushroomOverlordBoss,
                rawArt.BackgroundForestLane,
                rawArt.BackgroundSwampLane,
                rawArt.BackgroundSnowMountainLane,
                beehiveStructureSprite,
                thornBarricadeSprite,
                amberCrystalSprite,
                windTotemBaseSprite,
                windTotemBladesSprite,
                uiArt,
                audioBundle,
                solidWhiteSprite);

            EditorSceneManager.SaveOpenScenes();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);

            Debug.Log(
                $"[AvianBastion] Build Full Game Loop tamamlandı ve sahne diske kaydedildi!\n" +
                $"  • UI Paneller: ParchmentPanel={(uiArt.ParchmentPanel != null ? uiArt.ParchmentPanel.name : "NONE")}, WoodButton={(uiArt.WoodButton != null ? uiArt.WoodButton.name : "NONE")}, HubBG={(uiArt.HubSanctuaryBg != null ? uiArt.HubSanctuaryBg.name : "NONE")}\n" +
                $"  • Üs Yapıları: Beehive={(beehiveStructureSprite != null ? beehiveStructureSprite.name : "NONE")}, ThornBarricade={(thornBarricadeSprite != null ? thornBarricadeSprite.name : "NONE")}, AmberCrystal={(amberCrystalSprite != null ? amberCrystalSprite.name : "NONE")}, WindTotem={(windTotemBaseSprite != null ? windTotemBaseSprite.name : "NONE")}\n" +
                $"  • Hibrit Kuşlar: Steam={(steamSprite != null ? steamSprite.name : "NONE")}, Plasma={(plasmaSprite != null ? plasmaSprite.name : "NONE")}, Magma={(magmaSprite != null ? magmaSprite.name : "NONE")}, Storm={(stormSprite != null ? stormSprite.name : "NONE")}, Toxic={(voltViperSprite != null ? voltViperSprite.name : "NONE")}, Solar={(starFalconSprite != null ? starFalconSprite.name : "NONE")}");
        }

        private static void EnsureDirectories()
        {
            string[] folders =
            {
                ProjectRoot,
                ProjectRoot + "/Art",
                ArtFolder,
                UIArtGenerator.UIArtFolder,
                UIArtGenerator.FontsFolder,
                AudioGenerator.AudioFolder,
                ProjectRoot + "/Data",
                BirdsDataFolder,
                RecipesDataFolder,
                EnemiesDataFolder,
                PrefabsFolder,
                ScenesFolder,
                ProjectRoot + "/Scripts/Core",
                ProjectRoot + "/Scripts/Data",
                ProjectRoot + "/Scripts/Grid",
                ProjectRoot + "/Scripts/Combat",
                ProjectRoot + "/Scripts/UI",
                ProjectRoot + "/Scripts/Editor"
            };

            foreach (string folder in folders)
            {
                if (!Directory.Exists(folder)) Directory.CreateDirectory(folder);
            }
        }

        private static BirdDataSO CreateOrUpdateBirdData(
            string assetPath,
            string id,
            string birdName,
            string description,
            BirdElement element,
            BirdAttackTag attackTags,
            float baseDamage,
            float attackSpeed,
            Color projectileColor,
            Color accentColor,
            Sprite sprite)
        {
            BirdDataSO asset = AssetDatabase.LoadAssetAtPath<BirdDataSO>(assetPath);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<BirdDataSO>();
                AssetDatabase.CreateAsset(asset, assetPath);
            }

            asset.Configure(id, birdName, description, element, attackTags, baseDamage, attackSpeed, projectileColor, accentColor, sprite);
            EditorUtility.SetDirty(asset);
            return asset;
        }

        private static RecipeDataSO CreateOrUpdateRecipe(string assetPath, BirdDataSO birdA, BirdDataSO birdB, BirdDataSO resultBird)
        {
            RecipeDataSO asset = AssetDatabase.LoadAssetAtPath<RecipeDataSO>(assetPath);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<RecipeDataSO>();
                AssetDatabase.CreateAsset(asset, assetPath);
            }

            asset.Configure(birdA, birdB, resultBird);
            EditorUtility.SetDirty(asset);
            return asset;
        }

        private static EnemyDataSO CreateOrUpdateEnemyData(
            string assetPath,
            string id,
            string displayName,
            EnemyArchetype archetype,
            float hp,
            float speed,
            int damage,
            int energyReward,
            int xpValue,
            bool boss,
            bool flying,
            bool armored,
            float damageReduction,
            int shatterHits,
            int shieldHits,
            Sprite enemySprite,
            Vector3 scale,
            float elemResistance = 0f)
        {
            EnemyDataSO asset = AssetDatabase.LoadAssetAtPath<EnemyDataSO>(assetPath);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<EnemyDataSO>();
                AssetDatabase.CreateAsset(asset, assetPath);
            }

            asset.Configure(id, displayName, archetype, hp, speed, damage, energyReward, xpValue, boss, flying, armored, damageReduction, shatterHits, shieldHits, enemySprite, scale, elemResistance);
            EditorUtility.SetDirty(asset);
            return asset;
        }

        private static Projectile BuildProjectilePrefab(string prefabPath, Sprite projectileSprite)
        {
            GameObject root = new GameObject("Projectile");
            Projectile projectile = root.AddComponent<Projectile>();

            GameObject visual = new GameObject("ProjectileVisual");
            visual.transform.SetParent(root.transform, false);
            visual.transform.localScale = new Vector3(0.42f, 0.48f, 1f);
            SpriteRenderer sr = visual.AddComponent<SpriteRenderer>();
            sr.sprite = projectileSprite;
            sr.sortingOrder = 25;

            projectile.ConfigureVisualReferences(sr);

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);
            return saved.GetComponent<Projectile>();
        }

        private static XPFeather BuildXPFeatherPrefab(string prefabPath, Sprite xpFeatherSprite)
        {
            GameObject root = new GameObject("XPFeather");
            XPFeather feather = root.AddComponent<XPFeather>();

            GameObject visual = new GameObject("FeatherVisual");
            visual.transform.SetParent(root.transform, false);
            SpriteRenderer sr = visual.AddComponent<SpriteRenderer>();
            sr.sprite = xpFeatherSprite;
            sr.sortingOrder = 32;

            feather.ConfigureVisualReferences(sr);

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);
            return saved.GetComponent<XPFeather>();
        }

        private static FloatingCombatText BuildFloatingCombatTextPrefab(string prefabPath, TMP_FontAsset tmpFont)
        {
            GameObject root = new GameObject("FloatingCombatText");
            root.transform.localScale = Vector3.one * 0.01f;

            Canvas canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.overrideSorting = true;
            canvas.sortingOrder = 80;

            RectTransform rect = root.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(320f, 96f);

            TextMeshProUGUI label = CreateTmpText("Label", root.transform, tmpFont, "CRACK!", 44f, GoldBright, FontStyles.Bold, TextAlignmentOptions.Center);
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Overflow;
            StretchFull(label.rectTransform);

            FloatingCombatText fct = root.AddComponent<FloatingCombatText>();
            fct.ConfigureVisualReferences(canvas, label);

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);
            return saved.GetComponent<FloatingCombatText>();
        }

        private static EnemyBase BuildEnemyPrefab(string prefabPath, Sprite defaultSprite, Sprite solidWhiteSprite, TMP_FontAsset tmpFont)
        {
            GameObject root = new GameObject("EnemyBase");
            EnemyBase enemy = root.AddComponent<EnemyBase>();

            GameObject bodyObj = new GameObject("BodyVisual");
            bodyObj.transform.SetParent(root.transform, false);
            SpriteRenderer bodyRenderer = bodyObj.AddComponent<SpriteRenderer>();
            bodyRenderer.sprite = defaultSprite;
            bodyRenderer.sortingOrder = 16;

            GameObject canvasObj = new GameObject("EnemyWorldHUD");
            canvasObj.transform.SetParent(root.transform, false);
            canvasObj.transform.localPosition = new Vector3(0f, 0.62f, 0f);
            canvasObj.transform.localScale = Vector3.one * 0.008f;

            Canvas worldCanvas = canvasObj.AddComponent<Canvas>();
            worldCanvas.renderMode = RenderMode.WorldSpace;
            worldCanvas.overrideSorting = true;
            worldCanvas.sortingOrder = 28;

            RectTransform canvasRect = canvasObj.GetComponent<RectTransform>();
            canvasRect.sizeDelta = new Vector2(150f, 56f);

            GameObject hpBgObj = new GameObject("HpBarFrame");
            hpBgObj.transform.SetParent(canvasObj.transform, false);
            Image hpBg = hpBgObj.AddComponent<Image>();
            hpBg.sprite = solidWhiteSprite;
            hpBg.color = InkBrown;
            RectTransform hpBgRect = hpBg.rectTransform;
            hpBgRect.anchorMin = new Vector2(0.08f, 0.05f);
            hpBgRect.anchorMax = new Vector2(0.92f, 0.34f);
            hpBgRect.offsetMin = Vector2.zero;
            hpBgRect.offsetMax = Vector2.zero;

            Image hpFill = CreateHorizontalFillImage("HpBarFill", hpBgObj.transform, solidWhiteSprite, new Color(0.92f, 0.26f, 0.22f, 1f), 1f, new Vector2(3f, 3f), new Vector2(-3f, -3f));

            TextMeshProUGUI traitBadge = CreateTmpText("TraitBadge", canvasObj.transform, tmpFont, string.Empty, 24f, CreamLight, FontStyles.Bold, TextAlignmentOptions.Bottom);
            traitBadge.textWrappingMode = TextWrappingModes.NoWrap;
            traitBadge.overflowMode = TextOverflowModes.Overflow;
            RectTransform badgeRect = traitBadge.rectTransform;
            badgeRect.anchorMin = new Vector2(0f, 0.38f);
            badgeRect.anchorMax = new Vector2(1f, 1f);
            badgeRect.offsetMin = Vector2.zero;
            badgeRect.offsetMax = Vector2.zero;

            enemy.ConfigureVisualReferences(bodyRenderer, hpFill, traitBadge);

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);
            return saved.GetComponent<EnemyBase>();
        }

        private static NestSlot BuildNestSlotPrefab(string prefabPath, Sprite slotSprite, Sprite highlightSprite)
        {
            GameObject root = new GameObject("NestSlot");
            NestSlot nestSlot = root.AddComponent<NestSlot>();

            GameObject baseVisual = new GameObject("SlotVisual");
            baseVisual.transform.SetParent(root.transform, false);
            baseVisual.transform.localScale = new Vector3(1.12f, 0.92f, 1f);
            SpriteRenderer slotRenderer = baseVisual.AddComponent<SpriteRenderer>();
            slotRenderer.sprite = slotSprite;
            // Softly visible (alpha = 0.55) at rest, brightens to 1.0 during drag!
            slotRenderer.color = new Color(1f, 1f, 1f, NestSlot.IdleNestAlpha);
            slotRenderer.sortingOrder = 1;

            GameObject highlightVisual = new GameObject("HighlightVisual");
            highlightVisual.transform.SetParent(root.transform, false);
            highlightVisual.transform.localScale = Vector3.one * 0.86f;
            SpriteRenderer highlightRenderer = highlightVisual.AddComponent<SpriteRenderer>();
            highlightRenderer.sprite = highlightSprite;
            highlightRenderer.color = new Color(1f, 1f, 1f, 0f);
            highlightRenderer.sortingOrder = 2;

            nestSlot.ConfigureVisualReferences(slotRenderer, highlightRenderer);

            GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);

            return savedPrefab.GetComponent<NestSlot>();
        }

        private static BirdUnit BuildBirdUnitPrefab(string prefabPath, Sprite defaultSprite, Projectile projectilePrefab, TMP_FontAsset tmpFont)
        {
            GameObject root = new GameObject("BirdUnit");
            BoxCollider2D col = root.AddComponent<BoxCollider2D>();
            col.size = new Vector2(0.95f, 0.95f);

            BirdUnit birdUnit = root.AddComponent<BirdUnit>();
            root.AddComponent<BirdDragHandler>();

            GameObject iconObj = new GameObject("IconVisual");
            iconObj.transform.SetParent(root.transform, false);
            iconObj.transform.localScale = Vector3.one * 0.94f;
            SpriteRenderer iconRenderer = iconObj.AddComponent<SpriteRenderer>();
            iconRenderer.sprite = defaultSprite;
            iconRenderer.sortingOrder = 10;

            GameObject labelCanvasObj = new GameObject("WorldLabelCanvas");
            labelCanvasObj.transform.SetParent(root.transform, false);
            labelCanvasObj.transform.localScale = Vector3.one * 0.008f;

            Canvas worldCanvas = labelCanvasObj.AddComponent<Canvas>();
            worldCanvas.renderMode = RenderMode.WorldSpace;
            worldCanvas.overrideSorting = true;
            worldCanvas.sortingOrder = 12;

            RectTransform canvasRect = labelCanvasObj.GetComponent<RectTransform>();
            canvasRect.sizeDelta = new Vector2(140f, 134f);

            TextMeshProUGUI levelText = CreateTmpText("LevelText", labelCanvasObj.transform, tmpFont, "Lv.1", 22f, GoldBright, FontStyles.Bold, TextAlignmentOptions.Bottom);
            RectTransform levelRect = levelText.rectTransform;
            levelRect.anchorMin = new Vector2(0.12f, 0.0f);
            levelRect.anchorMax = new Vector2(0.88f, 0.28f);
            levelRect.offsetMin = Vector2.zero;
            levelRect.offsetMax = Vector2.zero;

            TextMeshProUGUI nameText = CreateTmpText("NameText", labelCanvasObj.transform, tmpFont, string.Empty, 18f, CreamLight, FontStyles.Bold, TextAlignmentOptions.Bottom);
            RectTransform nameRect = nameText.rectTransform;
            nameRect.anchorMin = new Vector2(0.0f, 0.0f);
            nameRect.anchorMax = new Vector2(1.0f, 0.24f);
            nameRect.offsetMin = Vector2.zero;
            nameRect.offsetMax = Vector2.zero;
            nameText.gameObject.SetActive(false);

            birdUnit.ConfigureVisualReferences(iconRenderer, worldCanvas, levelText, nameText);
            birdUnit.ConfigureCombatReferences(projectilePrefab, speed: 9.5f);

            GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);

            return savedPrefab.GetComponent<BirdUnit>();
        }

        private static void BuildPrototypeScene(
            NestSlot nestSlotPrefab,
            BirdUnit birdUnitPrefab,
            EnemyBase enemyPrefab,
            Projectile projectilePrefab,
            XPFeather xpFeatherPrefab,
            FloatingCombatText floatingTextPrefab,
            List<BirdDataSO> baseBirds,
            List<RecipeDataSO> recipes,
            EnemyDataSO fastBug,
            EnemyDataSO armoredBug,
            EnemyDataSO flyingCrow,
            EnemyDataSO forestGolemBoss,
            EnemyDataSO swampLeech,
            EnemyDataSO queenHornetBoss,
            EnemyDataSO porcupineBug,
            EnemyDataSO shadowShaman,
            EnemyDataSO crystalTortoise,
            EnemyDataSO vampireBat,
            EnemyDataSO sporePuffer,
            EnemyDataSO frostWyvernBoss,
            EnemyDataSO mushroomOverlordBoss,
            Sprite backgroundForestLaneSprite,
            Sprite backgroundSwampLaneSprite,
            Sprite backgroundSnowMountainLaneSprite,
            Sprite beehiveStructureSprite,
            Sprite thornBarricadeSprite,
            Sprite amberCrystalSprite,
            Sprite windTotemBaseSprite,
            Sprite windTotemBladesSprite,
            DoodleUIArtBundle uiArt,
            ProceduralAudioBundle audioBundle,
            Sprite solidWhiteSprite)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // 1. Main Camera + CameraShaker + Physics2DRaycaster
            GameObject cameraObj = new GameObject("Main Camera");
            cameraObj.tag = "MainCamera";
            cameraObj.transform.position = new Vector3(0f, 0f, -10f);
            Camera cam = cameraObj.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = InkBrown;
            cameraObj.AddComponent<AudioListener>();
            cameraObj.AddComponent<Physics2DRaycaster>();
            cameraObj.AddComponent<CameraShaker>();

            // 2. EventSystem
            GameObject eventSystemObj = new GameObject("EventSystem");
            eventSystemObj.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
            eventSystemObj.AddComponent<InputSystemUIInputModule>();
#else
            eventSystemObj.AddComponent<StandaloneInputModule>();
#endif

            // 3. Environment: Pure uncluttered BG_ForestLane (flat wall/box divider removed!)
            GameObject envRoot = new GameObject("Environment");

            GameObject bgObj = new GameObject("BG_ForestLane");
            bgObj.transform.SetParent(envRoot.transform, false);
            bgObj.transform.position = Vector3.zero;
            SpriteRenderer bgRenderer = bgObj.AddComponent<SpriteRenderer>();
            bgRenderer.sortingOrder = -20;

            if (backgroundForestLaneSprite != null)
            {
                bgRenderer.sprite = backgroundForestLaneSprite;
                bgObj.transform.localScale = new Vector3(1.03f, 1.03f, 1f);
            }
            else
            {
                bgRenderer.sprite = solidWhiteSprite;
                bgRenderer.color = new Color(0.82f, 0.72f, 0.54f, 1f);
                bgObj.transform.localScale = new Vector3(6.4f, 10.4f, 1f);
            }

            // 3b. Physical Sacred Tree Defense Structures (visible in Combat when unlocked, hidden in Main Hub)
            GameObject defenseStructuresRoot = new GameObject("DefenseStructuresRoot");
            defenseStructuresRoot.transform.SetParent(envRoot.transform, false);

            GameObject beehiveObj = new GameObject("Structure_Beehive");
            beehiveObj.transform.SetParent(defenseStructuresRoot.transform, false);
            beehiveObj.transform.position = new Vector3(-2.20f, -0.58f, 0f);
            beehiveObj.transform.localScale = new Vector3(1.02f, 1.02f, 1f);
            SpriteRenderer beehiveRenderer = beehiveObj.AddComponent<SpriteRenderer>();
            beehiveRenderer.sprite = beehiveStructureSprite;
            beehiveRenderer.sortingOrder = 18;
            beehiveObj.SetActive(false);

            GameObject thornObj = new GameObject("Structure_ThornBarricade");
            thornObj.transform.SetParent(defenseStructuresRoot.transform, false);
            thornObj.transform.position = new Vector3(0f, DefenseBreachLineY + 0.04f, 0f);
            thornObj.transform.localScale = new Vector3(1.75f, 0.72f, 1f);
            SpriteRenderer thornRenderer = thornObj.AddComponent<SpriteRenderer>();
            thornRenderer.sprite = thornBarricadeSprite;
            thornRenderer.sortingOrder = 15;
            thornObj.SetActive(false);

            GameObject crystalObj = new GameObject("Structure_AmberCrystal");
            crystalObj.transform.SetParent(defenseStructuresRoot.transform, false);
            crystalObj.transform.position = new Vector3(2.22f, -0.60f, 0f);
            crystalObj.transform.localScale = new Vector3(1.04f, 1.04f, 1f);
            SpriteRenderer crystalRenderer = crystalObj.AddComponent<SpriteRenderer>();
            crystalRenderer.sprite = amberCrystalSprite;
            crystalRenderer.sortingOrder = 18;
            crystalObj.SetActive(false);

            GameObject windTotemBaseObj = new GameObject("Structure_WindTotemBase");
            windTotemBaseObj.transform.SetParent(defenseStructuresRoot.transform, false);
            windTotemBaseObj.transform.position = new Vector3(2.24f, -2.10f, 0f);
            windTotemBaseObj.transform.localScale = new Vector3(1.08f, 1.08f, 1f);
            SpriteRenderer windTotemBaseRenderer = windTotemBaseObj.AddComponent<SpriteRenderer>();
            windTotemBaseRenderer.sprite = windTotemBaseSprite;
            windTotemBaseRenderer.sortingOrder = 15;
            windTotemBaseObj.SetActive(false);

            GameObject windTotemBladesObj = new GameObject("Structure_WindTotemBlades");
            windTotemBladesObj.transform.SetParent(windTotemBaseObj.transform, false);
            windTotemBladesObj.transform.localPosition = new Vector3(0f, 0.24f, 0f);
            windTotemBladesObj.transform.localScale = new Vector3(0.92f, 0.92f, 1f);
            SpriteRenderer windTotemBladesRenderer = windTotemBladesObj.AddComponent<SpriteRenderer>();
            windTotemBladesRenderer.sprite = windTotemBladesSprite;
            windTotemBladesRenderer.sortingOrder = 17;
            windTotemBladesObj.SetActive(false);

            // 4. Core Systems (Grid positioned deeper back at y = -2.35 for a spacious upper combat lane!)
            GameObject systemsObj = new GameObject("GameSystems");
            systemsObj.transform.position = new Vector3(0f, GridCenterY, 0f);

            MetaProgressionManager metaProgression = systemsObj.AddComponent<MetaProgressionManager>();
            StageManager stageManager = systemsObj.AddComponent<StageManager>();
            SacredTree sacredTree = systemsObj.AddComponent<SacredTree>();
            BaseDefenseController baseDefenseController = systemsObj.AddComponent<BaseDefenseController>();
            HatchEnergyManager energyManager = systemsObj.AddComponent<HatchEnergyManager>();
            MergeResolver mergeResolver = systemsObj.AddComponent<MergeResolver>();
            GridManager gridManager = systemsObj.AddComponent<GridManager>();
            WaveManager waveManager = systemsObj.AddComponent<WaveManager>();
            RogueliteModifierManager modifierManager = systemsObj.AddComponent<RogueliteModifierManager>();
            ExperienceManager experienceManager = systemsObj.AddComponent<ExperienceManager>();
            SoundManager soundManager = systemsObj.AddComponent<SoundManager>();
            soundManager.ConfigureClips(
                audioBundle.FireHit,
                audioBundle.IceHit,
                audioBundle.LightningHit,
                audioBundle.EarthHit,
                audioBundle.Hatch,
                audioBundle.Merge,
                audioBundle.NewSpecies,
                audioBundle.LevelUp,
                audioBundle.BaseDamage,
                audioBundle.ButtonClick,
                audioBundle.BgmForestLoop,
                audioBundle.VenomHit,
                audioBundle.SolarBeam,
                audioBundle.Split,
                audioBundle.HornetBuzz,
                audioBundle.Spike,
                audioBundle.Chant,
                audioBundle.FrostBreath,
                audioBundle.SporeCloud,
                audioBundle.BatScreech,
                audioBundle.BeeBuzz,
                audioBundle.ThornHit,
                audioBundle.CrystalZap);

            GameObject gridRoot = new GameObject("GridRoot");
            gridRoot.transform.SetParent(systemsObj.transform, false);

            GameObject slotsRoot = new GameObject("SlotsRoot");
            slotsRoot.transform.SetParent(gridRoot.transform, false);

            GameObject birdsRoot = new GameObject("BirdsRoot");
            birdsRoot.transform.SetParent(gridRoot.transform, false);

            GameObject projectilesRoot = new GameObject("ProjectilesRoot");
            projectilesRoot.transform.SetParent(systemsObj.transform, false);

            GameObject enemiesRoot = new GameObject("EnemiesRoot");
            enemiesRoot.transform.SetParent(systemsObj.transform, false);

            GameObject effectsRoot = new GameObject("EffectsRoot");
            effectsRoot.transform.SetParent(systemsObj.transform, false);

            sacredTree.Configure(
                maxHealth: 90,
                defenseBreachY: DefenseBreachLineY,
                beehiveProjPrefab: projectilePrefab,
                projContainer: projectilesRoot.transform,
                wallRenderer: null,
                floorRenderer: null,
                treeEmblemRenderer: null);

            // Fair Start Economy: start at 80/100 energy (+ 2 Kızılgerdan ready on grid), refill +20 every 4.2 seconds
            energyManager.Configure(sacredTree, maxPool: 100f, startPool: 80f, costPerHatch: 20f, refillSeconds: 4.2f);
            mergeResolver.ConfigureRecipes(recipes);

            List<NestSlot> initialSlots = new List<NestSlot>();
            gridManager.ConfigureReferences(nestSlotPrefab, birdUnitPrefab, slotsRoot.transform, birdsRoot.transform, mergeResolver, baseBirds, initialSlots, gridRoot);

            for (int r = 0; r < 3; r++)
            {
                for (int c = 0; c < 3; c++)
                {
                    GameObject slotInstanceObj = (GameObject)PrefabUtility.InstantiatePrefab(nestSlotPrefab.gameObject, slotsRoot.transform);
                    NestSlot slotInstance = slotInstanceObj.GetComponent<NestSlot>();
                    slotInstance.Configure(r, c, unlocked: true);
                    slotInstance.transform.position = gridManager.GetSlotWorldPosition(r, c, 3, 3);
                    slotInstance.transform.localScale = Vector3.one * gridManager.CurrentSlotScale;
                    initialSlots.Add(slotInstance);
                }
            }

            gridManager.ConfigureReferences(nestSlotPrefab, birdUnitPrefab, slotsRoot.transform, birdsRoot.transform, mergeResolver, baseBirds, initialSlots, gridRoot);
            gridManager.ConfigureCombatSystems(waveManager, sacredTree, projectilesRoot.transform);
            waveManager.ConfigureReferences(
                gridManager,
                sacredTree,
                enemyPrefab,
                enemiesRoot.transform,
                fastBug,
                armoredBug,
                flyingCrow,
                forestGolemBoss,
                swampLeech,
                queenHornetBoss,
                porcupineBug,
                shadowShaman,
                crystalTortoise,
                vampireBat,
                sporePuffer,
                frostWyvernBoss,
                mushroomOverlordBoss);
            modifierManager.ConfigureReferences(gridManager, mergeResolver, sacredTree, energyManager, uiArt.IconSlotExpand, uiArt.IconHeartShield, uiArt.IconChaosBolt);
            baseDefenseController.ConfigureReferences(
                metaProgression,
                sacredTree,
                experienceManager,
                defenseStructuresRoot,
                beehiveRenderer,
                thornRenderer,
                crystalRenderer,
                windTotemBaseRenderer,
                windTotemBladesObj.transform);
            stageManager.ConfigureBiomeAndDefenses(
                baseDefenseController,
                bgRenderer,
                backgroundForestLaneSprite,
                backgroundSwampLaneSprite,
                backgroundSnowMountainLaneSprite);

            // 5. Build Full Portrait 9:16 Max-Readability UI (Pass envRoot so BG_ForestLane hides completely in Main Hub!)
            BuildFullUI(
                stageManager,
                metaProgression,
                gridManager,
                mergeResolver,
                sacredTree,
                energyManager,
                waveManager,
                experienceManager,
                modifierManager,
                xpFeatherPrefab,
                floatingTextPrefab,
                effectsRoot.transform,
                envRoot,
                uiArt,
                solidWhiteSprite);

            EditorUtility.SetDirty(metaProgression);
            EditorUtility.SetDirty(stageManager);
            EditorUtility.SetDirty(sacredTree);
            EditorUtility.SetDirty(baseDefenseController);
            EditorUtility.SetDirty(energyManager);
            EditorUtility.SetDirty(mergeResolver);
            EditorUtility.SetDirty(gridManager);
            EditorUtility.SetDirty(waveManager);
            EditorUtility.SetDirty(modifierManager);
            EditorUtility.SetDirty(experienceManager);
            EditorUtility.SetDirty(soundManager);

            EditorSceneManager.SaveScene(scene, PrototypeScenePath);
            AddSceneToBuildSettings(PrototypeScenePath);
            Selection.activeGameObject = systemsObj;
        }

        private static void BuildFullUI(
            StageManager stageManager,
            MetaProgressionManager metaProgression,
            GridManager gridManager,
            MergeResolver mergeResolver,
            SacredTree sacredTree,
            HatchEnergyManager energyManager,
            WaveManager waveManager,
            ExperienceManager experienceManager,
            RogueliteModifierManager modifierManager,
            XPFeather xpFeatherPrefab,
            FloatingCombatText floatingTextPrefab,
            Transform effectsRoot,
            GameObject combatWorldDecorRoot,
            DoodleUIArtBundle uiArt,
            Sprite solidWhiteSprite)
        {
            TMP_FontAsset font = uiArt.ComicFontAsset;

            GameObject canvasObj = CreateOverlayCanvas("HUDCanvas", sortingOrder: 10);
            Phase1HUDController hudController = canvasObj.AddComponent<Phase1HUDController>();

            // === A. COMBAT HUD ROOT ===
            GameObject combatHudRoot = new GameObject("CombatHUDRoot");
            combatHudRoot.transform.SetParent(canvasObj.transform, false);
            StretchFull(combatHudRoot.AddComponent<RectTransform>());

            // SINGLE-ROW HAND-DRAWN PARCHMENT TOP STRIP — strictly locked flush to very top edge (0px gap!)
            GameObject topBar = CreateSlicedImage("TopHUD", combatHudRoot.transform, uiArt.ParchmentPanel, Color.white);
            RectTransform topRect = topBar.GetComponent<RectTransform>();
            topRect.anchorMin = new Vector2(0f, 1f);
            topRect.anchorMax = new Vector2(1f, 1f);
            topRect.pivot = new Vector2(0.5f, 1f);
            topRect.sizeDelta = new Vector2(-24f, 110f);
            topRect.anchoredPosition = Vector2.zero;
            Canvas.ForceUpdateCanvases();

            // Left: Sacred Tree HP Progress Bar (0.020 .. 0.315)
            GameObject hpBarContainer = CreateSlicedImage("SacredTreeHpBar", topBar.transform, uiArt.ProgressBarFrame, Color.white);
            RectTransform hpContainerRect = hpBarContainer.GetComponent<RectTransform>();
            hpContainerRect.anchorMin = new Vector2(0.020f, 0.16f);
            hpContainerRect.anchorMax = new Vector2(0.315f, 0.84f);
            hpContainerRect.offsetMin = Vector2.zero;
            hpContainerRect.offsetMax = Vector2.zero;

            Image sacredTreeHpFill = CreateHorizontalFillImage("SacredTreeHpFill", hpBarContainer.transform, uiArt.ProgressBarFill, new Color(0.22f, 0.78f, 0.36f, 1f), 1f, new Vector2(10f, 9f), new Vector2(-10f, -8f));
            TextMeshProUGUI sacredTreeHpText = CreateTmpText("SacredTreeHpText", hpBarContainer.transform, font, "♥ 90/90", 24f, CreamLight, FontStyles.Bold, TextAlignmentOptions.Center);
            StretchFull(sacredTreeHpText.rectTransform);

            // Center: Parchment Stage / Wave Plaque (0.325 .. 0.510)
            GameObject wavePlaque = CreateSlicedImage("StageWavePlaque", topBar.transform, uiArt.ParchmentCard, Color.white);
            RectTransform wavePlaqueRect = wavePlaque.GetComponent<RectTransform>();
            wavePlaqueRect.anchorMin = new Vector2(0.325f, 0.12f);
            wavePlaqueRect.anchorMax = new Vector2(0.510f, 0.88f);
            wavePlaqueRect.offsetMin = Vector2.zero;
            wavePlaqueRect.offsetMax = Vector2.zero;

            TextMeshProUGUI waveAndKillText = CreateTmpText("StageWaveText", wavePlaque.transform, font, "BÖLÜM 1\nD 1/6", 22f, InkBrown, FontStyles.Bold, TextAlignmentOptions.Center);
            waveAndKillText.enableAutoSizing = true;
            waveAndKillText.fontSizeMin = 20f;
            waveAndKillText.fontSizeMax = 24f;
            StretchFull(waveAndKillText.rectTransform);

            // Right: Gold Level Badge + XP Progress Bar (0.520 .. 0.802)
            GameObject lvlBadge = CreateSlicedImage("PlayerLevelBadge", topBar.transform, uiArt.WoodButton, Color.white);
            RectTransform lvlBadgeRect = lvlBadge.GetComponent<RectTransform>();
            lvlBadgeRect.anchorMin = new Vector2(0.520f, 0.14f);
            lvlBadgeRect.anchorMax = new Vector2(0.635f, 0.86f);
            lvlBadgeRect.offsetMin = Vector2.zero;
            lvlBadgeRect.offsetMax = Vector2.zero;

            TextMeshProUGUI playerLevelText = CreateTmpText("PlayerLevelText", lvlBadge.transform, font, "LVL 1", 23f, InkBrown, FontStyles.Bold, TextAlignmentOptions.Center);
            StretchFull(playerLevelText.rectTransform);

            GameObject xpBarContainer = CreateSlicedImage("XpBarFrame", topBar.transform, uiArt.ProgressBarFrame, Color.white);
            RectTransform xpBarRect = xpBarContainer.GetComponent<RectTransform>();
            xpBarRect.anchorMin = new Vector2(0.642f, 0.16f);
            xpBarRect.anchorMax = new Vector2(0.802f, 0.84f);
            xpBarRect.offsetMin = Vector2.zero;
            xpBarRect.offsetMax = Vector2.zero;

            Image xpBarFill = CreateHorizontalFillImage("XpBarFill", xpBarContainer.transform, uiArt.ProgressBarFill, GoldBright, 0f, new Vector2(9f, 9f), new Vector2(-9f, -8f));
            TextMeshProUGUI xpValueText = CreateTmpText("XpValueText", xpBarContainer.transform, font, "0/35", 22f, CreamLight, FontStyles.Bold, TextAlignmentOptions.Center);
            StretchFull(xpValueText.rectTransform);

            // Compact Sound Mute/Unmute Toggle Button (0.812 .. 0.892)
            Button combatSoundToggleBtn = CreateDoodleIconButton("SoundToggleButton", topBar.transform, uiArt.WoodButton, uiArt.IconSoundOn, out Image combatSoundToggleIcon);
            RectTransform combatSoundRect = combatSoundToggleBtn.GetComponent<RectTransform>();
            combatSoundRect.anchorMin = new Vector2(0.812f, 0.14f);
            combatSoundRect.anchorMax = new Vector2(0.892f, 0.86f);
            combatSoundRect.offsetMin = Vector2.zero;
            combatSoundRect.offsetMax = Vector2.zero;

            // Far-Right: Tactile Hub Button (0.900 .. 0.980)
            Button returnHubBtn = CreateDoodleButton("ReturnHubButton", topBar.transform, uiArt.WoodButton, font, "ÜS", 24f, InkBrown, out _);
            RectTransform hubBtnRect = returnHubBtn.GetComponent<RectTransform>();
            hubBtnRect.anchorMin = new Vector2(0.900f, 0.14f);
            hubBtnRect.anchorMax = new Vector2(0.980f, 0.86f);
            hubBtnRect.offsetMin = Vector2.zero;
            hubBtnRect.offsetMax = Vector2.zero;

            // Transient Compact Status Toast Ribbon tucked cleanly right below TopHUD
            GameObject statusPanel = CreateSlicedImage("StatusToastRibbon", combatHudRoot.transform, uiArt.ParchmentPanel, Color.white);
            statusPanel.GetComponent<Image>().raycastTarget = false;
            RectTransform statusPanelRect = statusPanel.GetComponent<RectTransform>();
            statusPanelRect.anchorMin = new Vector2(0.08f, 1f);
            statusPanelRect.anchorMax = new Vector2(0.92f, 1f);
            statusPanelRect.pivot = new Vector2(0.5f, 1f);
            statusPanelRect.sizeDelta = new Vector2(0f, 64f);
            statusPanelRect.anchoredPosition = new Vector2(0f, -118f);

            TextMeshProUGUI statusFeedText = CreateTmpText("StatusFeedText", statusPanel.transform, font, "Bölüm 1 Başladı!", 24f, InkBrown, FontStyles.Bold, TextAlignmentOptions.Center);
            statusFeedText.enableAutoSizing = true;
            statusFeedText.fontSizeMin = 22f;
            statusFeedText.fontSizeMax = 26f;
            StretchFull(statusFeedText.rectTransform);
            statusPanel.SetActive(false);

            // Discovery Toast Popup Banner
            GameObject discoveryBanner = CreateSlicedImage("DiscoveryBanner", canvasObj.transform, uiArt.ParchmentPanel, Color.white);
            discoveryBanner.GetComponent<Image>().raycastTarget = false;
            RectTransform bannerRect = discoveryBanner.GetComponent<RectTransform>();
            bannerRect.anchorMin = new Vector2(0.08f, 0.65f);
            bannerRect.anchorMax = new Vector2(0.92f, 0.78f);
            bannerRect.offsetMin = Vector2.zero;
            bannerRect.offsetMax = Vector2.zero;

            TextMeshProUGUI discoveryBannerText = CreateTmpText("DiscoveryBannerText", discoveryBanner.transform, font, "YENİ TÜR KEŞFEDİLDİ!", 38f, InkBrown, FontStyles.Bold, TextAlignmentOptions.Center);
            RectTransform bannerTextRect = discoveryBannerText.rectTransform;
            bannerTextRect.anchorMin = new Vector2(0.05f, 0.1f);
            bannerTextRect.anchorMax = new Vector2(0.95f, 0.9f);
            bannerTextRect.offsetMin = Vector2.zero;
            bannerTextRect.offsetMax = Vector2.zero;
            discoveryBanner.SetActive(false);

            // COMPACT BOTTOM UX (Total height <= 12% of screen: 0.012 .. 0.128)
            GameObject energyBarBg = CreateSlicedImage("CompactEnergyBar", combatHudRoot.transform, uiArt.ProgressBarFrame, Color.white);
            RectTransform energyBgRect = energyBarBg.GetComponent<RectTransform>();
            energyBgRect.anchorMin = new Vector2(0.14f, 0.094f);
            energyBgRect.anchorMax = new Vector2(0.86f, 0.128f);
            energyBgRect.offsetMin = Vector2.zero;
            energyBgRect.offsetMax = Vector2.zero;

            Image energyBarFill = CreateHorizontalFillImage("EnergyBarFill", energyBarBg.transform, uiArt.ProgressBarFill, new Color(0.24f, 0.76f, 0.98f, 1f), 0.8f, new Vector2(10f, 8f), new Vector2(-10f, -7f));
            TextMeshProUGUI energyText = CreateTmpText("EnergyText", energyBarBg.transform, font, "ENERJİ 80/100", 28f, CreamLight, FontStyles.Bold, TextAlignmentOptions.Center);
            StretchFull(energyText.rectTransform);

            Button hatchButton = CreateDoodleButton("HatchButton", combatHudRoot.transform, uiArt.WoodButton, font, "KULUÇKA (-20)", 44f, InkBrown, out TextMeshProUGUI hatchButtonLabel);
            RectTransform hatchRect = hatchButton.GetComponent<RectTransform>();
            hatchRect.anchorMin = new Vector2(0.12f, 0.012f);
            hatchRect.anchorMax = new Vector2(0.88f, 0.088f);
            hatchRect.offsetMin = Vector2.zero;
            hatchRect.offsetMax = Vector2.zero;

            // === B. DEDICATED GAME OVER CANVAS (sortingOrder = 200) ===
            GameObject goCanvasObj = CreateOverlayCanvas("GameOverCanvas", sortingOrder: 200);
            Canvas goCanvas = goCanvasObj.GetComponent<Canvas>();

            GameObject gameOverOverlay = new GameObject("GameOverModal");
            gameOverOverlay.transform.SetParent(goCanvasObj.transform, false);
            CanvasGroup goCanvasGroup = gameOverOverlay.AddComponent<CanvasGroup>();
            Image dimBg = gameOverOverlay.AddComponent<Image>();
            dimBg.color = new Color32(0, 0, 0, 0xD9);
            StretchFull(dimBg.rectTransform);

            GameObject gameOverCard = CreateSlicedImage("GameOverCard", gameOverOverlay.transform, uiArt.ParchmentCard, Color.white);
            RectTransform cardRect = gameOverCard.GetComponent<RectTransform>();
            cardRect.anchorMin = new Vector2(0.05f, 0.26f);
            cardRect.anchorMax = new Vector2(0.95f, 0.74f);
            cardRect.offsetMin = Vector2.zero;
            cardRect.offsetMax = Vector2.zero;

            GameObject goHeader = CreateSlicedImage("GameOverHeader", gameOverCard.transform, uiArt.WoodButton, Color.white);
            RectTransform goHeaderRect = goHeader.GetComponent<RectTransform>();
            goHeaderRect.anchorMin = new Vector2(0.06f, 0.75f);
            goHeaderRect.anchorMax = new Vector2(0.94f, 0.94f);
            goHeaderRect.offsetMin = Vector2.zero;
            goHeaderRect.offsetMax = Vector2.zero;

            TextMeshProUGUI goTitle = CreateTmpText("GameOverTitle", goHeader.transform, font, "YENİLGİ!", 56f, InkBrown, FontStyles.Bold, TextAlignmentOptions.Center);
            StretchFull(goTitle.rectTransform);

            TextMeshProUGUI gameOverSummaryText = CreateTmpText("GameOverSummaryText", gameOverCard.transform, font, "KUTSAL AĞAÇ DÜŞTÜ!", 34f, InkBrown, FontStyles.Bold, TextAlignmentOptions.Center);
            gameOverSummaryText.enableAutoSizing = true;
            gameOverSummaryText.fontSizeMin = 24f;
            gameOverSummaryText.fontSizeMax = 36f;
            RectTransform summaryRect = gameOverSummaryText.rectTransform;
            summaryRect.anchorMin = new Vector2(0.06f, 0.34f);
            summaryRect.anchorMax = new Vector2(0.94f, 0.72f);
            summaryRect.offsetMin = Vector2.zero;
            summaryRect.offsetMax = Vector2.zero;

            Button restartButton = CreateDoodleButton("RestartButton", gameOverCard.transform, uiArt.WoodButton, font, "TEKRAR DENE", 34f, InkBrown, out TextMeshProUGUI restartLbl);
            restartLbl.enableAutoSizing = true;
            restartLbl.fontSizeMin = 22f;
            restartLbl.fontSizeMax = 36f;
            RectTransform restartRect = restartButton.GetComponent<RectTransform>();
            restartRect.anchorMin = new Vector2(0.04f, 0.08f);
            restartRect.anchorMax = new Vector2(0.45f, 0.30f);
            restartRect.offsetMin = Vector2.zero;
            restartRect.offsetMax = Vector2.zero;

            Button gameOverHubButton = CreateDoodleButton("GameOverHubButton", gameOverCard.transform, uiArt.WoodButton, font, "AĞACI GELİŞTİR (ANA ÜS)", 30f, InkBrown, out TextMeshProUGUI goHubLbl);
            goHubLbl.enableAutoSizing = true;
            goHubLbl.fontSizeMin = 20f;
            goHubLbl.fontSizeMax = 30f;
            RectTransform goHubRect = gameOverHubButton.GetComponent<RectTransform>();
            goHubRect.anchorMin = new Vector2(0.47f, 0.08f);
            goHubRect.anchorMax = new Vector2(0.96f, 0.30f);
            goHubRect.offsetMin = Vector2.zero;
            goHubRect.offsetMax = Vector2.zero;

            gameOverOverlay.SetActive(false);

            // === C. DEDICATED STAGE VICTORY CANVAS (sortingOrder = 200) ===
            StageVictoryUI stageVictoryUI = BuildStageVictoryModal(uiArt);

            // === D. MAIN HUB PANEL (Open Scenic Forest Road + Tactile Oak Dock) ===
            MainHubUI mainHubUI = BuildMainHubUI(
                canvasObj.transform,
                stageManager,
                metaProgression,
                gridManager,
                mergeResolver,
                uiArt,
                solidWhiteSprite);

            // === E. DEDICATED 3-CARD LEVEL-UP CANVAS (sortingOrder = 200, #000000D9) ===
            LevelUpUI levelUpUI = BuildLevelUpModal(uiArt);

            // Wire HUD, ExperienceManager, and StageManager
            hudController.ConfigureReferences(
                stageManager,
                gridManager,
                sacredTree,
                energyManager,
                waveManager,
                experienceManager,
                combatHudRoot,
                hatchButton,
                hatchButtonLabel,
                returnHubBtn,
                restartButton,
                gameOverHubButton,
                playerLevelText,
                xpBarFill,
                xpValueText,
                sacredTreeHpFill,
                sacredTreeHpText,
                energyBarFill,
                energyText,
                waveAndKillText,
                statusPanel,
                statusFeedText,
                discoveryBanner,
                discoveryBannerText,
                goCanvas,
                gameOverOverlay,
                goCanvasGroup,
                gameOverSummaryText);
            hudController.ConfigureSoundToggle(combatSoundToggleBtn, combatSoundToggleIcon, uiArt.IconSoundOn, uiArt.IconSoundOff);
            hudController.ConfigureTopHud(topRect);
            EditorUtility.SetDirty(hudController);

            experienceManager.ConfigureReferences(
                xpFeatherPrefab,
                floatingTextPrefab,
                effectsRoot,
                sacredTree,
                stageManager,
                modifierManager,
                levelUpUI);

            stageManager.ConfigureReferences(
                metaProgression,
                gridManager,
                waveManager,
                sacredTree,
                energyManager,
                experienceManager,
                modifierManager,
                mainHubUI,
                stageVictoryUI,
                levelUpUI,
                hudController,
                combatWorldDecorRoot);
        }

        private static GameObject CreateOverlayCanvas(string name, int sortingOrder)
        {
            GameObject canvasObj = new GameObject(name);
            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.overrideSorting = true;
            canvas.sortingOrder = sortingOrder;

            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            canvasObj.AddComponent<GraphicRaycaster>();
            return canvasObj;
        }

        private static StageVictoryUI BuildStageVictoryModal(DoodleUIArtBundle uiArt)
        {
            TMP_FontAsset font = uiArt.ComicFontAsset;
            GameObject topCanvasObj = CreateOverlayCanvas("StageVictoryCanvas", sortingOrder: 200);
            Canvas topCanvas = topCanvasObj.GetComponent<Canvas>();
            StageVictoryUI victoryUI = topCanvasObj.AddComponent<StageVictoryUI>();

            GameObject modalRoot = new GameObject("StageVictoryModal");
            modalRoot.transform.SetParent(topCanvasObj.transform, false);

            CanvasGroup cg = modalRoot.AddComponent<CanvasGroup>();
            Image dim = modalRoot.AddComponent<Image>();
            dim.color = new Color32(0, 0, 0, 0xD9);
            StretchFull(dim.rectTransform);

            GameObject card = CreateSlicedImage("VictoryCard", modalRoot.transform, uiArt.ParchmentCard, Color.white);
            RectTransform cardRect = card.GetComponent<RectTransform>();
            cardRect.anchorMin = new Vector2(0.06f, 0.27f);
            cardRect.anchorMax = new Vector2(0.94f, 0.73f);
            cardRect.offsetMin = Vector2.zero;
            cardRect.offsetMax = Vector2.zero;

            GameObject banner = CreateSlicedImage("VictoryBanner", card.transform, uiArt.WoodButton, Color.white);
            RectTransform bannerRect = banner.GetComponent<RectTransform>();
            bannerRect.anchorMin = new Vector2(0.06f, 0.75f);
            bannerRect.anchorMax = new Vector2(0.94f, 0.94f);
            bannerRect.offsetMin = Vector2.zero;
            bannerRect.offsetMax = Vector2.zero;

            TextMeshProUGUI titleText = CreateTmpText("VictoryTitle", banner.transform, font, "BÖLÜM 1 TAMAMLANDI!", 54f, InkBrown, FontStyles.Bold, TextAlignmentOptions.Center);
            titleText.enableAutoSizing = true;
            titleText.fontSizeMin = 38f;
            titleText.fontSizeMax = 56f;
            StretchFull(titleText.rectTransform);

            TextMeshProUGUI rewardText = CreateTmpText("RewardSummary", card.transform, font, "KAZANILAN KEHRİBAR: +90", 38f, InkBrown, FontStyles.Bold, TextAlignmentOptions.Center);
            RectTransform rewardRect = rewardText.rectTransform;
            rewardRect.anchorMin = new Vector2(0.06f, 0.36f);
            rewardRect.anchorMax = new Vector2(0.94f, 0.72f);
            rewardRect.offsetMin = Vector2.zero;
            rewardRect.offsetMax = Vector2.zero;

            Button nextBtn = CreateDoodleButton("NextStageButton", card.transform, uiArt.WoodButton, font, "SONRAKİ (2)", 42f, InkBrown, out TextMeshProUGUI nextLabel);
            RectTransform nextRect = nextBtn.GetComponent<RectTransform>();
            nextRect.anchorMin = new Vector2(0.06f, 0.08f);
            nextRect.anchorMax = new Vector2(0.58f, 0.30f);
            nextRect.offsetMin = Vector2.zero;
            nextRect.offsetMax = Vector2.zero;

            Button hubBtn = CreateDoodleButton("MainHubButton", card.transform, uiArt.WoodButton, font, "ANA ÜS", 42f, InkBrown, out _);
            RectTransform hubRect = hubBtn.GetComponent<RectTransform>();
            hubRect.anchorMin = new Vector2(0.61f, 0.08f);
            hubRect.anchorMax = new Vector2(0.94f, 0.30f);
            hubRect.offsetMin = Vector2.zero;
            hubRect.offsetMax = Vector2.zero;

            victoryUI.ConfigureReferences(topCanvas, modalRoot, cg, titleText, rewardText, nextBtn, nextLabel, hubBtn);
            modalRoot.SetActive(false);
            EditorUtility.SetDirty(victoryUI);

            return victoryUI;
        }

        private static MainHubUI BuildMainHubUI(
            Transform canvasTransform,
            StageManager stageManager,
            MetaProgressionManager metaProgression,
            GridManager gridManager,
            MergeResolver mergeResolver,
            DoodleUIArtBundle uiArt,
            Sprite solidWhiteSprite)
        {
            TMP_FontAsset font = uiArt.ComicFontAsset;

            GameObject hubRoot = new GameObject("MainHubPanel");
            hubRoot.transform.SetParent(canvasTransform, false);
            StretchFull(hubRoot.AddComponent<RectTransform>());

            CanvasGroup cg = hubRoot.AddComponent<CanvasGroup>();
            MainHubUI hubUI = hubRoot.AddComponent<MainHubUI>();

            // INDEPENDENT HUB SANCTUARY BACKDROP (Warm Parchment & Carved Oak Sacred Tree & Aviary!)
            GameObject hubBgObj = new GameObject("HubSanctuaryBackground");
            hubBgObj.transform.SetParent(hubRoot.transform, false);
            Image hubBgImg = hubBgObj.AddComponent<Image>();
            hubBgImg.sprite = uiArt.HubSanctuaryBg != null ? uiArt.HubSanctuaryBg : solidWhiteSprite;
            hubBgImg.color = Color.white;
            hubBgImg.preserveAspect = false;
            hubBgImg.raycastTarget = true; // Blocks clicks to any background layer
            StretchFull(hubBgImg.rectTransform);

            // Hand-Drawn Parchment Panel & Wood Button sprites (Image.Type.Sliced, Color.white)
            Sprite hubCardSprite = uiArt.ParchmentPanel != null ? uiArt.ParchmentPanel : uiArt.ParchmentCard;
            Sprite hubBtnSprite = uiArt.WoodButton != null ? uiArt.WoodButton : uiArt.HubInkButton;

            GameObject topBar = CreateSlicedImage("HubTopBar", hubRoot.transform, hubCardSprite, Color.white);
            RectTransform topRect = topBar.GetComponent<RectTransform>();
            topRect.anchorMin = new Vector2(0.025f, 0.934f);
            topRect.anchorMax = new Vector2(0.975f, 0.990f);
            topRect.offsetMin = Vector2.zero;
            topRect.offsetMax = Vector2.zero;

            TextMeshProUGUI eraText = CreateTmpText("EraTitleText", topBar.transform, font, "ÇAĞ 1: ÇALI YUVASI", 28f, InkBrown, FontStyles.Bold, TextAlignmentOptions.MidlineLeft);
            eraText.enableAutoSizing = true;
            eraText.fontSizeMin = 18f;
            eraText.fontSizeMax = 28f;
            RectTransform eraRect = eraText.rectTransform;
            eraRect.anchorMin = new Vector2(0.025f, 0.10f);
            eraRect.anchorMax = new Vector2(0.435f, 0.90f);
            eraRect.offsetMin = Vector2.zero;
            eraRect.offsetMax = Vector2.zero;

            GameObject amberBadge = CreateSlicedImage("AmberGoldBadge", topBar.transform, hubBtnSprite, Color.white);
            RectTransform amberBadgeRect = amberBadge.GetComponent<RectTransform>();
            amberBadgeRect.anchorMin = new Vector2(0.445f, 0.14f);
            amberBadgeRect.anchorMax = new Vector2(0.718f, 0.86f);
            amberBadgeRect.offsetMin = Vector2.zero;
            amberBadgeRect.offsetMax = Vector2.zero;

            TextMeshProUGUI amberText = CreateTmpText("AmberAmountText", amberBadge.transform, font, "0 KEHRİBAR", 26f, InkBrown, FontStyles.Bold, TextAlignmentOptions.Center);
            amberText.enableAutoSizing = true;
            amberText.fontSizeMin = 18f;
            amberText.fontSizeMax = 28f;
            StretchFull(amberText.rectTransform);

            Button hubSoundToggleBtn = CreateDoodleIconButton("HubSoundToggleButton", topBar.transform, hubBtnSprite, uiArt.IconSoundOn, out Image hubSoundToggleIcon);
            RectTransform hubSoundRect = hubSoundToggleBtn.GetComponent<RectTransform>();
            hubSoundRect.anchorMin = new Vector2(0.728f, 0.14f);
            hubSoundRect.anchorMax = new Vector2(0.808f, 0.86f);
            hubSoundRect.offsetMin = Vector2.zero;
            hubSoundRect.offsetMax = Vector2.zero;

            Button hubResetBtn = CreateDoodleButton("HubResetProgressButton", topBar.transform, hubBtnSprite, font, "SIFIRLA", 22f, InkBrown, out TextMeshProUGUI hubResetLbl);
            hubResetLbl.enableAutoSizing = true;
            hubResetLbl.fontSizeMin = 16f;
            hubResetLbl.fontSizeMax = 23f;
            RectTransform hubResetRect = hubResetBtn.GetComponent<RectTransform>();
            hubResetRect.anchorMin = new Vector2(0.818f, 0.14f);
            hubResetRect.anchorMax = new Vector2(0.978f, 0.86f);
            hubResetRect.offsetMin = Vector2.zero;
            hubResetRect.offsetMax = Vector2.zero;

            // === 1. HOME VIEW (Hand-Drawn Sacred Oak Sanctuary + Animated Perched Birds + Clean Parchment UI) ===
            GameObject homeView = new GameObject("HomeView");
            homeView.transform.SetParent(hubRoot.transform, false);
            StretchFull(homeView.AddComponent<RectTransform>());

            // 6 Live 6-Frame Animated Perched Base Bird Slots placed accurately on the Sacred Oak shelves & twig nests!
            List<Image> perchBirdIcons = new List<Image>();
            Vector4[] perchAnchors =
            {
                new Vector4(0.265f, 0.785f, 0.425f, 0.890f), // 0: Upper-Left Wooden Shelf -> Kızılgerdan (Pyro)
                new Vector4(0.575f, 0.738f, 0.745f, 0.848f), // 1: Upper-Right Woven Nest -> Kar Baykuşu (Frost)
                new Vector4(0.295f, 0.598f, 0.455f, 0.703f), // 2: Lower-Left Wooden Shelf -> Şimşek İspinozu (Volt)
                new Vector4(0.525f, 0.558f, 0.695f, 0.668f), // 3: Lower-Right Woven Nest -> Kaya Ağaçkakanı (Terra)
                new Vector4(0.125f, 0.725f, 0.275f, 0.825f), // 4: Left Canopy Branch -> Zehirli Sinekkuşu (Venom)
                new Vector4(0.725f, 0.688f, 0.885f, 0.793f)  // 5: Right Mossy Branch -> Güneş Turnası (Solar)
            };

            for (int i = 0; i < perchAnchors.Length; i++)
            {
                GameObject perchObj = new GameObject($"PerchBird_{i}");
                perchObj.transform.SetParent(homeView.transform, false);
                Image pImg = perchObj.AddComponent<Image>();
                pImg.preserveAspect = true;
                pImg.raycastTarget = false;
                RectTransform pRect = pImg.rectTransform;
                pRect.anchorMin = new Vector2(perchAnchors[i].x, perchAnchors[i].y);
                pRect.anchorMax = new Vector2(perchAnchors[i].z, perchAnchors[i].w);
                pRect.offsetMin = Vector2.zero;
                pRect.offsetMax = Vector2.zero;

                ProceduralAnimationController perchAnim = perchObj.AddComponent<ProceduralAnimationController>();
                perchAnim.ConfigureStandalone(AnimClip6Id.BirdIdle, 1.35f + i * 0.14f, i * 0.45f, uiPixelsScale: 22f, unscaled: true);

                perchBirdIcons.Add(pImg);
            }

            // Clean, Box-Free Parchment Clearing Layout (0.025 .. 0.382) harmonized with the hand-drawn parchment!
            GameObject parchmentArea = new GameObject("ParchmentControlArea");
            parchmentArea.transform.SetParent(homeView.transform, false);
            RectTransform parchmentRect = parchmentArea.AddComponent<RectTransform>();
            parchmentRect.anchorMin = new Vector2(0.055f, 0.024f);
            parchmentRect.anchorMax = new Vector2(0.945f, 0.382f);
            parchmentRect.offsetMin = Vector2.zero;
            parchmentRect.offsetMax = Vector2.zero;

            // Stage & Stats ink typography directly on the hand-drawn parchment (no boxy signboard!)
            TextMeshProUGUI stageInfoText = CreateTmpText("StageInfoText", parchmentArea.transform, font, "KADİM ORMAN • BÖLÜM 1 + BOSS • +35 KEHRİBAR", 27f, InkBrown, FontStyles.Bold, TextAlignmentOptions.Center);
            stageInfoText.enableAutoSizing = true;
            stageInfoText.fontSizeMin = 20f;
            stageInfoText.fontSizeMax = 28f;
            RectTransform stInfoRect = stageInfoText.rectTransform;
            stInfoRect.anchorMin = new Vector2(0.02f, 0.895f);
            stInfoRect.anchorMax = new Vector2(0.98f, 0.995f);
            stInfoRect.offsetMin = Vector2.zero;
            stInfoRect.offsetMax = Vector2.zero;

            TextMeshProUGUI treeStatsSummaryText = CreateTmpText("TreeStatsSummary", parchmentArea.transform, font, "Kuşlar: 1/6 • Ağaç Canı: 90 • Kuluçka: +%0", 22f, WoodTextMid, FontStyles.Bold, TextAlignmentOptions.Center);
            treeStatsSummaryText.enableAutoSizing = true;
            treeStatsSummaryText.fontSizeMin = 17f;
            treeStatsSummaryText.fontSizeMax = 23f;
            RectTransform statsRect = treeStatsSummaryText.rectTransform;
            statsRect.anchorMin = new Vector2(0.02f, 0.812f);
            statsRect.anchorMax = new Vector2(0.98f, 0.895f);
            statsRect.offsetMin = Vector2.zero;
            statsRect.offsetMax = Vector2.zero;

            // Tactical 2-Bird Squad Preview Strip (hand-drawn parchment panel, Color.white)
            GameObject squadStrip = CreateSlicedImage("HomeSquadStrip", parchmentArea.transform, hubCardSprite, Color.white);
            RectTransform squadStripRect = squadStrip.GetComponent<RectTransform>();
            squadStripRect.anchorMin = new Vector2(0.01f, 0.600f);
            squadStripRect.anchorMax = new Vector2(0.99f, 0.798f);
            squadStripRect.offsetMin = Vector2.zero;
            squadStripRect.offsetMax = Vector2.zero;

            GameObject sqIcon1Obj = new GameObject("HomeSquadIcon1");
            sqIcon1Obj.transform.SetParent(squadStrip.transform, false);
            Image homeSquadIcon1 = sqIcon1Obj.AddComponent<Image>();
            homeSquadIcon1.preserveAspect = true;
            homeSquadIcon1.raycastTarget = false;
            RectTransform sq1Rect = homeSquadIcon1.rectTransform;
            sq1Rect.anchorMin = new Vector2(0.020f, 0.10f);
            sq1Rect.anchorMax = new Vector2(0.145f, 0.90f);
            sq1Rect.offsetMin = Vector2.zero;
            sq1Rect.offsetMax = Vector2.zero;

            GameObject sqIcon2Obj = new GameObject("HomeSquadIcon2");
            sqIcon2Obj.transform.SetParent(squadStrip.transform, false);
            Image homeSquadIcon2 = sqIcon2Obj.AddComponent<Image>();
            homeSquadIcon2.preserveAspect = true;
            homeSquadIcon2.raycastTarget = false;
            RectTransform sq2Rect = homeSquadIcon2.rectTransform;
            sq2Rect.anchorMin = new Vector2(0.145f, 0.10f);
            sq2Rect.anchorMax = new Vector2(0.270f, 0.90f);
            sq2Rect.offsetMin = Vector2.zero;
            sq2Rect.offsetMax = Vector2.zero;

            TextMeshProUGUI homeSquadSummaryText = CreateTmpText("HomeSquadSummary", squadStrip.transform, font, "KADRO: Kızılgerdan (1/2)\n2. KUŞU AÇ & TAKIM KUR", 22f, InkBrown, FontStyles.Bold, TextAlignmentOptions.MidlineLeft);
            homeSquadSummaryText.enableAutoSizing = true;
            homeSquadSummaryText.fontSizeMin = 16f;
            homeSquadSummaryText.fontSizeMax = 24f;
            RectTransform sqSumRect = homeSquadSummaryText.rectTransform;
            sqSumRect.anchorMin = new Vector2(0.285f, 0.08f);
            sqSumRect.anchorMax = new Vector2(0.695f, 0.92f);
            sqSumRect.offsetMin = Vector2.zero;
            sqSumRect.offsetMax = Vector2.zero;

            Button openSquadSelectBtn = CreateDoodleButton("OpenSquadSelectButton", squadStrip.transform, hubBtnSprite, font, "KADRO SEÇ\n(2 KUŞ)", 22f, InkBrown, out TextMeshProUGUI openSqLbl);
            openSqLbl.enableAutoSizing = true;
            openSqLbl.fontSizeMin = 16f;
            openSqLbl.fontSizeMax = 23f;
            RectTransform openSqRect = openSquadSelectBtn.GetComponent<RectTransform>();
            openSqRect.anchorMin = new Vector2(0.710f, 0.12f);
            openSqRect.anchorMax = new Vector2(0.980f, 0.88f);
            openSqRect.offsetMin = Vector2.zero;
            openSqRect.offsetMax = Vector2.zero;

            // Primary Battle CTA Button (Hand-Drawn Wood Button, Color.white, #2B1810 ink)
            Button startStageBtn = CreateDoodleButton("StartStageButton", parchmentArea.transform, hubBtnSprite, font, "BÖLÜM 1 - SAVAŞA GİR", 38f, InkBrown, out TextMeshProUGUI startStageBtnLabel);
            startStageBtnLabel.enableAutoSizing = true;
            startStageBtnLabel.fontSizeMin = 26f;
            startStageBtnLabel.fontSizeMax = 38f;
            RectTransform startRect = startStageBtn.GetComponent<RectTransform>();
            startRect.anchorMin = new Vector2(0.01f, 0.395f);
            startRect.anchorMax = new Vector2(0.99f, 0.580f);
            startRect.offsetMin = Vector2.zero;
            startRect.offsetMax = Vector2.zero;

            // 4 Hand-Drawn Wooden Navigation Buttons (2x2 grid, Color.white, #2B1810 ink)
            Button openAviaryBtn = CreateDoodleButton("OpenAviaryButton", parchmentArea.transform, hubBtnSprite, font, "KUŞHANE", 28f, InkBrown, out TextMeshProUGUI aviaryBtnLbl);
            aviaryBtnLbl.enableAutoSizing = true;
            aviaryBtnLbl.fontSizeMin = 22f;
            aviaryBtnLbl.fontSizeMax = 30f;
            RectTransform aviaryBtnRect = openAviaryBtn.GetComponent<RectTransform>();
            aviaryBtnRect.anchorMin = new Vector2(0.01f, 0.205f);
            aviaryBtnRect.anchorMax = new Vector2(0.49f, 0.375f);
            aviaryBtnRect.offsetMin = Vector2.zero;
            aviaryBtnRect.offsetMax = Vector2.zero;

            Button openCampaignMapBtn = CreateDoodleButton("OpenCampaignMapButton", parchmentArea.transform, hubBtnSprite, font, "YOL HARİTASI", 28f, InkBrown, out TextMeshProUGUI mapBtnLbl);
            mapBtnLbl.enableAutoSizing = true;
            mapBtnLbl.fontSizeMin = 22f;
            mapBtnLbl.fontSizeMax = 30f;
            RectTransform mapBtnRect = openCampaignMapBtn.GetComponent<RectTransform>();
            mapBtnRect.anchorMin = new Vector2(0.51f, 0.205f);
            mapBtnRect.anchorMax = new Vector2(0.99f, 0.375f);
            mapBtnRect.offsetMin = Vector2.zero;
            mapBtnRect.offsetMax = Vector2.zero;

            Button openUpgradesBtn = CreateDoodleButton("OpenUpgradesButton", parchmentArea.transform, hubBtnSprite, font, "AĞACI GELİŞTİR", 26f, InkBrown, out TextMeshProUGUI upgBtnLbl);
            upgBtnLbl.enableAutoSizing = true;
            upgBtnLbl.fontSizeMin = 20f;
            upgBtnLbl.fontSizeMax = 28f;
            RectTransform upgBtnRect = openUpgradesBtn.GetComponent<RectTransform>();
            upgBtnRect.anchorMin = new Vector2(0.01f, 0.015f);
            upgBtnRect.anchorMax = new Vector2(0.49f, 0.185f);
            upgBtnRect.offsetMin = Vector2.zero;
            upgBtnRect.offsetMax = Vector2.zero;

            Button openEncyclopediaBtn = CreateDoodleButton("OpenEncyclopediaButton", parchmentArea.transform, hubBtnSprite, font, "ANSİKLOPEDİ", 26f, InkBrown, out TextMeshProUGUI encBtnLbl);
            encBtnLbl.enableAutoSizing = true;
            encBtnLbl.fontSizeMin = 20f;
            encBtnLbl.fontSizeMax = 28f;
            RectTransform encBtnRect = openEncyclopediaBtn.GetComponent<RectTransform>();
            encBtnRect.anchorMin = new Vector2(0.51f, 0.015f);
            encBtnRect.anchorMax = new Vector2(0.99f, 0.185f);
            encBtnRect.offsetMin = Vector2.zero;
            encBtnRect.offsetMax = Vector2.zero;

            // === 1A. KADRO SEÇİMİ (2 KUŞ) VIEW — Pre-Match Tactical Squad Loadout ===
            GameObject squadSelectView = CreateSlicedImage("SquadSelectView", hubRoot.transform, hubCardSprite, Color.white);
            RectTransform squadViewRect = squadSelectView.GetComponent<RectTransform>();
            squadViewRect.anchorMin = new Vector2(0.025f, 0.025f);
            squadViewRect.anchorMax = new Vector2(0.975f, 0.922f);
            squadViewRect.offsetMin = Vector2.zero;
            squadViewRect.offsetMax = Vector2.zero;

            TextMeshProUGUI squadHeader = CreateTmpText("SquadSelectHeader", squadSelectView.transform, font, "KADRO SEÇİMİ (1/2 KUŞ)", 44f, InkBrown, FontStyles.Bold, TextAlignmentOptions.Center);
            squadHeader.enableAutoSizing = true;
            squadHeader.fontSizeMin = 30f;
            squadHeader.fontSizeMax = 44f;
            RectTransform sqHeaderRect = squadHeader.rectTransform;
            sqHeaderRect.anchorMin = new Vector2(0.04f, 0.915f);
            sqHeaderRect.anchorMax = new Vector2(0.96f, 0.985f);
            sqHeaderRect.offsetMin = Vector2.zero;
            sqHeaderRect.offsetMax = Vector2.zero;

            TextMeshProUGUI squadSubHint = CreateTmpText("SquadSelectHint", squadSelectView.transform, font, "Maçta kuluçkalanacak 2 kuşu seç! Seçtiğin ikilinin özel HİBRİT tarifi aktif olur.", 24f, WoodTextMid, FontStyles.Bold, TextAlignmentOptions.Center);
            squadSubHint.enableAutoSizing = true;
            squadSubHint.fontSizeMin = 18f;
            squadSubHint.fontSizeMax = 24f;
            RectTransform sqHintRect = squadSubHint.rectTransform;
            sqHintRect.anchorMin = new Vector2(0.04f, 0.865f);
            sqHintRect.anchorMax = new Vector2(0.96f, 0.915f);
            sqHintRect.offsetMin = Vector2.zero;
            sqHintRect.offsetMax = Vector2.zero;

            // 2 columns x 3 rows grid of the 6 base birds
            List<MainHubUI.SquadBirdCardView> squadBirdCards = new List<MainHubUI.SquadBirdCardView>();
            for (int i = 0; i < 6; i++)
            {
                int col = i % 2;
                int row = i / 2;
                float xMin = col == 0 ? 0.035f : 0.510f;
                float xMax = col == 0 ? 0.490f : 0.965f;
                float yMax = 0.852f - row * 0.172f;
                float yMin = yMax - 0.156f;

                GameObject birdCard = CreateSlicedImage($"SquadBirdCard_{i}", squadSelectView.transform, hubCardSprite, Color.white);
                RectTransform bcRect = birdCard.GetComponent<RectTransform>();
                bcRect.anchorMin = new Vector2(xMin, yMin);
                bcRect.anchorMax = new Vector2(xMax, yMax);
                bcRect.offsetMin = Vector2.zero;
                bcRect.offsetMax = Vector2.zero;

                Button cardBtn = birdCard.AddComponent<Button>();
                birdCard.AddComponent<UIButtonClickSound>();
                Image cardBg = birdCard.GetComponent<Image>();
                cardBtn.targetGraphic = cardBg;

                GameObject bIconObj = new GameObject("BirdIcon");
                bIconObj.transform.SetParent(birdCard.transform, false);
                Image bIconImg = bIconObj.AddComponent<Image>();
                bIconImg.preserveAspect = true;
                bIconImg.raycastTarget = false;
                RectTransform biRect = bIconImg.rectTransform;
                biRect.anchorMin = new Vector2(0.04f, 0.14f);
                biRect.anchorMax = new Vector2(0.36f, 0.86f);
                biRect.offsetMin = Vector2.zero;
                biRect.offsetMax = Vector2.zero;

                TextMeshProUGUI bName = CreateTmpText("BirdName", birdCard.transform, font, "KUŞ", 26f, InkBrown, FontStyles.Bold, TextAlignmentOptions.MidlineLeft);
                bName.enableAutoSizing = true;
                bName.fontSizeMin = 18f;
                bName.fontSizeMax = 26f;
                RectTransform bnRect = bName.rectTransform;
                bnRect.anchorMin = new Vector2(0.38f, 0.62f);
                bnRect.anchorMax = new Vector2(0.96f, 0.92f);
                bnRect.offsetMin = Vector2.zero;
                bnRect.offsetMax = Vector2.zero;

                TextMeshProUGUI bRole = CreateTmpText("BirdRole", birdCard.transform, font, "ATEŞ", 20f, WoodTextMid, FontStyles.Bold, TextAlignmentOptions.MidlineLeft);
                bRole.enableAutoSizing = true;
                bRole.fontSizeMin = 15f;
                bRole.fontSizeMax = 22f;
                RectTransform brRect = bRole.rectTransform;
                brRect.anchorMin = new Vector2(0.38f, 0.36f);
                brRect.anchorMax = new Vector2(0.96f, 0.62f);
                brRect.offsetMin = Vector2.zero;
                brRect.offsetMax = Vector2.zero;

                TextMeshProUGUI bBadge = CreateTmpText("SelectionBadge", birdCard.transform, font, "SEÇ", 22f, InkBrown, FontStyles.Bold, TextAlignmentOptions.MidlineLeft);
                bBadge.enableAutoSizing = true;
                bBadge.fontSizeMin = 16f;
                bBadge.fontSizeMax = 24f;
                RectTransform bbRect = bBadge.rectTransform;
                bbRect.anchorMin = new Vector2(0.38f, 0.08f);
                bbRect.anchorMax = new Vector2(0.96f, 0.36f);
                bbRect.offsetMin = Vector2.zero;
                bbRect.offsetMax = Vector2.zero;

                squadBirdCards.Add(new MainHubUI.SquadBirdCardView
                {
                    rootObject = birdCard,
                    cardBackground = cardBg,
                    iconImage = bIconImg,
                    nameText = bName,
                    roleText = bRole,
                    selectionBadgeText = bBadge,
                    selectButton = cardBtn
                });
            }

            // Active Duo Hybrid Preview Card
            GameObject hybridPreviewCard = CreateSlicedImage("ActiveHybridPreviewCard", squadSelectView.transform, hubCardSprite, Color.white);
            RectTransform hpRect = hybridPreviewCard.GetComponent<RectTransform>();
            hpRect.anchorMin = new Vector2(0.035f, 0.140f);
            hpRect.anchorMax = new Vector2(0.965f, 0.320f);
            hpRect.offsetMin = Vector2.zero;
            hpRect.offsetMax = Vector2.zero;

            GameObject hIconObj = new GameObject("HybridIcon");
            hIconObj.transform.SetParent(hybridPreviewCard.transform, false);
            Image hybridPreviewIcon = hIconObj.AddComponent<Image>();
            hybridPreviewIcon.preserveAspect = true;
            hybridPreviewIcon.raycastTarget = false;
            RectTransform hiRect = hybridPreviewIcon.rectTransform;
            hiRect.anchorMin = new Vector2(0.03f, 0.12f);
            hiRect.anchorMax = new Vector2(0.24f, 0.88f);
            hiRect.offsetMin = Vector2.zero;
            hiRect.offsetMax = Vector2.zero;

            TextMeshProUGUI hybridTitle = CreateTmpText("HybridTitle", hybridPreviewCard.transform, font, "AKTİF HİBRİT: BUHAR ANKA", 30f, InkBrown, FontStyles.Bold, TextAlignmentOptions.MidlineLeft);
            hybridTitle.enableAutoSizing = true;
            hybridTitle.fontSizeMin = 22f;
            hybridTitle.fontSizeMax = 32f;
            RectTransform htRect = hybridTitle.rectTransform;
            htRect.anchorMin = new Vector2(0.26f, 0.56f);
            htRect.anchorMax = new Vector2(0.96f, 0.90f);
            htRect.offsetMin = Vector2.zero;
            htRect.offsetMax = Vector2.zero;

            TextMeshProUGUI hybridDesc = CreateTmpText("HybridDesc", hybridPreviewCard.transform, font, "İki farklı temel kuş seçildiğinde özel ikili hibrit tarifi maçta aktif olur!", 22f, WoodTextMid, FontStyles.Bold, TextAlignmentOptions.MidlineLeft);
            hybridDesc.enableAutoSizing = true;
            hybridDesc.fontSizeMin = 17f;
            hybridDesc.fontSizeMax = 24f;
            RectTransform hdRect = hybridDesc.rectTransform;
            hdRect.anchorMin = new Vector2(0.26f, 0.10f);
            hdRect.anchorMax = new Vector2(0.96f, 0.56f);
            hdRect.offsetMin = Vector2.zero;
            hdRect.offsetMax = Vector2.zero;

            Button squadBattleBtn = CreateDoodleButton("SquadStartBattleButton", squadSelectView.transform, hubBtnSprite, font, "SAVAŞA GİR", 34f, InkBrown, out _);
            RectTransform sqBatRect = squadBattleBtn.GetComponent<RectTransform>();
            sqBatRect.anchorMin = new Vector2(0.035f, 0.025f);
            sqBatRect.anchorMax = new Vector2(0.605f, 0.118f);
            sqBatRect.offsetMin = Vector2.zero;
            sqBatRect.offsetMax = Vector2.zero;

            Button closeSquadBtn = CreateDoodleButton("CloseSquadSelectButton", squadSelectView.transform, hubBtnSprite, font, "GERİ DÖN", 32f, InkBrown, out _);
            RectTransform clSqRect = closeSquadBtn.GetComponent<RectTransform>();
            clSqRect.anchorMin = new Vector2(0.625f, 0.025f);
            clSqRect.anchorMax = new Vector2(0.965f, 0.118f);
            clSqRect.offsetMin = Vector2.zero;
            clSqRect.offsetMax = Vector2.zero;
            squadSelectView.SetActive(false);

            // === 1C. ORMAN YOL HARİTASI (CAMPAIGN MAP) VIEW — Stages 1 to 30 ===
            GameObject campaignMapView = CreateSlicedImage("CampaignMapView", hubRoot.transform, hubCardSprite, Color.white);
            RectTransform mapViewRect = campaignMapView.GetComponent<RectTransform>();
            mapViewRect.anchorMin = new Vector2(0.02f, 0.02f);
            mapViewRect.anchorMax = new Vector2(0.98f, 0.902f);
            mapViewRect.offsetMin = Vector2.zero;
            mapViewRect.offsetMax = Vector2.zero;

            TextMeshProUGUI mapHeader = CreateTmpText("CampaignMapHeader", campaignMapView.transform, font, "ORMAN YOL HARİTASI (BÖLÜM 1/30)", 46f, InkBrown, FontStyles.Bold, TextAlignmentOptions.Center);
            mapHeader.enableAutoSizing = true;
            mapHeader.fontSizeMin = 32f;
            mapHeader.fontSizeMax = 48f;
            RectTransform mapHeaderRect = mapHeader.rectTransform;
            mapHeaderRect.anchorMin = new Vector2(0.04f, 0.89f);
            mapHeaderRect.anchorMax = new Vector2(0.96f, 0.978f);
            mapHeaderRect.offsetMin = Vector2.zero;
            mapHeaderRect.offsetMax = Vector2.zero;

            GameObject mapScrollObj = new GameObject("CampaignMapScrollView");
            mapScrollObj.transform.SetParent(campaignMapView.transform, false);
            RectTransform mapScrollRectT = mapScrollObj.AddComponent<RectTransform>();
            mapScrollRectT.anchorMin = new Vector2(0.03f, 0.135f);
            mapScrollRectT.anchorMax = new Vector2(0.97f, 0.880f);
            mapScrollRectT.offsetMin = Vector2.zero;
            mapScrollRectT.offsetMax = Vector2.zero;

            ScrollRect mapScrollRect = mapScrollObj.AddComponent<ScrollRect>();
            mapScrollRect.horizontal = false;
            mapScrollRect.vertical = true;
            mapScrollRect.movementType = ScrollRect.MovementType.Elastic;
            mapScrollRect.scrollSensitivity = 38f;

            GameObject mapViewport = new GameObject("Viewport");
            mapViewport.transform.SetParent(mapScrollObj.transform, false);
            RectTransform mapVpRect = mapViewport.AddComponent<RectTransform>();
            StretchFull(mapVpRect);
            Image mapVpImg = mapViewport.AddComponent<Image>();
            mapVpImg.sprite = solidWhiteSprite;
            mapVpImg.color = new Color(0f, 0f, 0f, 0f);
            mapViewport.AddComponent<RectMask2D>();
            mapScrollRect.viewport = mapVpRect;

            GameObject mapContent = new GameObject("Content");
            mapContent.transform.SetParent(mapViewport.transform, false);
            RectTransform mapContentRect = mapContent.AddComponent<RectTransform>();
            mapContentRect.anchorMin = new Vector2(0f, 1f);
            mapContentRect.anchorMax = new Vector2(1f, 1f);
            mapContentRect.pivot = new Vector2(0.5f, 1f);
            mapContentRect.offsetMin = Vector2.zero;
            mapContentRect.offsetMax = Vector2.zero;

            VerticalLayoutGroup mapVlg = mapContent.AddComponent<VerticalLayoutGroup>();
            mapVlg.padding = new RectOffset(16, 16, 16, 16);
            mapVlg.spacing = 12f;
            mapVlg.childControlWidth = true;
            mapVlg.childControlHeight = false;
            mapVlg.childForceExpandWidth = true;
            mapVlg.childForceExpandHeight = false;

            ContentSizeFitter mapCsf = mapContent.AddComponent<ContentSizeFitter>();
            mapCsf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            mapScrollRect.content = mapContentRect;

            List<MainHubUI.CampaignNodeView> campaignNodes = new List<MainHubUI.CampaignNodeView>();
            for (int s = 1; s <= 30; s++)
            {
                GameObject rowContainer = new GameObject($"MapStageRow_{s}");
                rowContainer.transform.SetParent(mapContent.transform, false);
                RectTransform rowCRect = rowContainer.AddComponent<RectTransform>();
                rowCRect.sizeDelta = new Vector2(0f, 152f);

                // Forest trail winding offset (alternates left / center / right for organic forest path feel!)
                float offsetAnchorX = (s % 4 == 1) ? 0.00f : ((s % 4 == 2 || s % 4 == 0) ? 0.08f : 0.16f);

                // Subtle earthen trail dot connecting nodes
                if (s < 30)
                {
                    GameObject trailConnector = new GameObject("TrailLine");
                    trailConnector.transform.SetParent(rowContainer.transform, false);
                    Image trailImg = trailConnector.AddComponent<Image>();
                    trailImg.sprite = solidWhiteSprite;
                    trailImg.color = new Color(0.82f, 0.72f, 0.50f, 0.55f);
                    trailImg.raycastTarget = false;
                    RectTransform tRect = trailImg.rectTransform;
                    tRect.anchorMin = new Vector2(0.49f, -0.14f);
                    tRect.anchorMax = new Vector2(0.51f, 0.12f);
                    tRect.offsetMin = Vector2.zero;
                    tRect.offsetMax = Vector2.zero;
                }

                GameObject nodeCard = CreateSlicedImage($"StageNode_{s}", rowContainer.transform, uiArt.ParchmentCard, Color.white);
                RectTransform ncRect = nodeCard.GetComponent<RectTransform>();
                ncRect.anchorMin = new Vector2(offsetAnchorX, 0.04f);
                ncRect.anchorMax = new Vector2(offsetAnchorX + 0.84f, 0.96f);
                ncRect.offsetMin = Vector2.zero;
                ncRect.offsetMax = Vector2.zero;

                Button nodeBtn = nodeCard.AddComponent<Button>();
                nodeCard.AddComponent<UIButtonClickSound>();
                Image nodeBg = nodeCard.GetComponent<Image>();
                nodeBtn.targetGraphic = nodeBg;

                TextMeshProUGUI stageTitle = CreateTmpText("StageTitle", nodeCard.transform, font, $"BÖLÜM {s}", 38f, InkBrown, FontStyles.Bold, TextAlignmentOptions.MidlineLeft);
                stageTitle.enableAutoSizing = true;
                stageTitle.fontSizeMin = 28f;
                stageTitle.fontSizeMax = 40f;
                RectTransform stTRect = stageTitle.rectTransform;
                stTRect.anchorMin = new Vector2(0.04f, 0.52f);
                stTRect.anchorMax = new Vector2(0.68f, 0.92f);
                stTRect.offsetMin = Vector2.zero;
                stTRect.offsetMax = Vector2.zero;

                TextMeshProUGUI milestoneText = CreateTmpText("MilestoneBadge", nodeCard.transform, font, "+35 KEHRİBAR", 26f, WoodTextMid, FontStyles.Bold, TextAlignmentOptions.MidlineLeft);
                milestoneText.enableAutoSizing = true;
                milestoneText.fontSizeMin = 20f;
                milestoneText.fontSizeMax = 28f;
                RectTransform msRect = milestoneText.rectTransform;
                msRect.anchorMin = new Vector2(0.04f, 0.08f);
                msRect.anchorMax = new Vector2(0.68f, 0.50f);
                msRect.offsetMin = Vector2.zero;
                msRect.offsetMax = Vector2.zero;

                TextMeshProUGUI statusText = CreateTmpText("StatusText", nodeCard.transform, font, "KİLİTLİ", 30f, WoodTextMid, FontStyles.Bold, TextAlignmentOptions.MidlineRight);
                statusText.enableAutoSizing = true;
                statusText.fontSizeMin = 22f;
                statusText.fontSizeMax = 32f;
                RectTransform statusR = statusText.rectTransform;
                statusR.anchorMin = new Vector2(0.69f, 0.14f);
                statusR.anchorMax = new Vector2(0.96f, 0.86f);
                statusR.offsetMin = Vector2.zero;
                statusR.offsetMax = Vector2.zero;

                campaignNodes.Add(new MainHubUI.CampaignNodeView
                {
                    rootObject = rowContainer,
                    cardBackground = nodeBg,
                    stageTitleText = stageTitle,
                    milestoneBadgeText = milestoneText,
                    statusText = statusText,
                    nodeButton = nodeBtn
                });
            }

            Button closeCampaignMapBtn = CreateDoodleButton("CloseCampaignMapButton", campaignMapView.transform, hubBtnSprite, font, "GERİ DÖN", 44f, InkBrown, out _);
            RectTransform closeMapRect = closeCampaignMapBtn.GetComponent<RectTransform>();
            closeMapRect.anchorMin = new Vector2(0.18f, 0.025f);
            closeMapRect.anchorMax = new Vector2(0.82f, 0.120f);
            closeMapRect.offsetMin = Vector2.zero;
            closeMapRect.offsetMax = Vector2.zero;
            campaignMapView.SetActive(false);

            // === 1B. KUŞHANE (AVIARY) VIEW — Sequential Amber Bird Unlocks ===
            GameObject aviaryView = CreateSlicedImage("AviaryView", hubRoot.transform, hubCardSprite, Color.white);
            RectTransform aviaryViewRect = aviaryView.GetComponent<RectTransform>();
            aviaryViewRect.anchorMin = new Vector2(0.02f, 0.02f);
            aviaryViewRect.anchorMax = new Vector2(0.98f, 0.902f);
            aviaryViewRect.offsetMin = Vector2.zero;
            aviaryViewRect.offsetMax = Vector2.zero;

            TextMeshProUGUI aviaryHeader = CreateTmpText("AviaryHeader", aviaryView.transform, font, "KUTSAL KUŞHANE (1/6)", 52f, InkBrown, FontStyles.Bold, TextAlignmentOptions.Center);
            aviaryHeader.enableAutoSizing = true;
            aviaryHeader.fontSizeMin = 38f;
            aviaryHeader.fontSizeMax = 54f;
            RectTransform aviaryHeaderRect = aviaryHeader.rectTransform;
            aviaryHeaderRect.anchorMin = new Vector2(0.04f, 0.89f);
            aviaryHeaderRect.anchorMax = new Vector2(0.96f, 0.978f);
            aviaryHeaderRect.offsetMin = Vector2.zero;
            aviaryHeaderRect.offsetMax = Vector2.zero;

            GameObject aviaryScrollObj = new GameObject("AviaryScrollView");
            aviaryScrollObj.transform.SetParent(aviaryView.transform, false);
            RectTransform aviaryScrollRectT = aviaryScrollObj.AddComponent<RectTransform>();
            aviaryScrollRectT.anchorMin = new Vector2(0.03f, 0.135f);
            aviaryScrollRectT.anchorMax = new Vector2(0.97f, 0.880f);
            aviaryScrollRectT.offsetMin = Vector2.zero;
            aviaryScrollRectT.offsetMax = Vector2.zero;

            ScrollRect aviaryScrollRect = aviaryScrollObj.AddComponent<ScrollRect>();
            aviaryScrollRect.horizontal = false;
            aviaryScrollRect.vertical = true;
            aviaryScrollRect.movementType = ScrollRect.MovementType.Elastic;
            aviaryScrollRect.scrollSensitivity = 35f;

            GameObject aviaryViewport = new GameObject("Viewport");
            aviaryViewport.transform.SetParent(aviaryScrollObj.transform, false);
            RectTransform aviaryVpRect = aviaryViewport.AddComponent<RectTransform>();
            StretchFull(aviaryVpRect);
            Image aviaryVpImg = aviaryViewport.AddComponent<Image>();
            aviaryVpImg.sprite = solidWhiteSprite;
            aviaryVpImg.color = new Color(0f, 0f, 0f, 0f);
            aviaryViewport.AddComponent<RectMask2D>();
            aviaryScrollRect.viewport = aviaryVpRect;

            GameObject aviaryContent = new GameObject("Content");
            aviaryContent.transform.SetParent(aviaryViewport.transform, false);
            RectTransform aviaryContentRect = aviaryContent.AddComponent<RectTransform>();
            aviaryContentRect.anchorMin = new Vector2(0f, 1f);
            aviaryContentRect.anchorMax = new Vector2(1f, 1f);
            aviaryContentRect.pivot = new Vector2(0.5f, 1f);
            aviaryContentRect.offsetMin = Vector2.zero;
            aviaryContentRect.offsetMax = Vector2.zero;

            VerticalLayoutGroup aviaryVlg = aviaryContent.AddComponent<VerticalLayoutGroup>();
            aviaryVlg.padding = new RectOffset(14, 14, 14, 14);
            aviaryVlg.spacing = 16f;
            aviaryVlg.childControlWidth = true;
            aviaryVlg.childControlHeight = false;
            aviaryVlg.childForceExpandWidth = true;
            aviaryVlg.childForceExpandHeight = false;

            ContentSizeFitter aviaryCsf = aviaryContent.AddComponent<ContentSizeFitter>();
            aviaryCsf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            aviaryScrollRect.content = aviaryContentRect;

            List<MainHubUI.AviaryEntryView> aviaryEntries = new List<MainHubUI.AviaryEntryView>();
            for (int i = 0; i < 6; i++)
            {
                GameObject card = CreateSlicedImage($"AviaryBird_{i}", aviaryContent.transform, uiArt.ParchmentCard, Color.white);
                RectTransform cardRect = card.GetComponent<RectTransform>();
                cardRect.sizeDelta = new Vector2(0f, 212f);

                GameObject iconObj = new GameObject("BirdIcon");
                iconObj.transform.SetParent(card.transform, false);
                Image iconImg = iconObj.AddComponent<Image>();
                iconImg.preserveAspect = true;
                iconImg.raycastTarget = false;
                RectTransform iconRect = iconImg.rectTransform;
                iconRect.anchorMin = new Vector2(0.025f, 0.12f);
                iconRect.anchorMax = new Vector2(0.215f, 0.88f);
                iconRect.offsetMin = Vector2.zero;
                iconRect.offsetMax = Vector2.zero;

                TextMeshProUGUI birdTitle = CreateTmpText("BirdTitle", card.transform, font, "KUŞ ADI", 36f, InkBrown, FontStyles.Bold, TextAlignmentOptions.MidlineLeft);
                birdTitle.enableAutoSizing = true;
                birdTitle.fontSizeMin = 26f;
                birdTitle.fontSizeMax = 38f;
                RectTransform btRect = birdTitle.rectTransform;
                btRect.anchorMin = new Vector2(0.23f, 0.56f);
                btRect.anchorMax = new Vector2(0.69f, 0.90f);
                btRect.offsetMin = Vector2.zero;
                btRect.offsetMax = Vector2.zero;

                TextMeshProUGUI birdAbility = CreateTmpText("BirdAbility", card.transform, font, "Yetenek açıklaması", 26f, WoodTextMid, FontStyles.Bold, TextAlignmentOptions.MidlineLeft);
                birdAbility.enableAutoSizing = true;
                birdAbility.fontSizeMin = 20f;
                birdAbility.fontSizeMax = 28f;
                RectTransform baRect = birdAbility.rectTransform;
                baRect.anchorMin = new Vector2(0.23f, 0.10f);
                baRect.anchorMax = new Vector2(0.69f, 0.56f);
                baRect.offsetMin = Vector2.zero;
                baRect.offsetMax = Vector2.zero;

                Button unlockBtn = CreateDoodleButton("UnlockButton", card.transform, uiArt.WoodButton, font, "80 KEHRİBAR", 32f, InkBrown, out TextMeshProUGUI unlockLbl);
                unlockLbl.enableAutoSizing = true;
                unlockLbl.fontSizeMin = 22f;
                unlockLbl.fontSizeMax = 32f;
                RectTransform ubRect = unlockBtn.GetComponent<RectTransform>();
                ubRect.anchorMin = new Vector2(0.71f, 0.16f);
                ubRect.anchorMax = new Vector2(0.975f, 0.84f);
                ubRect.offsetMin = Vector2.zero;
                ubRect.offsetMax = Vector2.zero;

                aviaryEntries.Add(new MainHubUI.AviaryEntryView
                {
                    rootObject = card,
                    iconImage = iconImg,
                    titleText = birdTitle,
                    abilityText = birdAbility,
                    unlockButton = unlockBtn,
                    unlockButtonLabel = unlockLbl
                });
            }

            Button closeAviaryBtn = CreateDoodleButton("CloseAviaryButton", aviaryView.transform, hubBtnSprite, font, "GERİ DÖN", 44f, InkBrown, out _);
            RectTransform closeAviaryRect = closeAviaryBtn.GetComponent<RectTransform>();
            closeAviaryRect.anchorMin = new Vector2(0.18f, 0.025f);
            closeAviaryRect.anchorMax = new Vector2(0.82f, 0.120f);
            closeAviaryRect.offsetMin = Vector2.zero;
            closeAviaryRect.offsetMax = Vector2.zero;
            aviaryView.SetActive(false);

            // === 2. AĞACI GELİŞTİR VIEW (Scrollable 7-Upgrade Sacred Tree Defense & Meta Shop!) ===
            GameObject upgradeView = CreateSlicedImage("TreeUpgradeView", hubRoot.transform, hubCardSprite, Color.white);
            RectTransform upgradeViewRect = upgradeView.GetComponent<RectTransform>();
            upgradeViewRect.anchorMin = new Vector2(0.02f, 0.02f);
            upgradeViewRect.anchorMax = new Vector2(0.98f, 0.902f);
            upgradeViewRect.offsetMin = Vector2.zero;
            upgradeViewRect.offsetMax = Vector2.zero;

            TextMeshProUGUI upgHeader = CreateTmpText("UpgradeHeader", upgradeView.transform, font, "AĞACI GELİŞTİR", 56f, InkBrown, FontStyles.Bold, TextAlignmentOptions.Center);
            RectTransform upgHeaderRect = upgHeader.rectTransform;
            upgHeaderRect.anchorMin = new Vector2(0.04f, 0.89f);
            upgHeaderRect.anchorMax = new Vector2(0.96f, 0.978f);
            upgHeaderRect.offsetMin = Vector2.zero;
            upgHeaderRect.offsetMax = Vector2.zero;

            GameObject upgScrollObj = new GameObject("UpgradesScrollView");
            upgScrollObj.transform.SetParent(upgradeView.transform, false);
            RectTransform upgScrollRectT = upgScrollObj.AddComponent<RectTransform>();
            upgScrollRectT.anchorMin = new Vector2(0.03f, 0.135f);
            upgScrollRectT.anchorMax = new Vector2(0.97f, 0.880f);
            upgScrollRectT.offsetMin = Vector2.zero;
            upgScrollRectT.offsetMax = Vector2.zero;

            ScrollRect upgScrollRect = upgScrollObj.AddComponent<ScrollRect>();
            upgScrollRect.horizontal = false;
            upgScrollRect.vertical = true;
            upgScrollRect.movementType = ScrollRect.MovementType.Elastic;
            upgScrollRect.scrollSensitivity = 36f;

            GameObject upgViewport = new GameObject("Viewport");
            upgViewport.transform.SetParent(upgScrollObj.transform, false);
            RectTransform upgVpRect = upgViewport.AddComponent<RectTransform>();
            StretchFull(upgVpRect);
            Image upgVpImg = upgViewport.AddComponent<Image>();
            upgVpImg.sprite = solidWhiteSprite;
            upgVpImg.color = new Color(0f, 0f, 0f, 0f);
            upgViewport.AddComponent<RectMask2D>();
            upgScrollRect.viewport = upgVpRect;

            GameObject upgListObj = new GameObject("Content");
            upgListObj.transform.SetParent(upgViewport.transform, false);
            RectTransform upgListRect = upgListObj.AddComponent<RectTransform>();
            upgListRect.anchorMin = new Vector2(0f, 1f);
            upgListRect.anchorMax = new Vector2(1f, 1f);
            upgListRect.pivot = new Vector2(0.5f, 1f);
            upgListRect.offsetMin = Vector2.zero;
            upgListRect.offsetMax = Vector2.zero;

            VerticalLayoutGroup upgVlg = upgListObj.AddComponent<VerticalLayoutGroup>();
            upgVlg.padding = new RectOffset(14, 14, 14, 14);
            upgVlg.spacing = 14f;
            upgVlg.childControlWidth = true;
            upgVlg.childControlHeight = false;
            upgVlg.childForceExpandWidth = true;
            upgVlg.childForceExpandHeight = false;

            ContentSizeFitter upgCsf = upgListObj.AddComponent<ContentSizeFitter>();
            upgCsf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            upgScrollRect.content = upgListRect;

            MainHubUI.UpgradeRowView beehiveRow = BuildUpgradeRow("BeehiveUpgradeRow", upgListObj.transform, hubCardSprite, hubBtnSprite, font, InkBrown);
            MainHubUI.UpgradeRowView thornRow = BuildUpgradeRow("ThornBarricadeUpgradeRow", upgListObj.transform, hubCardSprite, hubBtnSprite, font, InkBrown);
            MainHubUI.UpgradeRowView crystalRow = BuildUpgradeRow("AmberCrystalUpgradeRow", upgListObj.transform, hubCardSprite, hubBtnSprite, font, InkBrown);
            MainHubUI.UpgradeRowView windTotemRow = BuildUpgradeRow("WindTotemUpgradeRow", upgListObj.transform, hubCardSprite, hubBtnSprite, font, InkBrown);
            MainHubUI.UpgradeRowView trunkRow = BuildUpgradeRow("TrunkUpgradeRow", upgListObj.transform, hubCardSprite, hubBtnSprite, font, InkBrown);
            MainHubUI.UpgradeRowView hatchRow = BuildUpgradeRow("FastHatchUpgradeRow", upgListObj.transform, hubCardSprite, hubBtnSprite, font, InkBrown);
            MainHubUI.UpgradeRowView eraRow = BuildUpgradeRow("EraUpgradeRow", upgListObj.transform, hubCardSprite, hubBtnSprite, font, InkBrown);

            Button closeUpgradesBtn = CreateDoodleButton("CloseUpgradesButton", upgradeView.transform, hubBtnSprite, font, "GERİ DÖN", 44f, InkBrown, out _);
            RectTransform closeUpgRect = closeUpgradesBtn.GetComponent<RectTransform>();
            closeUpgRect.anchorMin = new Vector2(0.18f, 0.025f);
            closeUpgRect.anchorMax = new Vector2(0.82f, 0.120f);
            closeUpgRect.offsetMin = Vector2.zero;
            closeUpgRect.offsetMax = Vector2.zero;
            upgradeView.SetActive(false);

            // === 3. KUŞ ANSİKLOPEDİSİ VIEW (56pt header, 40pt titles, 34pt stats!) ===
            GameObject encyclopediaView = CreateSlicedImage("EncyclopediaView", hubRoot.transform, hubCardSprite, Color.white);
            RectTransform encViewRect = encyclopediaView.GetComponent<RectTransform>();
            encViewRect.anchorMin = new Vector2(0.02f, 0.02f);
            encViewRect.anchorMax = new Vector2(0.98f, 0.902f);
            encViewRect.offsetMin = Vector2.zero;
            encViewRect.offsetMax = Vector2.zero;

            TextMeshProUGUI encHeader = CreateTmpText("EncyclopediaHeader", encyclopediaView.transform, font, "ANSİKLOPEDİ (0/6)", 54f, InkBrown, FontStyles.Bold, TextAlignmentOptions.Center);
            encHeader.enableAutoSizing = true;
            encHeader.fontSizeMin = 42f;
            encHeader.fontSizeMax = 56f;
            RectTransform encHeaderRect = encHeader.rectTransform;
            encHeaderRect.anchorMin = new Vector2(0.04f, 0.89f);
            encHeaderRect.anchorMax = new Vector2(0.96f, 0.978f);
            encHeaderRect.offsetMin = Vector2.zero;
            encHeaderRect.offsetMax = Vector2.zero;

            GameObject scrollObj = new GameObject("EncyclopediaScrollView");
            scrollObj.transform.SetParent(encyclopediaView.transform, false);
            RectTransform scrollRectTransform = scrollObj.AddComponent<RectTransform>();
            scrollRectTransform.anchorMin = new Vector2(0.03f, 0.135f);
            scrollRectTransform.anchorMax = new Vector2(0.97f, 0.880f);
            scrollRectTransform.offsetMin = Vector2.zero;
            scrollRectTransform.offsetMax = Vector2.zero;

            ScrollRect scrollRect = scrollObj.AddComponent<ScrollRect>();
            scrollRect.horizontal = false;
            scrollRect.vertical = true;
            scrollRect.movementType = ScrollRect.MovementType.Elastic;
            scrollRect.scrollSensitivity = 35f;

            GameObject viewport = new GameObject("Viewport");
            viewport.transform.SetParent(scrollObj.transform, false);
            RectTransform vpRect = viewport.AddComponent<RectTransform>();
            StretchFull(vpRect);
            Image vpImg = viewport.AddComponent<Image>();
            vpImg.sprite = solidWhiteSprite;
            vpImg.color = new Color(0f, 0f, 0f, 0f);
            viewport.AddComponent<RectMask2D>();
            scrollRect.viewport = vpRect;

            GameObject content = new GameObject("Content");
            content.transform.SetParent(viewport.transform, false);
            RectTransform contentRect = content.AddComponent<RectTransform>();
            contentRect.anchorMin = new Vector2(0f, 1f);
            contentRect.anchorMax = new Vector2(1f, 1f);
            contentRect.pivot = new Vector2(0.5f, 1f);
            contentRect.offsetMin = Vector2.zero;
            contentRect.offsetMax = Vector2.zero;

            VerticalLayoutGroup vlg = content.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(14, 14, 14, 14);
            vlg.spacing = 16f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            ContentSizeFitter csf = content.AddComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scrollRect.content = contentRect;

            List<MainHubUI.EncyclopediaEntryView> encEntries = new List<MainHubUI.EncyclopediaEntryView>();
            for (int i = 0; i < 24; i++)
            {
                GameObject row = CreateSlicedImage($"BirdEntry_{i}", content.transform, uiArt.ParchmentCard, Color.white);
                RectTransform rowRect = row.GetComponent<RectTransform>();
                rowRect.sizeDelta = new Vector2(0f, 196f);

                GameObject iconObj = new GameObject("BirdIcon");
                iconObj.transform.SetParent(row.transform, false);
                Image iconImg = iconObj.AddComponent<Image>();
                iconImg.preserveAspect = true;
                iconImg.raycastTarget = false;
                RectTransform iconRect = iconImg.rectTransform;
                iconRect.anchorMin = new Vector2(0.025f, 0.12f);
                iconRect.anchorMax = new Vector2(0.21f, 0.88f);
                iconRect.offsetMin = Vector2.zero;
                iconRect.offsetMax = Vector2.zero;

                TextMeshProUGUI entryTitle = CreateTmpText("EntryTitle", row.transform, font, "KUŞ ADI", 42f, InkBrown, FontStyles.Bold, TextAlignmentOptions.MidlineLeft);
                entryTitle.enableAutoSizing = true;
                entryTitle.fontSizeMin = 34f;
                entryTitle.fontSizeMax = 44f;
                RectTransform etRect = entryTitle.rectTransform;
                etRect.anchorMin = new Vector2(0.23f, 0.54f);
                etRect.anchorMax = new Vector2(0.96f, 0.90f);
                etRect.offsetMin = Vector2.zero;
                etRect.offsetMax = Vector2.zero;

                TextMeshProUGUI entryDesc = CreateTmpText("EntrySubtitle", row.transform, font, "ATEŞ • HASAR 12", 34f, WoodTextMid, FontStyles.Bold, TextAlignmentOptions.MidlineLeft);
                entryDesc.enableAutoSizing = true;
                entryDesc.fontSizeMin = 28f;
                entryDesc.fontSizeMax = 36f;
                RectTransform edRect = entryDesc.rectTransform;
                edRect.anchorMin = new Vector2(0.23f, 0.12f);
                edRect.anchorMax = new Vector2(0.96f, 0.52f);
                edRect.offsetMin = Vector2.zero;
                edRect.offsetMax = Vector2.zero;

                encEntries.Add(new MainHubUI.EncyclopediaEntryView
                {
                    rootObject = row,
                    iconImage = iconImg,
                    titleText = entryTitle,
                    subtitleText = entryDesc
                });
            }

            Button closeEncyclopediaBtn = CreateDoodleButton("CloseEncyclopediaButton", encyclopediaView.transform, hubBtnSprite, font, "GERİ DÖN", 44f, InkBrown, out _);
            RectTransform closeEncRect = closeEncyclopediaBtn.GetComponent<RectTransform>();
            closeEncRect.anchorMin = new Vector2(0.18f, 0.025f);
            closeEncRect.anchorMax = new Vector2(0.82f, 0.120f);
            closeEncRect.offsetMin = Vector2.zero;
            closeEncRect.offsetMax = Vector2.zero;
            encyclopediaView.SetActive(false);

            // === 4. FULL PROGRESS RESET CONFIRMATION MODAL ("Tüm ilerleme silinsin mi?") ===
            GameObject resetConfirmModal = new GameObject("ResetConfirmModal");
            resetConfirmModal.transform.SetParent(hubRoot.transform, false);
            Image resetDim = resetConfirmModal.AddComponent<Image>();
            resetDim.color = new Color32(0, 0, 0, 0xD4);
            StretchFull(resetDim.rectTransform);

            GameObject resetCard = CreateSlicedImage("ResetConfirmCard", resetConfirmModal.transform, hubCardSprite, Color.white);
            RectTransform resetCardRect = resetCard.GetComponent<RectTransform>();
            resetCardRect.anchorMin = new Vector2(0.08f, 0.32f);
            resetCardRect.anchorMax = new Vector2(0.92f, 0.68f);
            resetCardRect.offsetMin = Vector2.zero;
            resetCardRect.offsetMax = Vector2.zero;

            GameObject resetHeader = CreateSlicedImage("ResetConfirmHeader", resetCard.transform, hubBtnSprite, Color.white);
            RectTransform resetHeaderRect = resetHeader.GetComponent<RectTransform>();
            resetHeaderRect.anchorMin = new Vector2(0.06f, 0.74f);
            resetHeaderRect.anchorMax = new Vector2(0.94f, 0.94f);
            resetHeaderRect.offsetMin = Vector2.zero;
            resetHeaderRect.offsetMax = Vector2.zero;

            TextMeshProUGUI resetTitle = CreateTmpText("ResetConfirmTitle", resetHeader.transform, font, "İLERLEMEYİ SIFIRLA", 42f, InkBrown, FontStyles.Bold, TextAlignmentOptions.Center);
            resetTitle.enableAutoSizing = true;
            resetTitle.fontSizeMin = 30f;
            resetTitle.fontSizeMax = 44f;
            StretchFull(resetTitle.rectTransform);

            TextMeshProUGUI resetPrompt = CreateTmpText(
                "ResetConfirmPrompt",
                resetCard.transform,
                font,
                "Tüm ilerleme silinsin mi?\n\nBölüm 1, 0 Kehribar ve yalnızca Kızılgerdan açık başlangıç durumuna dönülecek.",
                32f,
                InkBrown,
                FontStyles.Bold,
                TextAlignmentOptions.Center);
            resetPrompt.enableAutoSizing = true;
            resetPrompt.fontSizeMin = 24f;
            resetPrompt.fontSizeMax = 34f;
            RectTransform resetPromptRect = resetPrompt.rectTransform;
            resetPromptRect.anchorMin = new Vector2(0.06f, 0.34f);
            resetPromptRect.anchorMax = new Vector2(0.94f, 0.72f);
            resetPromptRect.offsetMin = Vector2.zero;
            resetPromptRect.offsetMax = Vector2.zero;

            Button resetYesBtn = CreateDoodleButton("ResetConfirmYesButton", resetCard.transform, hubBtnSprite, font, "EVET, SIFIRLA", 34f, InkBrown, out TextMeshProUGUI resetYesLbl);
            resetYesLbl.enableAutoSizing = true;
            resetYesLbl.fontSizeMin = 24f;
            resetYesLbl.fontSizeMax = 36f;
            RectTransform resetYesRect = resetYesBtn.GetComponent<RectTransform>();
            resetYesRect.anchorMin = new Vector2(0.05f, 0.08f);
            resetYesRect.anchorMax = new Vector2(0.49f, 0.30f);
            resetYesRect.offsetMin = Vector2.zero;
            resetYesRect.offsetMax = Vector2.zero;

            Button resetNoBtn = CreateDoodleButton("ResetConfirmNoButton", resetCard.transform, hubBtnSprite, font, "VAZGEÇ", 34f, InkBrown, out TextMeshProUGUI resetNoLbl);
            resetNoLbl.enableAutoSizing = true;
            resetNoLbl.fontSizeMin = 24f;
            resetNoLbl.fontSizeMax = 36f;
            RectTransform resetNoRect = resetNoBtn.GetComponent<RectTransform>();
            resetNoRect.anchorMin = new Vector2(0.51f, 0.08f);
            resetNoRect.anchorMax = new Vector2(0.95f, 0.30f);
            resetNoRect.offsetMin = Vector2.zero;
            resetNoRect.offsetMax = Vector2.zero;

            resetConfirmModal.SetActive(false);

            hubUI.ConfigureReferences(
                stageManager,
                metaProgression,
                gridManager,
                mergeResolver,
                hubRoot,
                cg,
                eraText,
                amberText,
                homeView,
                stageInfoText,
                treeStatsSummaryText,
                startStageBtn,
                startStageBtnLabel,
                openAviaryBtn,
                openUpgradesBtn,
                openEncyclopediaBtn,
                perchBirdIcons,
                aviaryView,
                aviaryHeader,
                aviaryEntries,
                closeAviaryBtn,
                upgradeView,
                trunkRow,
                hatchRow,
                beehiveRow,
                eraRow,
                closeUpgradesBtn,
                encyclopediaView,
                encHeader,
                encEntries,
                closeEncyclopediaBtn);
            hubUI.ConfigureSoundToggle(hubSoundToggleBtn, hubSoundToggleIcon, uiArt.IconSoundOn, uiArt.IconSoundOff);
            hubUI.ConfigureExtendedUpgradeRows(thornRow, crystalRow, windTotemRow);
            hubUI.ConfigureResetControls(hubResetBtn, resetConfirmModal, resetYesBtn, resetNoBtn);
            hubUI.ConfigureCampaignMap(openCampaignMapBtn, campaignMapView, mapHeader, mapScrollRect, campaignNodes, closeCampaignMapBtn);
            hubUI.ConfigureSquadLoadout(
                openSquadSelectBtn,
                homeSquadIcon1,
                homeSquadIcon2,
                homeSquadSummaryText,
                squadSelectView,
                squadHeader,
                squadBirdCards,
                hybridPreviewIcon,
                hybridTitle,
                hybridDesc,
                squadBattleBtn,
                closeSquadBtn);
            EditorUtility.SetDirty(hubUI);

            return hubUI;
        }

        private static MainHubUI.UpgradeRowView BuildUpgradeRow(
            string name,
            Transform parent,
            Sprite parchmentSprite,
            Sprite buttonSprite,
            TMP_FontAsset font,
            Color buttonTextColor)
        {
            GameObject row = CreateSlicedImage(name, parent, parchmentSprite, Color.white);
            RectTransform rowRect = row.GetComponent<RectTransform>();
            rowRect.sizeDelta = new Vector2(0f, 188f);
            LayoutElement rowLayout = row.AddComponent<LayoutElement>();
            rowLayout.minHeight = 188f;
            rowLayout.preferredHeight = 188f;

            // Bold 36pt Title + 30pt Punchy Detail
            TextMeshProUGUI title = CreateTmpText("Title", row.transform, font, "YÜKSELTME", 36f, InkBrown, FontStyles.Bold, TextAlignmentOptions.MidlineLeft);
            title.enableAutoSizing = true;
            title.fontSizeMin = 24f;
            title.fontSizeMax = 38f;
            RectTransform titleRect = title.rectTransform;
            titleRect.anchorMin = new Vector2(0f, 0.54f);
            titleRect.anchorMax = new Vector2(1f, 0.90f);
            titleRect.offsetMin = new Vector2(26f, 0f);
            titleRect.offsetMax = new Vector2(-315f, 0f);

            TextMeshProUGUI detail = CreateTmpText("Detail", row.transform, font, "+25 MAKS CAN", 30f, WoodTextMid, FontStyles.Bold, TextAlignmentOptions.MidlineLeft);
            detail.enableAutoSizing = true;
            detail.fontSizeMin = 22f;
            detail.fontSizeMax = 32f;
            RectTransform detailRect = detail.rectTransform;
            detailRect.anchorMin = new Vector2(0f, 0.12f);
            detailRect.anchorMax = new Vector2(1f, 0.52f);
            detailRect.offsetMin = new Vector2(28f, 0f);
            detailRect.offsetMax = new Vector2(-315f, 0f);

            // Wide 275px Tactile Buy Button so "40 KEHRİBAR" fits crisp in 36-40pt Bold on ONE line!
            Button buyBtn = CreateDoodleButton("BuyButton", row.transform, buttonSprite, font, "40 KEHRİBAR", 38f, buttonTextColor, out TextMeshProUGUI buyLabel);
            buyLabel.textWrappingMode = TextWrappingModes.NoWrap;
            buyLabel.enableAutoSizing = true;
            buyLabel.fontSizeMin = 28f;
            buyLabel.fontSizeMax = 38f;

            RectTransform btnRect = buyBtn.GetComponent<RectTransform>();
            btnRect.anchorMin = new Vector2(1f, 0.14f);
            btnRect.anchorMax = new Vector2(1f, 0.86f);
            btnRect.pivot = new Vector2(1f, 0.5f);
            btnRect.sizeDelta = new Vector2(278f, 0f);
            btnRect.anchoredPosition = new Vector2(-22f, 0f);

            return new MainHubUI.UpgradeRowView
            {
                titleText = title,
                detailText = detail,
                buyButton = buyBtn,
                buyButtonLabel = buyLabel
            };
        }

        private static LevelUpUI BuildLevelUpModal(DoodleUIArtBundle uiArt)
        {
            TMP_FontAsset font = uiArt.ComicFontAsset;

            GameObject topCanvasObj = CreateOverlayCanvas("LevelUpCanvas", sortingOrder: 200);
            Canvas topCanvas = topCanvasObj.GetComponent<Canvas>();
            LevelUpUI levelUpUI = topCanvasObj.AddComponent<LevelUpUI>();

            GameObject modalRoot = new GameObject("LevelUpModal");
            modalRoot.transform.SetParent(topCanvasObj.transform, false);

            CanvasGroup cg = modalRoot.AddComponent<CanvasGroup>();
            Image dimBackdrop = modalRoot.AddComponent<Image>();
            dimBackdrop.color = new Color32(0, 0, 0, 0xD9);
            StretchFull(dimBackdrop.rectTransform);

            // Hand-Drawn Parchment Header Signboard (54 pt Bold, #2B1810 ink!)
            GameObject headerPanel = CreateSlicedImage("LevelUpHeaderBanner", modalRoot.transform, uiArt.ParchmentPanel, Color.white);
            headerPanel.GetComponent<Image>().raycastTarget = false;
            RectTransform headerRect = headerPanel.GetComponent<RectTransform>();
            headerRect.anchorMin = new Vector2(0.04f, 0.75f);
            headerRect.anchorMax = new Vector2(0.96f, 0.89f);
            headerRect.offsetMin = Vector2.zero;
            headerRect.offsetMax = Vector2.zero;

            TextMeshProUGUI headerText = CreateTmpText("LevelUpHeaderText", headerPanel.transform, font, "SEVİYE ATLADIN! (LVL 2)\nBİR GÜÇLENDİRME SEÇ", 54f, InkBrown, FontStyles.Bold, TextAlignmentOptions.Center);
            headerText.enableAutoSizing = true;
            headerText.fontSizeMin = 40f;
            headerText.fontSizeMax = 54f;
            RectTransform headerTextRect = headerText.rectTransform;
            headerTextRect.anchorMin = new Vector2(0.04f, 0.08f);
            headerTextRect.anchorMax = new Vector2(0.96f, 0.92f);
            headerTextRect.offsetMin = Vector2.zero;
            headerTextRect.offsetMax = Vector2.zero;

            // 3 Tall Side-by-Side Parchment Cards (42pt Titles, 36pt Punchy Descriptions, 40pt SEÇ!)
            LevelUpUI.UpgradeCardSlotView[] slots = new LevelUpUI.UpgradeCardSlotView[3];
            float[] minX = { 0.02f, 0.345f, 0.67f };
            float[] maxX = { 0.33f, 0.655f, 0.98f };

            for (int i = 0; i < 3; i++)
            {
                GameObject cardObj = CreateSlicedImage($"UpgradeCard_{i}", modalRoot.transform, uiArt.ParchmentCard, Color.white);
                RectTransform cardRect = cardObj.GetComponent<RectTransform>();
                cardRect.anchorMin = new Vector2(minX[i], 0.16f);
                cardRect.anchorMax = new Vector2(maxX[i], 0.72f);
                cardRect.offsetMin = Vector2.zero;
                cardRect.offsetMax = Vector2.zero;

                Button cardBtn = cardObj.AddComponent<Button>();
                cardObj.AddComponent<UIButtonClickSound>();
                cardBtn.targetGraphic = cardObj.GetComponent<Image>();
                ColorBlock cb = cardBtn.colors;
                cb.normalColor = Color.white;
                cb.highlightedColor = new Color(1.05f, 1.05f, 1.05f, 1f);
                cb.pressedColor = new Color(0.88f, 0.84f, 0.78f, 1f);
                cardBtn.colors = cb;

                GameObject catStrip = CreateSlicedImage("CategoryHeader", cardObj.transform, uiArt.ProgressBarFrame, Color.white);
                Image catImg = catStrip.GetComponent<Image>();
                catImg.raycastTarget = false;
                RectTransform catRect = catStrip.GetComponent<RectTransform>();
                catRect.anchorMin = new Vector2(0.08f, 0.86f);
                catRect.anchorMax = new Vector2(0.92f, 0.955f);
                catRect.offsetMin = Vector2.zero;
                catRect.offsetMax = Vector2.zero;

                TextMeshProUGUI catText = CreateTmpText("CategoryText", catStrip.transform, font, "ELEMENT", 26f, CreamLight, FontStyles.Bold, TextAlignmentOptions.Center);
                StretchFull(catText.rectTransform);

                // Big Bird / Element Icon
                GameObject iconObj = new GameObject("CardIcon");
                iconObj.transform.SetParent(cardObj.transform, false);
                Image iconImg = iconObj.AddComponent<Image>();
                iconImg.preserveAspect = true;
                iconImg.raycastTarget = false;
                RectTransform iconRect = iconImg.rectTransform;
                iconRect.anchorMin = new Vector2(0.14f, 0.59f);
                iconRect.anchorMax = new Vector2(0.86f, 0.84f);
                iconRect.offsetMin = Vector2.zero;
                iconRect.offsetMax = Vector2.zero;

                // 42 pt Bold Card Title
                TextMeshProUGUI cardTitle = CreateTmpText("TitleText", cardObj.transform, font, "GÜÇLENDİRME", 42f, InkBrown, FontStyles.Bold, TextAlignmentOptions.Center);
                cardTitle.enableAutoSizing = true;
                cardTitle.fontSizeMin = 32f;
                cardTitle.fontSizeMax = 44f;
                RectTransform titleRect = cardTitle.rectTransform;
                titleRect.anchorMin = new Vector2(0.05f, 0.43f);
                titleRect.anchorMax = new Vector2(0.95f, 0.58f);
                titleRect.offsetMin = Vector2.zero;
                titleRect.offsetMax = Vector2.zero;

                // 36 pt Bold Punchy Description
                TextMeshProUGUI cardDesc = CreateTmpText("DescriptionText", cardObj.transform, font, "+%30 HASAR", 36f, WoodTextMid, FontStyles.Bold, TextAlignmentOptions.Center);
                cardDesc.enableAutoSizing = true;
                cardDesc.fontSizeMin = 28f;
                cardDesc.fontSizeMax = 38f;
                RectTransform descRect = cardDesc.rectTransform;
                descRect.anchorMin = new Vector2(0.06f, 0.17f);
                descRect.anchorMax = new Vector2(0.94f, 0.42f);
                descRect.offsetMin = Vector2.zero;
                descRect.offsetMax = Vector2.zero;

                // Tactile Wooden SEÇ Pill (40 pt Bold, #2B1810 ink)
                GameObject pickPill = CreateSlicedImage("SelectPill", cardObj.transform, uiArt.WoodButton, Color.white);
                pickPill.GetComponent<Image>().raycastTarget = false;
                RectTransform pillRect = pickPill.GetComponent<RectTransform>();
                pillRect.anchorMin = new Vector2(0.10f, 0.035f);
                pillRect.anchorMax = new Vector2(0.90f, 0.150f);
                pillRect.offsetMin = Vector2.zero;
                pillRect.offsetMax = Vector2.zero;

                TextMeshProUGUI pillText = CreateTmpText("SelectLabel", pickPill.transform, font, "SEÇ", 40f, InkBrown, FontStyles.Bold, TextAlignmentOptions.Center);
                StretchFull(pillText.rectTransform);

                slots[i] = new LevelUpUI.UpgradeCardSlotView
                {
                    rootObject = cardObj,
                    cardButton = cardBtn,
                    headerBannerImage = catImg,
                    cardIconImage = iconImg,
                    categoryText = catText,
                    titleText = cardTitle,
                    descriptionText = cardDesc
                };
            }

            levelUpUI.ConfigureReferences(topCanvas, modalRoot, cg, headerText, slots);
            modalRoot.SetActive(false);
            EditorUtility.SetDirty(levelUpUI);

            return levelUpUI;
        }

        private static Image CreateHorizontalFillImage(
            string name,
            Transform parent,
            Sprite fillSprite,
            Color fillColor,
            float initialFill,
            Vector2 offsetMin,
            Vector2 offsetMax)
        {
            GameObject fillObj = new GameObject(name);
            fillObj.transform.SetParent(parent, false);
            Image img = fillObj.AddComponent<Image>();
            img.sprite = fillSprite;
            img.type = Image.Type.Filled;
            img.fillMethod = Image.FillMethod.Horizontal;
            img.fillOrigin = (int)Image.OriginHorizontal.Left;
            img.fillAmount = initialFill;
            img.color = fillColor;
            img.raycastTarget = false;

            RectTransform rect = img.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;
            return img;
        }

        private static void StretchFull(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static GameObject CreateSlicedImage(string name, Transform parent, Sprite sprite, Color tintColor)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Image image = go.AddComponent<Image>();
            image.sprite = sprite;
            image.type = Image.Type.Sliced;
            image.color = tintColor;
            return go;
        }

        private static Button CreateDoodleButton(
            string name,
            Transform parent,
            Sprite buttonSprite,
            TMP_FontAsset font,
            string label,
            float fontSize,
            Color textColor,
            out TextMeshProUGUI labelComponent)
        {
            GameObject btnObj = CreateSlicedImage(name, parent, buttonSprite, Color.white);
            Button button = btnObj.AddComponent<Button>();
            btnObj.AddComponent<UIButtonClickSound>();

            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.06f, 1.06f, 1.06f, 1f);
            colors.pressedColor = new Color(0.84f, 0.84f, 0.84f, 1f);
            colors.disabledColor = new Color(0.56f, 0.54f, 0.50f, 0.85f);
            button.colors = colors;

            labelComponent = CreateTmpText("Label", btnObj.transform, font, label, fontSize, textColor, FontStyles.Bold, TextAlignmentOptions.Center);
            labelComponent.enableAutoSizing = true;
            labelComponent.fontSizeMin = 22f;
            labelComponent.fontSizeMax = fontSize;
            RectTransform rect = labelComponent.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(12f, 12f);
            rect.offsetMax = new Vector2(-12f, -6f);

            return button;
        }

        private static Button CreateDoodleIconButton(
            string name,
            Transform parent,
            Sprite buttonSprite,
            Sprite iconSprite,
            out Image iconImage)
        {
            GameObject btnObj = CreateSlicedImage(name, parent, buttonSprite, Color.white);
            Button button = btnObj.AddComponent<Button>();

            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.06f, 1.06f, 1.06f, 1f);
            colors.pressedColor = new Color(0.84f, 0.84f, 0.84f, 1f);
            colors.disabledColor = new Color(0.56f, 0.54f, 0.50f, 0.85f);
            button.colors = colors;

            GameObject iconObj = new GameObject("Icon");
            iconObj.transform.SetParent(btnObj.transform, false);
            iconImage = iconObj.AddComponent<Image>();
            iconImage.sprite = iconSprite;
            iconImage.preserveAspect = true;
            iconImage.raycastTarget = false;
            iconImage.color = Color.white;

            RectTransform iconRect = iconImage.rectTransform;
            iconRect.anchorMin = new Vector2(0.14f, 0.18f);
            iconRect.anchorMax = new Vector2(0.86f, 0.88f);
            iconRect.offsetMin = Vector2.zero;
            iconRect.offsetMax = Vector2.zero;

            return button;
        }

        /// <summary>
        /// Creates a razor-sharp TextMeshProUGUI using our Dynamic SDFAA font asset.
        /// Zero legacy Outline/Shadow components that blur text!
        /// </summary>
        private static TextMeshProUGUI CreateTmpText(
            string name,
            Transform parent,
            TMP_FontAsset font,
            string content,
            float fontSize,
            Color color,
            FontStyles style,
            TextAlignmentOptions alignment)
        {
            GameObject textObj = new GameObject(name);
            textObj.transform.SetParent(parent, false);

            TextMeshProUGUI tmp = textObj.AddComponent<TextMeshProUGUI>();
            if (font != null)
            {
                tmp.font = font;
            }

            tmp.text = content;
            tmp.fontSize = fontSize;
            tmp.fontStyle = style;
            tmp.color = color;
            tmp.alignment = alignment;
            tmp.lineSpacing = 8f;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.overflowMode = TextOverflowModes.Overflow;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static void AddSceneToBuildSettings(string scenePath)
        {
            List<EditorBuildSettingsScene> existing = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            for (int i = 0; i < existing.Count; i++)
            {
                if (existing[i].path == scenePath)
                {
                    existing[i].enabled = true;
                    EditorBuildSettings.scenes = existing.ToArray();
                    return;
                }
            }

            existing.Insert(0, new EditorBuildSettingsScene(scenePath, true));
            EditorBuildSettings.scenes = existing.ToArray();
        }

        #region Procedural Gameplay & Detailed 256x256 Hybrid Sprite Generators

        private static Sprite CreateOrUpdateDetailedHybridSprite(
            string assetPath,
            Color primaryColor,
            Color secondaryColor,
            HybridArtStyle style)
        {
            const int size = 256;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color32[] pixels = new Color32[size * size];

            Color primaryDark = Color.Lerp(primaryColor, InkBlack, 0.28f);
            Color secondaryBright = Color.Lerp(secondaryColor, Color.white, 0.28f);
            Color eyeGlow = style == HybridArtStyle.MagmaVulture
                ? new Color(1.00f, 0.82f, 0.16f, 1f)
                : (style == HybridArtStyle.StormEagle || style == HybridArtStyle.GlacierPelican
                    ? new Color(0.55f, 0.98f, 1.00f, 1f)
                    : new Color(1.00f, 0.96f, 0.55f, 1f));

            Vector2 bodyCenter = new Vector2(128f, 108f);
            Vector2 headCenter = new Vector2(128f, 152f);
            Vector2 leftEye = new Vector2(104f, 146f);
            Vector2 rightEye = new Vector2(152f, 146f);

            Vector2[] sparks =
            {
                new Vector2(36f, 200f),
                new Vector2(220f, 200f),
                new Vector2(26f, 148f),
                new Vector2(230f, 148f),
                new Vector2(72f, 226f),
                new Vector2(184f, 226f)
            };

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f);

                    float bodySdf = Vector2.Distance(new Vector2((p.x - bodyCenter.x) * 0.92f, (p.y - bodyCenter.y) * 1.05f), Vector2.zero) - 62f;
                    float headSdf = Vector2.Distance(new Vector2((p.x - headCenter.x) * 0.98f, (p.y - headCenter.y) * 1.08f), Vector2.zero) - 48f;

                    float lwUpper = CapsuleSdf(p, new Vector2(78f, 126f), new Vector2(26f, 162f), 20f);
                    float lwLower = CapsuleSdf(p, new Vector2(76f, 106f), new Vector2(34f, 118f), 17f);
                    float rwUpper = CapsuleSdf(p, new Vector2(178f, 126f), new Vector2(230f, 162f), 20f);
                    float rwLower = CapsuleSdf(p, new Vector2(180f, 106f), new Vector2(222f, 118f), 17f);
                    float wingsSdf = Mathf.Min(Mathf.Min(lwUpper, lwLower), Mathf.Min(rwUpper, rwLower));

                    float crestSdf = EvaluateHybridCrestSdf(p, style);
                    float tailSdf = CapsuleSdf(p, new Vector2(128f, 58f), new Vector2(128f, 34f), 22f);
                    float leftFoot = CapsuleSdf(p, new Vector2(106f, 52f), new Vector2(96f, 34f), 9f);
                    float rightFoot = CapsuleSdf(p, new Vector2(150f, 52f), new Vector2(160f, 34f), 9f);

                    float mainSdf = Mathf.Min(
                        Mathf.Min(bodySdf, headSdf),
                        Mathf.Min(Mathf.Min(wingsSdf, crestSdf), Mathf.Min(tailSdf, Mathf.Min(leftFoot, rightFoot))));

                    float sparkSdf = 999f;
                    for (int s = 0; s < sparks.Length; s++)
                    {
                        float r = (s % 2 == 0) ? 9.5f : 6.5f;
                        Vector2 d = p - sparks[s];
                        float star = (Mathf.Abs(d.x) + Mathf.Abs(d.y)) * 0.78f - r;
                        sparkSdf = Mathf.Min(sparkSdf, star);
                    }

                    if (mainSdf > 0f)
                    {
                        pixels[y * size + x] = sparkSdf <= 0f
                            ? (Color32)(sparkSdf > -3.5f ? InkBlack : secondaryBright)
                            : new Color32(0, 0, 0, 0);
                        continue;
                    }

                    if (mainSdf > -10.5f)
                    {
                        pixels[y * size + x] = (Color32)InkBlack;
                        continue;
                    }

                    Color col = primaryColor;
                    bool inWingRegion = wingsSdf < bodySdf - 4f && Mathf.Abs(p.x - 128f) > 54f;
                    if (inWingRegion)
                    {
                        float wingStripe = Mathf.Abs(p.y - 134f);
                        col = wingStripe < 3.5f ? InkBlack : (p.y > 134f ? secondaryColor : primaryDark);
                    }
                    else if (crestSdf < headSdf - 2f && p.y > 186f)
                    {
                        col = p.y > 208f ? GoldBright : secondaryBright;
                    }
                    else
                    {
                        float bellyDist = Vector2.Distance(new Vector2((p.x - 128f) * 0.85f, p.y - 84f), Vector2.zero);
                        if (bellyDist < 38f)
                        {
                            float scallop = Mathf.Sin((p.x - 128f) * 0.25f) * 4f;
                            col = (p.y + scallop < 92f) ? secondaryBright : secondaryColor;
                        }
                        else if (p.y < 92f)
                        {
                            col = primaryDark;
                        }

                        float runeV = Mathf.Abs(Mathf.Abs(p.x - 128f) - (p.y - 166f) * 0.9f);
                        if (p.y >= 166f && p.y <= 184f && runeV < 4.5f) col = GoldBright;
                    }

                    if (p.y < 48f && (leftFoot < 0f || rightFoot < 0f)) col = GoldBright;

                    float lEyeDist = Vector2.Distance(p, leftEye);
                    float rEyeDist = Vector2.Distance(p, rightEye);
                    if (lEyeDist < 19f || rEyeDist < 19f)
                    {
                        bool isLeft = lEyeDist < rEyeDist;
                        float eDist = isLeft ? lEyeDist : rEyeDist;
                        Vector2 ec = isLeft ? leftEye : rightEye;
                        float browLine = ec.y + 12f + (isLeft ? -(p.x - ec.x) * 0.45f : (p.x - ec.x) * 0.45f);

                        if (p.y > browLine || eDist > 14f) col = InkBlack;
                        else
                        {
                            float pupilDist = Vector2.Distance(p, ec + new Vector2(isLeft ? 3f : -3f, -1f));
                            float highlightDist = Vector2.Distance(p, ec + new Vector2(-4f, 5f));
                            if (highlightDist < 3.8f) col = Color.white;
                            else if (pupilDist < 6.2f) col = InkBlack;
                            else col = eyeGlow;
                        }
                    }

                    if (p.y >= 104f && p.y <= 136f)
                    {
                        float halfW = (p.y - 104f) * 0.68f;
                        float dx = Mathf.Abs(p.x - 128f);
                        if (dx <= halfW + 5f)
                        {
                            bool beakEdge = dx > halfW || p.y > 131f || p.y < 109f;
                            col = beakEdge ? InkBlack : (p.y > 122f ? GoldBright : AmberDeep);
                        }
                    }

                    pixels[y * size + x] = (Color32)col;
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            return SaveTextureAsSprite(tex, assetPath, pixelsPerUnit: 256f, border: Vector4.zero);
        }

        private static float EvaluateHybridCrestSdf(Vector2 p, HybridArtStyle style)
        {
            switch (style)
            {
                case HybridArtStyle.SteamPhoenix:
                    return Mathf.Min(
                        CapsuleSdf(p, new Vector2(128f, 186f), new Vector2(128f, 234f), 14f),
                        Mathf.Min(
                            CapsuleSdf(p, new Vector2(114f, 184f), new Vector2(96f, 222f), 10f),
                            CapsuleSdf(p, new Vector2(142f, 184f), new Vector2(160f, 222f), 10f)));
                case HybridArtStyle.PlasmaFalcon:
                    return Mathf.Min(
                        CapsuleSdf(p, new Vector2(116f, 184f), new Vector2(92f, 230f), 11f),
                        Mathf.Min(
                            CapsuleSdf(p, new Vector2(128f, 188f), new Vector2(138f, 234f), 12f),
                            CapsuleSdf(p, new Vector2(144f, 184f), new Vector2(170f, 224f), 10f)));
                case HybridArtStyle.MagmaVulture:
                    return Mathf.Min(
                        RoundedRectSdf(p.x, p.y, 128f, 200f, 36f, 16f, 8f),
                        Mathf.Min(
                            CapsuleSdf(p, new Vector2(100f, 194f), new Vector2(82f, 228f), 11f),
                            CapsuleSdf(p, new Vector2(156f, 194f), new Vector2(174f, 228f), 11f)));
                case HybridArtStyle.StormEagle:
                    return Mathf.Min(
                        CapsuleSdf(p, new Vector2(128f, 190f), new Vector2(128f, 234f), 12f),
                        Mathf.Min(
                            CapsuleSdf(p, new Vector2(104f, 182f), new Vector2(72f, 212f), 11f),
                            CapsuleSdf(p, new Vector2(152f, 182f), new Vector2(184f, 212f), 11f)));
                case HybridArtStyle.GlacierPelican:
                    return Mathf.Min(
                        CapsuleSdf(p, new Vector2(128f, 188f), new Vector2(128f, 230f), 15f),
                        Mathf.Min(
                            CapsuleSdf(p, new Vector2(106f, 184f), new Vector2(94f, 216f), 12f),
                            CapsuleSdf(p, new Vector2(150f, 184f), new Vector2(162f, 216f), 12f)));
                default:
                    return Mathf.Min(
                        CapsuleSdf(p, new Vector2(128f, 188f), new Vector2(128f, 232f), 13f),
                        Mathf.Min(
                            CapsuleSdf(p, new Vector2(108f, 184f), new Vector2(84f, 224f), 11f),
                            CapsuleSdf(p, new Vector2(148f, 184f), new Vector2(172f, 224f), 11f)));
            }
        }

        private static float CapsuleSdf(Vector2 p, Vector2 a, Vector2 b, float radius)
        {
            Vector2 pa = p - a;
            Vector2 ba = b - a;
            float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Mathf.Max(0.0001f, Vector2.Dot(ba, ba)));
            return (pa - ba * h).magnitude - radius;
        }

        private static Sprite CreateOrUpdateXPFeatherSprite(string assetPath)
        {
            const int size = 96;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color goldBright = new Color(1.00f, 0.90f, 0.22f, 1f);
            Color goldDeep = new Color(0.96f, 0.64f, 0.08f, 1f);
            Color shineWhite = new Color(1.00f, 0.99f, 0.80f, 1f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                    float normalizedY = (p.y - 20f) / 64f;
                    float widthCurve = Mathf.Sin(Mathf.Clamp01(normalizedY) * Mathf.PI) * 20f;
                    float plumeDist = Mathf.Abs(p.x - 48f) - widthCurve;
                    if (p.y < 20f || p.y > 84f) plumeDist = 99f;

                    float stemDist = RoundedRectSdf(p.x, p.y, 48f, 18f, 4.5f, 14f, 3f);
                    float sdf = Mathf.Min(plumeDist, stemDist);

                    if (sdf > 0f) { tex.SetPixel(x, y, Color.clear); continue; }
                    if (sdf > -5.5f) { tex.SetPixel(x, y, InkBlack); continue; }

                    Color col = p.x < 48f ? goldBright : goldDeep;
                    if (Mathf.Abs(p.x - 48f) < 2.6f) col = shineWhite;
                    tex.SetPixel(x, y, col);
                }
            }

            tex.Apply();
            return SaveTextureAsSprite(tex, assetPath, pixelsPerUnit: 96f, border: Vector4.zero);
        }

        private static Sprite CreateOrUpdateForestGolemBossSprite(string assetPath)
        {
            const int size = 160;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color stoneBody = new Color(0.42f, 0.44f, 0.40f, 1f);
            Color stoneDark = new Color(0.28f, 0.30f, 0.28f, 1f);
            Color mossGreen = new Color(0.22f, 0.66f, 0.28f, 1f);
            Color runeCyan = new Color(0.32f, 0.96f, 1.00f, 1f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                    float torso = RoundedRectSdf(p.x, p.y, 80f, 76f, 48f, 46f, 18f);
                    float shoulderL = Vector2.Distance(p, new Vector2(30f, 92f)) - 26f;
                    float shoulderR = Vector2.Distance(p, new Vector2(130f, 92f)) - 26f;
                    float crown = RoundedRectSdf(p.x, p.y, 80f, 126f, 34f, 18f, 10f);
                    float sdf = Mathf.Min(Mathf.Min(torso, crown), Mathf.Min(shoulderL, shoulderR));

                    if (sdf > 0f) { tex.SetPixel(x, y, Color.clear); continue; }
                    if (sdf > -9f) { tex.SetPixel(x, y, InkBlack); continue; }

                    Color col = p.y > 106f ? mossGreen : (p.y < 52f ? stoneDark : stoneBody);
                    float coreDist = Vector2.Distance(p, new Vector2(80f, 78f));
                    if (coreDist < 16f) col = coreDist > 11.5f ? InkBlack : runeCyan;

                    float eL = Vector2.Distance(p, new Vector2(60f, 46f));
                    float eR = Vector2.Distance(p, new Vector2(100f, 46f));
                    if (eL < 9f || eR < 9f) col = (eL > 6.2f && eL < 9f) || (eR > 6.2f && eR < 9f) ? InkBlack : runeCyan;

                    tex.SetPixel(x, y, col);
                }
            }

            tex.Apply();
            return SaveTextureAsSprite(tex, assetPath, pixelsPerUnit: 128f, border: Vector4.zero);
        }

        private static Sprite CreateOrUpdateProjectileSprite(string assetPath)
        {
            const int size = 64;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                    float dx = (p.x - 32f) / 14f;
                    float dy = (p.y - 34f) / 22f;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy) - 1f;

                    if (dist > 0f) tex.SetPixel(x, y, Color.clear);
                    else if (dist > -0.32f) tex.SetPixel(x, y, InkBlack);
                    else tex.SetPixel(x, y, Color.white);
                }
            }

            tex.Apply();
            return SaveTextureAsSprite(tex, assetPath, pixelsPerUnit: 64f, border: Vector4.zero);
        }

        private static Sprite CreateOrUpdateFastBugSprite(string assetPath)
        {
            const int size = 128;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color bugPurple = new Color(0.32f, 0.18f, 0.44f, 1f);
            Color bugDark = new Color(0.18f, 0.10f, 0.28f, 1f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                    float body = Vector2.Distance(p, new Vector2(64f, 64f)) - 38f;
                    if (body > 0f) { tex.SetPixel(x, y, Color.clear); continue; }
                    if (body > -7f) { tex.SetPixel(x, y, InkBlack); continue; }

                    Color col = p.y > 68f ? bugPurple : bugDark;
                    float eL = Vector2.Distance(p, new Vector2(50f, 52f));
                    float eR = Vector2.Distance(p, new Vector2(78f, 52f));
                    if (eL < 9f || eR < 9f) col = new Color(0.84f, 0.58f, 1f, 1f);
                    tex.SetPixel(x, y, col);
                }
            }

            tex.Apply();
            return SaveTextureAsSprite(tex, assetPath, pixelsPerUnit: 128f, border: Vector4.zero);
        }

        private static Sprite CreateOrUpdateArmoredBugSprite(string assetPath)
        {
            const int size = 128;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color armorSteel = new Color(0.42f, 0.48f, 0.62f, 1f);
            Color armorLight = new Color(0.68f, 0.74f, 0.86f, 1f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                    float shell = RoundedRectSdf(p.x, p.y, 64f, 68f, 44f, 40f, 22f);
                    if (shell > 0f) { tex.SetPixel(x, y, Color.clear); continue; }
                    if (shell > -8.5f) { tex.SetPixel(x, y, InkBlack); continue; }
                    tex.SetPixel(x, y, p.y > 70f ? armorLight : armorSteel);
                }
            }

            tex.Apply();
            return SaveTextureAsSprite(tex, assetPath, pixelsPerUnit: 128f, border: Vector4.zero);
        }

        private static Sprite CreateOrUpdateFlyingCrowSprite(string assetPath)
        {
            const int size = 128;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color crowBody = new Color(0.16f, 0.16f, 0.26f, 1f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                    float body = Vector2.Distance(p, new Vector2(64f, 64f)) - 26f;
                    float wingL = CapsuleSdf(p, new Vector2(46f, 68f), new Vector2(14f, 92f), 14f);
                    float wingR = CapsuleSdf(p, new Vector2(82f, 68f), new Vector2(114f, 92f), 14f);
                    float sdf = Mathf.Min(body, Mathf.Min(wingL, wingR));
                    if (sdf > 0f) { tex.SetPixel(x, y, Color.clear); continue; }
                    if (sdf > -7f) { tex.SetPixel(x, y, InkBlack); continue; }
                    tex.SetPixel(x, y, crowBody);
                }
            }

            tex.Apply();
            return SaveTextureAsSprite(tex, assetPath, pixelsPerUnit: 128f, border: Vector4.zero);
        }

        private static Sprite CreateOrUpdateQueenHornetBossSprite(string assetPath)
        {
            const int size = 256;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color32[] px = new Color32[size * size];

            Color hornetGold = new Color(1.00f, 0.78f, 0.14f, 1f);
            Color hornetAmber = new Color(0.92f, 0.44f, 0.08f, 1f);
            Color hornetDark = new Color(0.14f, 0.09f, 0.07f, 1f);
            Color wingCyan = new Color(0.84f, 0.96f, 1.00f, 0.85f);
            Color crownGold = new Color(1.00f, 0.88f, 0.24f, 1f);
            Color crimsonEye = new Color(0.96f, 0.16f, 0.18f, 1f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f);

                    float wingL = CapsuleSdf(p, new Vector2(96f, 150f), new Vector2(26f, 198f), 26f);
                    float wingR = CapsuleSdf(p, new Vector2(160f, 150f), new Vector2(230f, 198f), 26f);
                    float wingL2 = CapsuleSdf(p, new Vector2(98f, 128f), new Vector2(44f, 140f), 17f);
                    float wingR2 = CapsuleSdf(p, new Vector2(158f, 128f), new Vector2(212f, 140f), 17f);
                    float wings = Mathf.Min(Mathf.Min(wingL, wingR), Mathf.Min(wingL2, wingR2));

                    float abdomen = Vector2.Distance(new Vector2((p.x - 128f) * 1.15f, (p.y - 84f) * 0.82f), Vector2.zero) - 52f;
                    float thorax = Vector2.Distance(p, new Vector2(128f, 146f)) - 40f;
                    float head = Vector2.Distance(p, new Vector2(128f, 186f)) - 30f;
                    float stinger = CapsuleSdf(p, new Vector2(128f, 38f), new Vector2(128f, 14f), 8f);

                    // Royal golden crown atop head
                    float cBase = RoundedRectSdf(p.x, p.y, 128f, 218f, 24f, 9f, 4f);
                    float cTipL = CapsuleSdf(p, new Vector2(108f, 218f), new Vector2(102f, 240f), 7f);
                    float cTipM = CapsuleSdf(p, new Vector2(128f, 220f), new Vector2(128f, 244f), 8f);
                    float cTipR = CapsuleSdf(p, new Vector2(148f, 218f), new Vector2(154f, 240f), 7f);
                    float crown = Mathf.Min(Mathf.Min(cBase, cTipM), Mathf.Min(cTipL, cTipR));

                    float body = Mathf.Min(Mathf.Min(abdomen, thorax), Mathf.Min(head, stinger));
                    float all = Mathf.Min(Mathf.Min(body, crown), wings);

                    if (all > 0f)
                    {
                        px[y * size + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    if (all > -7.5f)
                    {
                        px[y * size + x] = (Color32)InkBlack;
                        continue;
                    }

                    Color col;
                    if (crown <= body && crown <= wings)
                    {
                        col = p.y > 224f ? crownGold : hornetAmber;
                    }
                    else if (body <= wings)
                    {
                        if (abdomen < thorax)
                        {
                            // Iconic bold hornet stripes
                            bool stripe = ((int)(p.y / 16f)) % 2 == 0;
                            col = stripe ? hornetDark : (p.x < 128f ? hornetGold : hornetAmber);
                        }
                        else
                        {
                            col = p.y > 164f ? hornetAmber : hornetDark;
                        }

                        // Glowing crimson boss eyes
                        float eL = Vector2.Distance(p, new Vector2(114f, 182f));
                        float eR = Vector2.Distance(p, new Vector2(142f, 182f));
                        if (eL < 10f || eR < 10f)
                        {
                            col = (eL > 7f && eL < 10f) || (eR > 7f && eR < 10f) ? InkBlack : crimsonEye;
                        }
                    }
                    else
                    {
                        col = wingCyan;
                    }

                    px[y * size + x] = (Color32)col;
                }
            }

            tex.SetPixels32(px);
            tex.Apply();
            return SaveTextureAsSprite(tex, assetPath, pixelsPerUnit: 256f, border: Vector4.zero);
        }


        private static Sprite CreateOrUpdateFrostWyvernBossSprite(string assetPath)
        {
            const int size = 256;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color32[] px = new Color32[size * size];

            Color navyDark = new Color(0.10f, 0.18f, 0.38f, 1f);
            Color iceCyan = new Color(0.28f, 0.86f, 0.98f, 1f);
            Color frostWhite = new Color(0.84f, 0.98f, 1.00f, 1f);
            Color eyeGlow = new Color(0.65f, 1.00f, 1.00f, 1f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f);

                    float wingL = CapsuleSdf(p, new Vector2(96f, 142f), new Vector2(18f, 198f), 26f);
                    float wingR = CapsuleSdf(p, new Vector2(160f, 142f), new Vector2(238f, 198f), 26f);
                    float wingL2 = CapsuleSdf(p, new Vector2(88f, 128f), new Vector2(28f, 118f), 18f);
                    float wingR2 = CapsuleSdf(p, new Vector2(168f, 128f), new Vector2(228f, 118f), 18f);
                    float wings = Mathf.Min(Mathf.Min(wingL, wingR), Mathf.Min(wingL2, wingR2));

                    float body = Vector2.Distance(new Vector2((p.x - 128f) * 1.15f, (p.y - 116f) * 0.85f), Vector2.zero) - 42f;
                    float tail = CapsuleSdf(p, new Vector2(128f, 76f), new Vector2(128f, 22f), 14f);
                    float head = Vector2.Distance(p, new Vector2(128f, 182f)) - 34f;
                    float hornL = CapsuleSdf(p, new Vector2(108f, 206f), new Vector2(86f, 240f), 9f);
                    float hornR = CapsuleSdf(p, new Vector2(148f, 206f), new Vector2(170f, 240f), 9f);
                    float horns = Mathf.Min(hornL, hornR);

                    float torso = Mathf.Min(Mathf.Min(body, tail), head);
                    float all = Mathf.Min(Mathf.Min(torso, horns), wings);

                    if (all > 0f)
                    {
                        px[y * size + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    if (all > -7.5f)
                    {
                        px[y * size + x] = (Color32)InkBlack;
                        continue;
                    }

                    Color col;
                    if (horns <= torso && horns <= wings) col = frostWhite;
                    else if (torso <= wings)
                    {
                        col = Mathf.Abs(p.x - 128f) < 18f ? iceCyan : navyDark;
                        float eL = Vector2.Distance(p, new Vector2(114f, 184f));
                        float eR = Vector2.Distance(p, new Vector2(142f, 184f));
                        if (eL < 9f || eR < 9f) col = (eL > 6f && eL < 9f) || (eR > 6f && eR < 9f) ? InkBlack : eyeGlow;
                    }
                    else
                    {
                        col = p.y > 158f ? navyDark : iceCyan;
                    }

                    px[y * size + x] = (Color32)col;
                }
            }

            tex.SetPixels32(px);
            tex.Apply();
            return SaveTextureAsSprite(tex, assetPath, pixelsPerUnit: 256f, border: Vector4.zero);
        }


        /// <summary>
        /// Generates a rich 256x256 thick-inked Indie Doodle Bird Nest sprite (Nest_Sprite.png)
        /// with interwoven straw & oak twigs, protruding twig tips, and a deep shaded center hollow.
        /// </summary>
        private static Sprite CreateOrUpdateRealBirdNestSprite(string assetPath)
        {
            const int size = 256;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color32[] px = new Color32[size * size];

            Color strawGold = new Color(0.86f, 0.68f, 0.34f, 1f);
            Color twigWarm = new Color(0.62f, 0.42f, 0.22f, 1f);
            Color twigDark = new Color(0.38f, 0.24f, 0.12f, 1f);
            Color hollowDeep = new Color(0.24f, 0.15f, 0.08f, 1f);
            Color hollowCore = new Color(0.16f, 0.10f, 0.05f, 1f);

            Vector2 center = new Vector2(128f, 122f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                    Vector2 rel = p - center;
                    float angle = Mathf.Atan2(rel.y, rel.x);

                    // Organic oval nest basket with protruding rustic twig ends around the rim
                    float twigBumps = Mathf.Sin(angle * 11f) * 5.5f + Mathf.Cos(angle * 7f + 1.2f) * 4.5f;
                    float radialDist = new Vector2(rel.x * 0.86f, rel.y * 1.12f).magnitude;
                    float outerRadius = 92f + twigBumps;
                    float sdf = radialDist - outerRadius;

                    // Protruding crossed twigs sticking out slightly around bottom/sides
                    float stick1 = CapsuleSdf(p, new Vector2(22f, 94f), new Vector2(74f, 118f), 7f);
                    float stick2 = CapsuleSdf(p, new Vector2(234f, 98f), new Vector2(182f, 120f), 7f);
                    float stick3 = CapsuleSdf(p, new Vector2(40f, 58f), new Vector2(98f, 72f), 6.5f);
                    float stick4 = CapsuleSdf(p, new Vector2(216f, 60f), new Vector2(158f, 74f), 6.5f);
                    sdf = Mathf.Min(sdf, Mathf.Min(Mathf.Min(stick1, stick2), Mathf.Min(stick3, stick4)));

                    if (sdf > 0f)
                    {
                        px[y * size + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    // Thick 8px black Indie Doodle ink border
                    if (sdf > -8.5f)
                    {
                        px[y * size + x] = (Color32)InkBlack;
                        continue;
                    }

                    // Inner hollow depression shifted slightly upward for 3/4 top-down perspective
                    Vector2 hollowRel = p - new Vector2(128f, 134f);
                    float hollowDist = new Vector2(hollowRel.x * 0.90f, hollowRel.y * 1.25f).magnitude;

                    if (hollowDist < 54f)
                    {
                        if (hollowDist > 48f)
                        {
                            px[y * size + x] = (Color32)InkBlack;
                        }
                        else
                        {
                            float weave = Mathf.Sin(hollowDist * 0.45f + angle * 5f);
                            Color hCol = hollowDist < 34f ? hollowCore : (weave > 0.25f ? twigDark : hollowDeep);
                            px[y * size + x] = (Color32)hCol;
                        }

                        continue;
                    }

                    // Interwoven concentric straw & twig strands around the nest wall
                    float strandA = Mathf.Sin(radialDist * 0.36f + angle * 4f);
                    float strandB = Mathf.Cos(radialDist * 0.28f - angle * 6f);
                    float combined = strandA + strandB * 0.7f;

                    Color col;
                    if (Mathf.Abs(strandA) < 0.14f && radialDist > 58f)
                    {
                        // Hand-inked internal twig separation creases
                        col = InkBlack;
                    }
                    else if (combined > 0.55f)
                    {
                        col = strawGold;
                    }
                    else if (combined > -0.35f)
                    {
                        col = twigWarm;
                    }
                    else
                    {
                        col = twigDark;
                    }

                    // Warm rim shading at bottom of nest
                    if (p.y < 86f)
                    {
                        col = Color.Lerp(col, twigDark, 0.45f);
                    }

                    px[y * size + x] = (Color32)col;
                }
            }

            tex.SetPixels32(px);
            tex.Apply();
            return SaveTextureAsSprite(tex, assetPath, pixelsPerUnit: 256f, border: Vector4.zero);
        }

        private static Sprite CreateOrUpdateBeehiveSprite(string assetPath)
        {
            const int size = 192;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color32[] px = new Color32[size * size];

            Color honeyGold = new Color(0.98f, 0.78f, 0.18f, 1f);
            Color honeyMid = new Color(0.86f, 0.56f, 0.10f, 1f);
            Color honeyDark = new Color(0.58f, 0.34f, 0.06f, 1f);
            Color twigCol = new Color(0.42f, 0.25f, 0.12f, 1f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x - 96f) / 60f;
                    float ny = (y - 84f) / 66f;

                    // Top hanging branch
                    bool onBranch = y >= 146 && y <= 168 && x >= 34 && x <= 158;
                    if (onBranch)
                    {
                        bool branchEdge = y <= 150 || y >= 164 || x <= 38 || x >= 154;
                        px[y * size + x] = (Color32)(branchEdge ? InkBlack : twigCol);
                        continue;
                    }

                    // Tiered ovoid beehive silhouette
                    float rib = 0.08f * Mathf.Sin(ny * 14f);
                    float widthFactor = 1.0f - 0.22f * ny * ny + rib;
                    float radial = Mathf.Sqrt((nx / Mathf.Max(0.25f, widthFactor)) * (nx / Mathf.Max(0.25f, widthFactor)) + ny * ny);

                    if (radial > 1.0f)
                    {
                        px[y * size + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    if (radial > 0.90f)
                    {
                        px[y * size + x] = (Color32)InkBlack;
                        continue;
                    }

                    // Dark bee entrance hole
                    float holeDist = Vector2.Distance(new Vector2(x, y), new Vector2(96f, 74f));
                    if (holeDist < 17f)
                    {
                        px[y * size + x] = (Color32)InkBlack;
                        continue;
                    }

                    // Horizontal honey bands + glossy top highlight
                    float band = Mathf.Sin(ny * 14f);
                    Color c = band > 0.25f ? honeyGold : (band > -0.45f ? honeyMid : honeyDark);
                    if (nx < -0.15f && ny > 0.10f) c = Color.Lerp(c, new Color(1f, 0.96f, 0.65f, 1f), 0.35f);
                    px[y * size + x] = (Color32)c;
                }
            }

            tex.SetPixels32(px);
            tex.Apply();
            return SaveTextureAsSprite(tex, assetPath, pixelsPerUnit: 192f, border: Vector4.zero);
        }

        private static Sprite CreateOrUpdateThornBarricadeSprite(string assetPath)
        {
            const int w = 512;
            const int h = 112;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Color32[] px = new Color32[w * h];

            Color barkMid = new Color(0.46f, 0.29f, 0.14f, 1f);
            Color barkDark = new Color(0.28f, 0.16f, 0.08f, 1f);
            Color vineGreen = new Color(0.22f, 0.62f, 0.22f, 1f);
            Color thornTip = new Color(0.92f, 0.84f, 0.64f, 1f);

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float u = x / (float)w;
                    // Woven horizontal root log beam
                    float beamCenterY = 38f + Mathf.Sin(u * Mathf.PI * 10f) * 6f;
                    float distBeam = Mathf.Abs(y - beamCenterY);
                    bool inBeam = distBeam <= 16f && x >= 12 && x <= w - 12;

                    // Repeating angled sharpened wooden stakes/thorns sticking upward
                    float cellX = ((x - 16f) % 44f + 44f) % 44f - 22f;
                    float stakeTop = 94f - Mathf.Abs(cellX) * 3.1f;
                    bool inStake = y >= 24f && y <= stakeTop && x >= 18 && x <= w - 18;

                    if (!inBeam && !inStake)
                    {
                        px[y * w + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    Color col;
                    if (inStake && y > beamCenterY + 10f)
                    {
                        bool edge = y >= stakeTop - 5f || Mathf.Abs(cellX) >= 13f;
                        if (edge) col = InkBlack;
                        else if (y > 76f) col = thornTip;
                        else col = barkMid;
                    }
                    else
                    {
                        bool edge = distBeam >= 12f || x <= 16 || x >= w - 16;
                        if (edge) col = InkBlack;
                        else
                        {
                            float vineWave = Mathf.Sin(u * 42f + y * 0.18f);
                            col = vineWave > 0.68f ? vineGreen : (y > beamCenterY ? barkMid : barkDark);
                        }
                    }

                    px[y * w + x] = (Color32)col;
                }
            }

            tex.SetPixels32(px);
            tex.Apply();
            return SaveTextureAsSprite(tex, assetPath, pixelsPerUnit: 112f, border: Vector4.zero);
        }


        private static Sprite CreateOrUpdateAmberCrystalSprite(string assetPath)
        {
            const int size = 192;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color32[] px = new Color32[size * size];

            Color crystalBright = new Color(1.00f, 0.92f, 0.34f, 1f);
            Color crystalGold = new Color(0.98f, 0.68f, 0.10f, 1f);
            Color crystalDeep = new Color(0.76f, 0.38f, 0.04f, 1f);
            Color stoneBase = new Color(0.42f, 0.38f, 0.34f, 1f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - 96f;
                    float dy = y - 102f;

                    // Stone pedestal base
                    if (y >= 22 && y <= 56 && Mathf.Abs(dx) <= 44f - (y - 22f) * 0.25f)
                    {
                        bool pedEdge = y <= 26 || y >= 52 || Mathf.Abs(dx) >= 40f - (y - 22f) * 0.25f;
                        px[y * size + x] = (Color32)(pedEdge ? InkBlack : stoneBase);
                        continue;
                    }

                    // Tall faceted diamond crystal spire
                    float maxW = dy >= 0f ? Mathf.Lerp(34f, 0f, dy / 76f) : Mathf.Lerp(34f, 14f, -dy / 56f);
                    if (y >= 48 && y <= 178 && Mathf.Abs(dx) <= maxW)
                    {
                        bool edge = Mathf.Abs(dx) >= maxW - 5f || y >= 173;
                        if (edge)
                        {
                            px[y * size + x] = (Color32)InkBlack;
                        }
                        else if (dx < -4f)
                        {
                            px[y * size + x] = (Color32)crystalBright;
                        }
                        else if (dx < 10f)
                        {
                            px[y * size + x] = (Color32)crystalGold;
                        }
                        else
                        {
                            px[y * size + x] = (Color32)crystalDeep;
                        }
                    }
                    else
                    {
                        px[y * size + x] = new Color32(0, 0, 0, 0);
                    }
                }
            }

            tex.SetPixels32(px);
            tex.Apply();
            return SaveTextureAsSprite(tex, assetPath, pixelsPerUnit: 192f, border: Vector4.zero);
        }

        private static Sprite CreateOrUpdateWindTotemBaseSprite(string assetPath)
        {
            const int size = 192;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color32[] px = new Color32[size * size];

            Color woodMid = new Color(0.56f, 0.36f, 0.18f, 1f);
            Color woodDark = new Color(0.36f, 0.22f, 0.10f, 1f);
            Color runeCyan = new Color(0.40f, 0.90f, 0.96f, 1f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Abs(x - 96f);
                    float halfW = y < 44 ? 32f : 18f;
                    if (y >= 18 && y <= 156 && dx <= halfW)
                    {
                        bool edge = y <= 22 || y >= 152 || dx >= halfW - 4.5f;
                        if (edge)
                        {
                            px[y * size + x] = (Color32)InkBlack;
                        }
                        else if ((y >= 64 && y <= 74) || (y >= 98 && y <= 108))
                        {
                            px[y * size + x] = (Color32)runeCyan;
                        }
                        else
                        {
                            px[y * size + x] = (Color32)(x < 96 ? woodMid : woodDark);
                        }
                    }
                    else
                    {
                        px[y * size + x] = new Color32(0, 0, 0, 0);
                    }
                }
            }

            tex.SetPixels32(px);
            tex.Apply();
            return SaveTextureAsSprite(tex, assetPath, pixelsPerUnit: 192f, border: Vector4.zero);
        }

        private static Sprite CreateOrUpdateWindTotemBladesSprite(string assetPath)
        {
            const int size = 192;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color32[] px = new Color32[size * size];

            Color sailCream = new Color(0.96f, 0.91f, 0.78f, 1f);
            Color hubGold = new Color(0.95f, 0.74f, 0.22f, 1f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - 96f;
                    float dy = y - 96f;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);

                    // Central hub
                    if (dist <= 16f)
                    {
                        px[y * size + x] = (Color32)(dist >= 12f ? InkBlack : hubGold);
                        continue;
                    }

                    // 4 symmetrical windmill blades extending along +X, -X, +Y, -Y
                    bool bladeV = Mathf.Abs(dx) <= 13f && Mathf.Abs(dy) >= 14f && Mathf.Abs(dy) <= 84f;
                    bool bladeH = Mathf.Abs(dy) <= 13f && Mathf.Abs(dx) >= 14f && Mathf.Abs(dx) <= 84f;
                    if (bladeV || bladeH)
                    {
                        bool edgeV = bladeV && (Mathf.Abs(dx) >= 9.5f || Mathf.Abs(dy) >= 80f);
                        bool edgeH = bladeH && (Mathf.Abs(dy) >= 9.5f || Mathf.Abs(dx) >= 80f);
                        px[y * size + x] = (Color32)((edgeV || edgeH) ? InkBlack : sailCream);
                    }
                    else
                    {
                        px[y * size + x] = new Color32(0, 0, 0, 0);
                    }
                }
            }

            tex.SetPixels32(px);
            tex.Apply();
            return SaveTextureAsSprite(tex, assetPath, pixelsPerUnit: 192f, border: Vector4.zero);
        }


        private static Sprite CreateOrUpdateSolidRoundedSprite(string assetPath, Color color, bool drawOutline)
        {
            const int size = 128;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float sdf = Vector2.Distance(new Vector2((x + 0.5f - 64f) * 0.88f, (y + 0.5f - 64f) * 1.08f), Vector2.zero) - 52f;
                    if (sdf > 0f) tex.SetPixel(x, y, Color.clear);
                    else if (drawOutline && sdf > -7f) tex.SetPixel(x, y, InkBlack);
                    else tex.SetPixel(x, y, color);
                }
            }

            tex.Apply();
            return SaveTextureAsSprite(tex, assetPath, pixelsPerUnit: 128f, border: Vector4.zero);
        }

        private static Sprite CreateOrUpdateSolidSquareSprite(string assetPath)
        {
            const int size = 32;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color[] pixels = new Color[size * size];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = Color.white;
            tex.SetPixels(pixels);
            tex.Apply();
            return SaveTextureAsSprite(tex, assetPath, pixelsPerUnit: 32f, border: Vector4.zero);
        }

        private static Sprite SaveTextureAsSprite(Texture2D texture, string assetPath, float pixelsPerUnit, Vector4 border)
        {
            byte[] pngBytes = texture.EncodeToPNG();
            Object.DestroyImmediate(texture);

            string directory = Path.GetDirectoryName(assetPath);
            if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory)) Directory.CreateDirectory(directory);

            File.WriteAllBytes(assetPath, pngBytes);
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);

            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = pixelsPerUnit;
                importer.spriteBorder = border;
                importer.filterMode = FilterMode.Bilinear;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        }

        private static float RoundedRectSdf(float px, float py, float cx, float cy, float halfW, float halfH, float radius)
        {
            float qx = Mathf.Abs(px - cx) - (halfW - radius);
            float qy = Mathf.Abs(py - cy) - (halfH - radius);
            float outside = Mathf.Sqrt(Mathf.Max(qx, 0f) * Mathf.Max(qx, 0f) + Mathf.Max(qy, 0f) * Mathf.Max(qy, 0f));
            float inside = Mathf.Min(Mathf.Max(qx, qy), 0f);
            return outside + inside - radius;
        }

        #endregion
    }
}
