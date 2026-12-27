using System;
using System.Collections.Generic;
using UnityEngine;

namespace AvianBastion.Core
{
    /// <summary>
    /// Persists permanent meta-progression (Stage progress, Amber currency, Sacred Tree upgrades,
    /// Era evolution, and sequential Base Bird unlocks in the Aviary) as JSON inside PlayerPrefs.
    /// </summary>
    public class MetaProgressionManager : MonoBehaviour
    {
        private const string SaveKey = "AvianBastion_MetaProgress_v2";

        public const string StarterBirdId = "base_kizilgerdan";

        public readonly struct BirdUnlockDefinition
        {
            public readonly string BirdId;
            public readonly string DisplayName;
            public readonly string ElementTitle;
            public readonly int Cost;
            public readonly string ShortAbilityText;

            public BirdUnlockDefinition(string birdId, string displayName, string elementTitle, int cost, string shortAbilityText)
            {
                BirdId = birdId;
                DisplayName = displayName;
                ElementTitle = elementTitle;
                Cost = cost;
                ShortAbilityText = shortAbilityText;
            }
        }

        public static readonly BirdUnlockDefinition[] BaseBirdProgression =
        {
            new BirdUnlockDefinition("base_kizilgerdan", "Kızılgerdan", "ATEŞ", 0, "Tekil yüksek ateş hasarı (Başlangıç Kuşu)"),
            new BirdUnlockDefinition("base_kar_baykusu", "Kar Baykuşu", "BUZ", 80, "Delici buz mızrağı + her 4. atışta %40 yavaşlatan Buz Alanı"),
            new BirdUnlockDefinition("base_simsek_ispinozu", "Şimşek İspinozu", "YILDIRIM", 180, "Hava Savunması (Uçanlara +%45 bonus) + 2 hedefe yıldırım sekmesi"),
            new BirdUnlockDefinition("base_kaya_agackakani", "Kaya Ağaçkakanı", "TOPRAK", 300, "Zırh Kırma (Zırhlı kabukları parçalar)"),
            new BirdUnlockDefinition("base_zehirli_sinek_kusu", "Zehirli Sinekkuşu", "ZEHİR", 450, "Çok hızlı atış + 4 kata kadar biriken gerçek zehir hasarı (DoT)"),
            new BirdUnlockDefinition("base_gunes_turnasi", "Güneş Turnası", "IŞIK", 975, "Şerit boyunca delici ışık huzmesi + her 5 atışta Kritik Patlama")
        };

        [Serializable]
        private class MetaSaveData
        {
            public int currentStage = 1;
            public int amber = 0;
            public int treeTrunkLevel;
            public int fastHatchLevel;
            public int beehiveLevel;
            public int thornBarricadeLevel;
            public int amberCrystalLevel;
            public int windTotemLevel;
            public int eraIndex;
            public List<string> unlockedBirdIds = new List<string> { StarterBirdId };
            public List<string> selectedSquadBirdIds = new List<string> { StarterBirdId };
        }

        private static readonly string[] EraNames =
        {
            "Çağ 1: Çalı Yuvası",
            "Çağ 2: Rünlü Meşe",
            "Çağ 3: Gök Tapınağı"
        };

        private static readonly float[] EraDamageBonuses = { 0f, 0.12f, 0.24f };
        private static readonly int[] EraRequiredUpgradeTotal = { 0, 2, 5 };
        private static readonly int[] EraUpgradeCosts = { 0, 80, 160 };

        private MetaSaveData _data;

        public int CurrentStage => EnsureLoaded().currentStage;
        public int MaxUnlockedStage => EnsureLoaded().currentStage;
        public int Amber => EnsureLoaded().amber;
        public int TreeTrunkLevel => EnsureLoaded().treeTrunkLevel;
        public int FastHatchLevel => EnsureLoaded().fastHatchLevel;
        public int BeehiveLevel => EnsureLoaded().beehiveLevel;
        public int ThornBarricadeLevel => EnsureLoaded().thornBarricadeLevel;
        public int AmberCrystalLevel => EnsureLoaded().amberCrystalLevel;
        public int WindTotemLevel => EnsureLoaded().windTotemLevel;
        public int EraIndex => Mathf.Clamp(EnsureLoaded().eraIndex, 0, EraNames.Length - 1);
        public int MaxEraIndex => EraNames.Length - 1;
        public bool CanEvolveEra => EraIndex < MaxEraIndex;
        public int TotalTreeUpgradeLevels => TreeTrunkLevel + FastHatchLevel + BeehiveLevel + ThornBarricadeLevel + AmberCrystalLevel + WindTotemLevel;

        public string CurrentEraName => EraNames[EraIndex];
        public string NextEraName => CanEvolveEra ? EraNames[EraIndex + 1] : "MAKSİMUM ÇAĞ";
        public float TreeBlessingDamageBonus => Mathf.Min(0.72f, TotalTreeUpgradeLevels * 0.015f);
        public float EraStartingDamageBonus => EraDamageBonuses[EraIndex] + TreeBlessingDamageBonus;

        public const int MaxTreeTrunkLevel = 8;
        public const int MaxFastHatchLevel = 8;
        public const int MaxBeehiveLevel = 8;
        public const int MaxThornBarricadeLevel = 8;
        public const int MaxAmberCrystalLevel = 8;
        public const int MaxWindTotemLevel = 8;

        public int MaxTreeHpBonus => TreeTrunkLevel * 25;
        public float HatchRegenSpeedBonus => FastHatchLevel * 0.08f;
        public float FastHatchStartingEnergyBonus => Mathf.Min(20f, FastHatchLevel * 10f);
        public float WindTotemAttackSpeedBonus => Mathf.Min(MaxWindTotemLevel * 0.05f, WindTotemLevel * 0.05f);

        public static int CalculateTreeUpgradeCost(int baseCost, int linearStep, int lateRamp, int currentLevel)
        {
            int cost = baseCost + currentLevel * linearStep;
            if (currentLevel >= 4)
            {
                int lateTier = currentLevel - 3;
                cost += lateTier * lateTier * lateRamp;
            }
            return cost;
        }

        public int TrunkUpgradeCost => CalculateTreeUpgradeCost(40, 30, 30, TreeTrunkLevel);
        public int FastHatchUpgradeCost => CalculateTreeUpgradeCost(45, 35, 35, FastHatchLevel);
        public int BeehiveUpgradeCost => CalculateTreeUpgradeCost(50, 45, 40, BeehiveLevel);
        public int ThornBarricadeUpgradeCost => CalculateTreeUpgradeCost(55, 45, 40, ThornBarricadeLevel) * 2;
        public int AmberCrystalUpgradeCost => CalculateTreeUpgradeCost(70, 55, 45, AmberCrystalLevel);
        public int WindTotemUpgradeCost => CalculateTreeUpgradeCost(65, 50, 45, WindTotemLevel);
        public int NextEraCost => CanEvolveEra ? EraUpgradeCosts[EraIndex + 1] : 0;
        public int NextEraRequiredLevels => CanEvolveEra ? EraRequiredUpgradeTotal[EraIndex + 1] : 0;

        public bool MeetsEraLevelRequirement => CanEvolveEra && TotalTreeUpgradeLevels >= NextEraRequiredLevels;

        public int UnlockedBaseBirdCount
        {
            get
            {
                MetaSaveData d = EnsureLoaded();
                int count = 0;
                for (int i = 0; i < BaseBirdProgression.Length; i++)
                {
                    if (IsBirdUnlocked(BaseBirdProgression[i].BirdId))
                    {
                        count++;
                    }
                }
                return Mathf.Max(1, count);
            }
        }

        public bool IsBirdUnlocked(string birdId)
        {
            if (string.IsNullOrWhiteSpace(birdId))
            {
                return false;
            }

            if (string.Equals(birdId, StarterBirdId, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            MetaSaveData d = EnsureLoaded();
            if (d.unlockedBirdIds == null)
            {
                return false;
            }

            for (int i = 0; i < d.unlockedBirdIds.Count; i++)
            {
                if (string.Equals(d.unlockedBirdIds[i], birdId, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        public int GetBirdUnlockOrderIndex(string birdId)
        {
            for (int i = 0; i < BaseBirdProgression.Length; i++)
            {
                if (string.Equals(BaseBirdProgression[i].BirdId, birdId, StringComparison.OrdinalIgnoreCase))
                {
                    return i;
                }
            }

            return -1;
        }

        public int GetBirdUnlockCost(string birdId)
        {
            int idx = GetBirdUnlockOrderIndex(birdId);
            return idx >= 0 ? BaseBirdProgression[idx].Cost : 0;
        }

        public bool IsNextSequentialUnlock(string birdId)
        {
            int idx = GetBirdUnlockOrderIndex(birdId);
            if (idx <= 0 || IsBirdUnlocked(birdId))
            {
                return false;
            }

            // Every previous bird in sequence must already be unlocked
            return IsBirdUnlocked(BaseBirdProgression[idx - 1].BirdId);
        }

        public bool CanUnlockBird(string birdId)
        {
            if (!IsNextSequentialUnlock(birdId))
            {
                return false;
            }

            int cost = GetBirdUnlockCost(birdId);
            return Amber >= cost;
        }

        public const int MaxSquadBirds = 2;

        public IReadOnlyList<string> SelectedSquadBirdIds
        {
            get
            {
                MetaSaveData d = EnsureLoaded();
                SanitizeSelectedSquad(d);
                return d.selectedSquadBirdIds;
            }
        }

        public bool IsBirdInSquad(string birdId)
        {
            if (string.IsNullOrWhiteSpace(birdId)) return false;
            IReadOnlyList<string> squad = SelectedSquadBirdIds;
            for (int i = 0; i < squad.Count; i++)
            {
                if (string.Equals(squad[i], birdId, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        public int GetSquadSlotNumber(string birdId)
        {
            if (string.IsNullOrWhiteSpace(birdId)) return 0;
            IReadOnlyList<string> squad = SelectedSquadBirdIds;
            for (int i = 0; i < squad.Count; i++)
            {
                if (string.Equals(squad[i], birdId, StringComparison.OrdinalIgnoreCase))
                {
                    return i + 1;
                }
            }

            return 0;
        }

        /// <summary>
        /// Toggles an unlocked base bird in/out of the active 2-bird tactical match squad.
        /// If 2 birds are already selected and a 3rd unlocked bird is tapped, replaces slot #2 smoothly.
        /// </summary>
        public bool TryToggleSquadBird(string birdId)
        {
            if (!IsBirdUnlocked(birdId))
            {
                return false;
            }

            MetaSaveData d = EnsureLoaded();
            SanitizeSelectedSquad(d);

            int existingIdx = -1;
            for (int i = 0; i < d.selectedSquadBirdIds.Count; i++)
            {
                if (string.Equals(d.selectedSquadBirdIds[i], birdId, StringComparison.OrdinalIgnoreCase))
                {
                    existingIdx = i;
                    break;
                }
            }

            if (existingIdx >= 0)
            {
                if (d.selectedSquadBirdIds.Count <= 1)
                {
                    return false; // Always keep at least 1 bird selected
                }

                d.selectedSquadBirdIds.RemoveAt(existingIdx);
            }
            else
            {
                if (d.selectedSquadBirdIds.Count < MaxSquadBirds)
                {
                    d.selectedSquadBirdIds.Add(birdId);
                }
                else
                {
                    // Smooth tactical swap: keep slot #1, replace slot #2 with newly tapped bird
                    d.selectedSquadBirdIds[1] = birdId;
                }
            }

            SanitizeSelectedSquad(d);
            SaveAndNotify();
            return true;
        }

        public void SetSquadLoadout(string firstBirdId, string secondBirdId = null)
        {
            MetaSaveData d = EnsureLoaded();
            d.selectedSquadBirdIds = new List<string>();
            if (!string.IsNullOrWhiteSpace(firstBirdId) && IsBirdUnlocked(firstBirdId))
            {
                d.selectedSquadBirdIds.Add(firstBirdId);
            }

            if (!string.IsNullOrWhiteSpace(secondBirdId)
                && IsBirdUnlocked(secondBirdId)
                && !string.Equals(firstBirdId, secondBirdId, StringComparison.OrdinalIgnoreCase))
            {
                d.selectedSquadBirdIds.Add(secondBirdId);
            }

            SanitizeSelectedSquad(d);
            SaveAndNotify();
        }

        public bool TryUnlockBird(string birdId)
        {
            if (!CanUnlockBird(birdId))
            {
                return false;
            }

            int cost = GetBirdUnlockCost(birdId);
            MetaSaveData d = EnsureLoaded();
            d.amber -= cost;
            if (d.unlockedBirdIds == null)
            {
                d.unlockedBirdIds = new List<string> { StarterBirdId };
            }

            d.unlockedBirdIds.Add(birdId);

            // Auto-equip newly unlocked bird if the player only had 1 bird in their squad so far!
            SanitizeSelectedSquad(d);
            if (d.selectedSquadBirdIds.Count < MaxSquadBirds && !IsBirdInSquad(birdId))
            {
                d.selectedSquadBirdIds.Add(birdId);
            }

            SoundManager.PlayUnlockChime();
            SaveAndNotify();
            return true;
        }

        private void Awake()
        {
            EnsureLoaded();
        }

        public void AddAmber(int amount)
        {
            if (amount <= 0)
            {
                return;
            }

            EnsureLoaded().amber += amount;
            SaveAndNotify();
        }

        public void AdvanceStage()
        {
            EnsureLoaded().currentStage = Mathf.Max(1, EnsureLoaded().currentStage + 1);
            SaveAndNotify();
        }

        public void RecordStageCompleted(int completedStage)
        {
            MetaSaveData d = EnsureLoaded();
            int nextUnlocked = Mathf.Max(1, completedStage + 1);
            if (nextUnlocked > d.currentStage)
            {
                d.currentStage = nextUnlocked;
                SaveAndNotify();
            }
        }

        public bool TryBuyTreeTrunkUpgrade()
        {
            if (TreeTrunkLevel >= MaxTreeTrunkLevel)
            {
                return false;
            }

            int cost = TrunkUpgradeCost;
            if (Amber < cost)
            {
                return false;
            }

            _data.amber -= cost;
            _data.treeTrunkLevel++;
            SaveAndNotify();
            return true;
        }

        public bool TryBuyFastHatchUpgrade()
        {
            if (FastHatchLevel >= MaxFastHatchLevel)
            {
                return false;
            }

            int cost = FastHatchUpgradeCost;
            if (Amber < cost)
            {
                return false;
            }

            _data.amber -= cost;
            _data.fastHatchLevel++;
            SaveAndNotify();
            return true;
        }

        public bool TryBuyBeehiveUpgrade()
        {
            if (BeehiveLevel >= MaxBeehiveLevel)
            {
                return false;
            }

            int cost = BeehiveUpgradeCost;
            if (Amber < cost)
            {
                return false;
            }

            _data.amber -= cost;
            _data.beehiveLevel++;
            SaveAndNotify();
            return true;
        }

        public bool TryBuyThornBarricadeUpgrade()
        {
            if (ThornBarricadeLevel >= MaxThornBarricadeLevel)
            {
                return false;
            }

            int cost = ThornBarricadeUpgradeCost;
            if (Amber < cost)
            {
                return false;
            }

            _data.amber -= cost;
            _data.thornBarricadeLevel++;
            SaveAndNotify();
            return true;
        }

        public bool TryBuyAmberCrystalUpgrade()
        {
            if (AmberCrystalLevel >= MaxAmberCrystalLevel)
            {
                return false;
            }

            int cost = AmberCrystalUpgradeCost;
            if (Amber < cost)
            {
                return false;
            }

            _data.amber -= cost;
            _data.amberCrystalLevel++;
            SaveAndNotify();
            return true;
        }

        public bool TryBuyWindTotemUpgrade()
        {
            if (WindTotemLevel >= MaxWindTotemLevel)
            {
                return false;
            }

            int cost = WindTotemUpgradeCost;
            if (Amber < cost)
            {
                return false;
            }

            _data.amber -= cost;
            _data.windTotemLevel++;
            SaveAndNotify();
            return true;
        }

        public bool TryEvolveEra()
        {
            if (!CanEvolveEra || !MeetsEraLevelRequirement)
            {
                return false;
            }

            int cost = NextEraCost;
            if (Amber < cost)
            {
                return false;
            }

            _data.amber -= cost;
            _data.eraIndex = Mathf.Min(MaxEraIndex, _data.eraIndex + 1);
            SaveAndNotify();
            return true;
        }

        public void ResetAllMetaProgress()
        {
            PersistentStorage.DeleteKey(SaveKey);
            PersistentStorage.DeleteKey(SpeciesDiscoveryBook.PlayerPrefsKey);
            PersistentStorage.DeleteKey(LocalizationManager.LanguagePrefsKey);
            PersistentStorage.DeleteKey(SoundManager.MutePrefsKey);
            PersistentStorage.DeleteKey("AvianBastion_TutCombat_v1");
            PersistentStorage.DeleteKey("AvianBastion_TutHub_v1");
            PlayerPrefs.DeleteAll();
            PlayerPrefs.Save();
            SpeciesDiscoveryBook.ResetAll();
            _data = new MetaSaveData();
            GameEvents.RaiseMetaProgressChanged();
        }

        private MetaSaveData EnsureLoaded()
        {
            if (_data != null)
            {
                return _data;
            }

            string json = PersistentStorage.GetStringWithSource(SaveKey, string.Empty, out string loadSource);
            if (!string.IsNullOrEmpty(json))
            {
                try
                {
                    _data = JsonUtility.FromJson<MetaSaveData>(json);
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[MetaProgressionManager] Failed to load JSON, creating default. {ex.Message}");
                }
            }

            if (_data == null)
            {
                _data = new MetaSaveData();
                loadSource = "default";
            }

            _data.currentStage = Mathf.Max(1, _data.currentStage);
            _data.amber = Mathf.Max(0, _data.amber);
            _data.eraIndex = Mathf.Clamp(_data.eraIndex, 0, MaxEraIndex);
            if (_data.unlockedBirdIds == null)
            {
                _data.unlockedBirdIds = new List<string>();
            }

            bool hasStarter = false;
            for (int i = 0; i < _data.unlockedBirdIds.Count; i++)
            {
                if (string.Equals(_data.unlockedBirdIds[i], StarterBirdId, StringComparison.OrdinalIgnoreCase))
                {
                    hasStarter = true;
                    break;
                }
            }

            if (!hasStarter)
            {
                _data.unlockedBirdIds.Insert(0, StarterBirdId);
            }

            SanitizeSelectedSquad(_data);
            Debug.Log($"[PersistentStorage] Loaded stage={_data.currentStage} amber={_data.amber} source={loadSource}");
            return _data;
        }

        private void SanitizeSelectedSquad(MetaSaveData d)
        {
            if (d == null) return;
            if (d.selectedSquadBirdIds == null)
            {
                d.selectedSquadBirdIds = new List<string>();
            }

            List<string> cleaned = new List<string>(MaxSquadBirds);
            for (int i = 0; i < d.selectedSquadBirdIds.Count && cleaned.Count < MaxSquadBirds; i++)
            {
                string id = d.selectedSquadBirdIds[i];
                if (string.IsNullOrWhiteSpace(id)) continue;

                bool unlocked = string.Equals(id, StarterBirdId, StringComparison.OrdinalIgnoreCase);
                if (!unlocked && d.unlockedBirdIds != null)
                {
                    for (int j = 0; j < d.unlockedBirdIds.Count; j++)
                    {
                        if (string.Equals(d.unlockedBirdIds[j], id, StringComparison.OrdinalIgnoreCase))
                        {
                            unlocked = true;
                            break;
                        }
                    }
                }

                if (!unlocked) continue;

                bool duplicate = false;
                for (int k = 0; k < cleaned.Count; k++)
                {
                    if (string.Equals(cleaned[k], id, StringComparison.OrdinalIgnoreCase))
                    {
                        duplicate = true;
                        break;
                    }
                }

                if (!duplicate)
                {
                    cleaned.Add(id);
                }
            }

            if (cleaned.Count == 0)
            {
                cleaned.Add(StarterBirdId);
            }

            d.selectedSquadBirdIds = cleaned;
        }

        private void SaveAndNotify()
        {
            string json = JsonUtility.ToJson(_data);
            PersistentStorage.SetString(SaveKey, json);
            GameEvents.RaiseMetaProgressChanged();
        }
    }
}
