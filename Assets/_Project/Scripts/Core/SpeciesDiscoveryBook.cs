using System;
using System.Collections.Generic;
using AvianBastion.Data;
using UnityEngine;

namespace AvianBastion.Core
{
    /// <summary>
    /// Persists discovered bird species (Keşif Defteri) as JSON inside PlayerPrefs.
    /// </summary>
    public static class SpeciesDiscoveryBook
    {
        private const string PlayerPrefsKey = "AvianBastion_DiscoveryBook_v1";

        [Serializable]
        private class DiscoverySaveData
        {
            public List<string> discoveredBirdIds = new List<string>();
        }

        private static HashSet<string> _discoveredIds;
        private static bool _isLoaded;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCacheOnDomainLoad()
        {
            _discoveredIds = null;
            _isLoaded = false;
        }

        public static int DiscoveredCount
        {
            get
            {
                EnsureLoaded();
                return _discoveredIds.Count;
            }
        }

        public static bool IsDiscovered(BirdDataSO bird)
        {
            if (bird == null || string.IsNullOrWhiteSpace(bird.BirdId))
            {
                return false;
            }

            EnsureLoaded();
            return _discoveredIds.Contains(bird.BirdId);
        }

        /// <summary>
        /// Registers a species if not yet recorded. Saves JSON to PlayerPrefs and raises
        /// GameEvents.OnNewSpeciesDiscovered only on the first discovery.
        /// </summary>
        public static bool TryRegisterDiscovery(BirdDataSO bird)
        {
            if (bird == null || string.IsNullOrWhiteSpace(bird.BirdId))
            {
                return false;
            }

            EnsureLoaded();

            if (!_discoveredIds.Add(bird.BirdId))
            {
                return false;
            }

            Save();
            GameEvents.RaiseNewSpeciesDiscovered(bird);
            return true;
        }

        public static IReadOnlyCollection<string> GetAllDiscoveredIds()
        {
            EnsureLoaded();
            return _discoveredIds;
        }

        public static void ResetAll()
        {
            EnsureLoaded();
            _discoveredIds.Clear();
            PlayerPrefs.DeleteKey(PlayerPrefsKey);
            PlayerPrefs.Save();
        }

        private static void EnsureLoaded()
        {
            if (_isLoaded && _discoveredIds != null)
            {
                return;
            }

            _discoveredIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            string rawJson = PlayerPrefs.GetString(PlayerPrefsKey, string.Empty);
            if (!string.IsNullOrEmpty(rawJson))
            {
                try
                {
                    DiscoverySaveData data = JsonUtility.FromJson<DiscoverySaveData>(rawJson);
                    if (data != null && data.discoveredBirdIds != null)
                    {
                        foreach (string id in data.discoveredBirdIds)
                        {
                            if (!string.IsNullOrWhiteSpace(id))
                            {
                                _discoveredIds.Add(id);
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[SpeciesDiscoveryBook] Could not parse saved JSON, starting fresh. Error: {ex.Message}");
                }
            }

            _isLoaded = true;
        }

        private static void Save()
        {
            DiscoverySaveData data = new DiscoverySaveData
            {
                discoveredBirdIds = new List<string>(_discoveredIds)
            };

            string json = JsonUtility.ToJson(data);
            PlayerPrefs.SetString(PlayerPrefsKey, json);
            PlayerPrefs.Save();
        }
    }
}
