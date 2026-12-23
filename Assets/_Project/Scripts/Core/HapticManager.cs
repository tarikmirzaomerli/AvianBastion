using System;
using System.Runtime.InteropServices;
using UnityEngine;

namespace AvianBastion.Core
{
    /// <summary>
    /// Cross-platform lightweight haptic feedback for WebGL mobile browsers (navigator.vibrate)
    /// and Android (VibrationEffect), with safe no-op on PC/Editor, mute awareness, and 60ms anti-spam cooldown.
    /// </summary>
    public static class HapticManager
    {
        private const float CooldownSeconds = 0.060f;
        private static float _lastVibrateTime = -1f;

#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")]
        private static extern void VibrateMs(int ms);

        [DllImport("__Internal")]
        private static extern void VibratePattern(int firstMs, int pauseMs, int secondMs);
#endif

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            _lastVibrateTime = -1f;
        }

        /// <summary>18ms light tap — Bird merge (LevelUp).</summary>
        public static void Light()
        {
            TriggerOneShot(18);
        }

        /// <summary>35ms medium tap — Hybrid creation, thorn stun, boss freeze.</summary>
        public static void Medium()
        {
            TriggerOneShot(35);
        }

        /// <summary>60ms heavy pulse — Sacred Tree damage, boss hit, defeat.</summary>
        public static void Heavy()
        {
            TriggerOneShot(60);
        }

        /// <summary>Double tap pattern — Stage victory.</summary>
        public static void Success()
        {
            if (!CanVibrate())
            {
                return;
            }

            _lastVibrateTime = Time.realtimeSinceStartup;

#if UNITY_WEBGL && !UNITY_EDITOR
            VibratePattern(24, 55, 42);
#elif UNITY_ANDROID && !UNITY_EDITOR
            TriggerAndroidPattern(new long[] { 0, 24, 55, 42 });
#endif
        }

        private static void TriggerOneShot(int milliseconds)
        {
            if (milliseconds <= 0 || !CanVibrate())
            {
                return;
            }

            _lastVibrateTime = Time.realtimeSinceStartup;

#if UNITY_WEBGL && !UNITY_EDITOR
            VibrateMs(milliseconds);
#elif UNITY_ANDROID && !UNITY_EDITOR
            TriggerAndroidOneShot(milliseconds);
#endif
        }

        private static bool CanVibrate()
        {
            if (SoundManager.Instance != null && SoundManager.Instance.IsMuted)
            {
                return false;
            }

            float now = Time.realtimeSinceStartup;
            if (_lastVibrateTime >= 0f && (now - _lastVibrateTime) < CooldownSeconds)
            {
                return false;
            }

            return true;
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        private static void TriggerAndroidOneShot(int milliseconds)
        {
            try
            {
                using (AndroidJavaClass unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (AndroidJavaObject activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
                using (AndroidJavaObject vibrator = activity?.Call<AndroidJavaObject>("getSystemService", "vibrator"))
                {
                    if (vibrator == null) return;

                    using (AndroidJavaClass version = new AndroidJavaClass("android.os.Build$VERSION"))
                    {
                        int sdkInt = version.GetStatic<int>("SDK_INT");
                        if (sdkInt >= 26)
                        {
                            using (AndroidJavaClass effectClass = new AndroidJavaClass("android.os.VibrationEffect"))
                            using (AndroidJavaObject effect = effectClass.CallStatic<AndroidJavaObject>("createOneShot", (long)milliseconds, -1))
                            {
                                vibrator.Call("vibrate", effect);
                            }
                        }
                        else
                        {
                            vibrator.Call("vibrate", (long)milliseconds);
                        }
                    }
                }
            }
            catch (Exception)
            {
                // Ignore unsupported devices or missing VIBRATE permission
            }
        }

        private static void TriggerAndroidPattern(long[] timings)
        {
            try
            {
                using (AndroidJavaClass unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (AndroidJavaObject activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
                using (AndroidJavaObject vibrator = activity?.Call<AndroidJavaObject>("getSystemService", "vibrator"))
                {
                    if (vibrator == null) return;

                    using (AndroidJavaClass version = new AndroidJavaClass("android.os.Build$VERSION"))
                    {
                        int sdkInt = version.GetStatic<int>("SDK_INT");
                        if (sdkInt >= 26)
                        {
                            using (AndroidJavaClass effectClass = new AndroidJavaClass("android.os.VibrationEffect"))
                            using (AndroidJavaObject effect = effectClass.CallStatic<AndroidJavaObject>("createWaveform", timings, -1))
                            {
                                vibrator.Call("vibrate", effect);
                            }
                        }
                        else
                        {
                            vibrator.Call("vibrate", timings, -1);
                        }
                    }
                }
            }
            catch (Exception)
            {
                // Ignore unsupported devices or missing VIBRATE permission
            }
        }
#endif
    }
}
