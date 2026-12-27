using System.Globalization;
#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif
using UnityEngine;

namespace AvianBastion.Core
{
    /// <summary>
    /// Unified persistent key-value storage.
    /// On WebGL builds, writes synchronously to both window.localStorage (origin-scoped,
    /// survives page reload and itch.io build ID updates) and Unity PlayerPrefs, and
    /// transparently migrates existing PlayerPrefs saves into localStorage on read.
    /// On Editor and non-WebGL platforms, delegates directly to PlayerPrefs.
    /// </summary>
    public static class PersistentStorage
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")]
        private static extern string AB_StorageGet(string key);

        [DllImport("__Internal")]
        private static extern void AB_StorageSet(string key, string value);

        [DllImport("__Internal")]
        private static extern void AB_StorageRemove(string key);

        [DllImport("__Internal")]
        private static extern int AB_StorageHasKey(string key);
#endif

        public static string GetString(string key, string defaultValue = "")
        {
            return GetStringWithSource(key, defaultValue, out _);
        }

        public static string GetStringWithSource(string key, string defaultValue, out string source)
        {
            if (string.IsNullOrEmpty(key))
            {
                source = "default";
                return defaultValue;
            }

#if UNITY_WEBGL && !UNITY_EDITOR
            string localVal = AB_StorageGet(key);
            if (!string.IsNullOrEmpty(localVal))
            {
                source = "localStorage";
                return localVal;
            }

            string prefsVal = PlayerPrefs.GetString(key, string.Empty);
            if (!string.IsNullOrEmpty(prefsVal))
            {
                AB_StorageSet(key, prefsVal);
                source = "PlayerPrefs";
                return prefsVal;
            }

            source = "default";
            return defaultValue;
#else
            string prefsVal = PlayerPrefs.GetString(key, string.Empty);
            if (!string.IsNullOrEmpty(prefsVal))
            {
                source = "PlayerPrefs";
                return prefsVal;
            }

            source = "default";
            return defaultValue;
#endif
        }

        public static void SetString(string key, string value)
        {
            if (string.IsNullOrEmpty(key))
            {
                return;
            }

            string safeValue = value ?? string.Empty;
#if UNITY_WEBGL && !UNITY_EDITOR
            AB_StorageSet(key, safeValue);
#endif
            PlayerPrefs.SetString(key, safeValue);
            PlayerPrefs.Save();
        }

        public static int GetInt(string key, int defaultValue = 0)
        {
            if (string.IsNullOrEmpty(key))
            {
                return defaultValue;
            }

#if UNITY_WEBGL && !UNITY_EDITOR
            string localVal = AB_StorageGet(key);
            if (!string.IsNullOrEmpty(localVal)
                && int.TryParse(localVal, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed))
            {
                return parsed;
            }

            if (PlayerPrefs.HasKey(key))
            {
                int prefsVal = PlayerPrefs.GetInt(key, defaultValue);
                AB_StorageSet(key, prefsVal.ToString(CultureInfo.InvariantCulture));
                return prefsVal;
            }

            return defaultValue;
#else
            return PlayerPrefs.GetInt(key, defaultValue);
#endif
        }

        public static void SetInt(string key, int value)
        {
            if (string.IsNullOrEmpty(key))
            {
                return;
            }

#if UNITY_WEBGL && !UNITY_EDITOR
            AB_StorageSet(key, value.ToString(CultureInfo.InvariantCulture));
#endif
            PlayerPrefs.SetInt(key, value);
            PlayerPrefs.Save();
        }

        public static bool HasKey(string key)
        {
            if (string.IsNullOrEmpty(key))
            {
                return false;
            }

#if UNITY_WEBGL && !UNITY_EDITOR
            return AB_StorageHasKey(key) != 0 || PlayerPrefs.HasKey(key);
#else
            return PlayerPrefs.HasKey(key);
#endif
        }

        public static void DeleteKey(string key)
        {
            if (string.IsNullOrEmpty(key))
            {
                return;
            }

#if UNITY_WEBGL && !UNITY_EDITOR
            AB_StorageRemove(key);
#endif
            PlayerPrefs.DeleteKey(key);
            PlayerPrefs.Save();
        }
    }
}
