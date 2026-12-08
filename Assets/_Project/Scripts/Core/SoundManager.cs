using System;
using AvianBastion.Data;
using AvianBastion.Grid;
using UnityEngine;

namespace AvianBastion.Core
{
    /// <summary>
    /// Central Singleton audio controller on GameSystems.
    /// Automatically listens to GameEvents, plays elemental hit SFX with pitch variation,
    /// drives the seamless looping forest BGM at low volume, and persists mute state via PlayerPrefs.
    /// </summary>
    public class SoundManager : MonoBehaviour
    {
        private const string MutePrefsKey = "AvianBastion_AudioMuted_v1";
        private const int SfxPoolSize = 8;
        private const float DefaultBgmVolume = 0.18f;

        public static SoundManager Instance { get; private set; }
        public static event Action<bool> OnMuteStateChanged;

        [Header("Elemental Impact Clips")]
        [SerializeField] private AudioClip sfxFireHit;
        [SerializeField] private AudioClip sfxIceHit;
        [SerializeField] private AudioClip sfxLightningHit;
        [SerializeField] private AudioClip sfxEarthHit;
        [SerializeField] private AudioClip sfxVenomHit;
        [SerializeField] private AudioClip sfxSolarBeam;

        [Header("Enemy Ability Clips")]
        [SerializeField] private AudioClip sfxSplit;
        [SerializeField] private AudioClip sfxHornetBuzz;
        [SerializeField] private AudioClip sfxSpike;
        [SerializeField] private AudioClip sfxChant;
        [SerializeField] private AudioClip sfxFrostBreath;
        [SerializeField] private AudioClip sfxSporeCloud;
        [SerializeField] private AudioClip sfxBatScreech;

        [Header("Base Defense Structure Clips")]
        [SerializeField] private AudioClip sfxBeeBuzz;
        [SerializeField] private AudioClip sfxThornHit;
        [SerializeField] private AudioClip sfxCrystalZap;

        [Header("Gameplay & Event Clips")]
        [SerializeField] private AudioClip sfxHatch;
        [SerializeField] private AudioClip sfxMerge;
        [SerializeField] private AudioClip sfxNewSpecies;
        [SerializeField] private AudioClip sfxLevelUp;
        [SerializeField] private AudioClip sfxBaseDamage;
        [SerializeField] private AudioClip sfxButtonClick;

        [Header("Background Music")]
        [SerializeField] private AudioClip bgmForestLoop;
        [SerializeField] [Range(0f, 1f)] private float bgmVolume = DefaultBgmVolume;
        [SerializeField] [Range(0f, 1f)] private float sfxMasterVolume = 0.80f;

        private AudioSource _bgmSource;
        private AudioSource[] _sfxPool;
        private int _sfxCursor;
        private bool _isMuted;

        // Per-channel unscaled-time cooldowns to avoid audio clipping under rapid fire
        private float _lastFireHitTime = -10f;
        private float _lastIceHitTime = -10f;
        private float _lastLightningHitTime = -10f;
        private float _lastEarthHitTime = -10f;
        private float _lastVenomHitTime = -10f;
        private float _lastSolarBeamTime = -10f;
        private float _lastButtonClickTime = -10f;

        public bool IsMuted => _isMuted;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            Instance = null;
            OnMuteStateChanged = null;
        }

        public void ConfigureClips(
            AudioClip fireHit,
            AudioClip iceHit,
            AudioClip lightningHit,
            AudioClip earthHit,
            AudioClip hatch,
            AudioClip merge,
            AudioClip newSpecies,
            AudioClip levelUp,
            AudioClip baseDamage,
            AudioClip buttonClick,
            AudioClip forestBgm,
            AudioClip venomHit = null,
            AudioClip solarBeam = null,
            AudioClip split = null,
            AudioClip hornetBuzz = null,
            AudioClip spike = null,
            AudioClip chant = null,
            AudioClip frostBreath = null,
            AudioClip sporeCloud = null,
            AudioClip batScreech = null,
            AudioClip beeBuzz = null,
            AudioClip thornHit = null,
            AudioClip crystalZap = null)
        {
            sfxFireHit = fireHit;
            sfxIceHit = iceHit;
            sfxLightningHit = lightningHit;
            sfxEarthHit = earthHit;
            sfxVenomHit = venomHit;
            sfxSolarBeam = solarBeam;
            sfxSplit = split;
            sfxHornetBuzz = hornetBuzz;
            sfxSpike = spike;
            sfxChant = chant;
            sfxFrostBreath = frostBreath;
            sfxSporeCloud = sporeCloud;
            sfxBatScreech = batScreech;
            sfxBeeBuzz = beeBuzz;
            sfxThornHit = thornHit;
            sfxCrystalZap = crystalZap;
            sfxHatch = hatch;
            sfxMerge = merge;
            sfxNewSpecies = newSpecies;
            sfxLevelUp = levelUp;
            sfxBaseDamage = baseDamage;
            sfxButtonClick = buttonClick;
            bgmForestLoop = forestBgm;
            bgmVolume = DefaultBgmVolume;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }

            Instance = this;
            _isMuted = PlayerPrefs.GetInt(MutePrefsKey, 0) == 1;
            InitializeAudioSources();
        }

        private void Start()
        {
            StartBgmIfReady();
            ApplyMuteToSources();
            OnMuteStateChanged?.Invoke(_isMuted);
        }

        private void OnEnable()
        {
            GameEvents.OnBirdSpawned += HandleBirdSpawned;
            GameEvents.OnBirdMerged += HandleBirdMerged;
            GameEvents.OnNewSpeciesDiscovered += HandleNewSpeciesDiscovered;
            GameEvents.OnLevelUp += HandleLevelUp;
            GameEvents.OnBaseDamaged += HandleBaseDamaged;
            GameEvents.OnStageCleared += HandleStageCleared;
        }

        private void OnDisable()
        {
            GameEvents.OnBirdSpawned -= HandleBirdSpawned;
            GameEvents.OnBirdMerged -= HandleBirdMerged;
            GameEvents.OnNewSpeciesDiscovered -= HandleNewSpeciesDiscovered;
            GameEvents.OnLevelUp -= HandleLevelUp;
            GameEvents.OnBaseDamaged -= HandleBaseDamaged;
            GameEvents.OnStageCleared -= HandleStageCleared;
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public void ToggleMute()
        {
            SetMuted(!_isMuted);
        }

        public void SetMuted(bool muted)
        {
            if (_isMuted == muted) return;

            _isMuted = muted;
            PlayerPrefs.SetInt(MutePrefsKey, _isMuted ? 1 : 0);
            PlayerPrefs.Save();

            ApplyMuteToSources();
            if (!_isMuted)
            {
                StartBgmIfReady();
                PlayButtonClickInternal();
            }

            OnMuteStateChanged?.Invoke(_isMuted);
        }

        public static void PlayElementHit(BirdElement element, BirdAttackTag tags)
        {
            if (Instance == null) return;
            Instance.PlayElementHitInternal(element, tags);
        }

        public static void PlayArmorBreak()
        {
            if (Instance == null) return;
            Instance.PlayEarthHitInternal(volumeScale: 0.72f, pitchMin: 1.04f, pitchMax: 1.14f);
        }

        public static void PlayButtonClick()
        {
            if (Instance == null) return;
            Instance.PlayButtonClickInternal();
        }

        public static void PlaySolarBeam(bool isCrit = false)
        {
            if (Instance == null) return;
            Instance.PlaySolarBeamInternal(isCrit ? 0.86f : 0.62f, isCrit ? 1.08f : 0.96f);
        }

        public static void PlaySplit()
        {
            if (Instance == null) return;
            Instance.PlaySfx(Instance.sfxSplit, volumeScale: 0.85f, pitchMin: 0.94f, pitchMax: 1.08f);
        }

        public static void PlayHornetBuzz()
        {
            if (Instance == null) return;
            Instance.PlaySfx(Instance.sfxHornetBuzz, volumeScale: 0.88f, pitchMin: 0.95f, pitchMax: 1.06f);
        }

        public static void PlaySpike()
        {
            if (Instance == null) return;
            Instance.PlaySfx(Instance.sfxSpike, volumeScale: 0.84f, pitchMin: 0.94f, pitchMax: 1.08f);
        }

        public static void PlayChant()
        {
            if (Instance == null) return;
            Instance.PlaySfx(Instance.sfxChant, volumeScale: 0.84f, pitchMin: 0.95f, pitchMax: 1.05f);
        }

        public static void PlayFrostBreath()
        {
            if (Instance == null) return;
            Instance.PlaySfx(Instance.sfxFrostBreath, volumeScale: 0.90f, pitchMin: 0.94f, pitchMax: 1.06f);
        }

        public static void PlaySporeCloud()
        {
            if (Instance == null) return;
            Instance.PlaySfx(Instance.sfxSporeCloud, volumeScale: 0.86f, pitchMin: 0.92f, pitchMax: 1.08f);
        }

        public static void PlayBatScreech()
        {
            if (Instance == null) return;
            Instance.PlaySfx(Instance.sfxBatScreech, volumeScale: 0.76f, pitchMin: 0.94f, pitchMax: 1.10f);
        }

        public static void PlayBeeBuzz()
        {
            if (Instance == null) return;
            Instance.PlaySfx(Instance.sfxBeeBuzz, volumeScale: 0.78f, pitchMin: 0.95f, pitchMax: 1.08f);
        }

        public static void PlayThornHit()
        {
            if (Instance == null) return;
            Instance.PlaySfx(Instance.sfxThornHit, volumeScale: 0.88f, pitchMin: 0.92f, pitchMax: 1.08f);
        }

        public static void PlayCrystalZap()
        {
            if (Instance == null) return;
            Instance.PlaySfx(Instance.sfxCrystalZap, volumeScale: 0.86f, pitchMin: 0.96f, pitchMax: 1.06f);
        }

        public static void PlayUnlockChime()
        {
            if (Instance == null) return;
            Instance.PlaySfx(Instance.sfxNewSpecies, volumeScale: 0.92f, pitchMin: 1.0f, pitchMax: 1.0f);
        }

        private void InitializeAudioSources()
        {
            GameObject audioRoot = new GameObject("AudioSources");
            audioRoot.transform.SetParent(transform, false);

            _bgmSource = audioRoot.AddComponent<AudioSource>();
            _bgmSource.playOnAwake = false;
            _bgmSource.loop = true;
            _bgmSource.spatialBlend = 0f;
            _bgmSource.volume = bgmVolume;

            _sfxPool = new AudioSource[SfxPoolSize];
            for (int i = 0; i < SfxPoolSize; i++)
            {
                AudioSource src = audioRoot.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.loop = false;
                src.spatialBlend = 0f;
                _sfxPool[i] = src;
            }
        }

        private void StartBgmIfReady()
        {
            if (_bgmSource == null || bgmForestLoop == null) return;

            if (_bgmSource.clip != bgmForestLoop)
            {
                _bgmSource.clip = bgmForestLoop;
            }

            _bgmSource.loop = true;
            _bgmSource.volume = bgmVolume;
            if (!_bgmSource.isPlaying)
            {
                _bgmSource.Play();
            }
        }

        private void ApplyMuteToSources()
        {
            if (_bgmSource != null)
            {
                _bgmSource.mute = _isMuted;
            }

            if (_sfxPool != null)
            {
                for (int i = 0; i < _sfxPool.Length; i++)
                {
                    if (_sfxPool[i] != null)
                    {
                        _sfxPool[i].mute = _isMuted;
                    }
                }
            }
        }

        // ---------------------------------------------------------------------
        // GameEvents Handlers
        // ---------------------------------------------------------------------
        private void HandleBirdSpawned(BirdUnit bird, NestSlot slot)
        {
            PlaySfx(sfxHatch, volumeScale: 0.85f, pitchMin: 0.94f, pitchMax: 1.08f);
        }

        private void HandleBirdMerged(BirdUnit resultBird, NestSlot slot, MergeType mergeType)
        {
            float pitchBoost = mergeType == MergeType.HybridMix ? 1.04f : 1.0f;
            PlaySfx(sfxMerge, volumeScale: 0.88f, pitchMin: 0.96f * pitchBoost, pitchMax: 1.04f * pitchBoost);
        }

        private void HandleNewSpeciesDiscovered(BirdDataSO discoveredBird)
        {
            PlaySfx(sfxNewSpecies, volumeScale: 0.95f, pitchMin: 1.0f, pitchMax: 1.0f);
        }

        private void HandleLevelUp(int newLevel)
        {
            PlaySfx(sfxLevelUp, volumeScale: 0.92f, pitchMin: 1.0f, pitchMax: 1.0f);
        }

        private void HandleBaseDamaged(int damageAmount, int remainingHp)
        {
            if (damageAmount <= 0) return;
            PlaySfx(sfxBaseDamage, volumeScale: 0.92f, pitchMin: 0.94f, pitchMax: 1.04f);
        }

        private void HandleStageCleared(int stageNumber)
        {
            PlaySfx(sfxNewSpecies, volumeScale: 0.95f, pitchMin: 1.0f, pitchMax: 1.0f);
        }

        // ---------------------------------------------------------------------
        // Elemental Hit & UI Click Playback
        // ---------------------------------------------------------------------
        private void PlayElementHitInternal(BirdElement element, BirdAttackTag tags)
        {
            if (_isMuted) return;

            switch (element)
            {
                case BirdElement.Fire:
                    PlayFireHitInternal(0.62f);
                    break;
                case BirdElement.Ice:
                    PlayIceHitInternal(0.58f);
                    break;
                case BirdElement.Lightning:
                    PlayLightningHitInternal(0.56f);
                    break;
                case BirdElement.Earth:
                    PlayEarthHitInternal(0.66f, 0.92f, 1.08f);
                    break;
                case BirdElement.Venom:
                    PlayVenomHitInternal(0.56f);
                    break;
                case BirdElement.Solar:
                    PlaySolarBeamInternal(0.62f, 1.0f);
                    break;
                case BirdElement.Hybrid:
                    PlayHybridImpactInternal(tags);
                    break;
            }
        }

        private void PlayHybridImpactInternal(BirdAttackTag tags)
        {
            bool playedAny = false;

            if ((tags & BirdAttackTag.AoE) != 0)
            {
                PlayFireHitInternal(0.46f);
                playedAny = true;
            }

            if ((tags & BirdAttackTag.PiercingSlow) != 0)
            {
                PlayIceHitInternal(0.44f);
                playedAny = true;
            }

            if ((tags & BirdAttackTag.AntiAirChain) != 0)
            {
                PlayLightningHitInternal(0.44f);
                playedAny = true;
            }

            if ((tags & BirdAttackTag.ArmorShatter) != 0)
            {
                PlayEarthHitInternal(0.48f, 0.92f, 1.08f);
                playedAny = true;
            }

            if ((tags & BirdAttackTag.VenomDoT) != 0)
            {
                PlayVenomHitInternal(0.46f);
                playedAny = true;
            }

            if ((tags & BirdAttackTag.SolarBeamCrit) != 0)
            {
                PlaySolarBeamInternal(0.52f, 1.02f);
                playedAny = true;
            }

            if (!playedAny)
            {
                PlayFireHitInternal(0.52f);
            }
        }

        private void PlayFireHitInternal(float volumeScale)
        {
            float now = Time.unscaledTime;
            if (now - _lastFireHitTime < 0.045f) return;
            _lastFireHitTime = now;
            PlaySfx(sfxFireHit, volumeScale, 0.92f, 1.08f);
        }

        private void PlayIceHitInternal(float volumeScale)
        {
            float now = Time.unscaledTime;
            if (now - _lastIceHitTime < 0.045f) return;
            _lastIceHitTime = now;
            PlaySfx(sfxIceHit, volumeScale, 0.92f, 1.08f);
        }

        private void PlayLightningHitInternal(float volumeScale)
        {
            float now = Time.unscaledTime;
            if (now - _lastLightningHitTime < 0.045f) return;
            _lastLightningHitTime = now;
            PlaySfx(sfxLightningHit, volumeScale, 0.92f, 1.08f);
        }

        private void PlayEarthHitInternal(float volumeScale, float pitchMin, float pitchMax)
        {
            float now = Time.unscaledTime;
            if (now - _lastEarthHitTime < 0.045f) return;
            _lastEarthHitTime = now;
            PlaySfx(sfxEarthHit, volumeScale, pitchMin, pitchMax);
        }

        private void PlayVenomHitInternal(float volumeScale)
        {
            float now = Time.unscaledTime;
            if (now - _lastVenomHitTime < 0.045f) return;
            _lastVenomHitTime = now;
            PlaySfx(sfxVenomHit, volumeScale, 0.92f, 1.10f);
        }

        private void PlaySolarBeamInternal(float volumeScale, float basePitch)
        {
            float now = Time.unscaledTime;
            if (now - _lastSolarBeamTime < 0.06f) return;
            _lastSolarBeamTime = now;
            PlaySfx(sfxSolarBeam, volumeScale, basePitch * 0.96f, basePitch * 1.04f);
        }

        private void PlayButtonClickInternal()
        {
            if (_isMuted) return;
            float now = Time.unscaledTime;
            if (now - _lastButtonClickTime < 0.03f) return;
            _lastButtonClickTime = now;
            PlaySfx(sfxButtonClick, volumeScale: 0.72f, pitchMin: 0.96f, pitchMax: 1.05f);
        }

        private void PlaySfx(AudioClip clip, float volumeScale, float pitchMin, float pitchMax)
        {
            if (_isMuted || clip == null || _sfxPool == null || _sfxPool.Length == 0) return;

            AudioSource src = AcquireSfxSource();
            if (src == null) return;

            src.pitch = Mathf.Approximately(pitchMin, pitchMax)
                ? pitchMin
                : UnityEngine.Random.Range(pitchMin, pitchMax);
            src.volume = Mathf.Clamp01(volumeScale * sfxMasterVolume);
            src.clip = clip;
            src.Play();
        }

        private AudioSource AcquireSfxSource()
        {
            // Prefer an idle AudioSource first to preserve overlapping clips cleanly
            for (int i = 0; i < _sfxPool.Length; i++)
            {
                int idx = (_sfxCursor + i) % _sfxPool.Length;
                if (_sfxPool[idx] != null && !_sfxPool[idx].isPlaying)
                {
                    _sfxCursor = (idx + 1) % _sfxPool.Length;
                    return _sfxPool[idx];
                }
            }

            // Fallback round-robin when all channels are busy
            AudioSource chosen = _sfxPool[_sfxCursor];
            _sfxCursor = (_sfxCursor + 1) % _sfxPool.Length;
            return chosen;
        }
    }
}
