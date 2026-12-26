using System.Collections;
using AvianBastion.Combat;
using AvianBastion.Core;
using AvianBastion.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AvianBastion.Grid
{
    /// <summary>
    /// Runtime instance of a bird placed inside a NestSlot on the bastion grid.
    /// Automatically fires projectiles upward when a targetable enemy enters its column.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class BirdUnit : MonoBehaviour
    {
        private const int DefaultBaseSortingOrder = 10;

        [Header("Visual References")]
        [SerializeField] private SpriteRenderer iconRenderer;
        [SerializeField] private Canvas labelCanvas;
        [SerializeField] private TextMeshProUGUI levelText;
        [SerializeField] private TextMeshProUGUI nameText;

        [Header("Combat")]
        [SerializeField] private Projectile projectilePrefab;
        [SerializeField] private float projectileSpeed = 9.5f;
        [SerializeField] private float muzzleOffsetY = 0.35f;

        private BirdDataSO _data;
        private int _level = 1;
        private NestSlot _currentSlot;
        private Vector3 _homeScale = Vector3.one;
        private Coroutine _popRoutine;

        private WaveManager _waveManager;
        private SacredTree _sacredTree;
        private RogueliteModifierManager _modifierManager;
        private Transform _projectilesRoot;
        private float _fireCooldown;
        private bool _isDragging;
        private int _solarShotCounter;
        private int _frostShotCounter;
        private int _totalShotCounter;
        private float _stunRemainingTime;
        private float _freezeRemainingTime;
        private float _sporeDebuffRemainingTime;
        private float _sporeSpeedMultiplier = 1f;
        private Transform _stunStarsRoot;
        private SpriteRenderer _freezeOverlayRenderer;
        private SpriteRenderer _contactShadowRenderer;
        private static Sprite _sharedStarSprite;
        private static Sprite _sharedIceBlockSprite;
        private static Sprite _sharedLevelPillSprite;

        // 6-frame procedural animation state (Idle loop, Attack anticipation/lunge/recoil, Merge spin+glow)
        private const float AttackAnimDuration = 0.24f;
        private const float MergeAnimDuration = 0.44f;
        private float _animSeed;
        private float _attackAnimTimer;
        private float _mergeAnimTimer;
        private Vector3 _iconBaseLocalPos = Vector3.zero;
        private Vector3 _iconBaseLocalScale = new Vector3(0.94f, 0.94f, 1f);
        private bool _capturedIconBase;

        public BirdDataSO Data => _data;
        public int Level => _level;
        public NestSlot CurrentSlot => _currentSlot;
        public Vector3 HomeScale => _homeScale;
        public bool IsDragging => _isDragging;
        public bool IsStunned => _stunRemainingTime > 0f;
        public bool IsFrozen => _freezeRemainingTime > 0f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticStarCache()
        {
            _sharedStarSprite = null;
            _sharedIceBlockSprite = null;
            _sharedLevelPillSprite = null;
        }

        public void ConfigureVisualReferences(
            SpriteRenderer icon,
            Canvas worldLabelCanvas,
            TextMeshProUGUI levelLabel,
            TextMeshProUGUI nameLabel)
        {
            iconRenderer = icon;
            labelCanvas = worldLabelCanvas;
            levelText = levelLabel;
            nameText = nameLabel;
            if (nameText != null)
            {
                nameText.text = string.Empty;
                nameText.gameObject.SetActive(false);
            }
        }

        public void ConfigureCombatReferences(Projectile projPrefab, float speed = 9.5f)
        {
            projectilePrefab = projPrefab;
            projectileSpeed = Mathf.Max(1f, speed);
        }

        public void BindCombatSystems(WaveManager waveManager, SacredTree sacredTree, Transform projectilesContainer)
        {
            _waveManager = waveManager;
            _sacredTree = sacredTree;
            _projectilesRoot = projectilesContainer;
        }

        public void SetDragging(bool dragging)
        {
            _isDragging = dragging;
        }

        public void Initialize(BirdDataSO birdData, int startLevel, NestSlot slot, float visualScale = 1f)
        {
            _data = birdData;
            _level = Mathf.Max(1, startLevel);
            _homeScale = Vector3.one * Mathf.Max(0.1f, visualScale);
            transform.localScale = _homeScale;
            _animSeed = Random.Range(0f, 12f);

            if (iconRenderer != null && !_capturedIconBase)
            {
                _iconBaseLocalPos = iconRenderer.transform.localPosition;
                _iconBaseLocalScale = iconRenderer.transform.localScale;
                _capturedIconBase = true;
            }

            RefreshVisuals();
            EnsureContactShadowVisual();
            SetSortingOrder(DefaultBaseSortingOrder);

            if (slot != null)
            {
                slot.AssignBird(this, snapToSlot: true);
            }

            _fireCooldown = 0.25f;
            _solarShotCounter = 0;
            _frostShotCounter = 0;
            _totalShotCounter = 0;
            _stunRemainingTime = 0f;
            _freezeRemainingTime = 0f;
            _sporeDebuffRemainingTime = 0f;
            _sporeSpeedMultiplier = 1f;
            if (_stunStarsRoot != null) _stunStarsRoot.gameObject.SetActive(false);
            if (_freezeOverlayRenderer != null) _freezeOverlayRenderer.gameObject.SetActive(false);
            PlayPopAnimation();
        }

        public void ApplyStun(float duration)
        {
            if (duration <= 0f) return;
            _stunRemainingTime = Mathf.Max(_stunRemainingTime, duration);
            EnsureStunStarsVisual();
            if (_stunStarsRoot != null)
            {
                _stunStarsRoot.gameObject.SetActive(true);
            }

            FloatingCombatText.SpawnStatus(transform.position + Vector3.up * 0.52f, Loc.T("DİKEN! SERSEM", "STUNNED!"));
            HapticManager.Medium();
        }

        public void ApplyFreeze(float duration)
        {
            if (duration <= 0f) return;
            _freezeRemainingTime = Mathf.Max(_freezeRemainingTime, duration);
            EnsureFreezeOverlayVisual();
            if (_freezeOverlayRenderer != null)
            {
                _freezeOverlayRenderer.gameObject.SetActive(true);
            }

            HapticManager.Medium();
        }

        public void BreakFreezeByDrag()
        {
            if (_freezeRemainingTime <= 0f) return;
            _freezeRemainingTime = 0f;
            if (_freezeOverlayRenderer != null) _freezeOverlayRenderer.gameObject.SetActive(false);
            if (iconRenderer != null) iconRenderer.color = StageManager.ActiveBiomeCharacterTint;
            CombatVFX.SpawnIceBurst(transform.position);
        }

        public void ApplyAttackSpeedDebuff(float speedMultiplier, float duration)
        {
            if (duration <= 0f) return;
            _sporeSpeedMultiplier = Mathf.Min(_sporeSpeedMultiplier, Mathf.Clamp(speedMultiplier, 0.35f, 1f));
            _sporeDebuffRemainingTime = Mathf.Max(_sporeDebuffRemainingTime, duration);
        }

        private void Update()
        {
            UpdateStatusEffects();
            UpdateFlightAnimation();

            if (_isDragging || IsStunned || IsFrozen || _data == null || _currentSlot == null || projectilePrefab == null)
            {
                return;
            }

            if (_sacredTree == null)
            {
                _sacredTree = FindAnyObjectByType<SacredTree>();
            }

            if (_sacredTree != null && _sacredTree.IsDefeated)
            {
                return;
            }

            if (_fireCooldown > 0f)
            {
                _fireCooldown -= Time.deltaTime;
                return;
            }

            if (_waveManager == null)
            {
                _waveManager = FindAnyObjectByType<WaveManager>();
            }

            if (_waveManager == null)
            {
                return;
            }

            if (!_waveManager.HasTargetableEnemyInColumn(_currentSlot.Column, _data.AttackTags, transform.position.y))
            {
                return;
            }

            if (_modifierManager == null)
            {
                _modifierManager = FindAnyObjectByType<RogueliteModifierManager>();
            }

            float speedMultiplier = (_modifierManager != null ? _modifierManager.GetAttackSpeedMultiplier(_data) : 1f) * _sporeSpeedMultiplier;
            FireProjectile();
            _fireCooldown = 1f / Mathf.Max(0.1f, _data.AttackSpeed * speedMultiplier);
        }

        private void UpdateFlightAnimation()
        {
            if (iconRenderer == null)
            {
                return;
            }

            if (!_capturedIconBase)
            {
                _iconBaseLocalPos = iconRenderer.transform.localPosition;
                _iconBaseLocalScale = iconRenderer.transform.localScale;
                _capturedIconBase = true;
            }

            // 1. Base 6-frame Idle loop (breathing + wing-flap + tail-wag), or dizzy stun / frozen stillness
            AnimPose6 finalPose = AnimPose6.Identity;
            if (!IsFrozen)
            {
                float t = Time.time + _animSeed;
                if (IsStunned)
                {
                    finalPose = ProceduralAnimationController.EvaluateLoop(AnimClip6Id.BirdStunned, t / 0.55f, out _);
                }
                else
                {
                    float idleCycle = (_data != null && _data.Element == BirdElement.Lightning) ? 1.05f : 1.32f;
                    finalPose = ProceduralAnimationController.EvaluateLoop(AnimClip6Id.BirdIdle, t / idleCycle, out _);
                }
            }

            // 2. 6-frame Attack anticipation -> lunge -> recoil overlay
            if (_attackAnimTimer > 0f)
            {
                _attackAnimTimer = Mathf.Max(0f, _attackAnimTimer - Time.unscaledDeltaTime);
                float progress = 1f - (_attackAnimTimer / AttackAnimDuration);
                AnimPose6 attackPose = ProceduralAnimationController.EvaluateOneShot(AnimClip6Id.BirdAttack, progress, out _);
                finalPose = AnimPose6.Combine(finalPose, attackPose);
            }

            // 3. 6-frame Merge 360-degree spin & glow leap (overrides idle while active)
            if (_mergeAnimTimer > 0f)
            {
                _mergeAnimTimer = Mathf.Max(0f, _mergeAnimTimer - Time.unscaledDeltaTime);
                float progress = 1f - (_mergeAnimTimer / MergeAnimDuration);
                finalPose = ProceduralAnimationController.EvaluateOneShot(AnimClip6Id.BirdMerge, progress, out _);
            }

            float levelVisualScale = GetLevelVisualScaleMultiplier();
            iconRenderer.transform.localPosition = _iconBaseLocalPos + finalPose.PositionOffset;
            iconRenderer.transform.localRotation = Quaternion.Euler(0f, 0f, _isDragging ? 0f : finalPose.RotationZ);
            iconRenderer.transform.localScale = new Vector3(
                _iconBaseLocalScale.x * levelVisualScale * finalPose.ScaleMultiplier.x,
                _iconBaseLocalScale.y * levelVisualScale * finalPose.ScaleMultiplier.y,
                _iconBaseLocalScale.z);

            // Subtle golden glow flash during 6-frame Merge spin leap
            if (_mergeAnimTimer > 0f && finalPose.GlowIntensity > 0.05f)
            {
                iconRenderer.color = Color.Lerp(StageManager.ActiveBiomeCharacterTint, new Color(1.00f, 0.96f, 0.62f, 1f), finalPose.GlowIntensity * 0.85f);
            }

            // Grounded contact shadow responds to drag lift, attack lunge & merge leap
            if (_contactShadowRenderer != null)
            {
                if (_isDragging)
                {
                    _contactShadowRenderer.transform.localPosition = new Vector3(0f, -0.58f, 0f);
                    _contactShadowRenderer.transform.localScale = new Vector3(0.66f, 0.19f, 1f);
                    _contactShadowRenderer.color = new Color(0.05f, 0.04f, 0.03f, 0.24f);
                }
                else
                {
                    float lift = Mathf.Clamp(finalPose.PositionOffset.y, -0.10f, 0.34f);
                    float liftNorm = Mathf.InverseLerp(-0.08f, 0.34f, lift);
                    float s = Mathf.Lerp(1.04f, 0.68f, liftNorm);
                    float a = Mathf.Lerp(0.42f, 0.20f, liftNorm);
                    _contactShadowRenderer.transform.localPosition = new Vector3(0f, -0.44f, 0f);
                    _contactShadowRenderer.transform.localScale = new Vector3(0.76f * s, 0.22f * s, 1f);
                    _contactShadowRenderer.color = new Color(0.05f, 0.04f, 0.03f, a);
                }
            }
        }

        private void EnsureContactShadowVisual()
        {
            if (_contactShadowRenderer == null)
            {
                GameObject shadowObj = new GameObject("BirdContactShadow");
                shadowObj.transform.SetParent(transform, false);
                shadowObj.transform.localPosition = new Vector3(0f, -0.44f, 0f);
                shadowObj.transform.localScale = new Vector3(0.76f, 0.22f, 1f);
                _contactShadowRenderer = shadowObj.AddComponent<SpriteRenderer>();
                _contactShadowRenderer.sprite = EnemyBase.GetOrCreateShadowSprite();
                _contactShadowRenderer.color = new Color(0.05f, 0.04f, 0.03f, 0.42f);
                _contactShadowRenderer.sortingOrder = DefaultBaseSortingOrder - 1;
            }

            _contactShadowRenderer.gameObject.SetActive(true);
        }

        private void FireProjectile()
        {
            _totalShotCounter++;
            float dmgMultiplier = _modifierManager != null ? _modifierManager.GetDamageMultiplier(_data) : 1f;
            bool isCrit = _modifierManager != null && _modifierManager.CritChance > 0f && Random.value < _modifierManager.CritChance;
            if (isCrit)
            {
                dmgMultiplier *= _modifierManager.CritDamageMultiplier;
            }

            int extraBounces = _modifierManager != null ? _modifierManager.ExtraChainBounceCount : 0;
            bool applyKnockback = _modifierManager != null && _modifierManager.HasKnockbackStrike && (_totalShotCounter % 4 == 0);
            float knockbackDistance = _modifierManager != null ? _modifierManager.KnockbackPushDistance : 0.55f;
            bool triggerMultishot = _modifierManager != null && _modifierManager.MultishotChance > 0f && Random.value < _modifierManager.MultishotChance;

            Vector3 spawnPos = transform.position + new Vector3(0f, muzzleOffsetY, 0f);

            // Solar Crane: piercing lane-wide golden light beam + every 5th shot Critical Explosion
            if (_data.Element == BirdElement.Solar || (_data.AttackTags & BirdAttackTag.SolarBeamCrit) != 0)
            {
                FireSolarBeam(spawnPos, dmgMultiplier * (triggerMultishot ? 1.55f : 1f), isCrit, applyKnockback, knockbackDistance);
                _attackAnimTimer = AttackAnimDuration;
                return;
            }

            // Kar Baykuşu (and Frost Hybrids): every 4th shot spawns the SINGLE central FrostPatch (x=0, y=1.15, r=1.45f, 3.5s) if none is active!
            bool dropFrostPatch = false;
            float frostRadius = 1.45f;
            float frostDuration = 3.5f;
            if (_data.Element == BirdElement.Ice || (_data.Element == BirdElement.Hybrid && (_data.AttackTags & BirdAttackTag.PiercingSlow) != 0))
            {
                _frostShotCounter++;
                if (_frostShotCounter % 4 == 0 && !CombatVFX.HasActiveFrostPatch)
                {
                    dropFrostPatch = true;
                    frostRadius = 1.45f + (_level - 1) * 0.18f;
                    frostDuration = 3.5f + (_level - 1) * 0.45f;
                }
            }

            if (triggerMultishot)
            {
                Vector3 leftPos = spawnPos + new Vector3(-0.17f, 0f, 0f);
                Vector3 rightPos = spawnPos + new Vector3(0.17f, 0f, 0f);
                Projectile p1 = Instantiate(projectilePrefab, leftPos, Quaternion.identity, _projectilesRoot);
                p1.Initialize(new ProjectileSpec(_data, _level, dmgMultiplier, isCrit, extraBounces, applyKnockback, dropFrostPatch, frostRadius, frostDuration, knockbackDistance), projectileSpeed);
                Projectile p2 = Instantiate(projectilePrefab, rightPos, Quaternion.identity, _projectilesRoot);
                p2.Initialize(new ProjectileSpec(_data, _level, dmgMultiplier, isCrit, extraBounces, applyKnockback, false, 1.45f, 3.5f, knockbackDistance), projectileSpeed);
            }
            else
            {
                Projectile proj = Instantiate(projectilePrefab, spawnPos, Quaternion.identity, _projectilesRoot);
                proj.Initialize(new ProjectileSpec(_data, _level, dmgMultiplier, isCrit, extraBounces, applyKnockback, dropFrostPatch, frostRadius, frostDuration, knockbackDistance), projectileSpeed);
            }

            _attackAnimTimer = AttackAnimDuration;
        }

        private void FireSolarBeam(Vector3 spawnPos, float dmgMultiplier, bool critCardTriggered = false, bool applyKnockback = false, float knockbackDistance = 0.55f)
        {
            _solarShotCounter++;
            bool isFifthFlash = (_solarShotCounter % 5) == 0;
            bool isCrit = isFifthFlash || critCardTriggered;

            float baseDmg = _data.GetDamageForLevel(_level) * Mathf.Max(0.1f, dmgMultiplier);
            float finalDamage = isFifthFlash ? baseDmg * 2.25f : baseDmg;

            CombatVFX.SpawnSolarBeam(spawnPos, topY: 4.85f, isCrit: isCrit);
            SoundManager.PlaySolarBeam(isCrit);

            if (isCrit)
            {
                FloatingCombatText.SpawnCritical(spawnPos + Vector3.up * 0.55f, "CRIT!");
                if (isFifthFlash)
                {
                    CameraShaker.TriggerShake(0.12f, 0.06f);
                }
            }

            int laneCol = _currentSlot.Column;
            System.Collections.Generic.List<EnemyBase> snapshot = new System.Collections.Generic.List<EnemyBase>(EnemyBase.ActiveEnemies);
            EnemyBase frontHitEnemy = null;
            float lowestHitY = float.MaxValue;

            for (int i = 0; i < snapshot.Count; i++)
            {
                EnemyBase enemy = snapshot[i];
                if (enemy == null || !enemy.IsAlive) continue;
                if (enemy.LaneColumn != laneCol) continue;
                if (enemy.transform.position.y <= transform.position.y) continue;
                if (!enemy.CanBeHitBy(_data.AttackTags)) continue;

                Vector3 hitPos = enemy.transform.position;
                if (hitPos.y < lowestHitY)
                {
                    lowestHitY = hitPos.y;
                    frontHitEnemy = enemy;
                }

                enemy.TakeDamage(finalDamage, _data.Element, _data.AttackTags);
                if (applyKnockback && enemy != null && enemy.IsAlive)
                {
                    enemy.ApplyStrongKnockback(knockbackDistance);
                }

                if (isCrit)
                {
                    CombatVFX.SpawnSolarCritFlash(hitPos);
                }
                else
                {
                    CombatVFX.SpawnSolarImpact(hitPos);
                }
            }

            // Hybrid Solar synergies: trigger secondary element effects from the front-most hit point!
            if (frontHitEnemy != null)
            {
                Vector3 anchorPos = frontHitEnemy.transform.position;

                if ((_data.AttackTags & BirdAttackTag.PiercingSlow) != 0)
                {
                    _frostShotCounter++;
                    if (_frostShotCounter % 4 == 0 && !CombatVFX.HasActiveFrostPatch)
                    {
                        float patchRadius = 1.45f + (_level - 1) * 0.18f;
                        float patchDuration = 3.5f + (_level - 1) * 0.45f;
                        CombatVFX.SpawnFrostPatch(anchorPos, patchRadius, patchDuration);
                    }
                }

                if ((_data.AttackTags & BirdAttackTag.AoE) != 0)
                {
                    float splashDamage = finalDamage * 0.55f;
                    float radiusSqr = 1.45f * 1.45f;
                    for (int i = 0; i < snapshot.Count; i++)
                    {
                        EnemyBase other = snapshot[i];
                        if (other == null || !other.IsAlive || other.LaneColumn == laneCol) continue;
                        if (((Vector2)other.transform.position - (Vector2)anchorPos).sqrMagnitude <= radiusSqr)
                        {
                            other.TakeDamage(splashDamage, _data.Element, _data.AttackTags);
                            CombatVFX.SpawnElementImpact(other.transform.position, BirdElement.Fire, BirdAttackTag.AoE);
                        }
                    }
                }

                int extraBounces = _modifierManager != null ? _modifierManager.ExtraChainBounceCount : 0;
                if ((_data.AttackTags & BirdAttackTag.AntiAirChain) != 0)
                {
                    ApplySolarChainBounce(snapshot, laneCol, anchorPos, maxChains: 2 + extraBounces, chainDamage: finalDamage * 0.55f);
                }
                else if (extraBounces > 0)
                {
                    ApplySolarChainBounce(snapshot, laneCol, anchorPos, maxChains: extraBounces, chainDamage: finalDamage * 0.50f);
                }
            }
        }

        private void ApplySolarChainBounce(
            System.Collections.Generic.List<EnemyBase> snapshot,
            int laneCol,
            Vector3 anchorPos,
            int maxChains,
            float chainDamage)
        {
            if (maxChains <= 0)
            {
                return;
            }

            float chainRadiusSqr = 2.35f * 2.35f;
            int chained = 0;
            Vector3 lastPos = anchorPos;
            for (int i = 0; i < snapshot.Count && chained < maxChains; i++)
            {
                EnemyBase other = snapshot[i];
                if (other == null || !other.IsAlive || other.LaneColumn == laneCol) continue;
                if (!other.CanBeHitBy(_data.AttackTags)) continue;
                if (other.transform.position.y < anchorPos.y - 0.15f) continue;
                if (((Vector2)other.transform.position - (Vector2)anchorPos).sqrMagnitude <= chainRadiusSqr)
                {
                    CombatVFX.SpawnZigzagLightning(lastPos, other.transform.position, _data.ProjectileColor);
                    other.TakeDamage(chainDamage, BirdElement.Lightning, _data.AttackTags);
                    lastPos = other.transform.position;
                    chained++;
                }
            }
        }

        private void UpdateStatusEffects()
        {
            if (_freezeRemainingTime > 0f)
            {
                _freezeRemainingTime -= Time.deltaTime;
                if (_freezeRemainingTime <= 0f)
                {
                    _freezeRemainingTime = 0f;
                    if (_freezeOverlayRenderer != null) _freezeOverlayRenderer.gameObject.SetActive(false);
                }
            }

            if (_sporeDebuffRemainingTime > 0f)
            {
                _sporeDebuffRemainingTime -= Time.deltaTime;
                if (_sporeDebuffRemainingTime <= 0f)
                {
                    _sporeDebuffRemainingTime = 0f;
                    _sporeSpeedMultiplier = 1f;
                }
            }

            if (_stunRemainingTime > 0f)
            {
                _stunRemainingTime -= Time.deltaTime;
                if (_stunStarsRoot != null)
                {
                    _stunStarsRoot.gameObject.SetActive(true);
                    float angleBase = Time.time * 5.2f;
                    int count = _stunStarsRoot.childCount;
                    for (int i = 0; i < count; i++)
                    {
                        float a = angleBase + (i * Mathf.PI * 2f / Mathf.Max(1, count));
                        _stunStarsRoot.GetChild(i).localPosition = new Vector3(Mathf.Cos(a) * 0.36f, Mathf.Sin(a) * 0.13f, 0f);
                    }
                }

                if (_stunRemainingTime <= 0f)
                {
                    _stunRemainingTime = 0f;
                    if (_stunStarsRoot != null) _stunStarsRoot.gameObject.SetActive(false);
                }
            }

            if (iconRenderer != null)
            {
                if (_freezeRemainingTime > 0f) iconRenderer.color = new Color(0.55f, 0.88f, 1.00f, 1f);
                else if (_stunRemainingTime > 0f) iconRenderer.color = new Color(0.86f, 0.82f, 0.66f, 1f);
                else if (_sporeDebuffRemainingTime > 0f) iconRenderer.color = new Color(0.76f, 0.94f, 0.62f, 1f);
                else iconRenderer.color = StageManager.ActiveBiomeCharacterTint;
            }
        }

        private void EnsureFreezeOverlayVisual()
        {
            if (_freezeOverlayRenderer != null) return;

            GameObject iceObj = new GameObject("FreezeIceBlock");
            iceObj.transform.SetParent(transform, false);
            iceObj.transform.localScale = Vector3.one * 1.08f;
            _freezeOverlayRenderer = iceObj.AddComponent<SpriteRenderer>();
            _freezeOverlayRenderer.sprite = GetOrCreateIceBlockSprite();
            _freezeOverlayRenderer.color = new Color(0.68f, 0.95f, 1.00f, 0.62f);
            _freezeOverlayRenderer.sortingOrder = DefaultBaseSortingOrder + 5;
        }

        private static Sprite GetOrCreateIceBlockSprite()
        {
            if (_sharedIceBlockSprite != null) return _sharedIceBlockSprite;

            const int size = 64;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color32[] px = new Color32[size * size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Abs(x + 0.5f - 32f);
                    float dy = Mathf.Abs(y + 0.5f - 32f);
                    float dist = Mathf.Max(dx, dy);
                    if (dist > 28f)
                    {
                        px[y * size + x] = new Color32(0, 0, 0, 0);
                    }
                    else if (dist > 24f)
                    {
                        px[y * size + x] = new Color32(225, 250, 255, 235);
                    }
                    else
                    {
                        bool gleam = Mathf.Abs((x - y) - 8) < 4 || Mathf.Abs((x - y) + 12) < 3;
                        px[y * size + x] = gleam
                            ? new Color32(235, 252, 255, 195)
                            : new Color32(115, 220, 255, 145);
                    }
                }
            }

            tex.SetPixels32(px);
            tex.Apply();
            _sharedIceBlockSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 64f);
            return _sharedIceBlockSprite;
        }

        private void EnsureStunStarsVisual()
        {
            if (_stunStarsRoot != null) return;

            GameObject root = new GameObject("StunStarsRoot");
            root.transform.SetParent(transform, false);
            root.transform.localPosition = new Vector3(0f, 0.52f, 0f);
            _stunStarsRoot = root.transform;

            Sprite starSprite = GetOrCreateStarSprite();
            for (int i = 0; i < 3; i++)
            {
                GameObject starObj = new GameObject($"Star_{i}");
                starObj.transform.SetParent(_stunStarsRoot, false);
                starObj.transform.localScale = Vector3.one * 0.24f;
                SpriteRenderer sr = starObj.AddComponent<SpriteRenderer>();
                sr.sprite = starSprite;
                sr.color = new Color(1.00f, 0.90f, 0.18f, 1f);
                sr.sortingOrder = DefaultBaseSortingOrder + 6;
            }
        }

        private static Sprite GetOrCreateStarSprite()
        {
            if (_sharedStarSprite != null) return _sharedStarSprite;

            const int size = 32;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color32[] px = new Color32[size * size];
            Vector2 c = new Vector2(16f, 16f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 d = new Vector2(x + 0.5f, y + 0.5f) - c;
                    float dist = d.magnitude;
                    float angle = Mathf.Atan2(d.y, d.x);
                    float starR = 9.5f + 4.5f * Mathf.Cos(angle * 5f);
                    if (dist > starR)
                    {
                        px[y * size + x] = new Color32(0, 0, 0, 0);
                    }
                    else if (dist > starR - 2.2f)
                    {
                        px[y * size + x] = new Color32(20, 12, 6, 255);
                    }
                    else
                    {
                        px[y * size + x] = new Color32(255, 232, 64, 255);
                    }
                }
            }

            tex.SetPixels32(px);
            tex.Apply();
            _sharedStarSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 32f);
            return _sharedStarSprite;
        }

        public void AttachToSlot(NestSlot slot, bool snapPosition = true)
        {
            _currentSlot = slot;
            if (snapPosition && _currentSlot != null)
            {
                SnapToSlot();
            }
        }

        public void DetachFromSlot()
        {
            _currentSlot = null;
        }

        public void SnapToSlot()
        {
            if (_currentSlot == null)
            {
                return;
            }

            Vector3 slotPos = _currentSlot.transform.position;
            transform.position = new Vector3(slotPos.x, slotPos.y, 0f);
            transform.localScale = _homeScale;
        }

        public void SetHomeScale(float visualScale)
        {
            _homeScale = Vector3.one * Mathf.Max(0.1f, visualScale);
            transform.localScale = _homeScale;
        }

        public void UpgradeTo(BirdDataSO newData, int newLevel)
        {
            _data = newData;
            _level = Mathf.Max(1, newLevel);
            RefreshVisuals();
            SnapToSlot();
            _mergeAnimTimer = MergeAnimDuration;
            PlayPopAnimation(1.24f);
        }

        public void SetSortingOrder(int baseOrder)
        {
            if (_contactShadowRenderer != null)
            {
                _contactShadowRenderer.sortingOrder = baseOrder - 1;
            }

            if (iconRenderer != null)
            {
                iconRenderer.sortingOrder = baseOrder;
            }

            if (labelCanvas != null)
            {
                labelCanvas.sortingOrder = baseOrder + 2;
            }
        }

        public void ResetSortingOrder()
        {
            SetSortingOrder(DefaultBaseSortingOrder);
        }

        private float GetLevelVisualScaleMultiplier()
        {
            // Gradual visual growth by level without overflowing slot bounds:
            // Lv.1: 1.00x, Lv.2: 1.05x, Lv.3: 1.10x, Lv.4: 1.15x, Lv.5: 1.20x
            return 1f + Mathf.Clamp(_level - 1, 0, 4) * 0.05f;
        }

        private void GetLevelBadgeStyle(out string badgeLabel, out Color pillBgColor, out Color borderColor, out Color textColor)
        {
            if (_level >= 5)
            {
                badgeLabel = "MAX ★";
                pillBgColor = new Color32(0x7A, 0x1E, 0x12, 248); // Deep crimson-bronze
                borderColor = new Color32(0xFF, 0xD2, 0x3F, 255); // Bright gold rim
                textColor = new Color32(0xFF, 0xE6, 0x52, 255);   // Bright gold
            }
            else if (_level == 4)
            {
                badgeLabel = "Lv.4 ★★★";
                pillBgColor = new Color32(0x4A, 0x1C, 0x6B, 246); // Deep purple
                borderColor = new Color32(0xEB, 0xB0, 0xFF, 255); // Lilac-gold rim
                textColor = new Color32(0xF8, 0xD2, 0xFF, 255);   // Bright lilac-gold
            }
            else if (_level == 3)
            {
                badgeLabel = "Lv.3 ★★";
                pillBgColor = new Color32(0x12, 0x3B, 0x6E, 246); // Deep sapphire blue
                borderColor = new Color32(0x66, 0xD4, 0xFF, 255); // Crisp ice-blue rim
                textColor = new Color32(0x8A, 0xEA, 0xFF, 255);   // Bright ice blue
            }
            else if (_level == 2)
            {
                badgeLabel = "Lv.2 ★";
                pillBgColor = new Color32(0x14, 0x4A, 0x24, 246); // Deep emerald green
                borderColor = new Color32(0x62, 0xEA, 0x82, 255); // Crisp emerald rim
                textColor = new Color32(0x8A, 0xFF, 0xA4, 255);   // Bright light green
            }
            else
            {
                badgeLabel = "Lv.1";
                pillBgColor = new Color32(0x24, 0x1A, 0x14, 242); // Dark wood / charcoal
                borderColor = new Color32(0xC8, 0xB2, 0x98, 245); // Warm parchment rim
                textColor = new Color32(0xFF, 0xFF, 0xFF, 255);   // Crisp white
            }
        }

        public void RefreshVisuals()
        {
            if (_data == null)
            {
                return;
            }

            gameObject.name = $"Bird_{_data.BirdName}_Lv{_level}";

            if (iconRenderer != null)
            {
                iconRenderer.sprite = _data.Sprite;
                iconRenderer.color = StageManager.ActiveBiomeCharacterTint;
                if (_capturedIconBase)
                {
                    float levelScale = GetLevelVisualScaleMultiplier();
                    iconRenderer.transform.localScale = new Vector3(
                        _iconBaseLocalScale.x * levelScale,
                        _iconBaseLocalScale.y * levelScale,
                        _iconBaseLocalScale.z);
                }
            }

            if (levelText != null)
            {
                GetLevelBadgeStyle(out string badgeLabel, out Color pillBgColor, out Color borderColor, out Color textColor);

                levelText.gameObject.SetActive(true);
                levelText.text = badgeLabel;
                levelText.fontStyle = FontStyles.Bold;
                levelText.alignment = TextAlignmentOptions.Center;
                levelText.textWrappingMode = TextWrappingModes.NoWrap;
                levelText.overflowMode = TextOverflowModes.Overflow;
                levelText.enableAutoSizing = true;
                levelText.fontSizeMin = 20f;
                levelText.fontSizeMax = 29f;
                levelText.color = textColor;
                levelText.outlineWidth = 0.34f;
                levelText.outlineColor = new Color32(14, 8, 4, 255);

                RectTransform textRect = levelText.rectTransform;
                textRect.anchorMin = new Vector2(0.05f, -0.04f);
                textRect.anchorMax = new Vector2(0.95f, 0.30f);
                textRect.offsetMin = Vector2.zero;
                textRect.offsetMax = Vector2.zero;

                EnsureLevelBadgePill(pillBgColor, borderColor);
            }

            if (nameText != null)
            {
                nameText.text = string.Empty;
                nameText.gameObject.SetActive(false);
            }
        }

        private void EnsureLevelBadgePill(Color bgColor, Color borderColor)
        {
            if (levelText == null || labelCanvas == null) return;

            Transform existing = labelCanvas.transform.Find("LevelPillBackdrop");
            GameObject pillObj;
            Image pillImg;

            if (existing != null)
            {
                pillObj = existing.gameObject;
                pillImg = pillObj.GetComponent<Image>();
                if (pillImg == null)
                {
                    pillImg = pillObj.AddComponent<Image>();
                }
            }
            else
            {
                pillObj = new GameObject("LevelPillBackdrop");
                pillObj.transform.SetParent(labelCanvas.transform, false);
                pillObj.transform.SetAsFirstSibling();
                pillImg = pillObj.AddComponent<Image>();
            }

            pillImg.sprite = GetOrCreateLevelPillSprite();
            pillImg.type = Image.Type.Sliced;
            pillImg.color = bgColor;
            pillImg.raycastTarget = false;

            RectTransform pillRect = pillImg.rectTransform;
            pillRect.anchorMin = new Vector2(0.03f, -0.04f);
            pillRect.anchorMax = new Vector2(0.97f, 0.30f);
            pillRect.offsetMin = Vector2.zero;
            pillRect.offsetMax = Vector2.zero;

            Outline borderOutline = pillObj.GetComponent<Outline>();
            if (borderOutline == null)
            {
                borderOutline = pillObj.AddComponent<Outline>();
            }

            borderOutline.effectColor = borderColor;
            borderOutline.effectDistance = new Vector2(2.6f, -2.6f);
            borderOutline.useGraphicAlpha = true;
        }

        private static Sprite GetOrCreateLevelPillSprite()
        {
            if (_sharedLevelPillSprite != null) return _sharedLevelPillSprite;

            const int w = 64;
            const int h = 32;
            const float radius = 12f;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            Color32[] px = new Color32[w * h];

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float dx = Mathf.Max(0f, Mathf.Abs((x + 0.5f) - w * 0.5f) - (w * 0.5f - radius));
                    float dy = Mathf.Max(0f, Mathf.Abs((y + 0.5f) - h * 0.5f) - (h * 0.5f - radius));
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = Mathf.Clamp01((radius - dist) * 1.5f);
                    px[y * w + x] = new Color(1f, 1f, 1f, alpha);
                }
            }

            tex.SetPixels32(px);
            tex.Apply();
            _sharedLevelPillSprite = Sprite.Create(
                tex,
                new Rect(0, 0, w, h),
                new Vector2(0.5f, 0.5f),
                64f,
                0,
                SpriteMeshType.FullRect,
                new Vector4(14f, 10f, 14f, 10f));
            return _sharedLevelPillSprite;
        }

        public void PlayPopAnimation(float peakMultiplier = 1.2f)
        {
            if (!gameObject.activeInHierarchy)
            {
                return;
            }

            if (_popRoutine != null)
            {
                StopCoroutine(_popRoutine);
            }

            _popRoutine = StartCoroutine(PopRoutine(peakMultiplier));
        }

        private IEnumerator PopRoutine(float peakMultiplier)
        {
            const float upDuration = 0.08f;
            const float downDuration = 0.12f;

            Vector3 peakScale = _homeScale * peakMultiplier;
            float elapsed = 0f;

            while (elapsed < upDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / upDuration);
                transform.localScale = Vector3.Lerp(_homeScale, peakScale, t);
                yield return null;
            }

            elapsed = 0f;
            while (elapsed < downDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / downDuration);
                transform.localScale = Vector3.Lerp(peakScale, _homeScale, t);
                yield return null;
            }

            transform.localScale = _homeScale;
            _popRoutine = null;
        }
    }
}
