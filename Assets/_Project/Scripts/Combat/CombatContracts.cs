using AvianBastion.Data;
using UnityEngine;

namespace AvianBastion.Combat
{
    /// <summary>
    /// Shared combat contracts prepared for Phase 2 projectile & enemy systems.
    /// </summary>
    public interface IDamageable
    {
        bool IsAlive { get; }
        void TakeDamage(float amount, BirdElement element, BirdAttackTag attackTags);
    }

    public readonly struct ProjectileSpec
    {
        public readonly float Damage;
        public readonly BirdElement Element;
        public readonly BirdAttackTag AttackTags;
        public readonly Color Color;
        public readonly bool IsCrit;
        public readonly int ExtraChainBounces;
        public readonly bool ApplyKnockback;
        public readonly float KnockbackDistance;
        public readonly bool SpawnFrostPatch;
        public readonly float FrostPatchRadius;
        public readonly float FrostPatchDuration;

        public ProjectileSpec(
            BirdDataSO birdData,
            int level,
            float damageMultiplier = 1f,
            bool isCrit = false,
            int extraChainBounces = 0,
            bool applyKnockback = false,
            bool spawnFrostPatch = false,
            float frostPatchRadius = 1.45f,
            float frostPatchDuration = 3.5f,
            float knockbackDistance = 0.55f)
        {
            float baseDmg = birdData != null ? birdData.GetDamageForLevel(level) : 1f;
            Damage = baseDmg * Mathf.Max(0.1f, damageMultiplier);
            Element = birdData != null ? birdData.Element : BirdElement.Fire;
            AttackTags = birdData != null ? birdData.AttackTags : BirdAttackTag.SingleTarget;
            Color = birdData != null ? birdData.ProjectileColor : Color.white;
            IsCrit = isCrit;
            ExtraChainBounces = Mathf.Max(0, extraChainBounces);
            ApplyKnockback = applyKnockback;
            KnockbackDistance = Mathf.Max(0.1f, knockbackDistance);
            SpawnFrostPatch = spawnFrostPatch;
            FrostPatchRadius = Mathf.Max(0.5f, frostPatchRadius);
            FrostPatchDuration = Mathf.Max(0.5f, frostPatchDuration);
        }

        public ProjectileSpec(
            float damage,
            BirdElement element,
            BirdAttackTag tags,
            Color color,
            bool isCrit = false,
            int extraChainBounces = 0,
            bool applyKnockback = false,
            bool spawnFrostPatch = false,
            float frostPatchRadius = 1.45f,
            float frostPatchDuration = 3.5f,
            float knockbackDistance = 0.55f)
        {
            Damage = Mathf.Max(0.1f, damage);
            Element = element;
            AttackTags = tags;
            Color = color;
            IsCrit = isCrit;
            ExtraChainBounces = Mathf.Max(0, extraChainBounces);
            ApplyKnockback = applyKnockback;
            KnockbackDistance = Mathf.Max(0.1f, knockbackDistance);
            SpawnFrostPatch = spawnFrostPatch;
            FrostPatchRadius = Mathf.Max(0.5f, frostPatchRadius);
            FrostPatchDuration = Mathf.Max(0.5f, frostPatchDuration);
        }
    }
}
