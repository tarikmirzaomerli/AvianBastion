using System.Collections.Generic;
using AvianBastion.Core;
using AvianBastion.Data;
using AvianBastion.Grid;
using UnityEngine;

namespace AvianBastion.Combat
{
    /// <summary>
    /// Controls the physical on-battlefield Sacred Tree defense structures unlocked via Meta Progression:
    /// 1) Auto-Beehive (shakes, buzzes, fires yellow-black bee swarm at front-most enemy every 3.5s)
    /// 2) Thorn Root Barricade (physical stakes along breach line absorbing first 1-3 hits + thorn counter-damage)
    /// 3) Amber Crystal Spire (charges and zaps highest-HP enemy every 6s with golden beam + drops +1 bonus XP feather)
    /// 4) Wind Totem (wooden totem with continuously spinning windmill blades granting +6% global bird attack speed/level)
    /// </summary>
    public class BaseDefenseController : MonoBehaviour
    {
        public static BaseDefenseController Instance { get; private set; }

        [Header("Core Systems")]
        [SerializeField] private MetaProgressionManager metaProgression;
        [SerializeField] private SacredTree sacredTree;
        [SerializeField] private ExperienceManager experienceManager;

        [Header("Physical Structure Visuals")]
        [SerializeField] private GameObject structuresVisualRoot;
        [SerializeField] private SpriteRenderer beehiveRenderer;
        [SerializeField] private SpriteRenderer thornBarricadeRenderer;
        [SerializeField] private SpriteRenderer amberCrystalRenderer;
        [SerializeField] private SpriteRenderer windTotemBaseRenderer;
        [SerializeField] private Transform windTotemBladesTransform;

        private const float WindTotemFirstBreezeDelay = 1.5f;
        private const float WindTotemBreezeInterval = 5.5f;
        private const float WindTotemFlashDuration = 0.85f;

        private bool _isCombatActive;
        private int _beehiveLevel;
        private int _thornLevel;
        private int _crystalLevel;
        private int _windTotemLevel;

        private float _beehiveTimer;
        private float _beehiveShakeTimer;
        private float _crystalTimer;
        private float _crystalFlashTimer;
        private float _thornShakeTimer;
        private float _windBreezeTimer;
        private float _windBreezeFlashTimer;
        private int _remainingBarricadeHits;
        private int _maxBarricadeHits;

        private GridManager _gridManager;
        private SpriteRenderer _windBladesRenderer;

        private bool _capturedBaseTransforms;
        private Vector3 _beehiveBaseLocalPos;
        private Vector3 _beehiveBaseLocalScale = Vector3.one;
        private Vector3 _thornBaseLocalPos;
        private Vector3 _thornBaseLocalScale = Vector3.one;
        private Vector3 _crystalBaseLocalPos;
        private Vector3 _crystalBaseLocalScale = Vector3.one;
        private Vector3 _windBaseLocalPos;
        private Vector3 _windBaseLocalScale = Vector3.one;
        private Vector3 _windBladesBaseLocalScale = Vector3.one;
        private float _windSpinPhase;
        private float _crystalChargePhase;

        public int RemainingBarricadeHits => _remainingBarricadeHits;
        public int MaxBarricadeHits => _maxBarricadeHits;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
        }

        public void ConfigureReferences(
            MetaProgressionManager meta,
            SacredTree tree,
            ExperienceManager exp,
            GameObject visualRoot,
            SpriteRenderer beehive,
            SpriteRenderer thornBarricade,
            SpriteRenderer amberCrystal,
            SpriteRenderer windTotemBase,
            Transform windTotemBlades)
        {
            metaProgression = meta;
            sacredTree = tree;
            experienceManager = exp;
            structuresVisualRoot = visualRoot;
            beehiveRenderer = beehive;
            thornBarricadeRenderer = thornBarricade;
            amberCrystalRenderer = amberCrystal;
            windTotemBaseRenderer = windTotemBase;
            windTotemBladesTransform = windTotemBlades;
            _capturedBaseTransforms = false;
        }

        private void Awake()
        {
            Instance = this;
            if (metaProgression == null) metaProgression = FindAnyObjectByType<MetaProgressionManager>();
            if (sacredTree == null) sacredTree = FindAnyObjectByType<SacredTree>();
            if (experienceManager == null) experienceManager = FindAnyObjectByType<ExperienceManager>();
            if (_gridManager == null) _gridManager = FindAnyObjectByType<GridManager>();
            CaptureBaseTransforms();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void CaptureBaseTransforms()
        {
            if (_capturedBaseTransforms) return;

            if (beehiveRenderer != null)
            {
                _beehiveBaseLocalPos = beehiveRenderer.transform.localPosition;
                _beehiveBaseLocalScale = beehiveRenderer.transform.localScale;
            }
            if (thornBarricadeRenderer != null)
            {
                _thornBaseLocalPos = thornBarricadeRenderer.transform.localPosition;
                _thornBaseLocalScale = thornBarricadeRenderer.transform.localScale;
            }
            if (amberCrystalRenderer != null)
            {
                _crystalBaseLocalPos = amberCrystalRenderer.transform.localPosition;
                _crystalBaseLocalScale = amberCrystalRenderer.transform.localScale;
            }
            if (windTotemBaseRenderer != null)
            {
                _windBaseLocalPos = windTotemBaseRenderer.transform.localPosition;
                _windBaseLocalScale = windTotemBaseRenderer.transform.localScale;
            }
            if (windTotemBladesTransform != null)
            {
                _windBladesBaseLocalScale = windTotemBladesTransform.localScale;
            }

            _capturedBaseTransforms = true;
        }

        public void SetStructuresVisible(bool visible)
        {
            if (structuresVisualRoot != null)
            {
                structuresVisualRoot.SetActive(visible);
            }

            if (!visible)
            {
                _isCombatActive = false;
            }
        }

        public void ApplyMetaForStage(MetaProgressionManager meta, bool isCombatActive)
        {
            CaptureBaseTransforms();
            if (meta != null) metaProgression = meta;

            _isCombatActive = isCombatActive;
            _beehiveLevel = metaProgression != null ? metaProgression.BeehiveLevel : 0;
            _thornLevel = metaProgression != null ? metaProgression.ThornBarricadeLevel : 0;
            _crystalLevel = metaProgression != null ? metaProgression.AmberCrystalLevel : 0;
            _windTotemLevel = metaProgression != null ? metaProgression.WindTotemLevel : 0;

            _maxBarricadeHits = GetMaxBarricadeHits(_thornLevel);
            _remainingBarricadeHits = _maxBarricadeHits;

            _beehiveTimer = Mathf.Min(1.4f, GetBeehiveInterval());
            _crystalTimer = Mathf.Min(2.4f, GetCrystalInterval());
            _windBreezeTimer = WindTotemFirstBreezeDelay;
            _windBreezeFlashTimer = 0f;
            _beehiveShakeTimer = 0f;
            _crystalFlashTimer = 0f;
            _crystalChargePhase = 0f;
            _thornShakeTimer = 0f;

            if (structuresVisualRoot != null)
            {
                structuresVisualRoot.SetActive(isCombatActive);
            }

            RefreshStructureVisibility();
        }

        public static int GetMaxBarricadeHits(int thornLevel)
        {
            if (thornLevel <= 0) return 0;
            if (thornLevel <= 3) return thornLevel;
            return 3 + (thornLevel - 3) / 2;
        }

        public static float GetBeehiveInterval(int level)
        {
            if (level <= 0) return 3.5f;
            return Mathf.Max(2.2f, 3.5f - (level - 1) * 0.25f);
        }

        public static float GetCrystalInterval(int level)
        {
            if (level <= 0) return 6.0f;
            return Mathf.Max(3.6f, 6.0f - (level - 1) * 0.35f);
        }

        private float GetBeehiveInterval() => GetBeehiveInterval(_beehiveLevel);
        private float GetCrystalInterval() => GetCrystalInterval(_crystalLevel);

        private void RefreshStructureVisibility()
        {
            if (beehiveRenderer != null)
            {
                beehiveRenderer.gameObject.SetActive(_beehiveLevel > 0);
                beehiveRenderer.transform.localPosition = _beehiveBaseLocalPos;
                beehiveRenderer.transform.localRotation = Quaternion.identity;
            }

            if (thornBarricadeRenderer != null)
            {
                bool active = _thornLevel > 0 && _remainingBarricadeHits > 0;
                thornBarricadeRenderer.gameObject.SetActive(active);
                thornBarricadeRenderer.transform.localPosition = _thornBaseLocalPos;
                thornBarricadeRenderer.color = Color.white;
            }

            if (amberCrystalRenderer != null)
            {
                amberCrystalRenderer.gameObject.SetActive(_crystalLevel > 0);
                amberCrystalRenderer.transform.localPosition = _crystalBaseLocalPos;
                amberCrystalRenderer.transform.localScale = _crystalBaseLocalScale;
                amberCrystalRenderer.color = Color.white;
            }

            if (windTotemBaseRenderer != null)
            {
                windTotemBaseRenderer.gameObject.SetActive(_windTotemLevel > 0);
                windTotemBaseRenderer.transform.localPosition = _windBaseLocalPos;
                windTotemBaseRenderer.transform.localRotation = Quaternion.identity;
                windTotemBaseRenderer.transform.localScale = _windBaseLocalScale;
                windTotemBaseRenderer.color = Color.white;
            }

            if (windTotemBladesTransform != null)
            {
                _windBladesRenderer = windTotemBladesTransform.GetComponent<SpriteRenderer>();
                bool hasSeparateBlades = _windBladesRenderer != null && _windBladesRenderer.sprite != null;
                windTotemBladesTransform.gameObject.SetActive(_windTotemLevel > 0 && hasSeparateBlades);
                if (_windBladesRenderer != null)
                {
                    _windBladesRenderer.color = Color.white;
                }
            }
        }

        public bool TryInterceptBreach(EnemyBase enemy)
        {
            if (!_isCombatActive || _thornLevel <= 0 || _remainingBarricadeHits <= 0 || enemy == null)
            {
                return false;
            }

            _remainingBarricadeHits--;
            _thornShakeTimer = 0.36f;

            Vector3 hitPos = enemy.transform.position;
            SoundManager.PlayThornHit();
            CombatVFX.SpawnThornSplinters(hitPos);
            CameraShaker.TriggerShake(0.12f, 0.07f);

            float thornDmg = 36f + (_thornLevel - 1) * 22f;
            enemy.TakeDamage(thornDmg, BirdElement.Earth, BirdAttackTag.ArmorShatter | BirdAttackTag.AntiAirChain);

            if (enemy != null && enemy.IsAlive)
            {
                // Push surviving enemy cleanly back up the lane so it doesn't re-breach immediately
                enemy.ApplyStrongKnockback(enemy.IsBoss ? 2.15f : 1.55f);
            }

            if (_remainingBarricadeHits <= 0)
            {
                if (thornBarricadeRenderer != null)
                {
                    thornBarricadeRenderer.gameObject.SetActive(false);
                }
            }
            else if (thornBarricadeRenderer != null)
            {
                float ratio = _maxBarricadeHits > 0 ? (float)_remainingBarricadeHits / _maxBarricadeHits : 1f;
                thornBarricadeRenderer.color = Color.Lerp(new Color(0.75f, 0.56f, 0.44f, 0.88f), Color.white, ratio);
            }

            return true;
        }

        private void Update()
        {
            if (!_isCombatActive)
            {
                return;
            }

            if (sacredTree != null && sacredTree.IsDefeated)
            {
                return;
            }

            UpdateBeehive();
            UpdateAmberCrystal();
            UpdateWindTotem();
            UpdateThornShake();
        }

        private void UpdateBeehive()
        {
            if (_beehiveLevel <= 0) return;

            if (beehiveRenderer != null && beehiveRenderer.gameObject.activeSelf)
            {
                AnimPose6 pose;
                if (_beehiveShakeTimer > 0f)
                {
                    _beehiveShakeTimer = Mathf.Max(0f, _beehiveShakeTimer - Time.deltaTime);
                    float progress = 1f - (_beehiveShakeTimer / 0.42f);
                    pose = ProceduralAnimationController.EvaluateOneShot(AnimClip6Id.StructureBeehiveFire, progress, out _);
                }
                else
                {
                    pose = ProceduralAnimationController.EvaluateLoop(AnimClip6Id.StructureBeehiveIdle, Time.time / 1.85f, out _);
                }

                beehiveRenderer.transform.localPosition = _beehiveBaseLocalPos + pose.PositionOffset;
                beehiveRenderer.transform.localRotation = Quaternion.Euler(0f, 0f, pose.RotationZ);
                beehiveRenderer.transform.localScale = new Vector3(
                    _beehiveBaseLocalScale.x * pose.ScaleMultiplier.x,
                    _beehiveBaseLocalScale.y * pose.ScaleMultiplier.y,
                    _beehiveBaseLocalScale.z);
            }

            _beehiveTimer -= Time.deltaTime;
            if (_beehiveTimer > 0f) return;

            EnemyBase target = FindFrontMostEnemy();
            if (target == null)
            {
                _beehiveTimer = 0.35f;
                return;
            }

            FireBeeSwarm(target);
            _beehiveTimer = GetBeehiveInterval();
        }

        private void FireBeeSwarm(EnemyBase target)
        {
            _beehiveShakeTimer = 0.42f;
            Vector3 origin = beehiveRenderer != null
                ? beehiveRenderer.transform.position
                : new Vector3(-2.10f, -0.50f, 0f);
            Vector3 targetPos = target.transform.position;

            float dmg = 24f + (_beehiveLevel - 1) * 14f;

            SoundManager.PlayBeeBuzz();
            CombatVFX.SpawnBeeSwarmFlight(origin, targetPos);
            CombatVFX.SpawnBeeSwarmBuzz(targetPos);

            target.TakeDamage(dmg, BirdElement.Earth, BirdAttackTag.SingleTarget | BirdAttackTag.AntiAirChain);
        }

        private void UpdateAmberCrystal()
        {
            if (_crystalLevel <= 0) return;

            float interval = GetCrystalInterval();
            if (amberCrystalRenderer != null && amberCrystalRenderer.gameObject.activeSelf)
            {
                float charge = 1f - Mathf.Clamp01(_crystalTimer / Mathf.Max(0.1f, interval));
                float cycleSpeed = Mathf.Lerp(1.80f, 1.05f, charge);
                _crystalChargePhase += Time.deltaTime / cycleSpeed;

                float hoverWave = Mathf.Sin(_crystalChargePhase * Mathf.PI * 2f);
                Vector3 posOffset;
                float scaleMul;

                if (_crystalFlashTimer > 0f)
                {
                    _crystalFlashTimer = Mathf.Max(0f, _crystalFlashTimer - Time.deltaTime);
                    float progress = 1f - (_crystalFlashTimer / 0.30f);
                    float dischargePulse = Mathf.Sin(progress * Mathf.PI);

                    posOffset = new Vector3(0f, 0.05f + dischargePulse * 0.04f, 0f);
                    scaleMul = 1f + dischargePulse * 0.14f;
                    amberCrystalRenderer.color = Color.Lerp(
                        new Color(0.96f, 0.82f, 0.44f, 1f),
                        new Color(1.00f, 1.00f, 0.82f, 1f),
                        dischargePulse);
                }
                else
                {
                    // Smooth hover + clean golden glow/scale telegraph in the final ~1s before firing (zero jitter)
                    float telegraph = 1f - Mathf.Clamp01(_crystalTimer / 1.0f);
                    float telegraphSmooth = telegraph * telegraph;

                    posOffset = new Vector3(0f, hoverWave * (0.045f + charge * 0.025f) + telegraphSmooth * 0.03f, 0f);
                    scaleMul = 1f + charge * 0.05f + telegraphSmooth * 0.10f + hoverWave * 0.015f;
                    amberCrystalRenderer.color = Color.Lerp(
                        new Color(0.94f, 0.78f, 0.36f, 1f),
                        new Color(1.00f, 0.99f, 0.74f, 1f),
                        Mathf.Clamp01(charge * 0.45f + telegraphSmooth * 0.55f));
                }

                amberCrystalRenderer.transform.localPosition = _crystalBaseLocalPos + posOffset;
                amberCrystalRenderer.transform.localRotation = Quaternion.identity;
                amberCrystalRenderer.transform.localScale = new Vector3(
                    _crystalBaseLocalScale.x * scaleMul,
                    _crystalBaseLocalScale.y * scaleMul,
                    _crystalBaseLocalScale.z);
            }

            _crystalTimer -= Time.deltaTime;
            if (_crystalTimer > 0f) return;

            EnemyBase target = FindHighestHpEnemy();
            if (target == null)
            {
                _crystalTimer = 0.45f;
                return;
            }

            FireAmberCrystalZap(target);
            _crystalTimer = interval;
        }

        private void FireAmberCrystalZap(EnemyBase target)
        {
            _crystalFlashTimer = 0.30f;
            Vector3 origin = amberCrystalRenderer != null
                ? amberCrystalRenderer.transform.position + Vector3.up * 0.25f
                : new Vector3(2.10f, -0.45f, 0f);
            Vector3 targetPos = target.transform.position;

            float dmg = 36f + (_crystalLevel - 1) * 22f;

            SoundManager.PlayCrystalZap();
            CombatVFX.SpawnAmberCrystalZap(origin, targetPos);

            target.TakeDamage(dmg, BirdElement.Solar, BirdAttackTag.SolarBeamCrit | BirdAttackTag.AntiAirChain);

            if (experienceManager != null)
            {
                int bonusXp = 6 + (_crystalLevel - 1) * 2;
                experienceManager.SpawnBonusFeather(targetPos, bonusXp);
            }
        }

        private void UpdateWindTotem()
        {
            if (_windTotemLevel <= 0) return;

            float flashPulse = 0f;
            if (_windBreezeFlashTimer > 0f)
            {
                _windBreezeFlashTimer = Mathf.Max(0f, _windBreezeFlashTimer - Time.deltaTime);
                float progress = 1f - (_windBreezeFlashTimer / WindTotemFlashDuration);
                flashPulse = Mathf.Sin(progress * Mathf.PI);
            }

            float revolutionsPerSec = (0.36f + _windTotemLevel * 0.11f) * (1f + flashPulse * 0.70f);
            _windSpinPhase += revolutionsPerSec * Time.deltaTime;

            Color glowTint = Color.Lerp(Color.white, new Color(0.84f, 1.00f, 0.94f, 1f), flashPulse * 0.85f);

            if (windTotemBladesTransform != null && windTotemBladesTransform.gameObject.activeSelf)
            {
                AnimPose6 pose = ProceduralAnimationController.EvaluateLoop(AnimClip6Id.StructureWindTotemSpin, _windSpinPhase, out _);
                float scaleBoost = 1f + flashPulse * 0.10f;
                windTotemBladesTransform.localRotation = Quaternion.Euler(0f, 0f, pose.RotationZ);
                windTotemBladesTransform.localScale = new Vector3(
                    _windBladesBaseLocalScale.x * pose.ScaleMultiplier.x * scaleBoost,
                    _windBladesBaseLocalScale.y * pose.ScaleMultiplier.y * scaleBoost,
                    _windBladesBaseLocalScale.z);

                if (_windBladesRenderer != null)
                {
                    _windBladesRenderer.color = glowTint;
                }

                if (windTotemBaseRenderer != null && windTotemBaseRenderer.gameObject.activeSelf)
                {
                    windTotemBaseRenderer.color = glowTint;
                    float basePulse = 1f + flashPulse * 0.05f;
                    windTotemBaseRenderer.transform.localScale = new Vector3(
                        _windBaseLocalScale.x * basePulse,
                        _windBaseLocalScale.y * basePulse,
                        _windBaseLocalScale.z);
                }
            }
            else if (windTotemBaseRenderer != null && windTotemBaseRenderer.gameObject.activeSelf)
            {
                float breeze = Mathf.Sin(_windSpinPhase * Mathf.PI * 2f);
                float swayAngle = breeze * (3.2f + flashPulse * 4.0f);
                float pulse = 1f + Mathf.Abs(breeze) * 0.03f + flashPulse * 0.08f;
                windTotemBaseRenderer.transform.localPosition = _windBaseLocalPos + new Vector3(0f, Mathf.Abs(breeze) * 0.02f + flashPulse * 0.03f, 0f);
                windTotemBaseRenderer.transform.localRotation = Quaternion.Euler(0f, 0f, swayAngle);
                windTotemBaseRenderer.transform.localScale = new Vector3(
                    _windBaseLocalScale.x * pulse,
                    _windBaseLocalScale.y * pulse,
                    _windBaseLocalScale.z);
                windTotemBaseRenderer.color = glowTint;
            }

            _windBreezeTimer -= Time.deltaTime;
            if (_windBreezeTimer <= 0f)
            {
                EmitWindTotemBreeze();
                _windBreezeTimer = WindTotemBreezeInterval;
            }
        }

        private void EmitWindTotemBreeze()
        {
            _windBreezeFlashTimer = WindTotemFlashDuration;

            Vector3 origin;
            if (windTotemBladesTransform != null && windTotemBladesTransform.gameObject.activeSelf)
            {
                origin = windTotemBladesTransform.position;
            }
            else if (windTotemBaseRenderer != null && windTotemBaseRenderer.gameObject.activeSelf)
            {
                origin = windTotemBaseRenderer.transform.position + Vector3.up * 0.25f;
            }
            else
            {
                origin = new Vector3(-2.15f, -1.65f, 0f);
            }

            Vector3 targetGridCenter = GetBirdGridCenter();
            CombatVFX.SpawnWindTotemBreeze(origin, targetGridCenter);
        }

        private Vector3 GetBirdGridCenter()
        {
            if (_gridManager == null)
            {
                _gridManager = FindAnyObjectByType<GridManager>();
            }

            if (_gridManager != null && _gridManager.Slots != null && _gridManager.Slots.Count > 0)
            {
                Vector3 sum = Vector3.zero;
                int count = 0;
                for (int i = 0; i < _gridManager.Slots.Count; i++)
                {
                    NestSlot slot = _gridManager.Slots[i];
                    if (slot != null && slot.IsUnlocked)
                    {
                        sum += slot.transform.position;
                        count++;
                    }
                }

                if (count > 0)
                {
                    return sum / count;
                }
            }

            return new Vector3(0f, -2.55f, 0f);
        }

        private void UpdateThornShake()
        {
            if (thornBarricadeRenderer == null || !thornBarricadeRenderer.gameObject.activeSelf) return;

            // Keep the Thorn Barricade fence completely stationary (zero idle sway/wobble).
            thornBarricadeRenderer.transform.localPosition = _thornBaseLocalPos;
            thornBarricadeRenderer.transform.localRotation = Quaternion.identity;
            thornBarricadeRenderer.transform.localScale = _thornBaseLocalScale;

            float ratio = _maxBarricadeHits > 0 ? (float)_remainingBarricadeHits / _maxBarricadeHits : 1f;
            Color damageTint = Color.Lerp(new Color(0.75f, 0.56f, 0.44f, 0.90f), Color.white, ratio);

            if (_thornShakeTimer > 0f)
            {
                _thornShakeTimer = Mathf.Max(0f, _thornShakeTimer - Time.deltaTime);
                float flash = Mathf.Clamp01(_thornShakeTimer / 0.36f);
                thornBarricadeRenderer.color = Color.Lerp(damageTint, new Color(1.00f, 0.72f, 0.56f, 1f), flash);
            }
            else
            {
                thornBarricadeRenderer.color = damageTint;
            }
        }

        private static EnemyBase FindFrontMostEnemy()
        {
            List<EnemyBase> enemies = EnemyBase.ActiveEnemies;
            EnemyBase closest = null;
            float lowestY = float.MaxValue;

            for (int i = 0; i < enemies.Count; i++)
            {
                EnemyBase enemy = enemies[i];
                if (enemy == null || !enemy.IsAlive) continue;

                float y = enemy.transform.position.y;
                if (y < lowestY)
                {
                    lowestY = y;
                    closest = enemy;
                }
            }

            return closest;
        }

        private static EnemyBase FindHighestHpEnemy()
        {
            List<EnemyBase> enemies = EnemyBase.ActiveEnemies;
            EnemyBase strongest = null;
            float bestHp = -1f;

            for (int i = 0; i < enemies.Count; i++)
            {
                EnemyBase enemy = enemies[i];
                if (enemy == null || !enemy.IsAlive) continue;

                if (enemy.CurrentHp > bestHp)
                {
                    bestHp = enemy.CurrentHp;
                    strongest = enemy;
                }
            }

            return strongest;
        }
    }
}
