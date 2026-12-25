using System;
using System.Collections.Generic;
using AvianBastion.Data;
using UnityEngine;

namespace AvianBastion.Core
{
    public enum GameLanguage
    {
        English = 0,
        Turkish = 1
    }

    /// <summary>
    /// Persistent runtime English / Turkish localization controller.
    /// Defaults to English for non-Turkish system/browser locales (itch.io WebGL global friendly)
    /// and saves player preference to PlayerPrefs.
    /// </summary>
    public static class LocalizationManager
    {
        private const string LanguagePrefsKey = "AvianBastion_Language_v1";

        private static bool _initialized;
        private static GameLanguage _currentLanguage = GameLanguage.English;

        public static event Action<GameLanguage> OnLanguageChanged;

        public static GameLanguage CurrentLanguage
        {
            get
            {
                EnsureInitialized();
                return _currentLanguage;
            }
        }

        public static bool IsTurkish => CurrentLanguage == GameLanguage.Turkish;
        public static bool IsEnglish => CurrentLanguage == GameLanguage.English;
        public static string ShortCode => IsTurkish ? "TR" : "EN";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            _initialized = false;
            OnLanguageChanged = null;
        }

        private static void EnsureInitialized()
        {
            if (_initialized) return;
            _initialized = true;

            if (PlayerPrefs.HasKey(LanguagePrefsKey))
            {
                int saved = PlayerPrefs.GetInt(LanguagePrefsKey, (int)GameLanguage.English);
                _currentLanguage = saved == (int)GameLanguage.Turkish
                    ? GameLanguage.Turkish
                    : GameLanguage.English;
            }
            else
            {
                _currentLanguage = Application.systemLanguage == SystemLanguage.Turkish
                    ? GameLanguage.Turkish
                    : GameLanguage.English;
            }
        }

        public static void SetLanguage(GameLanguage language)
        {
            EnsureInitialized();
            if (_currentLanguage == language) return;

            _currentLanguage = language;
            PlayerPrefs.SetInt(LanguagePrefsKey, (int)_currentLanguage);
            PlayerPrefs.Save();
            OnLanguageChanged?.Invoke(_currentLanguage);
        }

        public static void ToggleLanguage()
        {
            SetLanguage(IsTurkish ? GameLanguage.English : GameLanguage.Turkish);
        }
    }

    /// <summary>
    /// Concise localization helper for inline TR/EN strings, casing, and BirdDataSO metadata
    /// without mutating ScriptableObject .asset files.
    /// </summary>
    public static class Loc
    {
        private readonly struct BirdLocEntry
        {
            public readonly string EnglishName;
            public readonly string EnglishDescription;

            public BirdLocEntry(string enName, string enDesc)
            {
                EnglishName = enName;
                EnglishDescription = enDesc;
            }
        }

        private static readonly Dictionary<string, BirdLocEntry> BirdsEn =
            new Dictionary<string, BirdLocEntry>(StringComparer.OrdinalIgnoreCase)
            {
                // 6 Base Birds
                ["base_kizilgerdan"] = new BirdLocEntry(
                    "Flame Robin",
                    "High single-target fire damage (Starter Bird)"),
                ["base_kar_baykusu"] = new BirdLocEntry(
                    "Snow Owl",
                    "Piercing ice spear + Frost Zone every 4th shot (40% slow)"),
                ["base_simsek_ispinozu"] = new BirdLocEntry(
                    "Volt Finch",
                    "Anti-Air (+45% vs flying) + chain lightning to 2 targets"),
                ["base_kaya_agackakani"] = new BirdLocEntry(
                    "Stone Woodpecker",
                    "Armor Shatter: cracks heavy armored shells"),
                ["base_zehirli_sinek_kusu"] = new BirdLocEntry(
                    "Venom Hummingbird",
                    "Rapid fire + stacking true poison DoT (up to 4 stacks)"),
                ["base_gunes_turnasi"] = new BirdLocEntry(
                    "Solar Crane",
                    "Lane-wide piercing light beam + Crit Burst every 5th shot"),

                // 15 Elemental Hybrid Birds
                ["hybrid_buhar_albatrosu"] = new BirdLocEntry(
                    "Steam Phoenix",
                    "Fire + Ice: Scalding piercing frost blasts with splash damage."),
                ["hybrid_plazma_sahini"] = new BirdLocEntry(
                    "Plasma Hawk",
                    "Fire + Volt: Explosive chain lightning strikes air and ground."),
                ["hybrid_magma_akbabasi"] = new BirdLocEntry(
                    "Magma Vulture",
                    "Fire + Earth: Molten boulders shatter armor in an area."),
                ["hybrid_asit_anka"] = new BirdLocEntry(
                    "Acid Phoenix",
                    "Fire + Venom: Explosive acid cloud poisons wide groups."),
                ["hybrid_gunes_anka"] = new BirdLocEntry(
                    "Solar Phoenix",
                    "Fire + Solar: Radiant lane beam erupts in fiery AoE blasts."),
                ["hybrid_firtina_kartali"] = new BirdLocEntry(
                    "Storm Eagle",
                    "Ice + Volt: Piercing frost bolts chain lightning to flyers."),
                ["hybrid_buzul_pelikani"] = new BirdLocEntry(
                    "Glacier Pelican",
                    "Ice + Earth: Glacial boulders pierce and shatter heavy armor."),
                ["hybrid_buzul_engerek"] = new BirdLocEntry(
                    "Frost Viper",
                    "Ice + Venom: Piercing toxic icicles chill and poison foes."),
                ["hybrid_kutup_turnasi"] = new BirdLocEntry(
                    "Polar Crane",
                    "Ice + Solar: Piercing aurora beam spawns freezing Frost Zones."),
                ["hybrid_sismik_kuzgun"] = new BirdLocEntry(
                    "Seismic Raven",
                    "Volt + Earth: Tectonic lightning shatters armor and hits air."),
                ["hybrid_zehirli_sahin"] = new BirdLocEntry(
                    "Venom Hawk",
                    "Volt + Venom: High-speed toxic lightning arcs across flyers."),
                ["hybrid_yildiz_sahini"] = new BirdLocEntry(
                    "Star Hawk",
                    "Volt + Solar: Celestial beam chains anti-air lightning."),
                ["hybrid_bataklik_akbabasi"] = new BirdLocEntry(
                    "Swamp Vulture",
                    "Earth + Venom: Heavy toxic strikes break armor and melt tanks."),
                ["hybrid_gunes_akbabasi"] = new BirdLocEntry(
                    "Solar Vulture",
                    "Earth + Solar: Blazing solar beam shatters armor down the lane."),
                ["hybrid_tutulma_turnasi"] = new BirdLocEntry(
                    "Eclipse Crane",
                    "Venom + Solar: Eclipse beam inflicts stacking true poison DoT.")
            };

        public static string T(string turkish, string english)
        {
            return LocalizationManager.IsTurkish ? turkish : english;
        }

        public static string Upper(string text)
        {
            if (string.IsNullOrEmpty(text)) return string.Empty;
            return LocalizationManager.IsTurkish
                ? TurkishText.ToUpper(text)
                : text.ToUpperInvariant();
        }

        public static string GetBirdName(BirdDataSO bird)
        {
            if (bird == null) return string.Empty;
            return GetBirdNameById(bird.BirdId, bird.BirdName);
        }

        public static string GetBirdNameById(string birdId, string fallbackTurkishName)
        {
            if (LocalizationManager.IsTurkish || string.IsNullOrWhiteSpace(birdId))
            {
                return fallbackTurkishName ?? string.Empty;
            }

            return BirdsEn.TryGetValue(birdId, out BirdLocEntry entry)
                ? entry.EnglishName
                : (fallbackTurkishName ?? string.Empty);
        }

        public static string GetBirdDescription(BirdDataSO bird)
        {
            if (bird == null) return string.Empty;
            return GetBirdDescriptionById(bird.BirdId, bird.Description);
        }

        public static string GetBirdDescriptionById(string birdId, string fallbackTurkishDesc)
        {
            if (LocalizationManager.IsTurkish || string.IsNullOrWhiteSpace(birdId))
            {
                return fallbackTurkishDesc ?? string.Empty;
            }

            return BirdsEn.TryGetValue(birdId, out BirdLocEntry entry)
                ? entry.EnglishDescription
                : (fallbackTurkishDesc ?? string.Empty);
        }

        public static string GetElementTitle(string turkishTitle)
        {
            if (LocalizationManager.IsTurkish || string.IsNullOrWhiteSpace(turkishTitle))
            {
                return turkishTitle ?? string.Empty;
            }

            switch (turkishTitle.Trim().ToUpperInvariant())
            {
                case "ATEŞ":
                case "ATES": return "FIRE";
                case "BUZ": return "ICE";
                case "YILDIRIM": return "VOLT";
                case "TOPRAK": return "EARTH";
                case "ZEHİR":
                case "ZEHIR": return "VENOM";
                case "IŞIK":
                case "ISIK": return "SOLAR";
                default: return turkishTitle;
            }
        }

        public static string GetElementName(BirdElement element)
        {
            switch (element)
            {
                case BirdElement.Fire: return T("Ateş", "Fire");
                case BirdElement.Ice: return T("Buz", "Ice");
                case BirdElement.Lightning: return T("Yıldırım", "Volt");
                case BirdElement.Earth: return T("Toprak", "Earth");
                case BirdElement.Venom: return T("Zehir", "Venom");
                case BirdElement.Solar: return T("Işık", "Solar");
                default: return T("Hibrit", "Hybrid");
            }
        }

        public static string GetEraName(int eraIndex)
        {
            switch (Mathf.Clamp(eraIndex, 0, 2))
            {
                case 0: return T("Çağ 1: Çalı Yuvası", "Era 1: Bush Nest");
                case 1: return T("Çağ 2: Rünlü Meşe", "Era 2: Runic Oak");
                default: return T("Çağ 3: Gök Tapınağı", "Era 3: Sky Temple");
            }
        }
    }
}
