using System.Collections.Generic;
using AvianBastion.Core;
using AvianBastion.Data;
using AvianBastion.Grid;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AvianBastion.Combat
{
    /// <summary>
    /// Base enemy marching down an active bastion grid column toward the Sacred Tree line.
    /// Supports Flying immunity (AntiAir required), Armor reduction (75% broken by ArmorShatter),
    /// Boss 5-hit Magic Shield, and Slow debuffs (PiercingSlow).
    /// </summary>
    public class EnemyBase : MonoBehaviour, IDamageable
    {
        public static readonly List<EnemyBase> ActiveEnemies = new List<EnemyBase>();

        private static readonly Color SlowTint = new Color(0.55f, 0.88f, 1.00f, 1f);
        private static readonly Color PoisonTint = new Color(0.62f, 1.00f, 0.56f, 1f);
        private static readonly Color ShamanHasteTint = new Color(0.88f, 0.62f, 1.00f, 1f);
        private static readonly Color FireFlashColor = new Color(1.00f, 0.30f, 0.20f, 1f);
        private static readonly Color VoltFlashColor = new Color(1.00f, 0.96f, 0.35f, 1f);
        private static readonly Color VenomFlashColor = new Color(0.32f, 1.00f, 0.36f, 1f);
        private static readonly Color SolarFlashColor = new Color(1.00f, 0.96f, 0.50f, 1f);
        private static readonly Color DefaultFlashColor = new Color(1.00f, 0.86f, 0.86f, 1f);

        [Header("Visual References")]
        [SerializeField] private SpriteRenderer bodyRenderer;
        [SerializeField] private Image hpBarFill;
        [SerializeField] private TextMeshProUGUI traitBadgeText;

        private EnemyDataSO _data;
        private GridManager _gridManager;
        private SacredTree _sacredTree;
        private WaveManager _waveManager;
        private RogueliteModifierManager _modifierManager;
        private SpriteRenderer _flightShadowRenderer;
        private static Sprite _sharedShadowSprite;

        private int _laneColumn;
        private float _maxHp;
        private float _currentHp;
        private float _baseSpeed;
        private float _speedScale = 1f;
        private float _breachLineY = -0.75f;

        private int _maxArmorStacks;
        private int _remainingArmorStacks;
        private int _remainingMagicShieldHits;
        private bool _isInsideFrostZone;
        private float _frostChillParticleTimer;
        private float _poisonRemainingTime;
        private float _poisonDps;
        private float _poisonTickTimer;
        private int _poisonStacks;
        private float _hasteRemainingTime;
        private float _hasteMultiplier = 1f;
        private float _hitFlashTimer;
        private float _hitSquashTimer;
        private const float HitSquashDuration = 0.22f;
        private Color _activeFlashColor = DefaultFlashColor;
        private float _shockShakeTimer;
        private float _bobSeed;
        private bool _isDead;

        // Archetype-specific runtime state
        private bool _isSplitChild;
        private bool _hasSplit;
        private bool _isElite;
        private bool _forceGroundTargetable;
        private float _hornetLaneSwitchTimer = 5.0f;
        private float _porcupineSpikeCooldown;
        private float _shamanChantTimer = 4.0f;
        private float _shamanCastAnimTimer;
        private float _wyvernFreezeTimer = 6.0f;
        private float _vampireBatShiftTimer = 3.0f;
        private int _overlordNextSummonThresholdPct = 75;
        private float _laneOffsetX;

        public EnemyDataSO Data => _data;
        public int LaneColumn => _laneColumn;
        public bool IsAlive => !_isDead && _currentHp > 0f;
        public bool IsBoss => _data != null && _data.IsBoss;
        public bool IsFlying => _data != null && _data.IsFlying && !_forceGroundTargetable;
        public bool IsArmored => _data != null && _data.IsArmored && _remainingArmorStacks > 0;
        public int RemainingArmorStacks => _remainingArmorStacks;
        public int RemainingMagicShieldHits => _remainingMagicShieldHits;
        public bool HasMagicShield => _remainingMagicShieldHits > 0;
        public float CurrentHp => _currentHp;
        public float MaxHp => _maxHp;

        public float CurrentDamageReduction
        {
            get
            {
                if (_data == null || !_data.IsArmored || _maxArmorStacks <= 0 || _remainingArmorStacks <= 0)
                {
                    return 0f;
                }

                float ratio = (float)_remainingArmorStacks / _maxArmorStacks;
                return Mathf.Min(0.68f, _data.ArmorDamageReduction) * ratio;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticRegistry()
        {
            ActiveEnemies.Clear();
            _sharedShadowSprite = null;
        }

        private void OnEnable()
        {
            if (!ActiveEnemies.Contains(this))
            {
                ActiveEnemies.Add(this);
            }
        }

        private void OnDisable()
        {
            ActiveEnemies.Remove(this);
        }

        public void ConfigureVisualReferences(SpriteRenderer spriteRenderer, Image healthFillImage, TextMeshProUGUI badgeLabel)
        {
            bodyRenderer = spriteRenderer;
            hpBarFill = healthFillImage;
            traitBadgeText = badgeLabel;
        }

        public void Initialize(
            EnemyDataSO enemyData,
            int laneColumn,
            float hpMultiplier,
            GridManager gridManager,
            SacredTree sacredTree,
            WaveManager waveManager = null,
            float speedMultiplier = 1f,
            bool isSplitChild = false,
            float laneOffsetX = 0f,
            bool isElite = false,
            bool forceGroundTargetable = false,
            int magicShieldHitsOverride = -1)
        {
            _data = enemyData;
            _laneColumn = laneColumn;
            _gridManager = gridManager;
            _sacredTree = sacredTree;
            _waveManager = waveManager != null ? waveManager : FindAnyObjectByType<WaveManager>();
            _modifierManager = FindAnyObjectByType<RogueliteModifierManager>();
            _breachLineY = sacredTree != null ? sacredTree.BreachLineY : 1.05f;
            _bobSeed = Random.Range(0f, 20f);
            _isDead = false;
            _isSplitChild = isSplitChild;
            _hasSplit = isSplitChild;
            _isElite = isElite;
            _forceGroundTargetable = forceGroundTargetable;
            _speedScale = Mathf.Max(0.25f, speedMultiplier);
            _laneOffsetX = laneOffsetX;

            _hornetLaneSwitchTimer = 5.0f;
            _porcupineSpikeCooldown = 0f;
            _shamanChantTimer = 4.0f;
            _shamanCastAnimTimer = 0f;
            _wyvernFreezeTimer = 6.0f;
            _vampireBatShiftTimer = 3.0f;
            _overlordNextSummonThresholdPct = 75;
            _isInsideFrostZone = false;
            _frostChillParticleTimer = 0f;
            _poisonRemainingTime = 0f;
            _poisonDps = 0f;
            _poisonTickTimer = 0f;
            _poisonStacks = 0;
            _hasteRemainingTime = 0f;
            _hasteMultiplier = 1f;

            _maxHp = Mathf.Max(1f, enemyData.MaxHp * Mathf.Max(0.20f, hpMultiplier));
            _currentHp = _maxHp;
            _baseSpeed = enemyData.MoveSpeed * _speedScale * (isSplitChild ? 1.45f : 1f);

            _maxArmorStacks = enemyData.ArmorShatterHitsRequired;
            _remainingArmorStacks = _maxArmorStacks;
            _remainingMagicShieldHits = magicShieldHitsOverride >= 0 ? magicShieldHitsOverride : enemyData.MagicShieldHits;

            gameObject.name = isSplitChild
                ? $"Enemy_{enemyData.EnemyName}_Baby_Col{laneColumn}"
                : (isElite ? $"Enemy_{enemyData.EnemyName}_Elite_Col{laneColumn}" : $"Enemy_{enemyData.EnemyName}_Col{laneColumn}");
            Vector3 targetScale = isSplitChild
                ? enemyData.VisualScale * 0.62f
                : (isElite ? enemyData.VisualScale * 1.14f : enemyData.VisualScale);
            transform.localScale = targetScale;

            if (bodyRenderer != null)
            {
                bodyRenderer.sprite = enemyData.Sprite;
                bodyRenderer.color = StageManager.ActiveBiomeCharacterTint;
                bodyRenderer.sortingOrder = enemyData.IsBoss ? 24 : (enemyData.IsFlying ? 22 : 16);
            }

            EnsureGroundOrFlightShadowVisual(enemyData.IsFlying, enemyData.IsBoss);

            UpdateHealthAndBadgeUI();
        }

        public const float FlyingNonAntiAirDamageMultiplier = 0.42f;
        public const float FlyingAntiAirBonusMultiplier = 1.45f;
        public const float FlyingKnockbackMultiplier = 0.45f;
        public const float FlyingFrostSlowMultiplier = 0.85f;
        public const int MaxPoisonStacks = 4;
        public const float PoisonStackBonusPerStack = 0.35f;

        public bool CanBeHitBy(BirdAttackTag attackTags)
        {
            return IsAlive;
        }

        public void TakeDamage(float amount, BirdElement element, BirdAttackTag attackTags)
        {
            if (!CanBeHitBy(attackTags) || amount <= 0f)
            {
                return;
            }

            // Boss Magic Shield absorbs the first N hits before HP can decrease
            if (_remainingMagicShieldHits > 0)
            {
                _remainingMagicShieldHits--;
                _hitFlashTimer = 0.09f;
                _hitSquashTimer = HitSquashDuration;
                UpdateHealthAndBadgeUI();

                if (_remainingMagicShieldHits == 0)
                {
                    CameraShaker.TriggerShake(0.18f, 0.11f);
                }

                return;
            }

            // ArmorShatter chips away armor stacks on Armored enemies
            bool armorFullyBroken = false;
            if (_data != null && _data.IsArmored && _remainingArmorStacks > 0 && (attackTags & BirdAttackTag.ArmorShatter) != 0)
            {
                _remainingArmorStacks = Mathf.Max(0, _remainingArmorStacks - 1);
                armorFullyBroken = _remainingArmorStacks == 0;
            }

            float reduction = CurrentDamageReduction;
            float elemResist = _data != null ? _data.ElementalResistance : 0f;
            float airMultiplier = IsFlying
                ? (((attackTags & BirdAttackTag.AntiAirChain) != 0) ? FlyingAntiAirBonusMultiplier : FlyingNonAntiAirDamageMultiplier)
                : 1f;
            float finalDamage = amount * (1f - reduction) * (1f - elemResist) * airMultiplier;

            // Apply elemental hit reactions + trigger 6-frame Squash & Stretch hit reaction
            _hitSquashTimer = HitSquashDuration;
            ApplyElementalReaction(element, attackTags, finalDamage);

            _currentHp = Mathf.Max(0f, _currentHp - finalDamage);

            if (armorFullyBroken)
            {
                CombatVFX.SpawnArmorBreakBurst(transform.position);
            }

            UpdateHealthAndBadgeUI();

            // Porcupine Bug retaliation: fires a spike at the front-most bird and stuns it for 1.5s
            if (_currentHp > 0f && _data != null && _data.Archetype == EnemyArchetype.PorcupineBug && _porcupineSpikeCooldown <= 0f)
            {
                TriggerPorcupineSpikeRetaliation();
            }

            // Swamp Leech split: splits into 2 smaller fast babies below 50% HP
            if (TryCheckSwampLeechSplit())
            {
                return;
            }

            // Mushroom Overlord Boss: summons 2 fast baby shadow bugs every 25% HP lost!
            CheckMushroomOverlordSummon();

            if (_currentHp <= 0f)
            {
                Die();
            }
        }

        public void ApplyStrongKnockback(float pushDistanceY)
        {
            ApplyKnockback(IsBoss ? pushDistanceY * 0.36f : pushDistanceY);
        }

        private void CheckMushroomOverlordSummon()
        {
            if (_isDead || _data == null || _data.Archetype != EnemyArchetype.MushroomOverlordBoss || _maxHp <= 0f)
            {
                return;
            }

            float hpPct = (_currentHp / _maxHp) * 100f;
            while (_overlordNextSummonThresholdPct >= 25 && hpPct <= _overlordNextSummonThresholdPct && _currentHp > 0f)
            {
                _overlordNextSummonThresholdPct -= 25;
                SoundManager.PlaySporeCloud();
                CombatVFX.SpawnSporeCloud(transform.position);
                _waveManager?.SpawnOverlordMinions(transform.position, _laneColumn, _speedScale);
            }
        }

        private void ApplyElementalReaction(BirdElement element, BirdAttackTag attackTags, float hitDamage)
        {
            _hitFlashTimer = 0.11f;
            _activeFlashColor = DefaultFlashColor;

            // Fire: bright fiery red flash + light backward recoil
            if (element == BirdElement.Fire || (attackTags & BirdAttackTag.AoE) != 0)
            {
                _activeFlashColor = FireFlashColor;
                ApplyKnockback(IsBoss ? 0.05f : 0.14f);
            }

            // Ice: normal ice shots deal pure damage without slow or permanent blue tint;
            // regional 40% slow + frost tint ONLY happens while physically inside an active FrostPatch!
            if (element == BirdElement.Ice)
            {
                _activeFlashColor = DefaultFlashColor;
            }

            // Lightning: rapid horizontal shock vibration + bright yellow flash
            if (element == BirdElement.Lightning || (attackTags & BirdAttackTag.AntiAirChain) != 0)
            {
                _shockShakeTimer = 0.22f;
                _activeFlashColor = VoltFlashColor;
            }

            // Earth: heavy physical backward knockback
            if (element == BirdElement.Earth || (attackTags & BirdAttackTag.ArmorShatter) != 0)
            {
                ApplyKnockback(IsBoss ? 0.10f : 0.34f);
            }

            // Venom: toxic green flash + Stacking Poison Damage-over-Time (True DoT, ignores armor/resist)
            if (element == BirdElement.Venom || (attackTags & BirdAttackTag.VenomDoT) != 0)
            {
                _activeFlashColor = VenomFlashColor;
                float dps = Mathf.Max(5.5f, hitDamage * 0.65f);
                ApplyPoison(dps, duration: 3.8f);
            }

            // Solar: golden radiant flash
            if (element == BirdElement.Solar || (attackTags & BirdAttackTag.SolarBeamCrit) != 0)
            {
                _activeFlashColor = SolarFlashColor;
            }
        }

        public void ApplyPoison(float dps, float duration)
        {
            _poisonStacks = Mathf.Min(MaxPoisonStacks, _poisonStacks + 1);
            _poisonDps = Mathf.Max(_poisonDps, dps);
            _poisonRemainingTime = Mathf.Max(_poisonRemainingTime, duration);
            if (_poisonTickTimer <= 0f)
            {
                _poisonTickTimer = 0.65f;
            }
        }

        public void ApplyShamanBlessing(float healPercent, float speedBoostMultiplier, float duration)
        {
            if (_isDead) return;

            float healAmount = _maxHp * Mathf.Clamp01(healPercent);
            if (healAmount > 0.5f && _currentHp < _maxHp)
            {
                _currentHp = Mathf.Min(_maxHp, _currentHp + healAmount);
                UpdateHealthAndBadgeUI();
            }

            _hasteMultiplier = Mathf.Max(_hasteMultiplier, speedBoostMultiplier);
            _hasteRemainingTime = Mathf.Max(_hasteRemainingTime, duration);
        }

        private void TriggerPorcupineSpikeRetaliation()
        {
            if (_gridManager == null) return;
            BirdUnit frontBird = _gridManager.GetFrontMostBirdInColumn(_laneColumn);
            if (frontBird == null) return;

            _porcupineSpikeCooldown = 3.0f;
            SoundManager.PlaySpike();
            BirdUnit targetBird = frontBird;
            CombatVFX.SpawnThornSpike(transform.position, targetBird.transform.position, () =>
            {
                if (targetBird != null && targetBird.gameObject.activeInHierarchy)
                {
                    targetBird.ApplyStun(1.5f);
                }
            });
        }

        private bool TryCheckSwampLeechSplit()
        {
            if (_isDead || _hasSplit || _isSplitChild || _data == null)
            {
                return false;
            }

            if (_data.Archetype != EnemyArchetype.SwampLeech)
            {
                return false;
            }

            if (_currentHp <= 0f || _currentHp > _maxHp * 0.50f)
            {
                return false;
            }

            _hasSplit = true;
            _isDead = true;

            SoundManager.PlaySplit();
            CombatVFX.SpawnLeechSplitSplash(transform.position);

            if (_waveManager != null)
            {
                _waveManager.SpawnLeechSplitBabies(transform.position, _data, _laneColumn, _maxHp, _speedScale);
            }

            Destroy(gameObject);
            return true;
        }

        private void ApplyKnockback(float pushDistanceY)
        {
            float effectivePush = IsFlying ? pushDistanceY * FlyingKnockbackMultiplier : pushDistanceY;
            Vector3 pos = transform.position;
            pos.y = Mathf.Min(3.65f, pos.y + effectivePush);
            transform.position = pos;
        }

        private void Update()
        {
            if (_isDead)
            {
                return;
            }

            if (_sacredTree != null && _sacredTree.IsDefeated)
            {
                return;
            }

            // Exact same-frame spatial FrostPatch check: 40% slow + icy tint ONLY while physically inside an active FrostPatch!
            _isInsideFrostZone = CombatVFX.IsPositionInsideAnyFrostPatch(transform.position);
            if (_isInsideFrostZone)
            {
                _frostChillParticleTimer -= Time.deltaTime;
                if (_frostChillParticleTimer <= 0f)
                {
                    _frostChillParticleTimer = 0.45f;
                    CombatVFX.SpawnFrostChillTick(transform.position);
                }
            }
            else
            {
                _frostChillParticleTimer = 0f;
            }

            // Tick shaman speed halo
            if (_hasteRemainingTime > 0f)
            {
                _hasteRemainingTime -= Time.deltaTime;
                if (_hasteRemainingTime <= 0f)
                {
                    _hasteMultiplier = 1f;
                }
            }

            // Tick Porcupine spike cooldown
            if (_porcupineSpikeCooldown > 0f)
            {
                _porcupineSpikeCooldown -= Time.deltaTime;
            }

            // Tick Venom Poison DoT (stacks up to 4x, ignores armor & elemental resist)
            if (_poisonRemainingTime > 0f)
            {
                _poisonRemainingTime -= Time.deltaTime;
                _poisonTickTimer -= Time.deltaTime;
                if (_poisonTickTimer <= 0f)
                {
                    _poisonTickTimer = 0.65f;
                    float stackMult = 1f + Mathf.Max(0, _poisonStacks - 1) * PoisonStackBonusPerStack;
                    float tickDmg = Mathf.Max(1f, _poisonDps * stackMult * 0.65f);
                    _currentHp = Mathf.Max(0f, _currentHp - tickDmg);
                    CombatVFX.SpawnVenomTickDrops(transform.position);
                    UpdateHealthAndBadgeUI();

                    if (TryCheckSwampLeechSplit())
                    {
                        return;
                    }

                    if (_currentHp <= 0f)
                    {
                        Die();
                        return;
                    }
                }

                if (_poisonRemainingTime <= 0f)
                {
                    _poisonStacks = 0;
                    _poisonDps = 0f;
                }
            }

            // Tick archetype active timers (Queen Hornet lane switch, Shadow Shaman chant aura)
            UpdateArchetypeBehaviors();

            // Tick hit flash color & procedural archetype animations
            UpdateBodyVisualReactions();

            // Move downward along column lane (ground enemies take 40% frost slow; flying enemies only 15%!)
            float globalSlow = _modifierManager != null ? _modifierManager.GlobalEnemySlowMultiplier : 1f;
            float frostZoneSlow = _isInsideFrostZone ? (IsFlying ? FlyingFrostSlowMultiplier : 0.60f) : 1f;
            float speed = _baseSpeed * frostZoneSlow * _hasteMultiplier * globalSlow;
            Vector3 pos = transform.position;
            pos.y -= speed * Time.deltaTime;

            if (_gridManager != null)
            {
                float targetX = _gridManager.GetColumnWorldX(_laneColumn) + _laneOffsetX;
                if (_data != null && _data.IsFlying)
                {
                    float swayFreq = (_data.Archetype == EnemyArchetype.QueenHornetBoss || _data.Archetype == EnemyArchetype.VampireBat) ? 7.5f : 4.8f;
                    targetX += Mathf.Sin((Time.time + _bobSeed) * swayFreq) * 0.13f;
                }

                pos.x = Mathf.Lerp(pos.x, targetX, Time.deltaTime * 8f);
            }

            transform.position = pos;

            // Check Sacred Tree breach line
            if (pos.y <= _breachLineY)
            {
                BreachBastion();
            }
        }

        private void UpdateArchetypeBehaviors()
        {
            if (_data == null) return;

            // Queen Hornet Boss: switches lane every 5 seconds with menacing buzz
            if (_data.Archetype == EnemyArchetype.QueenHornetBoss && _gridManager != null)
            {
                _hornetLaneSwitchTimer -= Time.deltaTime;
                if (_hornetLaneSwitchTimer <= 0f)
                {
                    _hornetLaneSwitchTimer = 5.0f;
                    int activeCols = Mathf.Max(1, _gridManager.ActiveColumns);
                    if (activeCols > 1)
                    {
                        int nextCol = _laneColumn;
                        for (int attempt = 0; attempt < 6 && nextCol == _laneColumn; attempt++)
                        {
                            nextCol = Random.Range(0, activeCols);
                        }

                        if (nextCol != _laneColumn)
                        {
                            Vector3 oldPos = transform.position;
                            _laneColumn = nextCol;
                            Vector3 previewPos = new Vector3(_gridManager.GetColumnWorldX(_laneColumn), oldPos.y, 0f);
                            SoundManager.PlayHornetBuzz();
                            CombatVFX.SpawnHornetLaneDash(oldPos, previewPos);
                        }
                    }
                }
            }

            // Vampire Bat: glides swiftly into an adjacent lane every 3 seconds
            if (_data.Archetype == EnemyArchetype.VampireBat && _gridManager != null)
            {
                _vampireBatShiftTimer -= Time.deltaTime;
                if (_vampireBatShiftTimer <= 0f)
                {
                    _vampireBatShiftTimer = 3.0f;
                    int activeCols = Mathf.Max(1, _gridManager.ActiveColumns);
                    if (activeCols > 1)
                    {
                        int dir = Random.value < 0.5f ? -1 : 1;
                        int nextCol = _laneColumn + dir;
                        if (nextCol < 0 || nextCol >= activeCols)
                        {
                            nextCol = _laneColumn - dir;
                        }

                        nextCol = Mathf.Clamp(nextCol, 0, activeCols - 1);
                        if (nextCol != _laneColumn)
                        {
                            Vector3 oldPos = transform.position;
                            _laneColumn = nextCol;
                            Vector3 nextPos = new Vector3(_gridManager.GetColumnWorldX(_laneColumn), oldPos.y, 0f);
                            SoundManager.PlayBatScreech();
                            CombatVFX.SpawnBatSwoopTrail(oldPos, nextPos);
                        }
                    }
                }
            }

            // Frost Wyvern Boss: every 6 seconds freezes all birds in a random column for 2 seconds (drag to break ice!)
            if (_data.Archetype == EnemyArchetype.FrostWyvernBoss && _gridManager != null)
            {
                _wyvernFreezeTimer -= Time.deltaTime;
                if (_wyvernFreezeTimer <= 0f)
                {
                    _wyvernFreezeTimer = 6.0f;
                    int activeCols = Mathf.Max(1, _gridManager.ActiveColumns);
                    int targetCol = Random.Range(0, activeCols);
                    float colX = _gridManager.GetColumnWorldX(targetCol);

                    SoundManager.PlayFrostBreath();
                    CombatVFX.SpawnFrostBreathColumn(colX, transform.position.y, -3.5f);
                    CameraShaker.TriggerShake(0.14f, 0.08f);

                    List<BirdUnit> colBirds = _gridManager.GetAllBirdsInColumn(targetCol);
                    for (int i = 0; i < colBirds.Count; i++)
                    {
                        if (colBirds[i] != null)
                        {
                            colBirds[i].ApplyFreeze(2.0f);
                        }
                    }
                }
            }

            // Shadow Shaman: every 4 seconds chants with purple staff aura -> heals & hastes allies in lane
            if (_data.Archetype == EnemyArchetype.ShadowShaman)
            {
                _shamanChantTimer -= Time.deltaTime;
                if (_shamanChantTimer <= 0f)
                {
                    _shamanChantTimer = 4.0f;
                    _shamanCastAnimTimer = 0.60f;
                    SoundManager.PlayChant();
                    CombatVFX.SpawnShamanChantAura(transform.position);

                    for (int i = 0; i < ActiveEnemies.Count; i++)
                    {
                        EnemyBase ally = ActiveEnemies[i];
                        if (ally != null && ally.IsAlive && ally.LaneColumn == _laneColumn)
                        {
                            ally.ApplyShamanBlessing(healPercent: 0.15f, speedBoostMultiplier: 1.35f, duration: 3.0f);
                        }
                    }
                }
            }
        }

        private void UpdateBodyVisualReactions()
        {
            if (bodyRenderer == null) return;

            if (_hitFlashTimer > 0f)
            {
                _hitFlashTimer -= Time.deltaTime;
                bodyRenderer.color = _activeFlashColor;
            }
            else if (_shamanCastAnimTimer > 0f)
            {
                bodyRenderer.color = new Color(0.95f, 0.55f, 1.00f, 1f);
            }
            else if (_poisonRemainingTime > 0f)
            {
                bodyRenderer.color = PoisonTint;
            }
            else if (_isInsideFrostZone)
            {
                bodyRenderer.color = SlowTint;
            }
            else if (_hasteRemainingTime > 0f)
            {
                bodyRenderer.color = ShamanHasteTint;
            }
            else
            {
                bodyRenderer.color = StageManager.ActiveBiomeCharacterTint;
            }

            // 6-Frame Archetype Locomotion Cycle + 6-Frame Hit Squash & Stretch Reaction
            float shakeX = 0f;
            if (_shockShakeTimer > 0f)
            {
                _shockShakeTimer -= Time.deltaTime;
                shakeX = Mathf.Sin(Time.time * 95f) * 0.10f;
            }
            else if (_isInsideFrostZone)
            {
                shakeX = Mathf.Sin((Time.time + _bobSeed) * 42f) * 0.04f;
            }

            AnimPose6 pose = AnimPose6.Identity;
            if (_data != null)
            {
                float t = Time.time + _bobSeed;
                switch (_data.Archetype)
                {
                    case EnemyArchetype.FastBug:
                    case EnemyArchetype.ArmoredBug:
                    case EnemyArchetype.PorcupineBug:
                    {
                        float cycleSec = _data.Archetype == EnemyArchetype.FastBug ? 0.56f : 0.78f;
                        pose = ProceduralAnimationController.EvaluateLoop(AnimClip6Id.EnemyBugWalk, t / cycleSec, out _);
                        break;
                    }

                    case EnemyArchetype.SwampLeech:
                    case EnemyArchetype.SporePuffer:
                    {
                        float cycleSec = _isSplitChild ? 0.58f : 1.05f;
                        pose = ProceduralAnimationController.EvaluateLoop(AnimClip6Id.EnemyCrawler, t / cycleSec, out _);
                        break;
                    }

                    case EnemyArchetype.FlyingCrow:
                    case EnemyArchetype.VampireBat:
                    case EnemyArchetype.QueenHornetBoss:
                    case EnemyArchetype.FrostWyvernBoss:
                    {
                        float cycleSec = (_data.Archetype == EnemyArchetype.QueenHornetBoss || _data.Archetype == EnemyArchetype.VampireBat) ? 0.48f : 0.72f;
                        pose = ProceduralAnimationController.EvaluateLoop(AnimClip6Id.EnemyFlyer, t / cycleSec, out _);

                        if (_flightShadowRenderer != null && _flightShadowRenderer.gameObject.activeSelf)
                        {
                            float altNorm = Mathf.InverseLerp(0.08f, 0.24f, pose.PositionOffset.y);
                            float shadowScale = Mathf.Lerp(0.88f, 0.66f, altNorm);
                            _flightShadowRenderer.transform.localScale = new Vector3(shadowScale * 0.85f, shadowScale * 0.30f, 1f);
                        }
                        break;
                    }

                    case EnemyArchetype.ForestGolemBoss:
                    case EnemyArchetype.MushroomOverlordBoss:
                    case EnemyArchetype.ShadowShaman:
                    case EnemyArchetype.CrystalTortoise:
                    {
                        float cycleSec = _data.IsBoss ? 1.55f : 1.18f;
                        pose = ProceduralAnimationController.EvaluateLoop(AnimClip6Id.EnemyHeavyStomp, t / cycleSec, out _);

                        if (_data.Archetype == EnemyArchetype.ShadowShaman && _shamanCastAnimTimer > 0f)
                        {
                            _shamanCastAnimTimer = Mathf.Max(0f, _shamanCastAnimTimer - Time.deltaTime);
                            float pulse = Mathf.Sin((_shamanCastAnimTimer / 0.60f) * Mathf.PI);
                            pose.PositionOffset.y += pulse * 0.16f;
                            pose.ScaleMultiplier.x *= 1f + pulse * 0.12f;
                            pose.ScaleMultiplier.y *= 1f + pulse * 0.12f;
                        }
                        break;
                    }
                }
            }

            // Layer 6-frame Squash & Stretch hit reaction cleanly on top of locomotion
            if (_hitSquashTimer > 0f)
            {
                _hitSquashTimer = Mathf.Max(0f, _hitSquashTimer - Time.deltaTime);
                float hitProgress = 1f - (_hitSquashTimer / HitSquashDuration);
                AnimPose6 hitPose = ProceduralAnimationController.EvaluateOneShot(AnimClip6Id.EnemyHitSquash, hitProgress, out _);
                pose = AnimPose6.Combine(pose, hitPose);
            }

            bodyRenderer.transform.localPosition = new Vector3(pose.PositionOffset.x + shakeX, pose.PositionOffset.y, 0f);
            bodyRenderer.transform.localRotation = Quaternion.Euler(0f, 0f, pose.RotationZ);
            bodyRenderer.transform.localScale = pose.ScaleMultiplier;

            // Keep grounded contact shadow subtly synced with bounce/stomp height for non-flying enemies
            if (_flightShadowRenderer != null && _flightShadowRenderer.gameObject.activeSelf && (_data == null || !_data.IsFlying))
            {
                float hop = Mathf.Clamp(pose.PositionOffset.y, -0.08f, 0.14f);
                float scaleFactor = Mathf.Lerp(1.06f, 0.88f, Mathf.InverseLerp(-0.08f, 0.14f, hop));
                float baseW = (_data != null && _data.IsBoss) ? 0.94f : 0.78f;
                float baseH = (_data != null && _data.IsBoss) ? 0.28f : 0.23f;
                _flightShadowRenderer.transform.localScale = new Vector3(baseW * scaleFactor, baseH * scaleFactor, 1f);
            }
        }

        private void EnsureGroundOrFlightShadowVisual(bool isFlying, bool isBoss)
        {
            if (_flightShadowRenderer == null)
            {
                GameObject shadowObj = new GameObject("ContactShadow");
                shadowObj.transform.SetParent(transform, false);
                _flightShadowRenderer = shadowObj.AddComponent<SpriteRenderer>();
                _flightShadowRenderer.sprite = GetOrCreateShadowSprite();
            }

            if (isFlying)
            {
                _flightShadowRenderer.transform.localPosition = new Vector3(0f, -0.46f, 0f);
                _flightShadowRenderer.transform.localScale = new Vector3(0.74f, 0.24f, 1f);
                _flightShadowRenderer.color = new Color(0.04f, 0.03f, 0.05f, 0.30f);
                _flightShadowRenderer.sortingOrder = 14;
            }
            else
            {
                float w = isBoss ? 0.94f : 0.78f;
                float h = isBoss ? 0.28f : 0.23f;
                _flightShadowRenderer.transform.localPosition = new Vector3(0f, isBoss ? -0.38f : -0.34f, 0f);
                _flightShadowRenderer.transform.localScale = new Vector3(w, h, 1f);
                _flightShadowRenderer.color = new Color(0.05f, 0.04f, 0.03f, isBoss ? 0.46f : 0.40f);
                _flightShadowRenderer.sortingOrder = isBoss ? 23 : 15;
            }

            _flightShadowRenderer.gameObject.SetActive(true);
        }

        public static Sprite GetOrCreateShadowSprite()
        {
            if (_sharedShadowSprite != null) return _sharedShadowSprite;

            const int size = 48;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color32[] px = new Color32[size * size];
            Vector2 c = new Vector2(24f, 24f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), c) / 22f;
                    float alpha = Mathf.Clamp01(1f - dist * dist);
                    px[y * size + x] = new Color(0f, 0f, 0f, alpha);
                }
            }

            tex.SetPixels32(px);
            tex.Apply();
            _sharedShadowSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 48f);
            return _sharedShadowSprite;
        }

        private void UpdateHealthAndBadgeUI()
        {
            if (hpBarFill != null && _maxHp > 0f)
            {
                hpBarFill.fillAmount = Mathf.Clamp01(_currentHp / _maxHp);
            }

            if (traitBadgeText != null && _data != null)
            {
                if (_remainingMagicShieldHits > 0)
                {
                    traitBadgeText.text = $"{Loc.T("KALKAN", "SHIELD")}: {_remainingMagicShieldHits}";
                    traitBadgeText.color = new Color(0.45f, 0.94f, 1f, 1f);
                }
                else if (_data.IsBoss)
                {
                    traitBadgeText.text = IsFlying
                        ? Loc.T("UÇAN BOSS!", "FLYING BOSS!")
                        : (_forceGroundTargetable ? Loc.T("BOSS (ALÇAK)", "BOSS (LOW)") : "BOSS!");
                    traitBadgeText.color = new Color(1f, 0.35f, 0.25f, 1f);
                }
                else if (IsFlying)
                {
                    traitBadgeText.text = Loc.T("UÇAN", "FLYING");
                    traitBadgeText.color = new Color(1f, 0.88f, 0.25f, 1f);
                }
                else if (_isElite && !_data.IsArmored)
                {
                    traitBadgeText.text = Loc.T("ELİT!", "ELITE!");
                    traitBadgeText.color = new Color(1.00f, 0.72f, 0.18f, 1f);
                }
                else if (_data.Archetype == EnemyArchetype.SwampLeech)
                {
                    traitBadgeText.text = string.Empty;
                }
                else if (_data.Archetype == EnemyArchetype.PorcupineBug)
                {
                    traitBadgeText.text = Loc.T("DİKENLİ", "SPIKED");
                    traitBadgeText.color = new Color(1.00f, 0.44f, 0.34f, 1f);
                }
                else if (_data.Archetype == EnemyArchetype.ShadowShaman)
                {
                    traitBadgeText.text = Loc.T("ŞAMAN", "SHAMAN");
                    traitBadgeText.color = new Color(0.88f, 0.45f, 1.00f, 1f);
                }
                else if (_data.Archetype == EnemyArchetype.CrystalTortoise)
                {
                    int resPct = Mathf.RoundToInt(_data.ElementalResistance * 100f);
                    traitBadgeText.text = Loc.T($"DİRENÇ %{resPct}", $"RES {resPct}%");
                    traitBadgeText.color = new Color(0.42f, 0.90f, 1.00f, 1f);
                }
                else if (_data.Archetype == EnemyArchetype.SporePuffer)
                {
                    traitBadgeText.text = Loc.T("SPORLU", "SPORE");
                    traitBadgeText.color = new Color(0.98f, 0.62f, 0.20f, 1f);
                }
                else if (_data.IsArmored)
                {
                    if (_remainingArmorStacks > 0)
                    {
                        int pct = Mathf.RoundToInt(CurrentDamageReduction * 100f);
                        traitBadgeText.text = Loc.T($"ZIRH %{pct}", $"ARMOR {pct}%");
                        traitBadgeText.color = new Color(0.80f, 0.86f, 0.96f, 1f);
                    }
                    else
                    {
                        traitBadgeText.text = Loc.T("KIRIK!", "BROKEN!");
                        traitBadgeText.color = new Color(1f, 0.45f, 0.30f, 1f);
                    }
                }
                else
                {
                    traitBadgeText.text = string.Empty;
                }
            }
        }

        private void BreachBastion()
        {
            if (BaseDefenseController.Instance != null && BaseDefenseController.Instance.TryInterceptBreach(this))
            {
                return;
            }

            int dmg = _data != null ? _data.BaseDamage : 10;

            if (_sacredTree != null)
            {
                _sacredTree.TakeBaseDamage(dmg);
            }
            else
            {
                GameEvents.RaiseBaseDamaged(dmg, 0);
            }

            // Bosses NEVER die on base breach: they slam the Sacred Tree, trigger impact VFX/shake,
            // and rebound back up the lane to march again until their HP actually reaches 0!
            if (_data != null && _data.IsBoss)
            {
                Vector3 hitPos = transform.position;
                CameraShaker.TriggerShake(0.24f, 0.14f);
                CombatVFX.SpawnThornSplinters(hitPos);
                ApplyStrongKnockback(2.65f);
                return;
            }

            _isDead = true;
            Destroy(gameObject);
        }

        private void Die()
        {
            _isDead = true;

            // Spore Puffer: releases toxic spore cloud on death, slowing birds in its lane by 40% for 2s!
            if (_data != null && _data.Archetype == EnemyArchetype.SporePuffer)
            {
                SoundManager.PlaySporeCloud();
                CombatVFX.SpawnSporeCloud(transform.position);
                if (_gridManager != null)
                {
                    List<BirdUnit> colBirds = _gridManager.GetAllBirdsInColumn(_laneColumn);
                    for (int i = 0; i < colBirds.Count; i++)
                    {
                        if (colBirds[i] != null)
                        {
                            colBirds[i].ApplyAttackSpeedDebuff(0.60f, 2.0f);
                        }
                    }
                }
            }

            int reward = _data != null ? _data.KillEnergyReward : 0;
            GameEvents.RaiseEnemyKilled(gameObject, reward);
            Destroy(gameObject);
        }
    }
}
