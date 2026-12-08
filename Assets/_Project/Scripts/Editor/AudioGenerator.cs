using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace AvianBastion.EditorTools
{
    public struct ProceduralAudioBundle
    {
        public AudioClip FireHit;
        public AudioClip IceHit;
        public AudioClip LightningHit;
        public AudioClip EarthHit;
        public AudioClip VenomHit;
        public AudioClip SolarBeam;
        public AudioClip Split;
        public AudioClip HornetBuzz;
        public AudioClip Spike;
        public AudioClip Chant;
        public AudioClip FrostBreath;
        public AudioClip SporeCloud;
        public AudioClip BatScreech;
        public AudioClip BeeBuzz;
        public AudioClip ThornHit;
        public AudioClip CrystalZap;
        public AudioClip Hatch;
        public AudioClip Merge;
        public AudioClip NewSpecies;
        public AudioClip LevelUp;
        public AudioClip BaseDamage;
        public AudioClip ButtonClick;
        public AudioClip BgmForestLoop;
    }

    /// <summary>
    /// Procedural C# mathematical waveform synthesizer generating real 16-bit PCM .wav
    /// sound effects and a seamless pentatonic woodland BGM loop under Assets/_Project/Audio/.
    /// </summary>
    public static class AudioGenerator
    {
        public const string AudioFolder = "Assets/_Project/Audio";

        public const string FireHitPath = AudioFolder + "/SFX_FireHit.wav";
        public const string IceHitPath = AudioFolder + "/SFX_IceHit.wav";
        public const string LightningHitPath = AudioFolder + "/SFX_LightningHit.wav";
        public const string EarthHitPath = AudioFolder + "/SFX_EarthHit.wav";
        public const string VenomHitPath = AudioFolder + "/SFX_VenomHit.wav";
        public const string SolarBeamPath = AudioFolder + "/SFX_SolarBeam.wav";
        public const string SplitPath = AudioFolder + "/SFX_Split.wav";
        public const string HornetBuzzPath = AudioFolder + "/SFX_HornetBuzz.wav";
        public const string SpikePath = AudioFolder + "/SFX_Spike.wav";
        public const string ChantPath = AudioFolder + "/SFX_Chant.wav";
        public const string FrostBreathPath = AudioFolder + "/SFX_FrostBreath.wav";
        public const string SporeCloudPath = AudioFolder + "/SFX_SporeCloud.wav";
        public const string BatScreechPath = AudioFolder + "/SFX_BatScreech.wav";
        public const string BeeBuzzPath = AudioFolder + "/SFX_BeeBuzz.wav";
        public const string ThornHitPath = AudioFolder + "/SFX_ThornHit.wav";
        public const string CrystalZapPath = AudioFolder + "/SFX_CrystalZap.wav";
        public const string HatchPath = AudioFolder + "/SFX_Hatch.wav";
        public const string MergePath = AudioFolder + "/SFX_Merge.wav";
        public const string NewSpeciesPath = AudioFolder + "/SFX_NewSpecies.wav";
        public const string LevelUpPath = AudioFolder + "/SFX_LevelUp.wav";
        public const string BaseDamagePath = AudioFolder + "/SFX_BaseDamage.wav";
        public const string ButtonClickPath = AudioFolder + "/SFX_ButtonClick.wav";
        public const string BgmForestLoopPath = AudioFolder + "/BGM_ForestLoop.wav";

        private const int SampleRate = 44100;
        private const float TwoPi = Mathf.PI * 2f;

        [MenuItem("AvianBastion/Generate Procedural Audio")]
        public static void GenerateProceduralAudioMenu()
        {
            ProceduralAudioBundle bundle = GenerateAndLoadAll();
            int loadedCount =
                (bundle.FireHit != null ? 1 : 0) +
                (bundle.IceHit != null ? 1 : 0) +
                (bundle.LightningHit != null ? 1 : 0) +
                (bundle.EarthHit != null ? 1 : 0) +
                (bundle.VenomHit != null ? 1 : 0) +
                (bundle.SolarBeam != null ? 1 : 0) +
                (bundle.Split != null ? 1 : 0) +
                (bundle.HornetBuzz != null ? 1 : 0) +
                (bundle.Spike != null ? 1 : 0) +
                (bundle.Chant != null ? 1 : 0) +
                (bundle.FrostBreath != null ? 1 : 0) +
                (bundle.SporeCloud != null ? 1 : 0) +
                (bundle.BatScreech != null ? 1 : 0) +
                (bundle.BeeBuzz != null ? 1 : 0) +
                (bundle.ThornHit != null ? 1 : 0) +
                (bundle.CrystalZap != null ? 1 : 0) +
                (bundle.Hatch != null ? 1 : 0) +
                (bundle.Merge != null ? 1 : 0) +
                (bundle.NewSpecies != null ? 1 : 0) +
                (bundle.LevelUp != null ? 1 : 0) +
                (bundle.BaseDamage != null ? 1 : 0) +
                (bundle.ButtonClick != null ? 1 : 0) +
                (bundle.BgmForestLoop != null ? 1 : 0);

            Debug.Log($"[AudioGenerator] {loadedCount}/23 prosedürel .wav ses dosyası Assets/_Project/Audio/ altına üretildi ve yüklendi.");
        }

        public static ProceduralAudioBundle GenerateAndLoadAll()
        {
            if (!Directory.Exists(AudioFolder))
            {
                Directory.CreateDirectory(AudioFolder);
            }

            WriteWavFile(FireHitPath, SynthesizeFireHit());
            WriteWavFile(IceHitPath, SynthesizeIceHit());
            WriteWavFile(LightningHitPath, SynthesizeLightningHit());
            WriteWavFile(EarthHitPath, SynthesizeEarthHit());
            WriteWavFile(VenomHitPath, SynthesizeVenomHit());
            WriteWavFile(SolarBeamPath, SynthesizeSolarBeam());
            WriteWavFile(SplitPath, SynthesizeSplit());
            WriteWavFile(HornetBuzzPath, SynthesizeHornetBuzz());
            WriteWavFile(SpikePath, SynthesizeSpike());
            WriteWavFile(ChantPath, SynthesizeChant());
            WriteWavFile(FrostBreathPath, SynthesizeFrostBreath());
            WriteWavFile(SporeCloudPath, SynthesizeSporeCloud());
            WriteWavFile(BatScreechPath, SynthesizeBatScreech());
            WriteWavFile(BeeBuzzPath, SynthesizeBeeBuzz());
            WriteWavFile(ThornHitPath, SynthesizeThornHit());
            WriteWavFile(CrystalZapPath, SynthesizeCrystalZap());
            WriteWavFile(HatchPath, SynthesizeHatch());
            WriteWavFile(MergePath, SynthesizeMerge());
            WriteWavFile(NewSpeciesPath, SynthesizeNewSpecies());
            WriteWavFile(LevelUpPath, SynthesizeLevelUp());
            WriteWavFile(BaseDamagePath, SynthesizeBaseDamage());
            WriteWavFile(ButtonClickPath, SynthesizeButtonClick());
            WriteWavFile(BgmForestLoopPath, SynthesizeForestBgmLoop());

            AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);

            ConfigureAudioImporter(FireHitPath, isBgm: false);
            ConfigureAudioImporter(IceHitPath, isBgm: false);
            ConfigureAudioImporter(LightningHitPath, isBgm: false);
            ConfigureAudioImporter(EarthHitPath, isBgm: false);
            ConfigureAudioImporter(VenomHitPath, isBgm: false);
            ConfigureAudioImporter(SolarBeamPath, isBgm: false);
            ConfigureAudioImporter(SplitPath, isBgm: false);
            ConfigureAudioImporter(HornetBuzzPath, isBgm: false);
            ConfigureAudioImporter(SpikePath, isBgm: false);
            ConfigureAudioImporter(ChantPath, isBgm: false);
            ConfigureAudioImporter(FrostBreathPath, isBgm: false);
            ConfigureAudioImporter(SporeCloudPath, isBgm: false);
            ConfigureAudioImporter(BatScreechPath, isBgm: false);
            ConfigureAudioImporter(BeeBuzzPath, isBgm: false);
            ConfigureAudioImporter(ThornHitPath, isBgm: false);
            ConfigureAudioImporter(CrystalZapPath, isBgm: false);
            ConfigureAudioImporter(HatchPath, isBgm: false);
            ConfigureAudioImporter(MergePath, isBgm: false);
            ConfigureAudioImporter(NewSpeciesPath, isBgm: false);
            ConfigureAudioImporter(LevelUpPath, isBgm: false);
            ConfigureAudioImporter(BaseDamagePath, isBgm: false);
            ConfigureAudioImporter(ButtonClickPath, isBgm: false);
            ConfigureAudioImporter(BgmForestLoopPath, isBgm: true);

            return new ProceduralAudioBundle
            {
                FireHit = AssetDatabase.LoadAssetAtPath<AudioClip>(FireHitPath),
                IceHit = AssetDatabase.LoadAssetAtPath<AudioClip>(IceHitPath),
                LightningHit = AssetDatabase.LoadAssetAtPath<AudioClip>(LightningHitPath),
                EarthHit = AssetDatabase.LoadAssetAtPath<AudioClip>(EarthHitPath),
                VenomHit = AssetDatabase.LoadAssetAtPath<AudioClip>(VenomHitPath),
                SolarBeam = AssetDatabase.LoadAssetAtPath<AudioClip>(SolarBeamPath),
                Split = AssetDatabase.LoadAssetAtPath<AudioClip>(SplitPath),
                HornetBuzz = AssetDatabase.LoadAssetAtPath<AudioClip>(HornetBuzzPath),
                Spike = AssetDatabase.LoadAssetAtPath<AudioClip>(SpikePath),
                Chant = AssetDatabase.LoadAssetAtPath<AudioClip>(ChantPath),
                FrostBreath = AssetDatabase.LoadAssetAtPath<AudioClip>(FrostBreathPath),
                SporeCloud = AssetDatabase.LoadAssetAtPath<AudioClip>(SporeCloudPath),
                BatScreech = AssetDatabase.LoadAssetAtPath<AudioClip>(BatScreechPath),
                BeeBuzz = AssetDatabase.LoadAssetAtPath<AudioClip>(BeeBuzzPath),
                ThornHit = AssetDatabase.LoadAssetAtPath<AudioClip>(ThornHitPath),
                CrystalZap = AssetDatabase.LoadAssetAtPath<AudioClip>(CrystalZapPath),
                Hatch = AssetDatabase.LoadAssetAtPath<AudioClip>(HatchPath),
                Merge = AssetDatabase.LoadAssetAtPath<AudioClip>(MergePath),
                NewSpecies = AssetDatabase.LoadAssetAtPath<AudioClip>(NewSpeciesPath),
                LevelUp = AssetDatabase.LoadAssetAtPath<AudioClip>(LevelUpPath),
                BaseDamage = AssetDatabase.LoadAssetAtPath<AudioClip>(BaseDamagePath),
                ButtonClick = AssetDatabase.LoadAssetAtPath<AudioClip>(ButtonClickPath),
                BgmForestLoop = AssetDatabase.LoadAssetAtPath<AudioClip>(BgmForestLoopPath)
            };
        }

        // ---------------------------------------------------------------------
        // 1. SFX_FireHit: Punchy low-end BOOM thump + crackling filtered flame
        // ---------------------------------------------------------------------
        private static float[] SynthesizeFireHit()
        {
            float duration = 0.28f;
            int count = Mathf.RoundToInt(duration * SampleRate);
            float[] samples = new float[count];
            System.Random rng = new System.Random(101);

            float phase = 0f;
            float lpNoise = 0f;
            float prevNoise = 0f;

            for (int i = 0; i < count; i++)
            {
                float t = (float)i / SampleRate;
                float u = t / duration;

                // Pitch-dropping explosion punch (185 Hz -> 42 Hz)
                float freq = 42f + 143f * Mathf.Exp(-t * 22f);
                phase += TwoPi * freq / SampleRate;
                float boomEnv = Adsr(t, 0.003f, 0.07f, 0.15f, 0.19f, duration);
                float boom = (Mathf.Sin(phase) * 0.80f + TriangleWave(phase * 0.5f) * 0.35f) * boomEnv;

                // Filtered flame whoosh & crackle
                float raw = (float)(rng.NextDouble() * 2.0 - 1.0);
                lpNoise = lpNoise + 0.18f * (raw - lpNoise);
                float bpNoise = lpNoise - prevNoise * 0.65f;
                prevNoise = lpNoise;

                float flameEnv = Adsr(t, 0.004f, 0.05f, 0.30f, 0.20f, duration);
                float crackle = (raw > 0.90f ? raw * 0.45f : 0f) * Mathf.Exp(-t * 14f);
                float fire = (bpNoise * 1.15f + crackle) * flameEnv;

                float mixed = (boom * 0.92f + fire * 0.52f) * (1f - u * 0.15f);
                samples[i] = SoftClip(mixed * 1.25f);
            }

            ApplyFadeOut(samples, 0.015f);
            Normalize(samples, 0.92f);
            return samples;
        }

        // ---------------------------------------------------------------------
        // 2. SFX_IceHit: High-frequency crystalline ice crackle (CRACK!)
        // ---------------------------------------------------------------------
        private static float[] SynthesizeIceHit()
        {
            float duration = 0.24f;
            int count = Mathf.RoundToInt(duration * SampleRate);
            float[] samples = new float[count];
            System.Random rng = new System.Random(202);

            float prevRaw = 0f;
            float[] crystalFreqs = { 2480f, 3690f, 4920f, 6410f };
            float[] crystalWeights = { 0.45f, 0.38f, 0.28f, 0.18f };

            for (int i = 0; i < count; i++)
            {
                float t = (float)i / SampleRate;

                // Crystalline inharmonic bell shimmer
                float shimmer = 0f;
                for (int k = 0; k < crystalFreqs.Length; k++)
                {
                    float decay = Mathf.Exp(-t * (16f + k * 6f));
                    shimmer += Mathf.Sin(TwoPi * crystalFreqs[k] * t) * crystalWeights[k] * decay;
                }

                // Dual sharp ice-fracture high-pass clicks (t=0 and t=0.028s)
                float raw = (float)(rng.NextDouble() * 2.0 - 1.0);
                float hpNoise = raw - prevRaw;
                prevRaw = raw;

                float crack1 = Mathf.Exp(-t * 95f);
                float crack2 = t >= 0.026f ? Mathf.Exp(-(t - 0.026f) * 80f) * 0.85f : 0f;
                float crackNoise = hpNoise * (crack1 + crack2) * 0.65f;

                float attack = Mathf.Clamp01(t / 0.002f);
                samples[i] = SoftClip((shimmer * 0.85f + crackNoise) * attack);
            }

            ApplyFadeOut(samples, 0.015f);
            Normalize(samples, 0.88f);
            return samples;
        }

        // ---------------------------------------------------------------------
        // 3. SFX_LightningHit: Fast pitch-swept electric zap (ZAP!)
        // ---------------------------------------------------------------------
        private static float[] SynthesizeLightningHit()
        {
            float duration = 0.22f;
            int count = Mathf.RoundToInt(duration * SampleRate);
            float[] samples = new float[count];
            System.Random rng = new System.Random(303);

            float phase = 0f;
            float prevRaw = 0f;

            for (int i = 0; i < count; i++)
            {
                float t = (float)i / SampleRate;

                // Rapid erratic downward frequency chirp modulated by 85 Hz FM
                float baseFreq = 380f + 2450f * Mathf.Exp(-t * 24f);
                float fm = Mathf.Sin(TwoPi * 88f * t) * 420f * Mathf.Exp(-t * 8f);
                float freq = Mathf.Max(140f, baseFreq + fm);

                phase += TwoPi * freq / SampleRate;
                float zapWave = SquareWave(phase) * 0.42f + SawWave(phase * 1.5f) * 0.25f;

                // Electric arc crackle
                float raw = (float)(rng.NextDouble() * 2.0 - 1.0);
                float hp = (raw - prevRaw) * 0.5f;
                prevRaw = raw;
                float arcEnv = Mathf.Exp(-t * 18f);

                float env = Adsr(t, 0.002f, 0.035f, 0.35f, 0.14f, duration);
                samples[i] = SoftClip((zapWave * 0.85f + hp * 0.60f * arcEnv) * env);
            }

            ApplyFadeOut(samples, 0.012f);
            Normalize(samples, 0.88f);
            return samples;
        }

        // ---------------------------------------------------------------------
        // 4. SFX_EarthHit: Heavy rock/earth impact (TOK!) + armor shatter ring
        // ---------------------------------------------------------------------
        private static float[] SynthesizeEarthHit()
        {
            float duration = 0.30f;
            int count = Mathf.RoundToInt(duration * SampleRate);
            float[] samples = new float[count];
            System.Random rng = new System.Random(404);

            float phase = 0f;
            float lpNoise = 0f;

            for (int i = 0; i < count; i++)
            {
                float t = (float)i / SampleRate;

                // Heavy stone thud (145 Hz -> 46 Hz)
                float freq = 46f + 99f * Mathf.Exp(-t * 26f);
                phase += TwoPi * freq / SampleRate;
                float thudEnv = Adsr(t, 0.002f, 0.06f, 0.12f, 0.20f, duration);
                float thud = (Mathf.Sin(phase) * 0.85f + TriangleWave(phase * 2f) * 0.22f) * thudEnv;

                // Rock debris crunch (lowpass noise)
                float raw = (float)(rng.NextDouble() * 2.0 - 1.0);
                lpNoise = lpNoise + 0.14f * (raw - lpNoise);
                float crunch = lpNoise * Mathf.Exp(-t * 19f) * 0.75f;

                // Subtle armor-shell fracture clack (740 Hz & 1120 Hz short metallic ping)
                float crackRing = (Mathf.Sin(TwoPi * 740f * t) * 0.24f + Mathf.Sin(TwoPi * 1120f * t) * 0.16f) * Mathf.Exp(-t * 32f);

                samples[i] = SoftClip((thud + crunch + crackRing) * 1.2f);
            }

            ApplyFadeOut(samples, 0.015f);
            Normalize(samples, 0.92f);
            return samples;
        }

        // ---------------------------------------------------------------------
        // 5. SFX_Hatch: Soft eggshell crack + cute two-syllable bird chirp
        // ---------------------------------------------------------------------
        private static float[] SynthesizeHatch()
        {
            float duration = 0.38f;
            int count = Mathf.RoundToInt(duration * SampleRate);
            float[] samples = new float[count];
            System.Random rng = new System.Random(505);

            float prevRaw = 0f;
            float chirpPhase1 = 0f;
            float chirpPhase2 = 0f;

            for (int i = 0; i < count; i++)
            {
                float t = (float)i / SampleRate;
                float sample = 0f;

                // Eggshell tiny crisp cracks at t=0.00s and t=0.042s
                float raw = (float)(rng.NextDouble() * 2.0 - 1.0);
                float hp = raw - prevRaw;
                prevRaw = raw;

                if (t < 0.03f)
                {
                    sample += hp * Mathf.Exp(-t * 160f) * 0.38f;
                }

                if (t >= 0.040f && t < 0.075f)
                {
                    sample += hp * Mathf.Exp(-(t - 0.040f) * 150f) * 0.45f;
                }

                // Cute chirp syllable #1 (0.07s .. 0.17s): 1050 Hz -> 1950 Hz
                if (t >= 0.070f && t <= 0.175f)
                {
                    float lt = t - 0.070f;
                    float len = 0.105f;
                    float u = lt / len;
                    float freq = 1050f + 900f * Mathf.Sin(u * Mathf.PI * 0.85f);
                    chirpPhase1 += TwoPi * freq / SampleRate;
                    float env = Mathf.Sin(u * Mathf.PI);
                    sample += (Mathf.Sin(chirpPhase1) * 0.72f + Mathf.Sin(chirpPhase1 * 2f) * 0.18f) * env;
                }

                // Cute chirp syllable #2 (0.19s .. 0.35s): 1280 Hz -> 2380 Hz -> 1900 Hz
                if (t >= 0.190f && t <= 0.355f)
                {
                    float lt = t - 0.190f;
                    float len = 0.165f;
                    float u = lt / len;
                    float freq = 1280f + 1120f * Mathf.Sin(u * Mathf.PI * 0.72f);
                    chirpPhase2 += TwoPi * freq / SampleRate;
                    float env = Mathf.Sin(u * Mathf.PI) * (1f - 0.25f * u);
                    sample += (Mathf.Sin(chirpPhase2) * 0.78f + Mathf.Sin(chirpPhase2 * 2f) * 0.20f) * env;
                }

                samples[i] = SoftClip(sample);
            }

            ApplyFadeOut(samples, 0.015f);
            Normalize(samples, 0.86f);
            return samples;
        }

        // ---------------------------------------------------------------------
        // 6. SFX_Merge: Ascending harmonic two-note merge chime (C5 -> G5+C6)
        // ---------------------------------------------------------------------
        private static float[] SynthesizeMerge()
        {
            float duration = 0.44f;
            int count = Mathf.RoundToInt(duration * SampleRate);
            float[] samples = new float[count];

            AddBellNote(samples, startTime: 0.00f, noteDuration: 0.24f, freq: 523.25f, gain: 0.68f); // C5
            AddBellNote(samples, startTime: 0.00f, noteDuration: 0.20f, freq: 659.25f, gain: 0.26f); // E5 warmth
            AddBellNote(samples, startTime: 0.11f, noteDuration: 0.32f, freq: 783.99f, gain: 0.76f); // G5
            AddBellNote(samples, startTime: 0.13f, noteDuration: 0.30f, freq: 1046.50f, gain: 0.44f); // C6 sparkle

            ApplyFadeOut(samples, 0.02f);
            Normalize(samples, 0.88f);
            return samples;
        }

        // ---------------------------------------------------------------------
        // 7. SFX_NewSpecies: Celebratory 4-note discovery fanfare (C5-E5-G5-C6)
        // ---------------------------------------------------------------------
        private static float[] SynthesizeNewSpecies()
        {
            float duration = 0.86f;
            int count = Mathf.RoundToInt(duration * SampleRate);
            float[] samples = new float[count];

            AddBellNote(samples, startTime: 0.00f, noteDuration: 0.22f, freq: 523.25f, gain: 0.62f); // C5
            AddBellNote(samples, startTime: 0.11f, noteDuration: 0.22f, freq: 659.25f, gain: 0.66f); // E5
            AddBellNote(samples, startTime: 0.22f, noteDuration: 0.24f, freq: 783.99f, gain: 0.72f); // G5
            AddBellNote(samples, startTime: 0.33f, noteDuration: 0.50f, freq: 1046.50f, gain: 0.82f); // C6

            // Celebratory final major triad shimmer
            AddBellNote(samples, startTime: 0.35f, noteDuration: 0.48f, freq: 1318.51f, gain: 0.34f); // E6
            AddBellNote(samples, startTime: 0.37f, noteDuration: 0.46f, freq: 1567.98f, gain: 0.24f); // G6

            ApplyFadeOut(samples, 0.03f);
            Normalize(samples, 0.90f);
            return samples;
        }

        // ---------------------------------------------------------------------
        // 8. SFX_LevelUp: Energetic level-up chord / ascending arpeggio
        // ---------------------------------------------------------------------
        private static float[] SynthesizeLevelUp()
        {
            float duration = 0.68f;
            int count = Mathf.RoundToInt(duration * SampleRate);
            float[] samples = new float[count];

            // Bright D-major upward arpeggio + chord sparkle
            AddBellNote(samples, startTime: 0.00f, noteDuration: 0.22f, freq: 587.33f, gain: 0.60f);  // D5
            AddBellNote(samples, startTime: 0.075f, noteDuration: 0.22f, freq: 739.99f, gain: 0.64f); // F#5
            AddBellNote(samples, startTime: 0.150f, noteDuration: 0.26f, freq: 880.00f, gain: 0.70f); // A5
            AddBellNote(samples, startTime: 0.225f, noteDuration: 0.44f, freq: 1174.66f, gain: 0.80f); // D6
            AddBellNote(samples, startTime: 0.240f, noteDuration: 0.42f, freq: 1479.98f, gain: 0.36f); // F#6

            ApplyFadeOut(samples, 0.025f);
            Normalize(samples, 0.90f);
            return samples;
        }

        // ---------------------------------------------------------------------
        // 9. SFX_BaseDamage: Heavy warning thud when Sacred Tree takes damage
        // ---------------------------------------------------------------------
        private static float[] SynthesizeBaseDamage()
        {
            float duration = 0.38f;
            int count = Mathf.RoundToInt(duration * SampleRate);
            float[] samples = new float[count];
            System.Random rng = new System.Random(909);

            float phase = 0f;
            float lpNoise = 0f;

            for (int i = 0; i < count; i++)
            {
                float t = (float)i / SampleRate;

                // Deep tree-trunk thud (115 Hz -> 36 Hz)
                float freq = 36f + 79f * Mathf.Exp(-t * 16f);
                phase += TwoPi * freq / SampleRate;
                float thudEnv = Adsr(t, 0.003f, 0.09f, 0.18f, 0.24f, duration);
                float thud = (Mathf.Sin(phase) * 0.88f + TriangleWave(phase) * 0.32f) * thudEnv;

                // Subtle low wooden warning groan (dissonant minor-2nd wood vibration)
                float warnEnv = Adsr(t, 0.01f, 0.08f, 0.25f, 0.22f, duration);
                float warn = (TriangleWave(TwoPi * 146.83f * t) * 0.24f + TriangleWave(TwoPi * 155.56f * t) * 0.22f) * warnEnv;

                // Dull bark crunch
                float raw = (float)(rng.NextDouble() * 2.0 - 1.0);
                lpNoise = lpNoise + 0.09f * (raw - lpNoise);
                float crunch = lpNoise * Mathf.Exp(-t * 15f) * 0.45f;

                samples[i] = SoftClip((thud + warn + crunch) * 1.15f);
            }

            ApplyFadeOut(samples, 0.02f);
            Normalize(samples, 0.92f);
            return samples;
        }

        // ---------------------------------------------------------------------
        // 10. SFX_ButtonClick: Soft, crisp wooden tactile UI click
        // ---------------------------------------------------------------------
        private static float[] SynthesizeButtonClick()
        {
            float duration = 0.075f;
            int count = Mathf.RoundToInt(duration * SampleRate);
            float[] samples = new float[count];
            System.Random rng = new System.Random(1010);

            float phase = 0f;
            float lpNoise = 0f;

            for (int i = 0; i < count; i++)
            {
                float t = (float)i / SampleRate;
                float freq = 360f + 420f * Mathf.Exp(-t * 85f);
                phase += TwoPi * freq / SampleRate;

                float bodyEnv = Mathf.Clamp01(t / 0.002f) * Mathf.Exp(-t * 58f);
                float woodPop = (Mathf.Sin(phase) * 0.80f + TriangleWave(phase * 1.5f) * 0.22f) * bodyEnv;

                float raw = (float)(rng.NextDouble() * 2.0 - 1.0);
                lpNoise = lpNoise + 0.35f * (raw - lpNoise);
                float tap = lpNoise * Mathf.Exp(-t * 190f) * 0.28f;

                samples[i] = SoftClip(woodPop + tap);
            }

            ApplyFadeOut(samples, 0.008f);
            Normalize(samples, 0.80f);
            return samples;
        }

        // ---------------------------------------------------------------------
        // 11b. SFX_VenomHit: Bubbly toxic acid splash + sizzling venom hiss
        // ---------------------------------------------------------------------
        private static float[] SynthesizeVenomHit()
        {
            float duration = 0.24f;
            int count = Mathf.RoundToInt(duration * SampleRate);
            float[] samples = new float[count];
            System.Random rng = new System.Random(1201);

            float phase = 0f;
            float prevRaw = 0f;

            for (int i = 0; i < count; i++)
            {
                float t = (float)i / SampleRate;
                // Wet acid bubble pop upward chirp + rapid gurgle
                float freq = 260f + 540f * Mathf.Sin(t * 28f) * Mathf.Exp(-t * 9f) + 320f * (t / duration);
                phase += TwoPi * Mathf.Max(120f, freq) / SampleRate;
                float bubble = Mathf.Sin(phase) * Adsr(t, 0.004f, 0.05f, 0.35f, 0.14f, duration);

                // Acid sizzle (high-pass noise)
                float raw = (float)(rng.NextDouble() * 2.0 - 1.0);
                float hp = (raw - prevRaw) * 0.55f;
                prevRaw = raw;
                float sizzle = hp * Adsr(t, 0.008f, 0.06f, 0.45f, 0.14f, duration);

                samples[i] = SoftClip(bubble * 0.65f + sizzle * 0.62f);
            }

            ApplyFadeOut(samples, 0.015f);
            Normalize(samples, 0.86f);
            return samples;
        }

        // ---------------------------------------------------------------------
        // 11c. SFX_SolarBeam: Radiant celestial golden laser chime & sweep
        // ---------------------------------------------------------------------
        private static float[] SynthesizeSolarBeam()
        {
            float duration = 0.36f;
            int count = Mathf.RoundToInt(duration * SampleRate);
            float[] samples = new float[count];

            float phase = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / SampleRate;
                float freq = 880f + 1320f * Mathf.Exp(-t * 11f);
                phase += TwoPi * freq / SampleRate;

                float env = Adsr(t, 0.006f, 0.07f, 0.55f, 0.22f, duration);
                float harmonic =
                    Mathf.Sin(phase) * 0.50f +
                    Mathf.Sin(phase * 1.5f) * 0.30f +
                    TriangleWave(phase * 2.0f) * 0.22f +
                    Mathf.Sin(TwoPi * 1760f * t) * 0.20f * Mathf.Exp(-t * 8f);

                float shimmer = 0.85f + 0.15f * Mathf.Sin(TwoPi * 36f * t);
                samples[i] = SoftClip(harmonic * shimmer * env * 1.15f);
            }

            ApplyFadeOut(samples, 0.02f);
            Normalize(samples, 0.88f);
            return samples;
        }

        // ---------------------------------------------------------------------
        // 11d. SFX_Split: Gelatinous swamp leech squelch + dual pop split
        // ---------------------------------------------------------------------
        private static float[] SynthesizeSplit()
        {
            float duration = 0.34f;
            int count = Mathf.RoundToInt(duration * SampleRate);
            float[] samples = new float[count];
            System.Random rng = new System.Random(1404);

            float phase1 = 0f;
            float phase2 = 0f;
            float lp = 0f;

            for (int i = 0; i < count; i++)
            {
                float t = (float)i / SampleRate;
                float s = 0f;

                // Squelch #1 (0.00 .. 0.16)
                if (t < 0.16f)
                {
                    float u = t / 0.16f;
                    float f = 180f + 420f * Mathf.Sin(u * Mathf.PI);
                    phase1 += TwoPi * f / SampleRate;
                    s += Mathf.Sin(phase1) * Mathf.Sin(u * Mathf.PI) * 0.72f;
                }

                // Squelch #2 (0.12 .. 0.32) slightly higher twin pop
                if (t >= 0.12f && t < 0.32f)
                {
                    float u = (t - 0.12f) / 0.20f;
                    float f = 240f + 560f * Mathf.Sin(u * Mathf.PI);
                    phase2 += TwoPi * f / SampleRate;
                    s += Mathf.Sin(phase2) * Mathf.Sin(u * Mathf.PI) * 0.78f;
                }

                float raw = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = lp + 0.18f * (raw - lp);
                s += lp * Mathf.Exp(-t * 9f) * 0.45f;

                samples[i] = SoftClip(s);
            }

            ApplyFadeOut(samples, 0.015f);
            Normalize(samples, 0.88f);
            return samples;
        }

        // ---------------------------------------------------------------------
        // 11e. SFX_HornetBuzz: Menacing Queen Hornet rapid wing-buzz sweep
        // ---------------------------------------------------------------------
        private static float[] SynthesizeHornetBuzz()
        {
            float duration = 0.46f;
            int count = Mathf.RoundToInt(duration * SampleRate);
            float[] samples = new float[count];

            float phase = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / SampleRate;
                float u = t / duration;
                float baseFreq = 165f + 75f * Mathf.Sin(u * Mathf.PI);
                float buzzMod = Mathf.Sin(TwoPi * 42f * t) * 28f;
                phase += TwoPi * (baseFreq + buzzMod) / SampleRate;

                float wingFlutter = 0.65f + 0.35f * Mathf.Sin(TwoPi * 34f * t);
                float env = Adsr(t, 0.03f, 0.08f, 0.75f, 0.14f, duration);
                float tone = SawWave(phase) * 0.48f + SquareWave(phase * 2f) * 0.24f + Mathf.Sin(phase * 3f) * 0.18f;

                samples[i] = SoftClip(tone * wingFlutter * env * 1.15f);
            }

            ApplyFadeOut(samples, 0.025f);
            Normalize(samples, 0.88f);
            return samples;
        }

        // ---------------------------------------------------------------------
        // 11f. SFX_Spike: Sharp quill/thorn whip launch + prick snap
        // ---------------------------------------------------------------------
        private static float[] SynthesizeSpike()
        {
            float duration = 0.22f;
            int count = Mathf.RoundToInt(duration * SampleRate);
            float[] samples = new float[count];
            System.Random rng = new System.Random(1606);

            float phase = 0f;
            float prevRaw = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / SampleRate;
                // Sharp downward whip-snap chirp
                float freq = 420f + 1950f * Mathf.Exp(-t * 32f);
                phase += TwoPi * freq / SampleRate;

                float whip = TriangleWave(phase) * 0.65f + Mathf.Sin(phase * 2f) * 0.30f;
                float raw = (float)(rng.NextDouble() * 2.0 - 1.0);
                float hp = (raw - prevRaw) * 0.6f;
                prevRaw = raw;

                float env = Adsr(t, 0.002f, 0.04f, 0.22f, 0.14f, duration);
                samples[i] = SoftClip((whip * 0.85f + hp * Mathf.Exp(-t * 28f) * 0.55f) * env * 1.2f);
            }

            ApplyFadeOut(samples, 0.012f);
            Normalize(samples, 0.88f);
            return samples;
        }

        // ---------------------------------------------------------------------
        // 11g. SFX_Chant: Mystical dark purple shaman aura chant
        // ---------------------------------------------------------------------
        private static float[] SynthesizeChant()
        {
            float duration = 0.54f;
            int count = Mathf.RoundToInt(duration * SampleRate);
            float[] samples = new float[count];

            float phaseA = 0f;
            float phaseB = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / SampleRate;
                float u = t / duration;
                float vib = 1f + 0.025f * Mathf.Sin(TwoPi * 7.5f * t);

                // Eerie minor-fifth mystical dark chord swell (A3 -> C4 + E4)
                float fA = Mathf.Lerp(220f, 261.63f, u) * vib;
                float fB = Mathf.Lerp(329.63f, 392.00f, u) * vib;
                phaseA += TwoPi * fA / SampleRate;
                phaseB += TwoPi * fB / SampleRate;

                float env = Adsr(t, 0.07f, 0.12f, 0.68f, 0.20f, duration);
                float vocal =
                    Mathf.Sin(phaseA) * 0.55f +
                    TriangleWave(phaseB) * 0.35f +
                    Mathf.Sin(phaseA * 3f) * 0.14f;

                samples[i] = SoftClip(vocal * env * 1.15f);
            }

            ApplyFadeOut(samples, 0.03f);
            Normalize(samples, 0.86f);
            return samples;
        }

        // ---------------------------------------------------------------------
        // 11h. SFX_FrostBreath: Icy howling dragon breath + crystal freeze snap
        // ---------------------------------------------------------------------
        private static float[] SynthesizeFrostBreath()
        {
            float duration = 0.62f;
            int count = Mathf.RoundToInt(duration * SampleRate);
            float[] samples = new float[count];
            System.Random rng = new System.Random(1808);

            float lp = 0f;
            float prev = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / SampleRate;
                float u = t / duration;
                float raw = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = lp + 0.24f * (raw - lp);
                float bp = (lp - prev * 0.65f);
                prev = lp;

                float windEnv = Adsr(t, 0.04f, 0.14f, 0.72f, 0.22f, duration);
                float iceChime = (Mathf.Sin(TwoPi * 2640f * t) * 0.25f + Mathf.Sin(TwoPi * 3960f * t) * 0.18f) * Mathf.Exp(-Mathf.Abs(t - 0.18f) * 14f);
                float howl = Mathf.Sin(TwoPi * Mathf.Lerp(540f, 320f, u) * t) * 0.22f * windEnv;

                samples[i] = SoftClip((bp * 1.15f + howl + iceChime) * windEnv * 1.2f);
            }

            ApplyFadeOut(samples, 0.03f);
            Normalize(samples, 0.88f);
            return samples;
        }

        // ---------------------------------------------------------------------
        // 11i. SFX_SporeCloud: Billowing mushroom spore poof + toxic hiss
        // ---------------------------------------------------------------------
        private static float[] SynthesizeSporeCloud()
        {
            float duration = 0.44f;
            int count = Mathf.RoundToInt(duration * SampleRate);
            float[] samples = new float[count];
            System.Random rng = new System.Random(1909);

            float phase = 0f;
            float lp = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / SampleRate;
                float freq = 140f + 160f * Mathf.Exp(-t * 18f);
                phase += TwoPi * freq / SampleRate;
                float poof = Mathf.Sin(phase) * Mathf.Exp(-t * 14f) * 0.75f;

                float raw = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = lp + 0.15f * (raw - lp);
                float cloudEnv = Adsr(t, 0.02f, 0.08f, 0.55f, 0.26f, duration);
                samples[i] = SoftClip(poof + lp * cloudEnv * 0.85f);
            }

            ApplyFadeOut(samples, 0.025f);
            Normalize(samples, 0.86f);
            return samples;
        }

        // ---------------------------------------------------------------------
        // 11j. SFX_BatScreech: Ultrasonic vampire bat chirp/screech
        // ---------------------------------------------------------------------
        private static float[] SynthesizeBatScreech()
        {
            float duration = 0.26f;
            int count = Mathf.RoundToInt(duration * SampleRate);
            float[] samples = new float[count];

            float phase = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / SampleRate;
                float u = t / duration;
                float freq = 2200f + 1650f * Mathf.Sin(u * Mathf.PI) - 900f * u;
                float fm = Mathf.Sin(TwoPi * 72f * t) * 260f;
                phase += TwoPi * Mathf.Max(800f, freq + fm) / SampleRate;

                float env = Adsr(t, 0.01f, 0.05f, 0.50f, 0.12f, duration);
                float tone = TriangleWave(phase) * 0.65f + SawWave(phase * 0.5f) * 0.25f;
                samples[i] = SoftClip(tone * env * 1.1f);
            }

            ApplyFadeOut(samples, 0.015f);
            Normalize(samples, 0.84f);
            return samples;
        }

        // ---------------------------------------------------------------------
        // 11k. SFX_BeeBuzz: Friendly rapid bee-swarm buzz launch
        // ---------------------------------------------------------------------
        private static float[] SynthesizeBeeBuzz()
        {
            float duration = 0.36f;
            int count = Mathf.RoundToInt(duration * SampleRate);
            float[] samples = new float[count];

            float phase = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / SampleRate;
                float u = t / duration;
                float freq = 235f + 55f * Mathf.Sin(u * Mathf.PI) + 18f * Mathf.Sin(TwoPi * 38f * t);
                phase += TwoPi * freq / SampleRate;
                float flutter = 0.72f + 0.28f * Mathf.Sin(TwoPi * 26f * t);
                float env = Adsr(t, 0.02f, 0.06f, 0.75f, 0.12f, duration);
                float tone = SawWave(phase) * 0.42f + TriangleWave(phase * 2f) * 0.30f;
                samples[i] = SoftClip(tone * flutter * env * 1.1f);
            }

            ApplyFadeOut(samples, 0.02f);
            Normalize(samples, 0.84f);
            return samples;
        }

        // ---------------------------------------------------------------------
        // 11l. SFX_ThornHit: Woody briar thorn impact + crisp splinter crunch
        // ---------------------------------------------------------------------
        private static float[] SynthesizeThornHit()
        {
            float duration = 0.26f;
            int count = Mathf.RoundToInt(duration * SampleRate);
            float[] samples = new float[count];
            System.Random rng = new System.Random(2212);

            float phase = 0f;
            float lp = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / SampleRate;
                float freq = 180f + 580f * Mathf.Exp(-t * 36f);
                phase += TwoPi * freq / SampleRate;
                float knock = (Mathf.Sin(phase) * 0.75f + TriangleWave(phase * 1.8f) * 0.32f) * Mathf.Exp(-t * 22f);

                float raw = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = lp + 0.30f * (raw - lp);
                float splinter = lp * Mathf.Exp(-t * 26f) * 0.78f;

                samples[i] = SoftClip((knock + splinter) * 1.2f);
            }

            ApplyFadeOut(samples, 0.015f);
            Normalize(samples, 0.88f);
            return samples;
        }

        // ---------------------------------------------------------------------
        // 11m. SFX_CrystalZap: Golden amber crystal charge-beam chime & zap
        // ---------------------------------------------------------------------
        private static float[] SynthesizeCrystalZap()
        {
            float duration = 0.40f;
            int count = Mathf.RoundToInt(duration * SampleRate);
            float[] samples = new float[count];

            float phase = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / SampleRate;
                float freq = 1180f + 1620f * Mathf.Exp(-t * 16f);
                phase += TwoPi * freq / SampleRate;
                float env = Adsr(t, 0.005f, 0.08f, 0.48f, 0.24f, duration);
                float chime =
                    Mathf.Sin(phase) * 0.55f +
                    Mathf.Sin(TwoPi * 1567.98f * t) * 0.30f * Mathf.Exp(-t * 6f) +
                    Mathf.Sin(TwoPi * 2093.00f * t) * 0.22f * Mathf.Exp(-t * 9f);
                samples[i] = SoftClip(chime * env * 1.15f);
            }

            ApplyFadeOut(samples, 0.02f);
            Normalize(samples, 0.88f);
            return samples;
        }

        // ---------------------------------------------------------------------
        // 11. BGM_ForestLoop: Seamless 16-second pentatonic marimba & flute loop
        //     120 BPM = 0.5s/beat -> 8 bars (32 beats, 64 eighth-note steps)
        // ---------------------------------------------------------------------
        private static float[] SynthesizeForestBgmLoop()
        {
            const float stepDuration = 0.25f; // Eighth-note at 120 BPM
            const int totalSteps = 64;        // 8 bars
            float duration = totalSteps * stepDuration; // 16.0 seconds exact
            int totalSamples = Mathf.RoundToInt(duration * SampleRate);
            float[] samples = new float[totalSamples];

            // F Major Pentatonic frequencies: F, G, A, C, D
            const float F2 = 87.31f, G2 = 98.00f, A2 = 110.00f, C3 = 130.81f, D3 = 146.83f;
            const float F3 = 174.61f, G3 = 196.00f, A3 = 220.00f, C4 = 261.63f, D4 = 293.66f;
            const float F4 = 349.23f, G4 = 392.00f, A4 = 440.00f, C5 = 523.25f, D5 = 587.33f, F5 = 698.46f;

            // Layer 1: Gentle rhythmic wooden marimba ostinato (8-bar progression: F -> Dm -> G/F -> C)
            float[] marimbaPattern =
            {
                // Bar 1 (F)
                F3, C4, A3, C4, F4, C4, A3, C4,
                // Bar 2 (F)
                F3, D4, A3, C4, G4, D4, C4, A3,
                // Bar 3 (Dm)
                D3, A3, F3, A3, D4, A3, F4, D4,
                // Bar 4 (C)
                C3, G3, C4, G3, D4, C4, A3, G3,
                // Bar 5 (F)
                F3, C4, A3, F4, C4, A3, G4, C4,
                // Bar 6 (Dm)
                D3, A3, D4, A3, F4, D4, C4, A3,
                // Bar 7 (G/D woodland lift)
                G3, D4, A3, D4, F4, D4, C4, A3,
                // Bar 8 (C turnaround back to F)
                C3, G3, C4, D4, C4, A3, G3, C4
            };

            for (int step = 0; step < totalSteps; step++)
            {
                float start = step * stepDuration;
                float accent = (step % 4 == 0) ? 0.24f : (step % 2 == 0 ? 0.17f : 0.12f);
                AddWrappedMarimbaNote(samples, start, 0.34f, marimbaPattern[step], accent);
            }

            // Layer 2: Warm plucked woodland bass (beats 1 and 3 of each bar)
            float[] barRoots = { F2, F2, D3 * 0.5f, C3 * 0.5f, F2, D3 * 0.5f, G2, C3 * 0.5f };
            float[] barFifths = { C3, A2, A2, G2, C3, A2, D3, G2 };
            for (int bar = 0; bar < 8; bar++)
            {
                float barStart = bar * 2.0f;
                AddWrappedBassNote(samples, barStart, 0.85f, barRoots[bar], 0.22f);
                AddWrappedBassNote(samples, barStart + 1.0f, 0.75f, barFifths[bar], 0.16f);
            }

            // Layer 3: Peaceful pentatonic wood flute melody (with breathing rests)
            // Tuples: (stepIndex, durationInSteps, freq, gain)
            (int step, float lenSteps, float freq, float gain)[] fluteMelody =
            {
                // Phrase A (Bars 1-2)
                (0, 2.0f, A4, 0.22f),
                (2, 1.0f, C5, 0.20f),
                (3, 2.0f, D5, 0.23f),
                (6, 2.0f, C5, 0.20f),
                (8, 2.0f, A4, 0.20f),
                (10, 1.5f, G4, 0.19f),
                (12, 3.0f, F4, 0.21f),

                // Phrase B (Bars 3-4)
                (16, 2.0f, A4, 0.21f),
                (18, 1.0f, C5, 0.20f),
                (19, 2.5f, D5, 0.24f),
                (22, 2.0f, F5, 0.22f),
                (24, 2.0f, D5, 0.21f),
                (26, 2.0f, C5, 0.20f),
                (28, 3.0f, G4, 0.19f),

                // Phrase C (Bars 5-6)
                (32, 1.5f, F4, 0.20f),
                (34, 1.5f, A4, 0.22f),
                (36, 2.0f, C5, 0.24f),
                (38, 2.0f, D5, 0.22f),
                (40, 2.0f, F5, 0.24f),
                (42, 1.5f, D5, 0.21f),
                (44, 3.0f, C5, 0.22f),

                // Phrase D (Bars 7-8 — gentle resolution back to F)
                (48, 2.0f, D5, 0.22f),
                (50, 2.0f, C5, 0.21f),
                (52, 2.0f, A4, 0.21f),
                (54, 2.0f, G4, 0.19f),
                (56, 2.0f, A4, 0.20f),
                (58, 2.0f, G4, 0.18f),
                (60, 3.5f, F4, 0.20f)
            };

            for (int i = 0; i < fluteMelody.Length; i++)
            {
                var n = fluteMelody[i];
                AddWrappedFluteNote(samples, n.step * stepDuration, n.lenSteps * stepDuration, n.freq, n.gain);
            }

            // Layer 4: Subtle rhythmic woodland wood-tap / leaf shaker pulse
            System.Random rng = new System.Random(777);
            for (int step = 0; step < totalSteps; step++)
            {
                if (step % 2 == 1) // light offbeat shaker
                {
                    AddWrappedShaker(samples, step * stepDuration, 0.045f, 0.045f, rng);
                }
                else if (step % 4 == 2) // soft hollow woodblock tap on beat 2 & 4
                {
                    AddWrappedMarimbaNote(samples, step * stepDuration, 0.06f, 880f, 0.06f);
                }
            }

            // Soft limiter + warm normalization (BGM volume is further scaled to 0.18 in SoundManager)
            for (int i = 0; i < totalSamples; i++)
            {
                samples[i] = SoftClip(samples[i] * 0.95f);
            }

            Normalize(samples, 0.78f);
            return samples;
        }

        // ---------------------------------------------------------------------
        // Synthesis Helpers
        // ---------------------------------------------------------------------
        private static void AddBellNote(float[] buffer, float startTime, float noteDuration, float freq, float gain)
        {
            int startSample = Mathf.RoundToInt(startTime * SampleRate);
            int lengthSamples = Mathf.RoundToInt(noteDuration * SampleRate);

            for (int i = 0; i < lengthSamples; i++)
            {
                int idx = startSample + i;
                if (idx < 0 || idx >= buffer.Length) continue;

                float t = (float)i / SampleRate;
                float env = Adsr(t, 0.005f, 0.08f, 0.35f, noteDuration * 0.65f, noteDuration);
                float tone =
                    Mathf.Sin(TwoPi * freq * t) * 0.68f +
                    TriangleWave(TwoPi * freq * 2f * t) * 0.22f * Mathf.Exp(-t * 10f) +
                    Mathf.Sin(TwoPi * freq * 3f * t) * 0.10f * Mathf.Exp(-t * 18f);

                buffer[idx] += tone * env * gain;
            }
        }

        private static void AddWrappedMarimbaNote(float[] buffer, float startTime, float noteDuration, float freq, float gain)
        {
            int startSample = Mathf.RoundToInt(startTime * SampleRate);
            int lengthSamples = Mathf.RoundToInt(noteDuration * SampleRate);
            int total = buffer.Length;

            for (int i = 0; i < lengthSamples; i++)
            {
                int idx = (startSample + i) % total;
                float t = (float)i / SampleRate;

                float attack = Mathf.Clamp01(t / 0.004f);
                float bodyDecay = Mathf.Exp(-t * 11.5f);
                float overtoneDecay = Mathf.Exp(-t * 36f);

                // Authentic marimba resonance: fundamental + 4th harmonic wooden knock
                float tone =
                    Mathf.Sin(TwoPi * freq * t) * bodyDecay +
                    Mathf.Sin(TwoPi * freq * 3.98f * t) * 0.22f * overtoneDecay;

                buffer[idx] += tone * attack * gain;
            }
        }

        private static void AddWrappedFluteNote(float[] buffer, float startTime, float noteDuration, float freq, float gain)
        {
            int startSample = Mathf.RoundToInt(startTime * SampleRate);
            int lengthSamples = Mathf.RoundToInt(noteDuration * SampleRate);
            int total = buffer.Length;

            float phase = 0f;
            for (int i = 0; i < lengthSamples; i++)
            {
                int idx = (startSample + i) % total;
                float t = (float)i / SampleRate;

                // Gentle vibrato starting softly after attack
                float vibDepth = Mathf.Clamp01(t / 0.18f) * 0.006f;
                float instFreq = freq * (1f + Mathf.Sin(TwoPi * 5.2f * t) * vibDepth);
                phase += TwoPi * instFreq / SampleRate;

                float env = Adsr(t, 0.045f, 0.09f, 0.72f, Mathf.Min(0.16f, noteDuration * 0.35f), noteDuration);
                float tone =
                    Mathf.Sin(phase) * 0.78f +
                    Mathf.Sin(phase * 2f) * 0.16f +
                    Mathf.Sin(phase * 3f) * 0.06f;

                buffer[idx] += tone * env * gain;
            }
        }

        private static void AddWrappedBassNote(float[] buffer, float startTime, float noteDuration, float freq, float gain)
        {
            int startSample = Mathf.RoundToInt(startTime * SampleRate);
            int lengthSamples = Mathf.RoundToInt(noteDuration * SampleRate);
            int total = buffer.Length;

            for (int i = 0; i < lengthSamples; i++)
            {
                int idx = (startSample + i) % total;
                float t = (float)i / SampleRate;
                float attack = Mathf.Clamp01(t / 0.012f);
                float decay = Mathf.Exp(-t * 4.2f);
                float tone = Mathf.Sin(TwoPi * freq * t) * 0.80f + TriangleWave(TwoPi * freq * t) * 0.25f;
                buffer[idx] += tone * attack * decay * gain;
            }
        }

        private static void AddWrappedShaker(float[] buffer, float startTime, float noteDuration, float gain, System.Random rng)
        {
            int startSample = Mathf.RoundToInt(startTime * SampleRate);
            int lengthSamples = Mathf.RoundToInt(noteDuration * SampleRate);
            int total = buffer.Length;
            float prev = 0f;

            for (int i = 0; i < lengthSamples; i++)
            {
                int idx = (startSample + i) % total;
                float t = (float)i / SampleRate;
                float raw = (float)(rng.NextDouble() * 2.0 - 1.0);
                float hp = (raw - prev) * 0.5f;
                prev = raw;

                float env = Mathf.Sin(Mathf.Clamp01(t / noteDuration) * Mathf.PI);
                buffer[idx] += hp * env * gain;
            }
        }

        private static float TriangleWave(float phase)
        {
            float cycle = (phase / TwoPi) % 1f;
            if (cycle < 0f) cycle += 1f;
            return 4f * Mathf.Abs(cycle - 0.5f) - 1f;
        }

        private static float SquareWave(float phase)
        {
            return Mathf.Sin(phase) >= 0f ? 1f : -1f;
        }

        private static float SawWave(float phase)
        {
            float cycle = (phase / TwoPi) % 1f;
            if (cycle < 0f) cycle += 1f;
            return 2f * cycle - 1f;
        }

        private static float Adsr(float t, float attack, float decay, float sustainLevel, float release, float totalDuration)
        {
            if (t < 0f || t >= totalDuration) return 0f;

            float releaseStart = Mathf.Max(attack + decay, totalDuration - release);
            if (t < attack)
            {
                return t / Mathf.Max(0.0001f, attack);
            }

            if (t < attack + decay)
            {
                float d = (t - attack) / Mathf.Max(0.0001f, decay);
                return Mathf.Lerp(1f, sustainLevel, d);
            }

            if (t < releaseStart)
            {
                return sustainLevel;
            }

            float r = (t - releaseStart) / Mathf.Max(0.0001f, totalDuration - releaseStart);
            return Mathf.Lerp(sustainLevel, 0f, Mathf.Clamp01(r));
        }

        private static float SoftClip(float x)
        {
            return (float)Math.Tanh(x);
        }

        private static void ApplyFadeOut(float[] samples, float fadeSeconds)
        {
            int fadeSamples = Mathf.Min(samples.Length, Mathf.RoundToInt(fadeSeconds * SampleRate));
            int start = samples.Length - fadeSamples;
            for (int i = 0; i < fadeSamples; i++)
            {
                float u = 1f - (float)i / Mathf.Max(1, fadeSamples);
                samples[start + i] *= u;
            }
        }

        private static void Normalize(float[] samples, float targetPeak)
        {
            float peak = 0f;
            for (int i = 0; i < samples.Length; i++)
            {
                float abs = Mathf.Abs(samples[i]);
                if (abs > peak) peak = abs;
            }

            if (peak <= 0.0001f) return;
            float scale = targetPeak / peak;
            for (int i = 0; i < samples.Length; i++)
            {
                samples[i] = Mathf.Clamp(samples[i] * scale, -1f, 1f);
            }
        }

        // ---------------------------------------------------------------------
        // 16-bit Mono PCM WAV File Encoder + AudioImporter Config
        // ---------------------------------------------------------------------
        private static void WriteWavFile(string assetPath, float[] samples)
        {
            string directory = Path.GetDirectoryName(assetPath);
            if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
            }

            int sampleCount = samples.Length;
            int dataBytes = sampleCount * 2; // 16-bit mono

            using (FileStream fs = new FileStream(assetPath, FileMode.Create, FileAccess.Write))
            using (BinaryWriter writer = new BinaryWriter(fs, Encoding.ASCII))
            {
                // RIFF header
                writer.Write(Encoding.ASCII.GetBytes("RIFF"));
                writer.Write(36 + dataBytes);
                writer.Write(Encoding.ASCII.GetBytes("WAVE"));

                // fmt subchunk
                writer.Write(Encoding.ASCII.GetBytes("fmt "));
                writer.Write(16);               // PCM subchunk size
                writer.Write((short)1);         // AudioFormat = 1 (PCM)
                writer.Write((short)1);         // NumChannels = 1 (Mono)
                writer.Write(SampleRate);       // SampleRate = 44100
                writer.Write(SampleRate * 2);   // ByteRate = SampleRate * Channels * Bits/8
                writer.Write((short)2);         // BlockAlign
                writer.Write((short)16);        // BitsPerSample

                // data subchunk
                writer.Write(Encoding.ASCII.GetBytes("data"));
                writer.Write(dataBytes);

                for (int i = 0; i < sampleCount; i++)
                {
                    float clamped = Mathf.Clamp(samples[i], -1f, 1f);
                    short pcm = (short)Mathf.RoundToInt(clamped * 32767f);
                    writer.Write(pcm);
                }
            }
        }

        private static void ConfigureAudioImporter(string assetPath, bool isBgm)
        {
            AudioImporter importer = AssetImporter.GetAtPath(assetPath) as AudioImporter;
            if (importer == null) return;

            importer.forceToMono = true;
            importer.loadInBackground = isBgm;

            AudioImporterSampleSettings settings = importer.defaultSampleSettings;
            settings.loadType = isBgm ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
            settings.compressionFormat = isBgm ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.PCM;
            settings.quality = isBgm ? 0.72f : 1f;
            settings.preloadAudioData = true;
            importer.defaultSampleSettings = settings;

            importer.SaveAndReimport();
        }
    }
}
