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
        private const int PriorityPoolSize = 4;
        private const int CombatPoolSize = 4;
        private const float DefaultBgmVolume = 0.15f;
        private const float DefaultSfxMasterVolume = 0.72f;
        private const float ElementImpactCooldown = 0.14f;
        private const float GlobalImpactCooldown = 0.085f;
        private const float ModalBgmDuckMultiplier = 0.55f;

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
        [SerializeField] [Range(0f, 1f)] private float sfxMasterVolume = DefaultSfxMasterVolume;

        private AudioSource _bgmSource;
        private AudioSource[] _priorityPool;
        private int _priorityCursor;
        private AudioSource[] _combatPool;
        private int _combatCursor;
        private bool _isMuted;

        // Tier 3 (Projectile impact) unscaled-time cooldowns
        private float _lastGlobalImpactTime = -10f;
        private float _lastFireHitTime = -10f;
        private float _lastIceHitTime = -10f;
        private float _lastLightningHitTime = -10f;
        private float _lastEarthHitTime = -10f;
        private float _lastVenomHitTime = -10f;
        private float _lastSolarBeamTime = -10f;

        // Tier 2 (Enemy ability & base defense) unscaled-time cooldowns
        private float _lastArmorBreakTime = -10f;
        private float _lastSplitTime = -10f;
        private float _lastHornetBuzzTime = -10f;
        private float _lastSpikeTime = -10f;
        private float _lastChantTime = -10f;
        private float _lastFrostBreathTime = -10f;
        private float _lastSporeCloudTime = -10f;
        private float _lastBatScreechTime = -10f;
        private float _lastBeeBuzzTime = -10f;
        private float _lastThornHitTime = -10f;
        private float _lastCrystalZapTime = -10f;

        // Tier 1 (UI click debounce)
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
            sfxMasterVolume = DefaultSfxMasterVolume;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }

            Instance = this;
            bgmVolume = DefaultBgmVolume;
            sfxMasterVolume = DefaultSfxMasterVolume;
            _isMuted = PlayerPrefs.GetInt(MutePrefsKey, 0) == 1;
            InitializeAudioSources();
        }

        private void Update()
        {
            if (_bgmSource == null || _isMuted) return;

            // Gently duck BGM while pause / level-up / modal overlay freezes gameplay
            float targetBgmVol = Time.timeScale < 0.05f ? bgmVolume * ModalBgmDuckMultiplier : bgmVolume;
            if (!Mathf.Approximately(_bgmSource.volume, targetBgmVol))
            {
                _bgmSource.volume = Mathf.MoveTowards(_bgmSource.volume, targetBgmVol, Time.unscaledDeltaTime * 0.45f);
            }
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
            Instance.PlayCooldownCombatSfx(Instance.sfxEarthHit, ref Instance._lastArmorBreakTime, cooldown: 0.25f, volumeScale: 0.54f, pitchMin: 1.04f, pitchMax: 1.14f);
        }

        public static void PlayButtonClick()
        {
            if (Instance == null) return;
            Instance.PlayButtonClickInternal();
        }

        public static void PlaySolarBeam(bool isCrit = false)
        {
            if (Instance == null) return;
            Instance.PlaySolarBeamInternal(isCrit ? 0.30f : 0.25f, isCrit ? 1.08f : 0.96f);
        }

        public static void PlaySplit()
        {
            if (Instance == null) return;
            Instance.PlayCooldownCombatSfx(Instance.sfxSplit, ref Instance._lastSplitTime, cooldown: 0.30f, volumeScale: 0.54f, pitchMin: 0.94f, pitchMax: 1.08f);
        }

        public static void PlayHornetBuzz()
        {
            if (Instance == null) return;
            Instance.PlayCooldownCombatSfx(Instance.sfxHornetBuzz, ref Instance._lastHornetBuzzTime, cooldown: 0.38f, volumeScale: 0.60f, pitchMin: 0.95f, pitchMax: 1.06f);
        }

        public static void PlaySpike()
        {
            if (Instance == null) return;
            Instance.PlayCooldownCombatSfx(Instance.sfxSpike, ref Instance._lastSpikeTime, cooldown: 0.30f, volumeScale: 0.52f, pitchMin: 0.94f, pitchMax: 1.08f);
        }

        public static void PlayChant()
        {
            if (Instance == null) return;
            Instance.PlayCooldownCombatSfx(Instance.sfxChant, ref Instance._lastChantTime, cooldown: 0.35f, volumeScale: 0.54f, pitchMin: 0.95f, pitchMax: 1.05f);
        }

        public static void PlayFrostBreath()
        {
            if (Instance == null) return;
            Instance.PlayCooldownCombatSfx(Instance.sfxFrostBreath, ref Instance._lastFrostBreathTime, cooldown: 0.40f, volumeScale: 0.62f, pitchMin: 0.94f, pitchMax: 1.06f);
        }

        public static void PlaySporeCloud()
        {
            if (Instance == null) return;
            Instance.PlayCooldownCombatSfx(Instance.sfxSporeCloud, ref Instance._lastSporeCloudTime, cooldown: 0.35f, volumeScale: 0.56f, pitchMin: 0.92f, pitchMax: 1.08f);
        }

        public static void PlayBatScreech()
        {
            if (Instance == null) return;
            Instance.PlayCooldownCombatSfx(Instance.sfxBatScreech, ref Instance._lastBatScreechTime, cooldown: 0.32f, volumeScale: 0.48f, pitchMin: 0.94f, pitchMax: 1.10f);
        }

        public static void PlayBeeBuzz()
        {
            if (Instance == null) return;
            Instance.PlayCooldownCombatSfx(Instance.sfxBeeBuzz, ref Instance._lastBeeBuzzTime, cooldown: 0.28f, volumeScale: 0.48f, pitchMin: 0.95f, pitchMax: 1.08f);
        }

        public static void PlayThornHit()
        {
            if (Instance == null) return;
            Instance.PlayCooldownCombatSfx(Instance.sfxThornHit, ref Instance._lastThornHitTime, cooldown: 0.26f, volumeScale: 0.58f, pitchMin: 0.92f, pitchMax: 1.08f);
        }

        public static void PlayCrystalZap()
        {
            if (Instance == null) return;
            Instance.PlayCooldownCombatSfx(Instance.sfxCrystalZap, ref Instance._lastCrystalZapTime, cooldown: 0.30f, volumeScale: 0.58f, pitchMin: 0.96f, pitchMax: 1.06f);
        }

        public static void PlayUnlockChime()
        {
            if (Instance == null) return;
            Instance.PlayPrioritySfx(Instance.sfxNewSpecies, volumeScale: 0.92f, pitchMin: 1.0f, pitchMax: 1.0f);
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

            _priorityPool = CreatePool(audioRoot, PriorityPoolSize);
            _combatPool = CreatePool(audioRoot, CombatPoolSize);
        }

        private static AudioSource[] CreatePool(GameObject root, int size)
        {
            AudioSource[] pool = new AudioSource[size];
            for (int i = 0; i < size; i++)
            {
                AudioSource src = root.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.loop = false;
                src.spatialBlend = 0f;
                pool[i] = src;
            }
            return pool;
        }

        private void StartBgmIfReady()
        {
            if (_bgmSource == null || bgmForestLoop == null) return;

            if (_bgmSource.clip != bgmForestLoop)
            {
                _bgmSource.clip = bgmForestLoop;
            }

            _bgmSource.loop = true;
            _bgmSource.volume = Time.timeScale < 0.05f ? bgmVolume * ModalBgmDuckMultiplier : bgmVolume;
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

            ApplyMuteToPool(_priorityPool);
            ApplyMuteToPool(_combatPool);
        }

        private void ApplyMuteToPool(AudioSource[] pool)
        {
            if (pool == null) return;
            for (int i = 0; i < pool.Length; i++)
            {
                if (pool[i] != null)
                {
                    pool[i].mute = _isMuted;
                }
            }
        }

        // ---------------------------------------------------------------------
        // Tier 1: Priority / Event Handlers (Dedicated 4-channel pool, uninterrupted)
        // ---------------------------------------------------------------------
        private void HandleBirdSpawned(BirdUnit bird, NestSlot slot)
        {
            PlayPrioritySfx(sfxHatch, volumeScale: 0.62f, pitchMin: 0.95f, pitchMax: 1.05f);
        }

        private void HandleBirdMerged(BirdUnit resultBird, NestSlot slot, MergeType mergeType)
        {
            float pitchBoost = mergeType == MergeType.HybridMix ? 1.04f : 1.0f;
            PlayPrioritySfx(sfxMerge, volumeScale: 0.88f, pitchMin: 0.96f * pitchBoost, pitchMax: 1.04f * pitchBoost);
        }

        private void HandleNewSpeciesDiscovered(BirdDataSO discoveredBird)
        {
            PlayPrioritySfx(sfxNewSpecies, volumeScale: 0.95f, pitchMin: 1.0f, pitchMax: 1.0f);
        }

        private void HandleLevelUp(int newLevel)
        {
            PlayPrioritySfx(sfxLevelUp, volumeScale: 0.92f, pitchMin: 1.0f, pitchMax: 1.0f);
        }

        private void HandleBaseDamaged(int damageAmount, int remainingHp)
        {
            if (damageAmount <= 0) return;
            PlayPrioritySfx(sfxBaseDamage, volumeScale: 0.92f, pitchMin: 0.94f, pitchMax: 1.04f);
        }

        private void HandleStageCleared(int stageNumber)
        {
            PlayPrioritySfx(sfxNewSpecies, volumeScale: 0.95f, pitchMin: 1.0f, pitchMax: 1.0f);
        }

        // ---------------------------------------------------------------------
        // Tier 3: Continuous Elemental Impacts (Soft rhythm + global & per-element cooldowns)
        // ---------------------------------------------------------------------
        private void PlayElementHitInternal(BirdElement element, BirdAttackTag tags)
        {
            if (_isMuted) return;

            switch (element)
            {
                case BirdElement.Fire:
                    PlayFireHitInternal(0.26f);
                    break;
                case BirdElement.Ice:
                    PlayIceHitInternal(0.24f);
                    break;
                case BirdElement.Lightning:
                    PlayLightningHitInternal(0.22f);
                    break;
                case BirdElement.Earth:
                    PlayEarthHitInternal(0.28f, 0.92f, 1.08f);
                    break;
                case BirdElement.Venom:
                    PlayVenomHitInternal(0.22f);
                    break;
                case BirdElement.Solar:
                    PlaySolarBeamInternal(0.26f, 1.0f);
                    break;
                case BirdElement.Hybrid:
                    PlayHybridImpactInternal(tags);
                    break;
            }
        }

        private void PlayHybridImpactInternal(BirdAttackTag tags)
        {
            // Single dominant element sound per hybrid impact (never layer 2-3 sounds at once)
            if ((tags & BirdAttackTag.SolarBeamCrit) != 0)
            {
                PlaySolarBeamInternal(0.26f, 1.02f);
            }
            else if ((tags & BirdAttackTag.ArmorShatter) != 0)
            {
                PlayEarthHitInternal(0.27f, 0.92f, 1.08f);
            }
            else if ((tags & BirdAttackTag.AntiAirChain) != 0)
            {
                PlayLightningHitInternal(0.23f);
            }
            else if ((tags & BirdAttackTag.AoE) != 0)
            {
                PlayFireHitInternal(0.26f);
            }
            else if ((tags & BirdAttackTag.PiercingSlow) != 0)
            {
                PlayIceHitInternal(0.24f);
            }
            else if ((tags & BirdAttackTag.VenomDoT) != 0)
            {
                PlayVenomHitInternal(0.22f);
            }
            else
            {
                PlayFireHitInternal(0.25f);
            }
        }

        private bool TryConsumeImpactCooldown(ref float lastElementTime)
        {
            float now = Time.unscaledTime;
            if (now - _lastGlobalImpactTime < GlobalImpactCooldown) return false;
            if (now - lastElementTime < ElementImpactCooldown) return false;
            _lastGlobalImpactTime = now;
            lastElementTime = now;
            return true;
        }

        private void PlayFireHitInternal(float volumeScale)
        {
            if (!TryConsumeImpactCooldown(ref _lastFireHitTime)) return;
            PlayCombatSfx(sfxFireHit, volumeScale, 0.92f, 1.08f);
        }

        private void PlayIceHitInternal(float volumeScale)
        {
            if (!TryConsumeImpactCooldown(ref _lastIceHitTime)) return;
            PlayCombatSfx(sfxIceHit, volumeScale, 0.92f, 1.08f);
        }

        private void PlayLightningHitInternal(float volumeScale)
        {
            if (!TryConsumeImpactCooldown(ref _lastLightningHitTime)) return;
            PlayCombatSfx(sfxLightningHit, volumeScale, 0.92f, 1.08f);
        }

        private void PlayEarthHitInternal(float volumeScale, float pitchMin, float pitchMax)
        {
            if (!TryConsumeImpactCooldown(ref _lastEarthHitTime)) return;
            PlayCombatSfx(sfxEarthHit, volumeScale, pitchMin, pitchMax);
        }

        private void PlayVenomHitInternal(float volumeScale)
        {
            if (!TryConsumeImpactCooldown(ref _lastVenomHitTime)) return;
            PlayCombatSfx(sfxVenomHit, volumeScale, 0.92f, 1.10f);
        }

        private void PlaySolarBeamInternal(float volumeScale, float basePitch)
        {
            if (!TryConsumeImpactCooldown(ref _lastSolarBeamTime)) return;
            PlayCombatSfx(sfxSolarBeam, volumeScale, basePitch * 0.96f, basePitch * 1.04f);
        }

        private void PlayCooldownCombatSfx(
            AudioClip clip,
            ref float lastPlayTime,
            float cooldown,
            float volumeScale,
            float pitchMin,
            float pitchMax)
        {
            if (_isMuted || clip == null) return;
            float now = Time.unscaledTime;
            if (now - lastPlayTime < cooldown) return;
            lastPlayTime = now;
            PlayCombatSfx(clip, volumeScale, pitchMin, pitchMax);
        }

        private void PlayButtonClickInternal()
        {
            if (_isMuted) return;
            float now = Time.unscaledTime;
            if (now - _lastButtonClickTime < 0.03f) return;
            _lastButtonClickTime = now;
            PlayPrioritySfx(sfxButtonClick, volumeScale: 0.78f, pitchMin: 0.96f, pitchMax: 1.05f);
        }

        private void PlayPrioritySfx(AudioClip clip, float volumeScale, float pitchMin, float pitchMax)
        {
            if (_isMuted || clip == null || _priorityPool == null || _priorityPool.Length == 0) return;

            AudioSource src = AcquirePoolSource(_priorityPool, ref _priorityCursor);
            if (src == null) return;

            src.pitch = Mathf.Approximately(pitchMin, pitchMax)
                ? pitchMin
                : UnityEngine.Random.Range(pitchMin, pitchMax);
            src.volume = Mathf.Clamp01(volumeScale * sfxMasterVolume);
            src.clip = clip;
            src.Play();
        }

        private void PlayCombatSfx(AudioClip clip, float volumeScale, float pitchMin, float pitchMax)
        {
            if (_isMuted || clip == null || _combatPool == null || _combatPool.Length == 0) return;

            // Dynamic Ducking: soften incoming combat SFX based on currently active combat channels
            int activeCount = 0;
            for (int i = 0; i < _combatPool.Length; i++)
            {
                if (_combatPool[i] != null && _combatPool[i].isPlaying)
                {
                    activeCount++;
                }
            }

            float duckFactor = 1f / Mathf.Sqrt(activeCount + 1);
            AudioSource src = AcquirePoolSource(_combatPool, ref _combatCursor);
            if (src == null) return;

            src.pitch = Mathf.Approximately(pitchMin, pitchMax)
                ? pitchMin
                : UnityEngine.Random.Range(pitchMin, pitchMax);
            src.volume = Mathf.Clamp01(volumeScale * duckFactor * sfxMasterVolume);
            src.clip = clip;
            src.Play();
        }

        private static AudioSource AcquirePoolSource(AudioSource[] pool, ref int cursor)
        {
            // Prefer an idle AudioSource first to preserve overlapping clips cleanly
            for (int i = 0; i < pool.Length; i++)
            {
                int idx = (cursor + i) % pool.Length;
                if (pool[idx] != null && !pool[idx].isPlaying)
                {
                    cursor = (idx + 1) % pool.Length;
                    return pool[idx];
                }
            }

            // Fallback round-robin when all channels are busy
            AudioSource chosen = pool[cursor];
            cursor = (cursor + 1) % pool.Length;
            return chosen;
        }
    }
}
