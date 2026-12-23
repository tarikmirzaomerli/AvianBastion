using System.Collections.Generic;
using AvianBastion.Data;
using UnityEngine;

namespace AvianBastion.Combat
{
    /// <summary>
    /// Upward-firing bird projectile supporting SingleTarget, PiercingSlow,
    /// AntiAirChain (hits Flying + chains lightning), ArmorShatter, and AoE splash.
    /// </summary>
    public class Projectile : MonoBehaviour
    {
        private const float DespawnTopY = 5.8f;
        private const float DefenseLineMinY = -0.75f;

        [Header("Visual & Physics")]
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private float moveSpeed = 9.5f;
        [SerializeField] private float hitRadius = 0.42f;
        [SerializeField] private float aoeRadius = 1.45f;
        [SerializeField] private float chainRadius = 2.35f;

        private ProjectileSpec _spec;
        private Vector3 _moveDirection = Vector3.up;
        private bool _ignoreFlyingImmunity;
        private int _remainingHits = 1;
        private bool _initialized;
        private bool _frostPatchSpawned;
        private readonly HashSet<EnemyBase> _hitEnemies = new HashSet<EnemyBase>();

        public void ConfigureVisualReferences(SpriteRenderer rendererComponent)
        {
            spriteRenderer = rendererComponent;
        }

        public void Initialize(ProjectileSpec spec, float speedOverride = -1f)
        {
            InitializeDirected(spec, Vector3.up, speedOverride, ignoreFlyingImmunity: false);
        }

        public void InitializeDirected(ProjectileSpec spec, Vector3 direction, float speedOverride = -1f, bool ignoreFlyingImmunity = false)
        {
            _spec = spec;
            _moveDirection = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector3.up;
            _ignoreFlyingImmunity = ignoreFlyingImmunity;
            _initialized = true;
            _frostPatchSpawned = false;
            _hitEnemies.Clear();

            if (speedOverride > 0f)
            {
                moveSpeed = speedOverride;
            }

            bool isPiercing = (_spec.AttackTags & BirdAttackTag.PiercingSlow) != 0;
            _remainingHits = isPiercing ? 2 : 1;

            float angle = Mathf.Atan2(_moveDirection.y, _moveDirection.x) * Mathf.Rad2Deg - 90f;
            transform.rotation = Quaternion.Euler(0f, 0f, angle);

            if (spriteRenderer != null)
            {
                spriteRenderer.color = _spec.Color;
            }
        }

        private void Update()
        {
            if (!_initialized)
            {
                return;
            }

            transform.position += _moveDirection * (moveSpeed * Time.deltaTime);

            Vector3 p = transform.position;
            if (p.y > DespawnTopY || p.y < -6f || Mathf.Abs(p.x) > 4.5f || (_moveDirection.y < 0f && p.y <= DefenseLineMinY))
            {
                Destroy(gameObject);
                return;
            }

            CheckHit();
        }

        private void CheckHit()
        {
            float hitRadiusSqr = hitRadius * hitRadius;
            Vector2 myPos = transform.position;
            EnemyBase closestTarget = null;
            float bestDistSqr = hitRadiusSqr;

            List<EnemyBase> enemies = EnemyBase.ActiveEnemies;
            for (int i = 0; i < enemies.Count; i++)
            {
                EnemyBase enemy = enemies[i];
                if (enemy == null || !enemy.IsAlive || _hitEnemies.Contains(enemy))
                {
                    continue;
                }

                if (!_ignoreFlyingImmunity && !enemy.CanBeHitBy(_spec.AttackTags))
                {
                    continue;
                }

                float distSqr = ((Vector2)enemy.transform.position - myPos).sqrMagnitude;
                if (distSqr <= bestDistSqr)
                {
                    bestDistSqr = distSqr;
                    closestTarget = enemy;
                }
            }

            if (closestTarget == null)
            {
                return;
            }

            ApplyImpact(closestTarget);
        }

        private void ApplyImpact(EnemyBase primaryTarget)
        {
            _hitEnemies.Add(primaryTarget);
            Vector3 impactPos = primaryTarget.transform.position;

            BirdAttackTag effectiveTags = _ignoreFlyingImmunity
                ? (_spec.AttackTags | BirdAttackTag.AntiAirChain)
                : _spec.AttackTags;

            primaryTarget.TakeDamage(_spec.Damage, _spec.Element, effectiveTags);
            CombatVFX.SpawnElementImpact(impactPos, _spec.Element, effectiveTags);

            // Single Active Central FrostPatch rule (x = 0, y = 1.15, r = 1.45f, 3.5s; max 1 active at any time!)
            if (_spec.SpawnFrostPatch && !_frostPatchSpawned)
            {
                _frostPatchSpawned = true;
                CombatVFX.SpawnFrostPatch(impactPos, _spec.FrostPatchRadius, _spec.FrostPatchDuration);
            }

            if (_spec.IsCrit)
            {
                CombatVFX.SpawnCritSparks(impactPos);
                FloatingCombatText.SpawnCritical(impactPos + Vector3.up * 0.30f, "CRIT!");
            }

            if (_spec.ApplyKnockback && primaryTarget != null && primaryTarget.IsAlive)
            {
                primaryTarget.ApplyStrongKnockback(_spec.KnockbackDistance);
            }

            // AoE Splash Damage
            if ((_spec.AttackTags & BirdAttackTag.AoE) != 0)
            {
                ApplyAoESplash(primaryTarget, impactPos);
            }

            // AntiAirChain Lightning Bounce (Balanced Volt: 2 base targets + 0.60x chain ratio, scales with ExtraChainBounces)
            if ((_spec.AttackTags & BirdAttackTag.AntiAirChain) != 0)
            {
                ApplyChainLightning(primaryTarget, impactPos, maxChains: 2 + _spec.ExtraChainBounces, damageRatio: 0.60f);
            }
            else if (_spec.ExtraChainBounces > 0)
            {
                // Roguelite Card: Zincirleme Şok (bounces to 1+ nearby enemy for 50% damage)
                ApplyChainLightning(primaryTarget, impactPos, maxChains: _spec.ExtraChainBounces, damageRatio: 0.50f);
            }

            _remainingHits--;
            if (_remainingHits <= 0)
            {
                Destroy(gameObject);
            }
        }

        private void ApplyAoESplash(EnemyBase primaryTarget, Vector3 center)
        {
            float radiusSqr = aoeRadius * aoeRadius;
            float splashDamage = _spec.Damage * 0.65f;

            List<EnemyBase> snapshot = new List<EnemyBase>(EnemyBase.ActiveEnemies);
            for (int i = 0; i < snapshot.Count; i++)
            {
                EnemyBase enemy = snapshot[i];
                if (enemy == null || enemy == primaryTarget || !enemy.IsAlive)
                {
                    continue;
                }

                if (!_ignoreFlyingImmunity && !enemy.CanBeHitBy(_spec.AttackTags))
                {
                    continue;
                }

                if (((Vector2)enemy.transform.position - (Vector2)center).sqrMagnitude <= radiusSqr)
                {
                    enemy.TakeDamage(splashDamage, _spec.Element, _spec.AttackTags);
                }
            }
        }

        private void ApplyChainLightning(EnemyBase primaryTarget, Vector3 origin, int maxChains = 3, float damageRatio = 0.78f)
        {
            if (origin.y < DefenseLineMinY)
            {
                return;
            }

            float radiusSqr = chainRadius * chainRadius;
            float chainDamage = _spec.Damage * damageRatio;

            List<EnemyBase> candidates = new List<EnemyBase>();
            List<EnemyBase> snapshot = new List<EnemyBase>(EnemyBase.ActiveEnemies);

            for (int i = 0; i < snapshot.Count; i++)
            {
                EnemyBase enemy = snapshot[i];
                if (enemy == null || enemy == primaryTarget || !enemy.IsAlive)
                {
                    continue;
                }

                if (!_ignoreFlyingImmunity && !enemy.CanBeHitBy(_spec.AttackTags))
                {
                    continue;
                }

                // Hard forward-only bounce rule: NEVER bounce backward toward the bird nest grid or below defense line!
                float candidateY = enemy.transform.position.y;
                if (candidateY < origin.y - 0.15f || candidateY < DefenseLineMinY)
                {
                    continue;
                }

                if (((Vector2)enemy.transform.position - (Vector2)origin).sqrMagnitude <= radiusSqr)
                {
                    candidates.Add(enemy);
                }
            }

            if (candidates.Count == 0)
            {
                return;
            }

            candidates.Sort((a, b) =>
            {
                float da = ((Vector2)a.transform.position - (Vector2)origin).sqrMagnitude;
                float db = ((Vector2)b.transform.position - (Vector2)origin).sqrMagnitude;
                return da.CompareTo(db);
            });

            int chainsApplied = 0;
            Vector3 lastPos = origin;
            for (int i = 0; i < candidates.Count && chainsApplied < maxChains; i++)
            {
                EnemyBase target = candidates[i];
                if (target == null || !target.IsAlive)
                {
                    continue;
                }

                Vector3 targetPos = target.transform.position;
                // Ensure every sequential hop also stays forward/level (never reverses downward!)
                if (targetPos.y < lastPos.y - 0.15f || targetPos.y < DefenseLineMinY)
                {
                    continue;
                }

                CombatVFX.SpawnZigzagLightning(lastPos, targetPos, _spec.Color);
                CombatVFX.SpawnLightningSparks(targetPos);
                target.TakeDamage(chainDamage, _spec.Element, _spec.AttackTags);
                lastPos = targetPos;
                chainsApplied++;
            }
        }
    }
}
