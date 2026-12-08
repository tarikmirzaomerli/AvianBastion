using System;
using UnityEngine;

namespace AvianBastion.Core
{
    /// <summary>
    /// Represents a single keyframe pose in the 6-frame procedural animation system.
    /// </summary>
    [Serializable]
    public struct AnimPose6
    {
        public Vector3 PositionOffset;
        public float RotationZ;
        public Vector3 ScaleMultiplier;
        public float GlowIntensity;

        public AnimPose6(Vector3 posOffset, float rotZ, Vector3 scaleMult, float glow = 0f)
        {
            PositionOffset = posOffset;
            RotationZ = rotZ;
            ScaleMultiplier = scaleMult;
            GlowIntensity = glow;
        }

        public static AnimPose6 Identity => new AnimPose6(Vector3.zero, 0f, Vector3.one, 0f);

        public static AnimPose6 SmoothLerp(in AnimPose6 a, in AnimPose6 b, float t)
        {
            float s = t * t * (3f - 2f * t); // SmoothStep cubic ease
            return new AnimPose6(
                Vector3.LerpUnclamped(a.PositionOffset, b.PositionOffset, s),
                Mathf.LerpUnclamped(a.RotationZ, b.RotationZ, s),
                Vector3.LerpUnclamped(a.ScaleMultiplier, b.ScaleMultiplier, s),
                Mathf.LerpUnclamped(a.GlowIntensity, b.GlowIntensity, s));
        }

        public static AnimPose6 Combine(in AnimPose6 basePose, in AnimPose6 overlayPose)
        {
            return new AnimPose6(
                basePose.PositionOffset + overlayPose.PositionOffset,
                basePose.RotationZ + overlayPose.RotationZ,
                new Vector3(
                    basePose.ScaleMultiplier.x * overlayPose.ScaleMultiplier.x,
                    basePose.ScaleMultiplier.y * overlayPose.ScaleMultiplier.y,
                    basePose.ScaleMultiplier.z * overlayPose.ScaleMultiplier.z),
                Mathf.Clamp01(basePose.GlowIntensity + overlayPose.GlowIntensity));
        }
    }

    public enum AnimClip6Id
    {
        // Birds (6-frame cycles)
        BirdIdle,
        BirdAttack,
        BirdMerge,
        BirdStunned,

        // Enemies & Bosses (6-frame cycles)
        EnemyBugWalk,
        EnemyCrawler,
        EnemyFlyer,
        EnemyHeavyStomp,
        EnemyHitSquash,

        // Base Defense Structures (6-frame cycles)
        StructureBeehiveIdle,
        StructureBeehiveFire,
        StructureThornIdle,
        StructureThornImpact,
        StructureCrystalCharge,
        StructureCrystalZap,
        StructureWindTotemSpin
    }

    /// <summary>
    /// 6-Keyframe (6-Phase) fluid procedural animation library and reusable controller component.
    /// Drives Birds (Idle/Attack/Merge), Enemies & Bosses (Archetype Locomotion + Hit Squash & Stretch),
    /// Base Defense Structures (Beehive/Thorn/Crystal/WindTotem), and perched Hub Sanctuary birds.
    /// </summary>
    public class ProceduralAnimationController : MonoBehaviour
    {
        public const int FrameCount = 6;

        [Header("Standalone / UI Mode")]
        [SerializeField] private AnimClip6Id defaultClip = AnimClip6Id.BirdIdle;
        [SerializeField] private float cycleDuration = 1.35f;
        [SerializeField] private float uiPositionPixels = 16f;
        [SerializeField] private bool useUnscaledTime = true;
        [SerializeField] private bool autoPlay = true;

        private RectTransform _rectTransform;
        private Vector2 _baseAnchoredPos;
        private Vector3 _baseLocalPos;
        private Vector3 _baseLocalScale = Vector3.one;
        private Quaternion _baseLocalRot = Quaternion.identity;
        private float _timeOffset;
        private bool _capturedBase;

        public int CurrentFrameIndex { get; private set; }
        public float CurrentGlowIntensity { get; private set; }

        // =========================================================================
        // 6-KEYFRAME POSE TABLES (EXACTLY 6 DISTINCT PHASES PER CLIP)
        // =========================================================================

        // Bird Idle: F0 Neutral -> F1 Inhale -> F2 Wing Flap Peak -> F3 Feather Settle -> F4 Tail Wag -> F5 Exhale
        private static readonly AnimPose6[] BirdIdleFrames =
        {
            new AnimPose6(new Vector3(0.00f,  0.000f, 0f),  0.0f, new Vector3(1.00f, 1.00f, 1f), 0.00f),
            new AnimPose6(new Vector3(0.00f,  0.028f, 0f),  2.0f, new Vector3(0.97f, 1.05f, 1f), 0.00f),
            new AnimPose6(new Vector3(0.00f,  0.068f, 0f),  4.2f, new Vector3(1.10f, 0.93f, 1f), 0.04f),
            new AnimPose6(new Vector3(0.00f,  0.035f, 0f), -1.8f, new Vector3(0.96f, 1.04f, 1f), 0.00f),
            new AnimPose6(new Vector3(0.00f,  0.012f, 0f), -4.5f, new Vector3(1.05f, 0.97f, 1f), 0.00f),
            new AnimPose6(new Vector3(0.00f, -0.012f, 0f),  1.4f, new Vector3(1.02f, 0.98f, 1f), 0.00f)
        };

        // Bird Attack (One-shot): F0 Anticipation -> F1 Deep Coil -> F2 Forward Lunge -> F3 Strike Peak -> F4 Recoil -> F5 Settle
        private static readonly AnimPose6[] BirdAttackFrames =
        {
            new AnimPose6(new Vector3(0.00f, -0.08f, 0f), -5.5f, new Vector3(1.12f, 0.87f, 1f), 0.05f),
            new AnimPose6(new Vector3(0.00f, -0.12f, 0f), -8.5f, new Vector3(1.16f, 0.83f, 1f), 0.12f),
            new AnimPose6(new Vector3(0.00f,  0.22f, 0f),  5.0f, new Vector3(0.86f, 1.21f, 1f), 0.25f),
            new AnimPose6(new Vector3(0.00f,  0.27f, 0f),  3.0f, new Vector3(0.89f, 1.16f, 1f), 0.18f),
            new AnimPose6(new Vector3(0.00f, -0.06f, 0f), -3.5f, new Vector3(1.08f, 0.92f, 1f), 0.04f),
            new AnimPose6(new Vector3(0.00f,  0.00f, 0f),  0.0f, new Vector3(1.00f, 1.00f, 1f), 0.00f)
        };

        // Bird Merge (One-shot): 6-frame 360° spin + glow leap + heroic squash landing
        private static readonly AnimPose6[] BirdMergeFrames =
        {
            new AnimPose6(new Vector3(0.00f, -0.08f, 0f),    0f, new Vector3(1.18f, 0.80f, 1f), 0.20f),
            new AnimPose6(new Vector3(0.00f,  0.22f, 0f),  120f, new Vector3(0.90f, 1.26f, 1f), 0.72f),
            new AnimPose6(new Vector3(0.00f,  0.34f, 0f),  240f, new Vector3(1.36f, 1.36f, 1f), 1.00f),
            new AnimPose6(new Vector3(0.00f,  0.22f, 0f),  360f, new Vector3(1.22f, 1.22f, 1f), 0.82f),
            new AnimPose6(new Vector3(0.00f, -0.05f, 0f),  365f, new Vector3(1.15f, 0.86f, 1f), 0.30f),
            new AnimPose6(new Vector3(0.00f,  0.00f, 0f),  360f, new Vector3(1.00f, 1.00f, 1f), 0.00f)
        };

        // Bird Stunned: 6-frame dizzy wobble
        private static readonly AnimPose6[] BirdStunnedFrames =
        {
            new AnimPose6(new Vector3(-0.03f,  0.00f, 0f),  12f, new Vector3(1.04f, 0.96f, 1f), 0f),
            new AnimPose6(new Vector3( 0.00f,  0.02f, 0f),   4f, new Vector3(0.98f, 1.02f, 1f), 0f),
            new AnimPose6(new Vector3( 0.03f,  0.00f, 0f), -12f, new Vector3(1.04f, 0.96f, 1f), 0f),
            new AnimPose6(new Vector3( 0.01f, -0.02f, 0f),  -6f, new Vector3(1.06f, 0.94f, 1f), 0f),
            new AnimPose6(new Vector3(-0.02f,  0.01f, 0f),   9f, new Vector3(0.97f, 1.03f, 1f), 0f),
            new AnimPose6(new Vector3( 0.00f, -0.01f, 0f),  -3f, new Vector3(1.02f, 0.98f, 1f), 0f)
        };

        // Enemy Bug Walk: 6-frame rhythmic left/right footstep scurry
        private static readonly AnimPose6[] EnemyBugWalkFrames =
        {
            new AnimPose6(new Vector3(-0.025f, 0.000f, 0f),  6.5f, new Vector3(1.07f, 0.94f, 1f), 0f),
            new AnimPose6(new Vector3(-0.010f, 0.075f, 0f),  3.2f, new Vector3(0.95f, 1.07f, 1f), 0f),
            new AnimPose6(new Vector3( 0.010f, 0.025f, 0f), -1.5f, new Vector3(1.03f, 0.97f, 1f), 0f),
            new AnimPose6(new Vector3( 0.025f, 0.000f, 0f), -6.5f, new Vector3(1.07f, 0.94f, 1f), 0f),
            new AnimPose6(new Vector3( 0.010f, 0.075f, 0f), -3.2f, new Vector3(0.95f, 1.07f, 1f), 0f),
            new AnimPose6(new Vector3(-0.010f, 0.025f, 0f),  1.5f, new Vector3(1.03f, 0.97f, 1f), 0f)
        };

        // Enemy Crawler (Leech / Spore Puffer): 6-frame inchworm accordion crawl
        private static readonly AnimPose6[] EnemyCrawlerFrames =
        {
            new AnimPose6(new Vector3(0.00f, -0.020f, 0f),  4.0f, new Vector3(1.16f, 0.86f, 1f), 0f),
            new AnimPose6(new Vector3(0.00f,  0.015f, 0f),  2.0f, new Vector3(1.04f, 0.97f, 1f), 0f),
            new AnimPose6(new Vector3(0.00f,  0.048f, 0f), -2.5f, new Vector3(0.87f, 1.15f, 1f), 0f),
            new AnimPose6(new Vector3(0.00f,  0.030f, 0f), -4.5f, new Vector3(0.92f, 1.09f, 1f), 0f),
            new AnimPose6(new Vector3(0.00f, -0.010f, 0f), -1.5f, new Vector3(1.10f, 0.91f, 1f), 0f),
            new AnimPose6(new Vector3(0.00f, -0.028f, 0f),  2.5f, new Vector3(1.15f, 0.87f, 1f), 0f)
        };

        // Enemy Flyer (Crow / Vampire Bat / Queen Hornet / Frost Wyvern): 6-frame wingbeat & altitude hover
        private static readonly AnimPose6[] EnemyFlyerFrames =
        {
            new AnimPose6(new Vector3(0.00f, 0.14f, 0f),  4.5f, new Vector3(1.14f, 0.94f, 1f), 0f),
            new AnimPose6(new Vector3(0.00f, 0.21f, 0f),  2.2f, new Vector3(1.02f, 1.02f, 1f), 0f),
            new AnimPose6(new Vector3(0.00f, 0.24f, 0f), -2.8f, new Vector3(0.88f, 1.07f, 1f), 0f),
            new AnimPose6(new Vector3(0.00f, 0.17f, 0f), -5.0f, new Vector3(0.94f, 1.03f, 1f), 0f),
            new AnimPose6(new Vector3(0.00f, 0.08f, 0f), -1.5f, new Vector3(1.12f, 0.93f, 1f), 0f),
            new AnimPose6(new Vector3(0.00f, 0.09f, 0f),  3.0f, new Vector3(1.16f, 0.92f, 1f), 0f)
        };

        // Enemy Heavy Stomp (Forest Golem / Overlord / Shaman / Tortoise): 6-frame weighty footsteps
        private static readonly AnimPose6[] EnemyHeavyStompFrames =
        {
            new AnimPose6(new Vector3(-0.02f,  0.01f, 0f),  4.2f, new Vector3(0.97f, 1.04f, 1f), 0f),
            new AnimPose6(new Vector3(-0.01f,  0.05f, 0f),  3.0f, new Vector3(0.95f, 1.06f, 1f), 0f),
            new AnimPose6(new Vector3( 0.00f, -0.07f, 0f),  0.5f, new Vector3(1.11f, 0.89f, 1f), 0f),
            new AnimPose6(new Vector3( 0.02f,  0.01f, 0f), -4.2f, new Vector3(0.97f, 1.04f, 1f), 0f),
            new AnimPose6(new Vector3( 0.01f,  0.05f, 0f), -3.0f, new Vector3(0.95f, 1.06f, 1f), 0f),
            new AnimPose6(new Vector3( 0.00f, -0.07f, 0f), -0.5f, new Vector3(1.11f, 0.89f, 1f), 0f)
        };

        // Enemy Hit Squash & Stretch (One-shot): 6-frame impact deformation & elastic rebound
        private static readonly AnimPose6[] EnemyHitSquashFrames =
        {
            new AnimPose6(new Vector3( 0.00f,  0.03f, 0f), -6.0f, new Vector3(1.24f, 0.76f, 1f), 0.95f),
            new AnimPose6(new Vector3( 0.03f,  0.06f, 0f),  5.0f, new Vector3(0.86f, 1.18f, 1f), 0.65f),
            new AnimPose6(new Vector3(-0.02f,  0.02f, 0f), -3.5f, new Vector3(1.10f, 0.91f, 1f), 0.35f),
            new AnimPose6(new Vector3( 0.01f,  0.01f, 0f),  2.0f, new Vector3(0.95f, 1.05f, 1f), 0.15f),
            new AnimPose6(new Vector3(-0.01f,  0.00f, 0f), -1.0f, new Vector3(1.03f, 0.98f, 1f), 0.05f),
            new AnimPose6(new Vector3( 0.00f,  0.00f, 0f),  0.0f, new Vector3(1.00f, 1.00f, 1f), 0.00f)
        };

        // Structure Beehive Idle: 6-frame gentle hanging sway
        private static readonly AnimPose6[] StructureBeehiveIdleFrames =
        {
            new AnimPose6(new Vector3( 0.00f,  0.00f, 0f),  0.0f, new Vector3(1.00f, 1.00f, 1f), 0.00f),
            new AnimPose6(new Vector3( 0.02f,  0.01f, 0f),  3.2f, new Vector3(1.02f, 0.98f, 1f), 0.05f),
            new AnimPose6(new Vector3( 0.03f,  0.02f, 0f),  4.5f, new Vector3(1.03f, 0.97f, 1f), 0.10f),
            new AnimPose6(new Vector3( 0.00f,  0.00f, 0f),  0.0f, new Vector3(0.99f, 1.02f, 1f), 0.05f),
            new AnimPose6(new Vector3(-0.02f,  0.01f, 0f), -3.4f, new Vector3(1.02f, 0.98f, 1f), 0.00f),
            new AnimPose6(new Vector3(-0.03f,  0.02f, 0f), -4.5f, new Vector3(1.03f, 0.97f, 1f), 0.00f)
        };

        // Structure Beehive Fire (One-shot): 6-frame shake & bee exit puff
        private static readonly AnimPose6[] StructureBeehiveFireFrames =
        {
            new AnimPose6(new Vector3(-0.06f, -0.02f, 0f), -12.0f, new Vector3(1.14f, 0.88f, 1f), 0.45f),
            new AnimPose6(new Vector3( 0.07f,  0.03f, 0f),  13.5f, new Vector3(0.90f, 1.14f, 1f), 0.85f),
            new AnimPose6(new Vector3(-0.05f,  0.05f, 0f), -10.0f, new Vector3(1.16f, 0.90f, 1f), 1.00f),
            new AnimPose6(new Vector3( 0.04f,  0.02f, 0f),   8.0f, new Vector3(0.94f, 1.08f, 1f), 0.60f),
            new AnimPose6(new Vector3(-0.02f,  0.00f, 0f),  -4.0f, new Vector3(1.04f, 0.97f, 1f), 0.25f),
            new AnimPose6(new Vector3( 0.00f,  0.00f, 0f),   0.0f, new Vector3(1.00f, 1.00f, 1f), 0.00f)
        };

        // Structure Thorn Barricade Idle: 6-frame subtle bristle tremble
        private static readonly AnimPose6[] StructureThornIdleFrames =
        {
            new AnimPose6(new Vector3( 0.000f,  0.000f, 0f),  0.0f, new Vector3(1.00f, 1.00f, 1f), 0f),
            new AnimPose6(new Vector3( 0.012f,  0.005f, 0f),  0.7f, new Vector3(1.01f, 0.99f, 1f), 0f),
            new AnimPose6(new Vector3(-0.012f, -0.004f, 0f), -0.8f, new Vector3(0.99f, 1.02f, 1f), 0f),
            new AnimPose6(new Vector3( 0.008f,  0.006f, 0f),  0.5f, new Vector3(1.01f, 1.00f, 1f), 0f),
            new AnimPose6(new Vector3(-0.010f,  0.002f, 0f), -0.6f, new Vector3(0.99f, 1.01f, 1f), 0f),
            new AnimPose6(new Vector3( 0.004f, -0.003f, 0f),  0.3f, new Vector3(1.00f, 1.00f, 1f), 0f)
        };

        // Structure Thorn Barricade Impact (One-shot): 6-frame heavy root recoil tremble
        private static readonly AnimPose6[] StructureThornImpactFrames =
        {
            new AnimPose6(new Vector3(-0.09f, -0.04f, 0f), -4.5f, new Vector3(1.10f, 0.86f, 1f), 0.80f),
            new AnimPose6(new Vector3( 0.09f,  0.03f, 0f),  4.2f, new Vector3(0.92f, 1.12f, 1f), 0.65f),
            new AnimPose6(new Vector3(-0.06f, -0.02f, 0f), -3.0f, new Vector3(1.06f, 0.94f, 1f), 0.40f),
            new AnimPose6(new Vector3( 0.05f,  0.01f, 0f),  2.2f, new Vector3(0.96f, 1.05f, 1f), 0.20f),
            new AnimPose6(new Vector3(-0.02f,  0.00f, 0f), -1.0f, new Vector3(1.02f, 0.99f, 1f), 0.08f),
            new AnimPose6(new Vector3( 0.00f,  0.00f, 0f),  0.0f, new Vector3(1.00f, 1.00f, 1f), 0.00f)
        };

        // Structure Amber Crystal Charge: 6-frame energy pulse & floating glow
        private static readonly AnimPose6[] StructureCrystalChargeFrames =
        {
            new AnimPose6(new Vector3(0f, -0.02f, 0f),  0.0f, new Vector3(0.97f, 0.97f, 1f), 0.15f),
            new AnimPose6(new Vector3(0f,  0.01f, 0f),  1.2f, new Vector3(1.02f, 1.03f, 1f), 0.35f),
            new AnimPose6(new Vector3(0f,  0.05f, 0f),  2.0f, new Vector3(1.08f, 1.09f, 1f), 0.70f),
            new AnimPose6(new Vector3(0f,  0.06f, 0f), -1.0f, new Vector3(1.12f, 1.12f, 1f), 0.95f),
            new AnimPose6(new Vector3(0f,  0.03f, 0f), -2.0f, new Vector3(1.04f, 1.05f, 1f), 0.55f),
            new AnimPose6(new Vector3(0f, -0.01f, 0f), -0.5f, new Vector3(0.99f, 0.99f, 1f), 0.25f)
        };

        // Structure Amber Crystal Zap (One-shot): 6-frame blinding discharge surge
        private static readonly AnimPose6[] StructureCrystalZapFrames =
        {
            new AnimPose6(new Vector3(0f,  0.09f, 0f),  0.0f, new Vector3(1.26f, 1.28f, 1f), 1.00f),
            new AnimPose6(new Vector3(0f,  0.07f, 0f),  4.0f, new Vector3(1.18f, 1.20f, 1f), 0.90f),
            new AnimPose6(new Vector3(0f,  0.04f, 0f), -3.5f, new Vector3(1.10f, 1.12f, 1f), 0.65f),
            new AnimPose6(new Vector3(0f,  0.01f, 0f),  2.0f, new Vector3(0.96f, 0.96f, 1f), 0.35f),
            new AnimPose6(new Vector3(0f,  0.00f, 0f), -1.0f, new Vector3(1.03f, 1.03f, 1f), 0.15f),
            new AnimPose6(new Vector3(0f,  0.00f, 0f),  0.0f, new Vector3(1.00f, 1.00f, 1f), 0.00f)
        };

        // Structure Wind Totem Spin: 6-frame 60-degree blade rotation steps with gentle gust scale pulse
        private static readonly AnimPose6[] StructureWindTotemFrames =
        {
            new AnimPose6(Vector3.zero,    0f, new Vector3(1.00f, 1.00f, 1f), 0.00f),
            new AnimPose6(Vector3.zero,  -60f, new Vector3(1.04f, 1.04f, 1f), 0.20f),
            new AnimPose6(Vector3.zero, -120f, new Vector3(1.00f, 1.00f, 1f), 0.10f),
            new AnimPose6(Vector3.zero, -180f, new Vector3(1.05f, 1.05f, 1f), 0.30f),
            new AnimPose6(Vector3.zero, -240f, new Vector3(1.00f, 1.00f, 1f), 0.10f),
            new AnimPose6(Vector3.zero, -300f, new Vector3(1.03f, 1.03f, 1f), 0.15f)
        };

        /// <summary>
        /// Evaluates a looping 6-frame clip at normalized phase (any float, wraps modulo 1).
        /// Outputs the active discrete frame index [0..5] and returns the smoothly interpolated AnimPose6.
        /// </summary>
        public static AnimPose6 EvaluateLoop(AnimClip6Id clipId, float normalizedCycle, out int frameIndex)
        {
            AnimPose6[] frames = GetFrames(clipId);
            float wrapped = Mathf.Repeat(normalizedCycle, 1f);
            float scaled = wrapped * FrameCount;
            int idxA = Mathf.FloorToInt(scaled) % FrameCount;
            int idxB = (idxA + 1) % FrameCount;
            float frac = scaled - Mathf.Floor(scaled);
            frameIndex = idxA;

            // Wind Totem wraps 300 deg -> -360 deg cleanly instead of lerping backward to 0 deg!
            if (clipId == AnimClip6Id.StructureWindTotemSpin && idxA == FrameCount - 1)
            {
                AnimPose6 wrappedEnd = frames[0];
                wrappedEnd.RotationZ = -360f;
                return AnimPose6.SmoothLerp(frames[idxA], wrappedEnd, frac);
            }

            return AnimPose6.SmoothLerp(frames[idxA], frames[idxB], frac);
        }

        /// <summary>
        /// Evaluates a one-shot 6-frame clip at normalized progress [0..1].
        /// </summary>
        public static AnimPose6 EvaluateOneShot(AnimClip6Id clipId, float normalizedProgress, out int frameIndex)
        {
            AnimPose6[] frames = GetFrames(clipId);
            float clamped = Mathf.Clamp01(normalizedProgress);
            float scaled = clamped * (FrameCount - 1);
            int idxA = Mathf.Clamp(Mathf.FloorToInt(scaled), 0, FrameCount - 1);
            int idxB = Mathf.Min(FrameCount - 1, idxA + 1);
            float frac = scaled - Mathf.Floor(scaled);
            frameIndex = idxA;
            return AnimPose6.SmoothLerp(frames[idxA], frames[idxB], frac);
        }

        private static AnimPose6[] GetFrames(AnimClip6Id clipId)
        {
            switch (clipId)
            {
                case AnimClip6Id.BirdAttack: return BirdAttackFrames;
                case AnimClip6Id.BirdMerge: return BirdMergeFrames;
                case AnimClip6Id.BirdStunned: return BirdStunnedFrames;
                case AnimClip6Id.EnemyBugWalk: return EnemyBugWalkFrames;
                case AnimClip6Id.EnemyCrawler: return EnemyCrawlerFrames;
                case AnimClip6Id.EnemyFlyer: return EnemyFlyerFrames;
                case AnimClip6Id.EnemyHeavyStomp: return EnemyHeavyStompFrames;
                case AnimClip6Id.EnemyHitSquash: return EnemyHitSquashFrames;
                case AnimClip6Id.StructureBeehiveIdle: return StructureBeehiveIdleFrames;
                case AnimClip6Id.StructureBeehiveFire: return StructureBeehiveFireFrames;
                case AnimClip6Id.StructureThornIdle: return StructureThornIdleFrames;
                case AnimClip6Id.StructureThornImpact: return StructureThornImpactFrames;
                case AnimClip6Id.StructureCrystalCharge: return StructureCrystalChargeFrames;
                case AnimClip6Id.StructureCrystalZap: return StructureCrystalZapFrames;
                case AnimClip6Id.StructureWindTotemSpin: return StructureWindTotemFrames;
                default: return BirdIdleFrames;
            }
        }

        // =========================================================================
        // COMPONENT MODE (Used on Perched Hub Sanctuary UI Birds or Standalone Props)
        // =========================================================================

        public void ConfigureStandalone(AnimClip6Id clip, float durationSeconds, float phaseOffsetSeconds, float uiPixelsScale = 16f, bool unscaled = true)
        {
            defaultClip = clip;
            cycleDuration = Mathf.Max(0.25f, durationSeconds);
            _timeOffset = phaseOffsetSeconds;
            uiPositionPixels = uiPixelsScale;
            useUnscaledTime = unscaled;
            autoPlay = true;
            CaptureBase();
        }

        public void SetAnimationEnabled(bool enabledAnim)
        {
            autoPlay = enabledAnim;
            if (!enabledAnim && _capturedBase)
            {
                RestoreBaseTransform();
            }
        }

        private void Awake()
        {
            if (_timeOffset == 0f)
            {
                _timeOffset = UnityEngine.Random.Range(0f, 3.0f);
            }

            CaptureBase();
        }

        private void OnEnable()
        {
            CaptureBase();
        }

        private void CaptureBase()
        {
            if (_capturedBase) return;
            _rectTransform = GetComponent<RectTransform>();
            if (_rectTransform != null)
            {
                _baseAnchoredPos = _rectTransform.anchoredPosition;
            }

            _baseLocalPos = transform.localPosition;
            _baseLocalScale = transform.localScale;
            _baseLocalRot = transform.localRotation;
            _capturedBase = true;
        }

        private void RestoreBaseTransform()
        {
            if (_rectTransform != null)
            {
                _rectTransform.anchoredPosition = _baseAnchoredPos;
            }
            else
            {
                transform.localPosition = _baseLocalPos;
            }

            transform.localRotation = _baseLocalRot;
            transform.localScale = _baseLocalScale;
        }

        private void Update()
        {
            if (!autoPlay) return;
            if (!_capturedBase) CaptureBase();

            float now = useUnscaledTime ? Time.unscaledTime : Time.time;
            float cycle = (now + _timeOffset) / Mathf.Max(0.2f, cycleDuration);
            AnimPose6 pose = EvaluateLoop(defaultClip, cycle, out int frameIdx);
            CurrentFrameIndex = frameIdx;
            CurrentGlowIntensity = pose.GlowIntensity;

            if (_rectTransform != null)
            {
                _rectTransform.anchoredPosition = _baseAnchoredPos + new Vector2(
                    pose.PositionOffset.x * uiPositionPixels,
                    pose.PositionOffset.y * uiPositionPixels);
                _rectTransform.localRotation = Quaternion.Euler(0f, 0f, pose.RotationZ);
                _rectTransform.localScale = new Vector3(
                    _baseLocalScale.x * pose.ScaleMultiplier.x,
                    _baseLocalScale.y * pose.ScaleMultiplier.y,
                    _baseLocalScale.z);
            }
            else
            {
                transform.localPosition = _baseLocalPos + pose.PositionOffset;
                transform.localRotation = Quaternion.Euler(0f, 0f, pose.RotationZ);
                transform.localScale = new Vector3(
                    _baseLocalScale.x * pose.ScaleMultiplier.x,
                    _baseLocalScale.y * pose.ScaleMultiplier.y,
                    _baseLocalScale.z);
            }
        }
    }
}
