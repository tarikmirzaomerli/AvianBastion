using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace AvianBastion.EditorTools
{
    public struct ConvertedArtBundle
    {
        public Sprite BirdPyro;
        public Sprite BirdFrost;
        public Sprite BirdVolt;
        public Sprite BirdTerra;
        public Sprite BirdVenom;
        public Sprite BirdSolar;

        public Sprite HybridSteamPhoenix;
        public Sprite HybridPlasmaFalcon;
        public Sprite HybridMagmaGolem;
        public Sprite HybridStormOwl;
        public Sprite HybridToxicThunder;
        public Sprite HybridSolarCrane;
        public Sprite HybridGlacierPelican;
        public Sprite HybridSeismicRaven;
        public Sprite HybridSolarPhoenix;
        public Sprite HybridStarFalcon;
        public Sprite HybridSunVulture;
        public Sprite HybridAcidPhoenix;
        public Sprite HybridFrostViper;
        public Sprite HybridSwampVulture;
        public Sprite HybridEclipseCrane;

        public Sprite StructureBeehive;
        public Sprite StructureThornBarricade;
        public Sprite StructureAmberCrystal;
        public Sprite StructureWindTotem;

        public Sprite UiParchmentPanel;
        public Sprite UiWoodButton;

        public Sprite EnemyShadowBug;
        public Sprite EnemyArmoredBug;
        public Sprite EnemyNightCrow;
        public Sprite EnemyForestGolem;
        public Sprite EnemySwampLeech;
        public Sprite EnemyPorcupineBug;
        public Sprite EnemyShadowShaman;
        public Sprite EnemyQueenHornet;
        public Sprite EnemyCrystalTortoise;
        public Sprite EnemyVampireBat;
        public Sprite EnemySporePuffer;
        public Sprite EnemyFrostWyvern;
        public Sprite EnemyMushroomOverlord;

        public Sprite BackgroundForestLane;
        public Sprite BackgroundSwampLane;
        public Sprite BackgroundSnowMountainLane;
        public Sprite HubSanctuaryBg;
    }

    /// <summary>
    /// Converts raw .jfif/.jpg/.png artwork from Assets/_Project/Art/Raw/ into clean,
    /// flood-fill transparent PNG sprites (except BG_ForestLane), classifies each image
    /// by aspect ratio and foreground color signature, configures Sprite import settings,
    /// and returns ready-to-bind Sprite references.
    /// </summary>
    public static class RawArtConverter
    {
        public const string RawFolder = "Assets/_Project/Art/Raw";
        public const string BirdsArtFolder = "Assets/_Project/Art/Birds";
        public const string EnemiesArtFolder = "Assets/_Project/Art/Enemies";
        public const string EnvironmentArtFolder = "Assets/_Project/Art/Environment";
        public const string StructuresArtFolder = "Assets/_Project/Art/Structures";
        public const string UIArtFolder = "Assets/_Project/Art/UI";

        public const string PyroPath = BirdsArtFolder + "/Bird_Pyro.png";
        public const string FrostPath = BirdsArtFolder + "/Bird_Frost.png";
        public const string VoltPath = BirdsArtFolder + "/Bird_Volt.png";
        public const string TerraPath = BirdsArtFolder + "/Bird_Terra.png";
        public const string VenomPath = BirdsArtFolder + "/Bird_Venom.png";
        public const string SolarPath = BirdsArtFolder + "/Bird_Solar.png";

        public const string HybridSteamPhoenixPath = BirdsArtFolder + "/Hybrid_SteamPhoenix.png";
        public const string HybridPlasmaFalconPath = BirdsArtFolder + "/Hybrid_PlasmaFalcon.png";
        public const string HybridMagmaGolemPath = BirdsArtFolder + "/Hybrid_MagmaGolem.png";
        public const string HybridStormOwlPath = BirdsArtFolder + "/Hybrid_StormOwl.png";
        public const string HybridToxicThunderPath = BirdsArtFolder + "/Hybrid_ToxicThunder.png";
        public const string HybridSolarCranePath = BirdsArtFolder + "/Hybrid_SolarCrane.png";
        public const string HybridGlacierPelicanPath = BirdsArtFolder + "/Hybrid_GlacierPelican.png";
        public const string HybridSeismicRavenPath = BirdsArtFolder + "/Hybrid_SeismicRaven.png";
        public const string HybridSolarPhoenixPath = BirdsArtFolder + "/Hybrid_SolarPhoenix.png";
        public const string HybridStarFalconPath = BirdsArtFolder + "/Hybrid_StarFalcon.png";
        public const string HybridSunVulturePath = BirdsArtFolder + "/Hybrid_SunVulture.png";
        public const string HybridAcidPhoenixPath = BirdsArtFolder + "/Hybrid_AcidPhoenix.png";
        public const string HybridFrostViperPath = BirdsArtFolder + "/Hybrid_FrostViper.png";
        public const string HybridSwampVulturePath = BirdsArtFolder + "/Hybrid_SwampVulture.png";
        public const string HybridEclipseCranePath = BirdsArtFolder + "/Hybrid_EclipseCrane.png";

        public const string StructureBeehivePath = StructuresArtFolder + "/Structure_Beehive.png";
        public const string StructureThornBarricadePath = StructuresArtFolder + "/Structure_ThornBarricade.png";
        public const string StructureAmberCrystalPath = StructuresArtFolder + "/Structure_AmberCrystal.png";
        public const string StructureWindTotemPath = StructuresArtFolder + "/Structure_WindTotem.png";

        public const string UiParchmentPanelPath = UIArtFolder + "/UI_ParchmentPanel.png";
        public const string UiWoodButtonPath = UIArtFolder + "/UI_WoodButton.png";

        public const string ShadowBugPath = EnemiesArtFolder + "/Enemy_ShadowBug.png";
        public const string ArmoredBugPath = EnemiesArtFolder + "/Enemy_ArmoredBug.png";
        public const string NightCrowPath = EnemiesArtFolder + "/Enemy_NightCrow.png";
        public const string ForestGolemPath = EnemiesArtFolder + "/Enemy_ForestGolem.png";
        public const string SwampLeechPath = EnemiesArtFolder + "/Enemy_SwampLeech.png";
        public const string PorcupineBugPath = EnemiesArtFolder + "/Enemy_PorcupineBug.png";
        public const string ShadowShamanPath = EnemiesArtFolder + "/Enemy_ShadowShaman.png";
        public const string QueenHornetPath = EnemiesArtFolder + "/Enemy_QueenHornet.png";
        public const string CrystalTortoisePath = EnemiesArtFolder + "/Enemy_CrystalTortoise.png";
        public const string VampireBatPath = EnemiesArtFolder + "/Enemy_VampireBat.png";
        public const string SporePufferPath = EnemiesArtFolder + "/Enemy_SporePuffer.png";
        public const string FrostWyvernPath = EnemiesArtFolder + "/Enemy_FrostWyvern.png";
        public const string MushroomOverlordPath = EnemiesArtFolder + "/Enemy_MushroomOverlord.png";

        public const string BackgroundPath = EnvironmentArtFolder + "/BG_ForestLane.png";
        public const string BackgroundSwampPath = EnvironmentArtFolder + "/BG_SwampLane.png";
        public const string BackgroundSnowPath = EnvironmentArtFolder + "/BG_SnowMountainLane.png";
        public const string HubSanctuaryBgPath = UIArtFolder + "/UI_HubSanctuaryBG.png";

        private enum ArtSlotKind
        {
            Unknown,
            BgForestLane,
            BgSwampLane,
            BgSnowMountainLane,
            UiHubSanctuaryBg,
            BirdPyro,
            BirdFrost,
            BirdVolt,
            BirdTerra,
            BirdVenom,
            BirdSolar,
            HybridSteamPhoenix,
            HybridPlasmaFalcon,
            HybridMagmaGolem,
            HybridStormOwl,
            HybridToxicThunder,
            HybridSolarCrane,
            StructureBeehive,
            StructureThornBarricade,
            StructureAmberCrystal,
            StructureWindTotem,
            UiParchmentPanel,
            UiWoodButton,
            EnemyShadowBug,
            EnemyArmoredBug,
            EnemyNightCrow,
            EnemyForestGolem,
            EnemySwampLeech,
            EnemyPorcupineBug,
            EnemyShadowShaman,
            EnemyQueenHornet,
            EnemyCrystalTortoise,
            EnemyVampireBat,
            EnemySporePuffer,
            EnemyFrostWyvern,
            EnemyMushroomOverlord
        }

        private class RawCandidate
        {
            public string FilePath;
            public string FileName;
            public DateTime LastWriteTimeUtc;
            public int OrigWidth;
            public int OrigHeight;
            public float AspectRatio;
            public Texture2D Texture;
            public ArtSlotKind AssignedKind;
            public float RedRatio;
            public float OrangeRatio;
            public float CrimsonRatio;
            public float CyanRatio;
            public float NavyRatio;
            public float YellowRatio;
            public float CreamWhiteRatio;
            public float CenterCreamRatio;
            public float PurpleRatio;
            public float MagentaRatio;
            public float EmeraldRatio;
            public float YellowGreenRatio;
            public float NeonGreenRatio;
            public float MossGreenRatio;
            public float BrownRatio;
            public float DarkCoolRatio;
            public float DarkInkRatio;
            public float GrayRatio;
            public bool IsVerticalBackground;
            public bool IsHorizontalWide;
            public float BgSnowRatio;
            public float BgTealRatio;
            public float BgWarmRatio;
            public float BgBottomParchmentRatio;
        }

        [MenuItem("AvianBastion/Convert Raw Art (.jfif -> PNG)")]
        public static void ConvertRawArtMenu()
        {
            ConvertedArtBundle bundle = ConvertAndLoadAllRawArt();
            Debug.Log(
                $"[RawArtConverter] Dönüştürme tamamlandı! " +
                $"Pyro={(bundle.BirdPyro != null)}, Frost={(bundle.BirdFrost != null)}, Volt={(bundle.BirdVolt != null)}, Terra={(bundle.BirdTerra != null)}, " +
                $"Venom={(bundle.BirdVenom != null)}, Solar={(bundle.BirdSolar != null)}, " +
                $"Hybrids=[Steam={(bundle.HybridSteamPhoenix != null)}, Plasma={(bundle.HybridPlasmaFalcon != null)}, Magma={(bundle.HybridMagmaGolem != null)}, Storm={(bundle.HybridStormOwl != null)}, Toxic={(bundle.HybridToxicThunder != null)}, SolarCrane={(bundle.HybridSolarCrane != null)}], " +
                $"Structures=[Bee={(bundle.StructureBeehive != null)}, Thorn={(bundle.StructureThornBarricade != null)}, Crystal={(bundle.StructureAmberCrystal != null)}, Wind={(bundle.StructureWindTotem != null)}], " +
                $"UI=[Parchment={(bundle.UiParchmentPanel != null)}, WoodBtn={(bundle.UiWoodButton != null)}, HubBG={(bundle.HubSanctuaryBg != null)}], " +
                $"ShadowBug={(bundle.EnemyShadowBug != null)}, ArmoredBug={(bundle.EnemyArmoredBug != null)}, NightCrow={(bundle.EnemyNightCrow != null)}, " +
                $"ForestGolem={(bundle.EnemyForestGolem != null)}, SwampLeech={(bundle.EnemySwampLeech != null)}, PorcupineBug={(bundle.EnemyPorcupineBug != null)}, " +
                $"ShadowShaman={(bundle.EnemyShadowShaman != null)}, QueenHornet={(bundle.EnemyQueenHornet != null)}, " +
                $"CrystalTortoise={(bundle.EnemyCrystalTortoise != null)}, VampireBat={(bundle.EnemyVampireBat != null)}, SporePuffer={(bundle.EnemySporePuffer != null)}, " +
                $"FrostWyvern={(bundle.EnemyFrostWyvern != null)}, MushroomOverlord={(bundle.EnemyMushroomOverlord != null)}, " +
                $"BG_Forest={(bundle.BackgroundForestLane != null)}, BG_Swamp={(bundle.BackgroundSwampLane != null)}, BG_Snow={(bundle.BackgroundSnowMountainLane != null)}");
        }

        public static ConvertedArtBundle ConvertAndLoadAllRawArt()
        {
            EnsureOutputFolders();

            if (Directory.Exists(RawFolder))
            {
                ConvertRawDirectory();
            }

            AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);

            ConfigureAllConvertedSpriteImporters();

            AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);

            return new ConvertedArtBundle
            {
                BirdPyro = AssetDatabase.LoadAssetAtPath<Sprite>(PyroPath),
                BirdFrost = AssetDatabase.LoadAssetAtPath<Sprite>(FrostPath),
                BirdVolt = AssetDatabase.LoadAssetAtPath<Sprite>(VoltPath),
                BirdTerra = AssetDatabase.LoadAssetAtPath<Sprite>(TerraPath),
                BirdVenom = AssetDatabase.LoadAssetAtPath<Sprite>(VenomPath),
                BirdSolar = AssetDatabase.LoadAssetAtPath<Sprite>(SolarPath),
                HybridSteamPhoenix = AssetDatabase.LoadAssetAtPath<Sprite>(HybridSteamPhoenixPath),
                HybridPlasmaFalcon = AssetDatabase.LoadAssetAtPath<Sprite>(HybridPlasmaFalconPath),
                HybridMagmaGolem = AssetDatabase.LoadAssetAtPath<Sprite>(HybridMagmaGolemPath),
                HybridStormOwl = AssetDatabase.LoadAssetAtPath<Sprite>(HybridStormOwlPath),
                HybridToxicThunder = AssetDatabase.LoadAssetAtPath<Sprite>(HybridToxicThunderPath),
                HybridSolarCrane = AssetDatabase.LoadAssetAtPath<Sprite>(HybridSolarCranePath),
                HybridGlacierPelican = AssetDatabase.LoadAssetAtPath<Sprite>(HybridGlacierPelicanPath),
                HybridSeismicRaven = AssetDatabase.LoadAssetAtPath<Sprite>(HybridSeismicRavenPath),
                HybridSolarPhoenix = AssetDatabase.LoadAssetAtPath<Sprite>(HybridSolarPhoenixPath),
                HybridStarFalcon = AssetDatabase.LoadAssetAtPath<Sprite>(HybridStarFalconPath),
                HybridSunVulture = AssetDatabase.LoadAssetAtPath<Sprite>(HybridSunVulturePath),
                HybridAcidPhoenix = AssetDatabase.LoadAssetAtPath<Sprite>(HybridAcidPhoenixPath),
                HybridFrostViper = AssetDatabase.LoadAssetAtPath<Sprite>(HybridFrostViperPath),
                HybridSwampVulture = AssetDatabase.LoadAssetAtPath<Sprite>(HybridSwampVulturePath),
                HybridEclipseCrane = AssetDatabase.LoadAssetAtPath<Sprite>(HybridEclipseCranePath),
                StructureBeehive = AssetDatabase.LoadAssetAtPath<Sprite>(StructureBeehivePath),
                StructureThornBarricade = AssetDatabase.LoadAssetAtPath<Sprite>(StructureThornBarricadePath),
                StructureAmberCrystal = AssetDatabase.LoadAssetAtPath<Sprite>(StructureAmberCrystalPath),
                StructureWindTotem = AssetDatabase.LoadAssetAtPath<Sprite>(StructureWindTotemPath),
                UiParchmentPanel = AssetDatabase.LoadAssetAtPath<Sprite>(UiParchmentPanelPath),
                UiWoodButton = AssetDatabase.LoadAssetAtPath<Sprite>(UiWoodButtonPath),
                EnemyShadowBug = AssetDatabase.LoadAssetAtPath<Sprite>(ShadowBugPath),
                EnemyArmoredBug = AssetDatabase.LoadAssetAtPath<Sprite>(ArmoredBugPath),
                EnemyNightCrow = AssetDatabase.LoadAssetAtPath<Sprite>(NightCrowPath),
                EnemyForestGolem = AssetDatabase.LoadAssetAtPath<Sprite>(ForestGolemPath),
                EnemySwampLeech = AssetDatabase.LoadAssetAtPath<Sprite>(SwampLeechPath),
                EnemyPorcupineBug = AssetDatabase.LoadAssetAtPath<Sprite>(PorcupineBugPath),
                EnemyShadowShaman = AssetDatabase.LoadAssetAtPath<Sprite>(ShadowShamanPath),
                EnemyQueenHornet = AssetDatabase.LoadAssetAtPath<Sprite>(QueenHornetPath),
                EnemyCrystalTortoise = AssetDatabase.LoadAssetAtPath<Sprite>(CrystalTortoisePath),
                EnemyVampireBat = AssetDatabase.LoadAssetAtPath<Sprite>(VampireBatPath),
                EnemySporePuffer = AssetDatabase.LoadAssetAtPath<Sprite>(SporePufferPath),
                EnemyFrostWyvern = AssetDatabase.LoadAssetAtPath<Sprite>(FrostWyvernPath),
                EnemyMushroomOverlord = AssetDatabase.LoadAssetAtPath<Sprite>(MushroomOverlordPath),
                BackgroundForestLane = AssetDatabase.LoadAssetAtPath<Sprite>(BackgroundPath),
                BackgroundSwampLane = AssetDatabase.LoadAssetAtPath<Sprite>(BackgroundSwampPath),
                BackgroundSnowMountainLane = AssetDatabase.LoadAssetAtPath<Sprite>(BackgroundSnowPath),
                HubSanctuaryBg = AssetDatabase.LoadAssetAtPath<Sprite>(HubSanctuaryBgPath)
            };
        }

        private static void EnsureOutputFolders()
        {
            string[] dirs = { BirdsArtFolder, EnemiesArtFolder, EnvironmentArtFolder, StructuresArtFolder, UIArtFolder };
            foreach (string d in dirs)
            {
                if (!Directory.Exists(d))
                {
                    Directory.CreateDirectory(d);
                }
            }
        }

        private static void ConvertRawDirectory()
        {
            string[] files = Directory.GetFiles(RawFolder);
            Array.Sort(files, (a, b) => File.GetLastWriteTimeUtc(b).CompareTo(File.GetLastWriteTimeUtc(a)));

            List<RawCandidate> candidates = new List<RawCandidate>();

            for (int i = 0; i < files.Length; i++)
            {
                string file = files[i];
                string ext = Path.GetExtension(file).ToLowerInvariant();
                if (ext != ".jfif" && ext != ".jpg" && ext != ".jpeg" && ext != ".png")
                {
                    continue;
                }

                byte[] bytes = File.ReadAllBytes(file);
                Texture2D loaded = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (!loaded.LoadImage(bytes))
                {
                    UnityEngine.Object.DestroyImmediate(loaded);
                    Debug.LogWarning($"[RawArtConverter] Görsel okunamadı: {file}");
                    continue;
                }

                float aspect = (float)loaded.width / Mathf.Max(1, loaded.height);
                RawCandidate cand = new RawCandidate
                {
                    FilePath = file,
                    FileName = Path.GetFileNameWithoutExtension(file),
                    LastWriteTimeUtc = File.GetLastWriteTimeUtc(file),
                    OrigWidth = loaded.width,
                    OrigHeight = loaded.height,
                    AspectRatio = aspect,
                    Texture = loaded,
                    AssignedKind = TryMatchByFilename(Path.GetFileNameWithoutExtension(file)),
                    IsVerticalBackground = (float)loaded.height / Mathf.Max(1, loaded.width) > 1.4f,
                    IsHorizontalWide = aspect > 1.25f
                };

                if (cand.IsVerticalBackground)
                {
                    AnalyzeBackgroundBiomeColors(cand);
                }
                else
                {
                    cand.CenterCreamRatio = MeasureCenterCreamRatio(loaded);
                }

                candidates.Add(cand);
            }

            // 1. Classify vertical 9:16 backgrounds (newest / bottom parchment -> HubSanctuaryBg, then Snow/Swamp/Forest)
            AssignVerticalBackgroundBiomes(candidates);

            // 2. Classify horizontal wide images (UI_ParchmentPanel, UI_WoodButton, Structure_ThornBarricade)
            //    BEFORE tight-rect cropping so each horizontal asset gets its exact target aspect & dimensions!
            ClassifyHorizontalWideCandidates(candidates);

            // 3. Process Flood-Fill background removal + normalization on all non-background candidates
            for (int i = 0; i < candidates.Count; i++)
            {
                RawCandidate c = candidates[i];
                if (c.IsVerticalBackground || IsBackgroundKind(c.AssignedKind))
                {
                    continue;
                }

                Texture2D cleaned;
                if (c.AssignedKind == ArtSlotKind.UiParchmentPanel)
                {
                    cleaned = RemoveBackgroundAndCropTightRect(c.Texture, targetW: 512, targetH: 384, padPixels: 0);
                }
                else if (c.AssignedKind == ArtSlotKind.UiWoodButton)
                {
                    cleaned = RemoveBackgroundAndCropTightRect(c.Texture, targetW: 512, targetH: 192, padPixels: 0);
                }
                else if (c.AssignedKind == ArtSlotKind.StructureThornBarricade)
                {
                    cleaned = RemoveBackgroundAndCropTightRect(c.Texture, targetW: 768, targetH: 256, padPixels: 6);
                }
                else
                {
                    cleaned = RemoveBackgroundAndNormalizeSprite(c.Texture, targetSize: 512);
                }

                UnityEngine.Object.DestroyImmediate(c.Texture);
                c.Texture = cleaned;
                AnalyzeForegroundColors(c);
            }

            // 4. Separate newest 1:1 square batch (Structures & Hybrid Birds) from older Base Bird & Enemy batch
            AssignSquareCandidatesByRecencyAndColor(candidates);

            // 5. Encode and save all mapped PNGs and print clear mapping log
            List<string> mappingSummary = new List<string>();
            for (int i = 0; i < candidates.Count; i++)
            {
                RawCandidate c = candidates[i];
                string targetPath = GetTargetAssetPath(c.AssignedKind);
                if (string.IsNullOrEmpty(targetPath))
                {
                    Debug.LogWarning($"[RawArtConverter] Eşleştirilemeyen ham görsel atlandı: {c.FileName} ({c.OrigWidth}x{c.OrigHeight})");
                    UnityEngine.Object.DestroyImmediate(c.Texture);
                    continue;
                }

                Texture2D finalTex = c.Texture;
                if (IsBackgroundKind(c.AssignedKind))
                {
                    finalTex = ResizeTextureBilinear(c.Texture, 1080, 1920);
                    UnityEngine.Object.DestroyImmediate(c.Texture);
                }

                byte[] pngBytes = finalTex.EncodeToPNG();
                UnityEngine.Object.DestroyImmediate(finalTex);

                File.WriteAllBytes(targetPath, pngBytes);
                string entry = $"{c.FileName} ({c.OrigWidth}x{c.OrigHeight}, {c.LastWriteTimeUtc:yyyy-MM-dd HH:mm}) --> {targetPath}";
                mappingSummary.Add(entry);
                Debug.Log($"[RawArtConverter] {entry}");
            }

            Debug.Log($"[RawArtConverter] Toplam {mappingSummary.Count} ham görsel otomatik eşleştirildi ve PNG'ye dönüştürüldü.");
        }

        private static void ConfigureAllConvertedSpriteImporters()
        {
            ConfigureSpriteImporter(PyroPath, 512f);
            ConfigureSpriteImporter(FrostPath, 512f);
            ConfigureSpriteImporter(VoltPath, 512f);
            ConfigureSpriteImporter(TerraPath, 512f);
            ConfigureSpriteImporter(VenomPath, 512f);
            ConfigureSpriteImporter(SolarPath, 512f);
            ConfigureSpriteImporter(HybridSteamPhoenixPath, 512f);
            ConfigureSpriteImporter(HybridPlasmaFalconPath, 512f);
            ConfigureSpriteImporter(HybridMagmaGolemPath, 512f);
            ConfigureSpriteImporter(HybridStormOwlPath, 512f);
            ConfigureSpriteImporter(HybridToxicThunderPath, 512f);
            ConfigureSpriteImporter(HybridSolarCranePath, 512f);
            ConfigureSpriteImporter(HybridGlacierPelicanPath, 512f);
            ConfigureSpriteImporter(HybridSeismicRavenPath, 512f);
            ConfigureSpriteImporter(HybridSolarPhoenixPath, 512f);
            ConfigureSpriteImporter(HybridStarFalconPath, 512f);
            ConfigureSpriteImporter(HybridSunVulturePath, 512f);
            ConfigureSpriteImporter(HybridAcidPhoenixPath, 512f);
            ConfigureSpriteImporter(HybridFrostViperPath, 512f);
            ConfigureSpriteImporter(HybridSwampVulturePath, 512f);
            ConfigureSpriteImporter(HybridEclipseCranePath, 512f);
            ConfigureSpriteImporter(StructureBeehivePath, 512f);
            ConfigureSpriteImporter(StructureThornBarricadePath, 256f);
            ConfigureSpriteImporter(StructureAmberCrystalPath, 512f);
            ConfigureSpriteImporter(StructureWindTotemPath, 512f);
            ConfigureSpriteImporter(UiParchmentPanelPath, 100f, new Vector4(64f, 64f, 64f, 64f));
            ConfigureSpriteImporter(UiWoodButtonPath, 100f, new Vector4(48f, 32f, 48f, 32f));
            ConfigureSpriteImporter(ShadowBugPath, 512f);
            ConfigureSpriteImporter(ArmoredBugPath, 512f);
            ConfigureSpriteImporter(NightCrowPath, 512f);
            ConfigureSpriteImporter(ForestGolemPath, 512f);
            ConfigureSpriteImporter(SwampLeechPath, 512f);
            ConfigureSpriteImporter(PorcupineBugPath, 512f);
            ConfigureSpriteImporter(ShadowShamanPath, 512f);
            ConfigureSpriteImporter(QueenHornetPath, 512f);
            ConfigureSpriteImporter(CrystalTortoisePath, 512f);
            ConfigureSpriteImporter(VampireBatPath, 512f);
            ConfigureSpriteImporter(SporePufferPath, 512f);
            ConfigureSpriteImporter(FrostWyvernPath, 512f);
            ConfigureSpriteImporter(MushroomOverlordPath, 512f);
            ConfigureSpriteImporter(BackgroundPath, 192f);
            ConfigureSpriteImporter(BackgroundSwampPath, 192f);
            ConfigureSpriteImporter(BackgroundSnowPath, 192f);
            ConfigureSpriteImporter(HubSanctuaryBgPath, 100f);
        }

        private static bool IsBackgroundKind(ArtSlotKind kind)
        {
            return kind == ArtSlotKind.BgForestLane
                || kind == ArtSlotKind.BgSwampLane
                || kind == ArtSlotKind.BgSnowMountainLane
                || kind == ArtSlotKind.UiHubSanctuaryBg;
        }

        private static void AnalyzeBackgroundBiomeColors(RawCandidate cand)
        {
            int w = cand.Texture.width;
            int h = cand.Texture.height;
            Color32[] pixels = cand.Texture.GetPixels32();
            int total = 0, snow = 0, teal = 0, warm = 0;
            for (int i = 0; i < pixels.Length; i += 8)
            {
                Color32 c = pixels[i];
                float r = c.r / 255f;
                float g = c.g / 255f;
                float b = c.b / 255f;
                total++;
                if (r > 0.72f && g > 0.78f && b > 0.82f) snow++;
                if (g > r + 0.05f && b > r * 0.85f && g > 0.25f) teal++;
                if (r > b + 0.10f && g > b) warm++;
            }

            // Detect clean warm cream/parchment clearing in the bottom 32% center band (hand-drawn Sacred Oak Hub art)
            int bottomTotal = 0;
            int bottomParchment = 0;
            int yMin = Mathf.RoundToInt(h * 0.08f);
            int yMax = Mathf.RoundToInt(h * 0.34f);
            int xMin = Mathf.RoundToInt(w * 0.18f);
            int xMax = Mathf.RoundToInt(w * 0.82f);
            int step = Mathf.Max(2, w / 96);
            for (int y = yMin; y < yMax; y += step)
            {
                int row = y * w;
                for (int x = xMin; x < xMax; x += step)
                {
                    Color32 c = pixels[row + x];
                    float r = c.r / 255f;
                    float g = c.g / 255f;
                    float b = c.b / 255f;
                    float lum = 0.299f * r + 0.587f * g + 0.114f * b;
                    bottomTotal++;
                    if (lum > 0.72f && r > 0.78f && g > 0.70f && b > 0.48f && (r - b) > 0.10f && (r - g) < 0.18f)
                    {
                        bottomParchment++;
                    }
                }
            }

            float denom = Mathf.Max(1, total);
            cand.BgSnowRatio = snow / denom;
            cand.BgTealRatio = teal / denom;
            cand.BgWarmRatio = warm / denom;
            cand.BgBottomParchmentRatio = bottomParchment / Mathf.Max(1f, bottomTotal);
        }

        private static void AssignVerticalBackgroundBiomes(List<RawCandidate> candidates)
        {
            HashSet<ArtSlotKind> taken = new HashSet<ArtSlotKind>();
            List<RawCandidate> bgs = new List<RawCandidate>();

            for (int i = 0; i < candidates.Count; i++)
            {
                if (candidates[i].AssignedKind != ArtSlotKind.Unknown)
                {
                    taken.Add(candidates[i].AssignedKind);
                }

                if (candidates[i].IsVerticalBackground && candidates[i].AssignedKind == ArtSlotKind.Unknown)
                {
                    bgs.Add(candidates[i]);
                }
            }

            if (bgs.Count == 0) return;

            // 1. Newest 9:16 vertical sanctuary artwork (or highest bottom warm parchment clearing) -> UI_HubSanctuaryBG
            AssignBestMatch(bgs, taken, ArtSlotKind.UiHubSanctuaryBg, c => c.BgBottomParchmentRatio, minScore: 0.40f);
            if (!taken.Contains(ArtSlotKind.UiHubSanctuaryBg))
            {
                // Fallback: newest vertical image by LastWriteTime (bgs is already sorted newest-first)
                bgs[0].AssignedKind = ArtSlotKind.UiHubSanctuaryBg;
                taken.Add(ArtSlotKind.UiHubSanctuaryBg);
            }

            // 2. Remaining 3 vertical combat lane biomes
            AssignBestMatch(bgs, taken, ArtSlotKind.BgSnowMountainLane, c => c.BgSnowRatio, minScore: 0.12f);
            AssignBestMatch(bgs, taken, ArtSlotKind.BgSwampLane, c => c.BgTealRatio, minScore: 0.12f);
            AssignBestMatch(bgs, taken, ArtSlotKind.BgForestLane, c => c.BgWarmRatio + 0.01f, minScore: 0.01f);
        }

        private static float MeasureCenterCreamRatio(Texture2D tex)
        {
            int w = tex.width;
            int h = tex.height;
            Color32[] pixels = tex.GetPixels32();
            int xMin = Mathf.RoundToInt(w * 0.25f);
            int xMax = Mathf.RoundToInt(w * 0.75f);
            int yMin = Mathf.RoundToInt(h * 0.25f);
            int yMax = Mathf.RoundToInt(h * 0.75f);
            int step = Mathf.Max(2, Mathf.Min(w, h) / 96);
            int total = 0;
            int cream = 0;

            for (int y = yMin; y < yMax; y += step)
            {
                int row = y * w;
                for (int x = xMin; x < xMax; x += step)
                {
                    Color32 c = pixels[row + x];
                    float r = c.r / 255f;
                    float g = c.g / 255f;
                    float b = c.b / 255f;
                    float lum = 0.299f * r + 0.587f * g + 0.114f * b;
                    total++;
                    if (lum > 0.78f && r > 0.82f && g > 0.74f && b > 0.50f && (r - b) > 0.08f && (r - b) < 0.36f)
                    {
                        cream++;
                    }
                }
            }

            return cream / Mathf.Max(1f, total);
        }

        private static void ClassifyHorizontalWideCandidates(List<RawCandidate> candidates)
        {
            HashSet<ArtSlotKind> taken = new HashSet<ArtSlotKind>();
            List<RawCandidate> wideList = new List<RawCandidate>();

            for (int i = 0; i < candidates.Count; i++)
            {
                if (candidates[i].AssignedKind != ArtSlotKind.Unknown)
                {
                    taken.Add(candidates[i].AssignedKind);
                }

                if (candidates[i].IsHorizontalWide && candidates[i].AssignedKind == ArtSlotKind.Unknown)
                {
                    AnalyzeRawNonWhiteColors(candidates[i]);
                    wideList.Add(candidates[i]);
                }
            }

            if (wideList.Count == 0) return;

            // 1. Cream parchment center + wooden frame -> UI_ParchmentPanel
            AssignBestMatch(wideList, taken, ArtSlotKind.UiParchmentPanel,
                c => c.CenterCreamRatio >= 0.45f ? (c.CenterCreamRatio + c.CreamWhiteRatio * 0.5f) : 0f,
                minScore: 0.45f);

            // 2. Warm wooden signboard with 4 brass/yellow corner rivets (no moss/green) -> UI_WoodButton
            AssignBestMatch(wideList, taken, ArtSlotKind.UiWoodButton,
                c => (c.RedRatio + c.YellowRatio * 1.5f + c.BrownRatio * 0.4f) - (c.MossGreenRatio + c.YellowGreenRatio + c.EmeraldRatio) * 6f,
                minScore: 0.30f);

            // 3. Horizontal thorny wooden roots/stakes with green moss -> Structure_ThornBarricade
            AssignBestMatch(wideList, taken, ArtSlotKind.StructureThornBarricade,
                c => c.BrownRatio + (c.MossGreenRatio + c.YellowGreenRatio) * 3f + c.DarkInkRatio * 0.5f,
                minScore: 0.15f);
        }

        private static void AnalyzeRawNonWhiteColors(RawCandidate cand)
        {
            Color32[] pixels = cand.Texture.GetPixels32();
            int fg = 0;
            int red = 0, orange = 0, yellow = 0, creamWhite = 0, mossGreen = 0, yellowGreen = 0, emerald = 0, brown = 0, darkInk = 0;
            int step = Mathf.Max(2, pixels.Length / 65536);

            for (int i = 0; i < pixels.Length; i += step)
            {
                Color32 c = pixels[i];
                float r = c.r / 255f;
                float g = c.g / 255f;
                float b = c.b / 255f;
                float mx = Mathf.Max(r, Mathf.Max(g, b));
                float mn = Mathf.Min(r, Mathf.Min(g, b));
                float sat = mx - mn;
                float lum = 0.299f * r + 0.587f * g + 0.114f * b;

                if (sat <= 0.13f && lum >= 0.88f) continue;

                fg++;
                if (r > 0.60f && (r - b) > 0.32f && r > g * 1.18f) red++;
                if (r > 0.72f && g > 0.28f && g < 0.65f && b < 0.24f && (r - g) > 0.18f) orange++;
                if (r > 0.70f && g > 0.55f && b < 0.38f) yellow++;
                if (r > 0.80f && g > 0.74f && b > 0.52f && lum > 0.75f && r >= b) creamWhite++;
                if (g > 0.38f && g > r * 1.32f && g > b * 1.02f && b > 0.22f) emerald++;
                if (g > 0.42f && g > b * 1.40f && r > 0.18f && g > r * 1.04f) yellowGreen++;
                if (g > r * 1.05f && g > b * 1.35f && g < 0.68f) mossGreen++;
                if (r > 0.28f && r < 0.75f && r > g && g > b && (r - b) > 0.10f) brown++;
                if (lum < 0.22f) darkInk++;
            }

            float denom = Mathf.Max(1, fg);
            cand.RedRatio = red / denom;
            cand.OrangeRatio = orange / denom;
            cand.YellowRatio = yellow / denom;
            cand.CreamWhiteRatio = creamWhite / denom;
            cand.EmeraldRatio = emerald / denom;
            cand.YellowGreenRatio = yellowGreen / denom;
            cand.MossGreenRatio = mossGreen / denom;
            cand.BrownRatio = brown / denom;
            cand.DarkInkRatio = darkInk / denom;
        }

        private static void ConfigureSpriteImporter(string assetPath, float pixelsPerUnit, Vector4? sliceBorder = null)
        {
            if (!File.Exists(assetPath))
            {
                return;
            }

            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null)
            {
                return;
            }

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = pixelsPerUnit;
            if (sliceBorder.HasValue)
            {
                importer.spriteBorder = sliceBorder.Value;
            }
            importer.filterMode = FilterMode.Bilinear;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.maxTextureSize = 2048;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }

        /// <summary>
        /// Edge-seeded 4-connected BFS Flood-Fill removing connected white or gray checkerboard backgrounds,
        /// followed by 1px halo cleanup, tight opaque auto-crop with 6% padding, and clean resize to targetSize.
        /// </summary>
        private static Texture2D RemoveBackgroundAndNormalizeSprite(Texture2D source, int targetSize)
        {
            int w = source.width;
            int h = source.height;
            Color32[] pixels = source.GetPixels32();

            bool hasCheckerboard = DetectBorderCheckerboard(pixels, w, h);

            bool[] visited = new bool[w * h];
            bool[] isBackground = new bool[w * h];
            int[] queue = new int[w * h];
            int head = 0;
            int tail = 0;

            void TryEnqueue(int x, int y)
            {
                int idx = y * w + x;
                if (visited[idx]) return;
                if (!IsBackgroundCandidate(pixels[idx], hasCheckerboard)) return;
                visited[idx] = true;
                isBackground[idx] = true;
                queue[tail++] = idx;
            }

            // Seed from all 4 outer borders
            for (int x = 0; x < w; x++)
            {
                TryEnqueue(x, 0);
                TryEnqueue(x, h - 1);
            }

            for (int y = 0; y < h; y++)
            {
                TryEnqueue(0, y);
                TryEnqueue(w - 1, y);
            }

            while (head < tail)
            {
                int curr = queue[head++];
                int cx = curr % w;
                int cy = curr / w;

                if (cx > 0) TryEnqueue(cx - 1, cy);
                if (cx < w - 1) TryEnqueue(cx + 1, cy);
                if (cy > 0) TryEnqueue(cx, cy - 1);
                if (cy < h - 1) TryEnqueue(cx, cy + 1);
            }

            // Zero out alpha on flood-filled background pixels
            for (int i = 0; i < pixels.Length; i++)
            {
                if (isBackground[i])
                {
                    pixels[i] = new Color32(0, 0, 0, 0);
                }
            }

            // 2-pass soft anti-alias edge de-fringe to eliminate white/gray halos around black comic ink outlines
            for (int pass = 0; pass < 2; pass++)
            {
                List<int> fringeToClear = new List<int>();
                for (int y = 1; y < h - 1; y++)
                {
                    int row = y * w;
                    for (int x = 1; x < w - 1; x++)
                    {
                        int idx = row + x;
                        Color32 c = pixels[idx];
                        if (c.a == 0) continue;

                        bool touchesBg = pixels[idx - 1].a == 0 || pixels[idx + 1].a == 0 || pixels[idx - w].a == 0 || pixels[idx + w].a == 0;
                        if (!touchesBg) continue;

                        int maxC = Mathf.Max(c.r, Mathf.Max(c.g, c.b));
                        int minC = Mathf.Min(c.r, Mathf.Min(c.g, c.b));
                        int sat = maxC - minC;
                        float lum = (0.299f * c.r + 0.587f * c.g + 0.114f * c.b) / 255f;

                        if (sat <= 34 && (hasCheckerboard ? lum >= 0.42f : lum >= 0.72f))
                        {
                            fringeToClear.Add(idx);
                        }
                    }
                }

                for (int i = 0; i < fringeToClear.Count; i++)
                {
                    pixels[fringeToClear[i]] = new Color32(0, 0, 0, 0);
                }
            }

            // Find tight opaque bounding box
            int minX = w, minY = h, maxX = -1, maxY = -1;
            for (int y = 0; y < h; y++)
            {
                int row = y * w;
                for (int x = 0; x < w; x++)
                {
                    if (pixels[row + x].a > 20)
                    {
                        if (x < minX) minX = x;
                        if (x > maxX) maxX = x;
                        if (y < minY) minY = y;
                        if (y > maxY) maxY = y;
                    }
                }
            }

            if (maxX < minX || maxY < minY)
            {
                minX = 0; minY = 0; maxX = w - 1; maxY = h - 1;
            }

            int cropW = maxX - minX + 1;
            int cropH = maxY - minY + 1;
            int maxDim = Mathf.Max(cropW, cropH);
            int pad = Mathf.RoundToInt(maxDim * 0.06f);
            int squareSize = maxDim + pad * 2;

            float centerX = (minX + maxX) * 0.5f;
            float centerY = (minY + maxY) * 0.5f;
            float srcStartX = centerX - squareSize * 0.5f;
            float srcStartY = centerY - squareSize * 0.5f;

            // Resample centered padded square directly into targetSize x targetSize with bilinear alpha filtering
            Texture2D output = new Texture2D(targetSize, targetSize, TextureFormat.RGBA32, false);
            Color32[] outPixels = new Color32[targetSize * targetSize];

            for (int y = 0; y < targetSize; y++)
            {
                float sy = srcStartY + (y + 0.5f) / targetSize * squareSize - 0.5f;
                int y0 = Mathf.FloorToInt(sy);
                int y1 = y0 + 1;
                float fy = sy - y0;

                for (int x = 0; x < targetSize; x++)
                {
                    float sx = srcStartX + (x + 0.5f) / targetSize * squareSize - 0.5f;
                    int x0 = Mathf.FloorToInt(sx);
                    int x1 = x0 + 1;
                    float fx = sx - x0;

                    Color c00 = SampleSafe(pixels, w, h, x0, y0);
                    Color c10 = SampleSafe(pixels, w, h, x1, y0);
                    Color c01 = SampleSafe(pixels, w, h, x0, y1);
                    Color c11 = SampleSafe(pixels, w, h, x1, y1);

                    // Premultiplied alpha interpolation prevents dark/white seams
                    Color p00 = Premultiply(c00);
                    Color p10 = Premultiply(c10);
                    Color p01 = Premultiply(c01);
                    Color p11 = Premultiply(c11);

                    Color top = Color.Lerp(p00, p10, fx);
                    Color bot = Color.Lerp(p01, p11, fx);
                    Color res = Color.Lerp(top, bot, fy);

                    if (res.a > 0.004f)
                    {
                        res.r /= res.a;
                        res.g /= res.a;
                        res.b /= res.a;
                    }
                    else
                    {
                        res = Color.clear;
                    }

                    outPixels[y * targetSize + x] = (Color32)res;
                }
            }

            output.SetPixels32(outPixels);
            output.Apply();
            return output;
        }

        /// <summary>
        /// Edge-seeded Flood-Fill background removal + tight rectangular crop into exact targetW x targetH
        /// (preserving full rectangular bounds for 9-slice UI panels, wooden buttons, and wide barricades).
        /// </summary>
        private static Texture2D RemoveBackgroundAndCropTightRect(Texture2D source, int targetW, int targetH, int padPixels)
        {
            int w = source.width;
            int h = source.height;
            Color32[] pixels = source.GetPixels32();

            bool hasCheckerboard = DetectBorderCheckerboard(pixels, w, h);
            bool[] visited = new bool[w * h];
            bool[] isBackground = new bool[w * h];
            int[] queue = new int[w * h];
            int head = 0;
            int tail = 0;

            void TryEnqueue(int x, int y)
            {
                int idx = y * w + x;
                if (visited[idx]) return;
                if (!IsBackgroundCandidate(pixels[idx], hasCheckerboard)) return;
                visited[idx] = true;
                isBackground[idx] = true;
                queue[tail++] = idx;
            }

            for (int x = 0; x < w; x++) { TryEnqueue(x, 0); TryEnqueue(x, h - 1); }
            for (int y = 0; y < h; y++) { TryEnqueue(0, y); TryEnqueue(w - 1, y); }

            while (head < tail)
            {
                int curr = queue[head++];
                int cx = curr % w;
                int cy = curr / w;
                if (cx > 0) TryEnqueue(cx - 1, cy);
                if (cx < w - 1) TryEnqueue(cx + 1, cy);
                if (cy > 0) TryEnqueue(cx, cy - 1);
                if (cy < h - 1) TryEnqueue(cx, cy + 1);
            }

            for (int i = 0; i < pixels.Length; i++)
            {
                if (isBackground[i]) pixels[i] = new Color32(0, 0, 0, 0);
            }

            for (int pass = 0; pass < 2; pass++)
            {
                List<int> fringeToClear = new List<int>();
                for (int y = 1; y < h - 1; y++)
                {
                    int row = y * w;
                    for (int x = 1; x < w - 1; x++)
                    {
                        int idx = row + x;
                        Color32 c = pixels[idx];
                        if (c.a == 0) continue;

                        bool touchesBg = pixels[idx - 1].a == 0 || pixels[idx + 1].a == 0 || pixels[idx - w].a == 0 || pixels[idx + w].a == 0;
                        if (!touchesBg) continue;

                        int maxC = Mathf.Max(c.r, Mathf.Max(c.g, c.b));
                        int minC = Mathf.Min(c.r, Mathf.Min(c.g, c.b));
                        int sat = maxC - minC;
                        float lum = (0.299f * c.r + 0.587f * c.g + 0.114f * c.b) / 255f;

                        if (sat <= 34 && (hasCheckerboard ? lum >= 0.42f : lum >= 0.72f))
                        {
                            fringeToClear.Add(idx);
                        }
                    }
                }

                for (int i = 0; i < fringeToClear.Count; i++) pixels[fringeToClear[i]] = new Color32(0, 0, 0, 0);
            }

            int minX = w, minY = h, maxX = -1, maxY = -1;
            for (int y = 0; y < h; y++)
            {
                int row = y * w;
                for (int x = 0; x < w; x++)
                {
                    if (pixels[row + x].a > 24)
                    {
                        if (x < minX) minX = x;
                        if (x > maxX) maxX = x;
                        if (y < minY) minY = y;
                        if (y > maxY) maxY = y;
                    }
                }
            }

            if (maxX < minX || maxY < minY) { minX = 0; minY = 0; maxX = w - 1; maxY = h - 1; }

            float cropW = (maxX - minX + 1);
            float cropH = (maxY - minY + 1);
            int innerW = Mathf.Max(1, targetW - padPixels * 2);
            int innerH = Mathf.Max(1, targetH - padPixels * 2);

            Texture2D output = new Texture2D(targetW, targetH, TextureFormat.RGBA32, false);
            Color32[] outPixels = new Color32[targetW * targetH];

            for (int y = 0; y < targetH; y++)
            {
                if (y < padPixels || y >= targetH - padPixels) continue;
                float sy = minY + ((y - padPixels + 0.5f) / innerH) * cropH - 0.5f;
                int y0 = Mathf.Clamp(Mathf.FloorToInt(sy), minY, maxY);
                int y1 = Mathf.Clamp(y0 + 1, minY, maxY);
                float fy = Mathf.Clamp01(sy - y0);

                for (int x = 0; x < targetW; x++)
                {
                    if (x < padPixels || x >= targetW - padPixels) continue;
                    float sx = minX + ((x - padPixels + 0.5f) / innerW) * cropW - 0.5f;
                    int x0 = Mathf.Clamp(Mathf.FloorToInt(sx), minX, maxX);
                    int x1 = Mathf.Clamp(x0 + 1, minX, maxX);
                    float fx = Mathf.Clamp01(sx - x0);

                    Color p00 = Premultiply(SampleSafe(pixels, w, h, x0, y0));
                    Color p10 = Premultiply(SampleSafe(pixels, w, h, x1, y0));
                    Color p01 = Premultiply(SampleSafe(pixels, w, h, x0, y1));
                    Color p11 = Premultiply(SampleSafe(pixels, w, h, x1, y1));

                    Color res = Color.Lerp(Color.Lerp(p00, p10, fx), Color.Lerp(p01, p11, fx), fy);
                    if (res.a > 0.004f)
                    {
                        res.r /= res.a;
                        res.g /= res.a;
                        res.b /= res.a;
                    }
                    else
                    {
                        res = Color.clear;
                    }

                    outPixels[y * targetW + x] = (Color32)res;
                }
            }

            output.SetPixels32(outPixels);
            output.Apply();
            return output;
        }

        private static bool DetectBorderCheckerboard(Color32[] pixels, int w, int h)
        {
            int grayCount = 0;
            int totalSamples = 0;
            int step = Mathf.Max(1, Mathf.Min(w, h) / 128);

            for (int x = 0; x < w; x += step)
            {
                CheckSample(pixels[x], ref grayCount, ref totalSamples);
                CheckSample(pixels[(h - 1) * w + x], ref grayCount, ref totalSamples);
            }

            for (int y = 0; y < h; y += step)
            {
                CheckSample(pixels[y * w], ref grayCount, ref totalSamples);
                CheckSample(pixels[y * w + (w - 1)], ref grayCount, ref totalSamples);
            }

            return totalSamples > 0 && ((float)grayCount / totalSamples) > 0.15f;
        }

        private static void CheckSample(Color32 c, ref int grayCount, ref int total)
        {
            total++;
            int maxC = Mathf.Max(c.r, Mathf.Max(c.g, c.b));
            int minC = Mathf.Min(c.r, Mathf.Min(c.g, c.b));
            float lum = (0.299f * c.r + 0.587f * c.g + 0.114f * c.b) / 255f;
            if ((maxC - minC) <= 22 && lum >= 0.40f && lum <= 0.88f)
            {
                grayCount++;
            }
        }

        private static bool IsBackgroundCandidate(Color32 c, bool hasCheckerboard)
        {
            if (c.a < 16)
            {
                return true;
            }

            int maxC = Mathf.Max(c.r, Mathf.Max(c.g, c.b));
            int minC = Mathf.Min(c.r, Mathf.Min(c.g, c.b));
            int sat = maxC - minC;
            float lum = (0.299f * c.r + 0.587f * c.g + 0.114f * c.b) / 255f;

            if (hasCheckerboard)
            {
                // Matches alternating gray (128..215) & white checkerboard squares, stops at dark ink or saturated art
                return sat <= 32 && lum >= 0.36f;
            }

            // Standard clean white / off-white background
            return sat <= 34 && lum >= 0.82f;
        }

        private static void AnalyzeForegroundColors(RawCandidate cand)
        {
            Color32[] pixels = cand.Texture.GetPixels32();
            int fg = 0;
            int red = 0, orange = 0, crimson = 0, cyan = 0, navy = 0, yellow = 0, creamWhite = 0, purple = 0, magenta = 0;
            int emerald = 0, yellowGreen = 0, neonGreen = 0, mossGreen = 0, brown = 0, darkCool = 0, darkInk = 0, gray = 0;

            for (int i = 0; i < pixels.Length; i += 2)
            {
                Color32 c = pixels[i];
                if (c.a < 128) continue;

                float r = c.r / 255f;
                float g = c.g / 255f;
                float b = c.b / 255f;
                float mx = Mathf.Max(r, Mathf.Max(g, b));
                float mn = Mathf.Min(r, Mathf.Min(g, b));
                float sat = mx - mn;
                float lum = 0.299f * r + 0.587f * g + 0.114f * b;

                fg++;
                if (r > 0.65f && (r - b) > 0.35f && r > g * 1.18f) red++;
                if (r > 0.72f && g > 0.28f && g < 0.62f && b < 0.22f && (r - g) > 0.22f) orange++;
                if (r > 0.48f && r < 0.88f && g < 0.34f && b < 0.38f && (r - g) > 0.28f) crimson++;
                if (b > 0.58f && g > 0.55f && (b - r) > 0.16f) cyan++;
                if (b > 0.30f && b > r * 1.45f && lum < 0.42f) navy++;
                if (r > 0.72f && g > 0.58f && b < 0.36f) yellow++;
                if (r > 0.80f && g > 0.74f && b > 0.55f && lum > 0.75f && r >= b) creamWhite++;
                if ((b - g) > 0.08f && (r - g) > 0.04f && b > 0.22f) purple++;
                if (r > 0.60f && b > 0.55f && g < 0.48f && (r - g) > 0.20f && (b - g) > 0.18f) magenta++;
                if (g > 0.38f && g > r * 1.32f && g > b * 1.02f && b > 0.22f) emerald++;
                if (g > 0.42f && g > b * 1.40f && r > 0.18f && g > r * 1.04f) yellowGreen++;
                if (g > 0.68f && (g - r) > 0.28f) neonGreen++;
                if (g > r * 1.05f && g > b * 1.35f && g < 0.68f) mossGreen++;
                if (r > 0.30f && r < 0.70f && r > g && g > b && (r - b) > 0.10f) brown++;
                if (lum < 0.28f && b >= r) darkCool++;
                if (lum < 0.18f) darkInk++;
                if (sat < 0.10f && lum >= 0.22f && lum <= 0.70f) gray++;
            }

            float denom = Mathf.Max(1, fg);
            cand.RedRatio = red / denom;
            cand.OrangeRatio = orange / denom;
            cand.CrimsonRatio = crimson / denom;
            cand.CyanRatio = cyan / denom;
            cand.NavyRatio = navy / denom;
            cand.YellowRatio = yellow / denom;
            cand.CreamWhiteRatio = creamWhite / denom;
            cand.PurpleRatio = purple / denom;
            cand.MagentaRatio = magenta / denom;
            cand.EmeraldRatio = emerald / denom;
            cand.YellowGreenRatio = yellowGreen / denom;
            cand.NeonGreenRatio = neonGreen / denom;
            cand.MossGreenRatio = mossGreen / denom;
            cand.BrownRatio = brown / denom;
            cand.DarkCoolRatio = darkCool / denom;
            cand.DarkInkRatio = darkInk / denom;
            cand.GrayRatio = gray / denom;
        }

        private static void AssignSquareCandidatesByRecencyAndColor(List<RawCandidate> candidates)
        {
            HashSet<ArtSlotKind> taken = new HashSet<ArtSlotKind>();
            List<RawCandidate> unknownSquares = new List<RawCandidate>();

            for (int i = 0; i < candidates.Count; i++)
            {
                RawCandidate c = candidates[i];
                if (c.AssignedKind != ArtSlotKind.Unknown)
                {
                    taken.Add(c.AssignedKind);
                    continue;
                }

                if (!c.IsVerticalBackground && !c.IsHorizontalWide)
                {
                    unknownSquares.Add(c);
                }
            }

            if (unknownSquares.Count == 0)
            {
                return;
            }

            // unknownSquares is already ordered newest-first by LastWriteTimeUtc.
            // Separate the newest 1:1 batch (up to 9 latest Hybrid Birds & Base Defense Structures)
            // from the earlier 1:1 batch (6 Base Birds + 13 Enemies) by timestamp cluster.
            List<RawCandidate> newestSquareBatch = new List<RawCandidate>();
            List<RawCandidate> legacySquareBatch = new List<RawCandidate>();

            DateTime newestStamp = unknownSquares[0].LastWriteTimeUtc;
            bool hasOlderCluster = unknownSquares.Count > 9 ||
                (unknownSquares.Count > 0 && (newestStamp - unknownSquares[unknownSquares.Count - 1].LastWriteTimeUtc).TotalHours >= 6.0);

            for (int i = 0; i < unknownSquares.Count; i++)
            {
                RawCandidate c = unknownSquares[i];
                bool inNewestWindow = (newestStamp - c.LastWriteTimeUtc).TotalHours < 6.0 && newestSquareBatch.Count < 9;
                if (inNewestWindow && (hasOlderCluster || unknownSquares.Count <= 9))
                {
                    newestSquareBatch.Add(c);
                }
                else
                {
                    legacySquareBatch.Add(c);
                }
            }

            // A. Classify the newest 1:1 square batch (Structures + Hybrid Birds) purely by color profile
            if (newestSquareBatch.Count > 0)
            {
                // 1. Green + Purple venomous lightning hummingbird -> Hybrid_ToxicThunder
                AssignBestMatch(newestSquareBatch, taken, ArtSlotKind.HybridToxicThunder,
                    c =>
                    {
                        float green = c.EmeraldRatio + c.YellowGreenRatio + c.MossGreenRatio + c.NeonGreenRatio;
                        return (green > 0.18f && c.PurpleRatio > 0.08f) ? (green + c.PurpleRatio) : 0f;
                    },
                    minScore: 0.28f);

                // 2. Crimson + Turquoise steam phoenix (if present) -> Hybrid_SteamPhoenix
                AssignBestMatch(newestSquareBatch, taken, ArtSlotKind.HybridSteamPhoenix,
                    c => (c.RedRatio > 0.20f && c.CyanRatio > 0.12f) ? (c.RedRatio + c.CyanRatio) : 0f,
                    minScore: 0.34f);

                // 3. Ice-blue + golden lightning owl -> Hybrid_StormOwl
                AssignBestMatch(newestSquareBatch, taken, ArtSlotKind.HybridStormOwl,
                    c => (c.CyanRatio > 0.18f && c.RedRatio < 0.12f) ? c.CyanRatio : 0f,
                    minScore: 0.18f);

                // 4. Golden-crowned white crane -> Hybrid_SolarCrane
                AssignBestMatch(newestSquareBatch, taken, ArtSlotKind.HybridSolarCrane,
                    c => (c.CreamWhiteRatio > 0.24f) ? (c.CreamWhiteRatio + c.YellowRatio * 0.5f) : 0f,
                    minScore: 0.24f);

                // 5. Volcanic obsidian/lava owl -> Hybrid_MagmaGolem
                AssignBestMatch(newestSquareBatch, taken, ArtSlotKind.HybridMagmaGolem,
                    c => (c.DarkInkRatio > 0.28f && c.GrayRatio > 0.12f && (c.OrangeRatio > 0.04f || c.RedRatio > 0.10f))
                        ? (c.DarkInkRatio + c.GrayRatio + c.OrangeRatio * 2f) : 0f,
                    minScore: 0.42f);

                // 6. Stone-pedestal glowing yellow amber crystal -> Structure_AmberCrystal
                AssignBestMatch(newestSquareBatch, taken, ArtSlotKind.StructureAmberCrystal,
                    c => (c.GrayRatio > 0.12f && (c.YellowRatio > 0.08f || c.OrangeRatio > 0.06f))
                        ? (c.GrayRatio * 1.6f + c.YellowRatio + c.OrangeRatio + c.MossGreenRatio) : 0f,
                    minScore: 0.30f);

                // 7. Tall wooden totem with windmill blades & cyan runes -> Structure_WindTotem
                AssignBestMatch(newestSquareBatch, taken, ArtSlotKind.StructureWindTotem,
                    c => (c.BrownRatio > 0.34f && c.YellowRatio < 0.10f)
                        ? (c.BrownRatio + c.CyanRatio * 3f + c.MossGreenRatio) : 0f,
                    minScore: 0.35f);

                // 8. Crimson-yellow lightning falcon -> Hybrid_PlasmaFalcon
                AssignBestMatch(newestSquareBatch, taken, ArtSlotKind.HybridPlasmaFalcon,
                    c => (c.RedRatio > 0.32f && c.BrownRatio < 0.20f)
                        ? (c.RedRatio + c.YellowRatio - c.BrownRatio * 0.8f) : 0f,
                    minScore: 0.30f);

                // 9. Branch-hanging honey beehive -> Structure_Beehive
                AssignBestMatch(newestSquareBatch, taken, ArtSlotKind.StructureBeehive,
                    c => c.BrownRatio + c.YellowRatio * 1.4f + c.OrangeRatio * 1.2f + c.MossGreenRatio,
                    minScore: 0.25f);

                // Any leftover unmatched item in newestSquareBatch falls through to legacy classifier
                for (int i = 0; i < newestSquareBatch.Count; i++)
                {
                    if (newestSquareBatch[i].AssignedKind == ArtSlotKind.Unknown)
                    {
                        legacySquareBatch.Add(newestSquareBatch[i]);
                    }
                }
            }

            // B. Classify Base Birds (6) & Enemies (13) from the legacy square batch
            AssignByColorSignatures(legacySquareBatch, taken);
        }

        private static void AssignByColorSignatures(List<RawCandidate> candidates, HashSet<ArtSlotKind> taken)
        {
            for (int i = 0; i < candidates.Count; i++)
            {
                if (candidates[i].AssignedKind != ArtSlotKind.Unknown)
                {
                    taken.Add(candidates[i].AssignedKind);
                }
            }

            // Greedy unique best-match assignment in descending distinctiveness order
            AssignBestMatch(candidates, taken, ArtSlotKind.EnemySporePuffer,
                c => (c.OrangeRatio > 0.22f && c.PurpleRatio > 0.05f)
                    ? (c.OrangeRatio + c.PurpleRatio) : 0f,
                minScore: 0.28f);

            AssignBestMatch(candidates, taken, ArtSlotKind.EnemyCrystalTortoise,
                c => (c.CyanRatio > 0.06f && c.MossGreenRatio > 0.10f)
                    ? (c.CyanRatio + c.MossGreenRatio) : 0f,
                minScore: 0.20f);

            AssignBestMatch(candidates, taken, ArtSlotKind.EnemyMushroomOverlord,
                c => (c.BrownRatio > 0.12f && c.MagentaRatio > 0.015f)
                    ? (c.BrownRatio + c.MagentaRatio * 10f + c.DarkInkRatio * 0.4f) : 0f,
                minScore: 0.30f);

            AssignBestMatch(candidates, taken, ArtSlotKind.BirdSolar,
                c => (c.CreamWhiteRatio > 0.12f && c.YellowRatio > 0.04f && c.CyanRatio < 0.10f)
                    ? (c.CreamWhiteRatio + c.YellowRatio * 0.5f) : 0f,
                minScore: 0.18f);

            AssignBestMatch(candidates, taken, ArtSlotKind.BirdVenom,
                c => (c.EmeraldRatio > 0.18f && c.PurpleRatio > 0.10f)
                    ? (c.EmeraldRatio + c.PurpleRatio) : 0f,
                minScore: 0.30f);

            AssignBestMatch(candidates, taken, ArtSlotKind.EnemySwampLeech,
                c => (c.YellowGreenRatio > 0.18f && c.PurpleRatio < 0.08f)
                    ? (c.EmeraldRatio + c.YellowGreenRatio) : 0f,
                minScore: 0.35f);

            AssignBestMatch(candidates, taken, ArtSlotKind.EnemyPorcupineBug,
                c => (c.CrimsonRatio > 0.16f && c.PurpleRatio > 0.10f)
                    ? (c.CrimsonRatio + c.BrownRatio + c.PurpleRatio * 0.5f) : 0f,
                minScore: 0.30f);

            AssignBestMatch(candidates, taken, ArtSlotKind.EnemyVampireBat,
                c => (c.PurpleRatio > 0.25f && c.CrimsonRatio > 0.05f && c.RedRatio < 0.15f && c.MagentaRatio < 0.01f)
                    ? (c.PurpleRatio + c.CrimsonRatio * 3f + c.DarkCoolRatio * 0.3f) : 0f,
                minScore: 0.45f);

            AssignBestMatch(candidates, taken, ArtSlotKind.EnemyShadowBug,
                c => c.PurpleRatio - c.MagentaRatio * 6f,
                minScore: 0.42f);

            AssignBestMatch(candidates, taken, ArtSlotKind.EnemyShadowShaman,
                c => c.PurpleRatio + c.MagentaRatio * 8f,
                minScore: 0.22f);

            AssignBestMatch(candidates, taken, ArtSlotKind.BirdPyro,
                c => c.RedRatio,
                minScore: 0.35f);

            AssignBestMatch(candidates, taken, ArtSlotKind.BirdFrost,
                c => c.CyanRatio - c.NavyRatio * 0.8f,
                minScore: 0.25f);

            AssignBestMatch(candidates, taken, ArtSlotKind.EnemyFrostWyvern,
                c => (c.CyanRatio > 0.08f && (c.NavyRatio > 0.06f || c.DarkCoolRatio > 0.22f))
                    ? (c.CyanRatio + c.NavyRatio * 2f + c.DarkCoolRatio * 0.4f) : 0f,
                minScore: 0.22f);

            AssignBestMatch(candidates, taken, ArtSlotKind.BirdVolt,
                c => c.YellowRatio - c.DarkInkRatio * 0.35f,
                minScore: 0.16f);

            AssignBestMatch(candidates, taken, ArtSlotKind.EnemyQueenHornet,
                c => (c.RedRatio > 0.12f || c.YellowRatio > 0.04f)
                    ? (c.RedRatio * 1.4f + c.YellowRatio + c.DarkInkRatio * 0.5f) : 0f,
                minScore: 0.22f);

            AssignBestMatch(candidates, taken, ArtSlotKind.EnemyNightCrow,
                c => c.DarkCoolRatio - c.PurpleRatio,
                minScore: 0.45f);

            AssignBestMatch(candidates, taken, ArtSlotKind.EnemyForestGolem,
                c => c.NeonGreenRatio * 10f + c.MossGreenRatio + c.YellowGreenRatio + c.GrayRatio,
                minScore: 0.30f);

            AssignBestMatch(candidates, taken, ArtSlotKind.BirdTerra,
                c => c.MossGreenRatio + c.YellowGreenRatio + c.BrownRatio,
                minScore: 0.20f);

            AssignBestMatch(candidates, taken, ArtSlotKind.EnemyArmoredBug,
                c => c.GrayRatio + c.BrownRatio * 0.5f,
                minScore: 0.05f);
        }

        private static void AssignBestMatch(
            List<RawCandidate> candidates,
            HashSet<ArtSlotKind> taken,
            ArtSlotKind kind,
            Func<RawCandidate, float> scorer,
            float minScore)
        {
            if (taken.Contains(kind)) return;

            RawCandidate best = null;
            float bestScore = minScore;

            for (int i = 0; i < candidates.Count; i++)
            {
                RawCandidate c = candidates[i];
                if (c.AssignedKind != ArtSlotKind.Unknown) continue;

                float score = scorer(c);
                if (score > bestScore)
                {
                    bestScore = score;
                    best = c;
                }
            }

            if (best != null)
            {
                best.AssignedKind = kind;
                taken.Add(kind);
            }
        }

        private static ArtSlotKind TryMatchByFilename(string fileName)
        {
            string lower = fileName.ToLowerInvariant().Trim();

            // Random / Gemini auto-generated filenames ALWAYS go through smart LastWriteTime + AspectRatio + ColorProfile matching!
            if (lower.StartsWith("gemini_generated_image"))
            {
                return ArtSlotKind.Unknown;
            }

            // Descriptive keyword matching
            if (lower.Contains("parchmentpanel") || lower.Contains("ui_parchment")) return ArtSlotKind.UiParchmentPanel;
            if (lower.Contains("woodbutton") || lower.Contains("ui_woodbutton")) return ArtSlotKind.UiWoodButton;
            if (lower.Contains("beehive") || lower.Contains("kovan")) return ArtSlotKind.StructureBeehive;
            if (lower.Contains("thornbarricade") || lower.Contains("barikat")) return ArtSlotKind.StructureThornBarricade;
            if (lower.Contains("ambercrystal") || lower.Contains("kristalkule")) return ArtSlotKind.StructureAmberCrystal;
            if (lower.Contains("windtotem") || lower.Contains("ruzgartotem")) return ArtSlotKind.StructureWindTotem;
            if (lower.Contains("steamphoenix") || lower.Contains("buharanka")) return ArtSlotKind.HybridSteamPhoenix;
            if (lower.Contains("plasmafalcon") || lower.Contains("plazma")) return ArtSlotKind.HybridPlasmaFalcon;
            if (lower.Contains("magmagolem") || lower.Contains("magma")) return ArtSlotKind.HybridMagmaGolem;
            if (lower.Contains("stormowl") || lower.Contains("firtinabaykus")) return ArtSlotKind.HybridStormOwl;
            if (lower.Contains("toxicthunder") || lower.Contains("zehirlisimsek")) return ArtSlotKind.HybridToxicThunder;
            if (lower.Contains("solarcrane") || lower.Contains("hybrid_solar")) return ArtSlotKind.HybridSolarCrane;

            if (lower.Contains("hubsanctuary") || lower.Contains("sanctuary") || lower.Contains("hub_bg") || lower.Contains("sacredoak")) return ArtSlotKind.UiHubSanctuaryBg;
            if (lower.Contains("swamplane") || lower.Contains("bg_swamp")) return ArtSlotKind.BgSwampLane;
            if (lower.Contains("snowmountain") || lower.Contains("bg_snow")) return ArtSlotKind.BgSnowMountainLane;
            if (lower.Contains("bg_") || lower.Contains("forestlane") || lower.Contains("background")) return ArtSlotKind.BgForestLane;
            if (lower.Contains("pyro") || lower.Contains("kizilgerdan")) return ArtSlotKind.BirdPyro;
            if (lower.Contains("frost") || lower.Contains("baykus")) return ArtSlotKind.BirdFrost;
            if (lower.Contains("volt") || lower.Contains("simsek")) return ArtSlotKind.BirdVolt;
            if (lower.Contains("terra") || lower.Contains("agackakan")) return ArtSlotKind.BirdTerra;
            if (lower.Contains("venom") || lower.Contains("zehir") || lower.Contains("sinek")) return ArtSlotKind.BirdVenom;
            if (lower.Contains("solar") || lower.Contains("gunes") || lower.Contains("turna")) return ArtSlotKind.BirdSolar;
            if (lower.Contains("shadowshaman") || lower.Contains("shaman") || lower.Contains("saman")) return ArtSlotKind.EnemyShadowShaman;
            if (lower.Contains("shadowbug") || lower.Contains("golge")) return ArtSlotKind.EnemyShadowBug;
            if (lower.Contains("armored") || lower.Contains("zirhli")) return ArtSlotKind.EnemyArmoredBug;
            if (lower.Contains("crow") || lower.Contains("karga")) return ArtSlotKind.EnemyNightCrow;
            if (lower.Contains("golem")) return ArtSlotKind.EnemyForestGolem;
            if (lower.Contains("leech") || lower.Contains("suluk") || lower.Contains("swamp")) return ArtSlotKind.EnemySwampLeech;
            if (lower.Contains("porcupine") || lower.Contains("kirpi") || lower.Contains("diken")) return ArtSlotKind.EnemyPorcupineBug;
            if (lower.Contains("hornet") || lower.Contains("queen") || lower.Contains("kralice") || lower.Contains("esek") || lower.Contains("wasp")) return ArtSlotKind.EnemyQueenHornet;
            if (lower.Contains("tortoise") || lower.Contains("kaplumbaga") || lower.Contains("crystal")) return ArtSlotKind.EnemyCrystalTortoise;
            if (lower.Contains("vampire") || lower.Contains("bat") || lower.Contains("yarasa")) return ArtSlotKind.EnemyVampireBat;
            if (lower.Contains("spore") || lower.Contains("puffer") || lower.Contains("mantar")) return ArtSlotKind.EnemySporePuffer;
            if (lower.Contains("wyvern") || lower.Contains("dragon") || lower.Contains("ejderha")) return ArtSlotKind.EnemyFrostWyvern;
            if (lower.Contains("overlord") || lower.Contains("mushroom")) return ArtSlotKind.EnemyMushroomOverlord;
            return ArtSlotKind.Unknown;
        }

        private static string GetTargetAssetPath(ArtSlotKind kind)
        {
            switch (kind)
            {
                case ArtSlotKind.BgForestLane: return BackgroundPath;
                case ArtSlotKind.BgSwampLane: return BackgroundSwampPath;
                case ArtSlotKind.BgSnowMountainLane: return BackgroundSnowPath;
                case ArtSlotKind.UiHubSanctuaryBg: return HubSanctuaryBgPath;
                case ArtSlotKind.BirdPyro: return PyroPath;
                case ArtSlotKind.BirdFrost: return FrostPath;
                case ArtSlotKind.BirdVolt: return VoltPath;
                case ArtSlotKind.BirdTerra: return TerraPath;
                case ArtSlotKind.BirdVenom: return VenomPath;
                case ArtSlotKind.BirdSolar: return SolarPath;
                case ArtSlotKind.HybridSteamPhoenix: return HybridSteamPhoenixPath;
                case ArtSlotKind.HybridPlasmaFalcon: return HybridPlasmaFalconPath;
                case ArtSlotKind.HybridMagmaGolem: return HybridMagmaGolemPath;
                case ArtSlotKind.HybridStormOwl: return HybridStormOwlPath;
                case ArtSlotKind.HybridToxicThunder: return HybridToxicThunderPath;
                case ArtSlotKind.HybridSolarCrane: return HybridSolarCranePath;
                case ArtSlotKind.StructureBeehive: return StructureBeehivePath;
                case ArtSlotKind.StructureThornBarricade: return StructureThornBarricadePath;
                case ArtSlotKind.StructureAmberCrystal: return StructureAmberCrystalPath;
                case ArtSlotKind.StructureWindTotem: return StructureWindTotemPath;
                case ArtSlotKind.UiParchmentPanel: return UiParchmentPanelPath;
                case ArtSlotKind.UiWoodButton: return UiWoodButtonPath;
                case ArtSlotKind.EnemyShadowBug: return ShadowBugPath;
                case ArtSlotKind.EnemyArmoredBug: return ArmoredBugPath;
                case ArtSlotKind.EnemyNightCrow: return NightCrowPath;
                case ArtSlotKind.EnemyForestGolem: return ForestGolemPath;
                case ArtSlotKind.EnemySwampLeech: return SwampLeechPath;
                case ArtSlotKind.EnemyPorcupineBug: return PorcupineBugPath;
                case ArtSlotKind.EnemyShadowShaman: return ShadowShamanPath;
                case ArtSlotKind.EnemyQueenHornet: return QueenHornetPath;
                case ArtSlotKind.EnemyCrystalTortoise: return CrystalTortoisePath;
                case ArtSlotKind.EnemyVampireBat: return VampireBatPath;
                case ArtSlotKind.EnemySporePuffer: return SporePufferPath;
                case ArtSlotKind.EnemyFrostWyvern: return FrostWyvernPath;
                case ArtSlotKind.EnemyMushroomOverlord: return MushroomOverlordPath;
                default: return string.Empty;
            }
        }

        private static Texture2D ResizeTextureBilinear(Texture2D source, int targetW, int targetH)
        {
            int srcW = source.width;
            int srcH = source.height;
            Color32[] srcPixels = source.GetPixels32();
            Color32[] dstPixels = new Color32[targetW * targetH];

            for (int y = 0; y < targetH; y++)
            {
                float sy = (y + 0.5f) / targetH * srcH - 0.5f;
                int y0 = Mathf.Clamp(Mathf.FloorToInt(sy), 0, srcH - 1);
                int y1 = Mathf.Clamp(y0 + 1, 0, srcH - 1);
                float fy = Mathf.Clamp01(sy - y0);

                for (int x = 0; x < targetW; x++)
                {
                    float sx = (x + 0.5f) / targetW * srcW - 0.5f;
                    int x0 = Mathf.Clamp(Mathf.FloorToInt(sx), 0, srcW - 1);
                    int x1 = Mathf.Clamp(x0 + 1, 0, srcW - 1);
                    float fx = Mathf.Clamp01(sx - x0);

                    Color c00 = srcPixels[y0 * srcW + x0];
                    Color c10 = srcPixels[y0 * srcW + x1];
                    Color c01 = srcPixels[y1 * srcW + x0];
                    Color c11 = srcPixels[y1 * srcW + x1];

                    Color top = Color.Lerp(c00, c10, fx);
                    Color bot = Color.Lerp(c01, c11, fx);
                    dstPixels[y * targetW + x] = (Color32)Color.Lerp(top, bot, fy);
                }
            }

            Texture2D res = new Texture2D(targetW, targetH, TextureFormat.RGBA32, false);
            res.SetPixels32(dstPixels);
            res.Apply();
            return res;
        }

        private static Color SampleSafe(Color32[] pixels, int w, int h, int x, int y)
        {
            if (x < 0 || x >= w || y < 0 || y >= h) return Color.clear;
            return pixels[y * w + x];
        }

        private static Color Premultiply(Color c)
        {
            return new Color(c.r * c.a, c.g * c.a, c.b * c.a, c.a);
        }
    }
}
