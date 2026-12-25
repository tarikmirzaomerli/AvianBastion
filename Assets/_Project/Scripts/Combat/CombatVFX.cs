using System.Collections;
using AvianBastion.Core;
using AvianBastion.Data;
using UnityEngine;

namespace AvianBastion.Combat
{
    /// <summary>
    /// Procedural, code-driven elemental impact VFX (ParticleSystem bursts, expanding fire rings,
    /// ice crystal shards, zigzag lightning bolts, earth rock debris, and armor shatter chunks).
    /// </summary>
    public static class CombatVFX
    {
        public static readonly Vector3 CentralFrostPatchPosition = new Vector3(0f, 1.15f, 0f);

        // Reduces combat particle counts by 45% to prevent screen clutter during intense waves
        private const float ParticleDensityScale = 0.55f;

        private static Material _sharedParticleMaterial;
        private static Sprite _sharedRingSprite;
        private static Sprite _sharedFrostPatchSprite;
        private static FrostPatchFX _activeFrostPatch;

        public static bool HasActiveFrostPatch => _activeFrostPatch != null && _activeFrostPatch.IsZoneActive;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticCache()
        {
            _sharedParticleMaterial = null;
            _sharedRingSprite = null;
            _sharedFrostPatchSprite = null;
            _activeFrostPatch = null;
        }

        public static void ClearActiveFrostPatches()
        {
            if (_activeFrostPatch != null)
            {
                Object.Destroy(_activeFrostPatch.gameObject);
                _activeFrostPatch = null;
            }
        }

        /// <summary>
        /// Exact same-frame spatial check: returns true if worldPos is currently inside the single active central FrostPatch.
        /// </summary>
        public static bool IsPositionInsideAnyFrostPatch(Vector2 worldPos)
        {
            if (_activeFrostPatch == null || !_activeFrostPatch.IsZoneActive)
            {
                return false;
            }

            return _activeFrostPatch.ContainsPoint(worldPos);
        }

        public static void SpawnFrostChillTick(Vector3 position)
        {
            SpawnParticleBurst(
                "VFX_FrostChillTick",
                position,
                new Color(0.84f, 0.98f, 1.00f, 1f),
                new Color(0.32f, 0.84f, 1.00f, 0f),
                count: 5,
                speedMin: 0.4f,
                speedMax: 1.3f,
                sizeMin: 0.07f,
                sizeMax: 0.14f,
                gravity: -0.2f,
                lifetime: 0.28f);
        }

        public static void SpawnElementImpact(Vector3 position, BirdElement element, BirdAttackTag tags)
        {
            SoundManager.PlayElementHit(element, tags);

            switch (element)
            {
                case BirdElement.Fire:
                    SpawnFireBurst(position, large: (tags & BirdAttackTag.AoE) != 0);
                    break;
                case BirdElement.Ice:
                    SpawnIceBurst(position);
                    break;
                case BirdElement.Lightning:
                    SpawnLightningSparks(position);
                    break;
                case BirdElement.Earth:
                    SpawnEarthDebris(position);
                    break;
                case BirdElement.Venom:
                    SpawnVenomBurst(position);
                    break;
                case BirdElement.Solar:
                    SpawnSolarImpact(position);
                    break;
                case BirdElement.Hybrid:
                    if ((tags & BirdAttackTag.AoE) != 0) SpawnFireBurst(position, large: true);
                    if ((tags & BirdAttackTag.PiercingSlow) != 0) SpawnIceBurst(position);
                    if ((tags & BirdAttackTag.AntiAirChain) != 0) SpawnLightningSparks(position);
                    if ((tags & BirdAttackTag.ArmorShatter) != 0) SpawnEarthDebris(position);
                    if ((tags & BirdAttackTag.VenomDoT) != 0) SpawnVenomBurst(position);
                    if ((tags & BirdAttackTag.SolarBeamCrit) != 0) SpawnSolarImpact(position);
                    break;
            }
        }

        public static void SpawnFireBurst(Vector3 position, bool large)
        {
            SpawnExpandingRing(
                position,
                new Color(1.00f, 0.42f, 0.12f, 0.95f),
                startScale: 0.25f,
                endScale: large ? 2.15f : 1.15f,
                duration: large ? 0.30f : 0.22f);

            SpawnParticleBurst(
                "VFX_FireSparks",
                position,
                new Color(1.00f, 0.65f, 0.14f, 1f),
                new Color(0.95f, 0.22f, 0.10f, 0f),
                count: large ? 22 : 12,
                speedMin: 1.8f,
                speedMax: large ? 5.2f : 3.6f,
                sizeMin: 0.10f,
                sizeMax: 0.22f,
                gravity: -0.5f,
                lifetime: 0.32f);
        }

        public static void SpawnIceBurst(Vector3 position)
        {
            SpawnParticleBurst(
                "VFX_IceShards",
                position,
                new Color(0.75f, 0.96f, 1.00f, 1f),
                new Color(0.32f, 0.78f, 1.00f, 0f),
                count: 14,
                speedMin: 1.5f,
                speedMax: 4.0f,
                sizeMin: 0.10f,
                sizeMax: 0.24f,
                gravity: 1.4f,
                lifetime: 0.38f);
        }

        /// <summary>
        /// Spawns the SINGLE active central FrostPatch at the midpoint of the combat path (x = 0, y = 1.15).
        /// If a FrostPatch is already active on the battlefield, does nothing and returns false until it melts.
        /// </summary>
        public static bool SpawnFrostPatch(Vector3 _, float radius = 1.45f, float duration = 3.5f)
        {
            if (HasActiveFrostPatch)
            {
                return false;
            }

            Vector3 fixedCenter = CentralFrostPatchPosition;
            SoundManager.PlayElementHit(BirdElement.Ice, BirdAttackTag.PiercingSlow);
            SpawnExpandingRing(fixedCenter, new Color(0.56f, 0.94f, 1.00f, 0.95f), 0.25f, radius * 1.75f, 0.30f);

            GameObject patchObj = new GameObject("VFX_FrostPatch");
            patchObj.transform.position = fixedCenter;

            SpriteRenderer sr = patchObj.AddComponent<SpriteRenderer>();
            sr.sprite = GetSharedFrostPatchSprite();
            sr.color = new Color(0.76f, 0.96f, 1.00f, 0.90f);
            sr.sortingOrder = 6;

            FrostPatchFX fx = patchObj.AddComponent<FrostPatchFX>();
            fx.Initialize(sr, radius, duration);
            _activeFrostPatch = fx;

            // Gentle drifting snowflake sparkles over the central ice checkpoint
            SpawnParticleBurst(
                "VFX_FrostPatchSnowflakes",
                fixedCenter,
                new Color(0.90f, 0.99f, 1.00f, 1f),
                new Color(0.36f, 0.86f, 1.00f, 0f),
                count: 18,
                speedMin: 0.4f,
                speedMax: 1.5f,
                sizeMin: 0.08f,
                sizeMax: 0.18f,
                gravity: -0.25f,
                lifetime: Mathf.Min(1.2f, duration * 0.45f));

            return true;
        }

        public static void SpawnLightningSparks(Vector3 position)
        {
            SpawnParticleBurst(
                "VFX_VoltSparks",
                position,
                new Color(1.00f, 0.96f, 0.30f, 1f),
                new Color(1.00f, 1.00f, 1.00f, 0f),
                count: 14,
                speedMin: 2.5f,
                speedMax: 5.5f,
                sizeMin: 0.08f,
                sizeMax: 0.18f,
                gravity: 0f,
                lifetime: 0.22f);
        }

        public static void SpawnEarthDebris(Vector3 position)
        {
            SpawnParticleBurst(
                "VFX_EarthRocks",
                position,
                new Color(0.58f, 0.40f, 0.24f, 1f),
                new Color(0.32f, 0.22f, 0.14f, 0f),
                count: 14,
                speedMin: 1.8f,
                speedMax: 4.4f,
                sizeMin: 0.12f,
                sizeMax: 0.26f,
                gravity: 4.5f,
                lifetime: 0.42f);
        }

        public static void SpawnVenomBurst(Vector3 position)
        {
            SpawnParticleBurst(
                "VFX_VenomDrops",
                position,
                new Color(0.32f, 0.98f, 0.34f, 1f),
                new Color(0.45f, 0.18f, 0.72f, 0f),
                count: 14,
                speedMin: 1.2f,
                speedMax: 3.4f,
                sizeMin: 0.10f,
                sizeMax: 0.22f,
                gravity: 2.2f,
                lifetime: 0.40f);
        }

        public static void SpawnVenomTickDrops(Vector3 position)
        {
            SpawnParticleBurst(
                "VFX_VenomTick",
                position,
                new Color(0.45f, 1.00f, 0.28f, 1f),
                new Color(0.18f, 0.72f, 0.20f, 0f),
                count: 6,
                speedMin: 0.6f,
                speedMax: 1.8f,
                sizeMin: 0.08f,
                sizeMax: 0.16f,
                gravity: -0.6f,
                lifetime: 0.30f);
        }

        public static void SpawnSolarImpact(Vector3 position)
        {
            SpawnParticleBurst(
                "VFX_SolarSparks",
                position,
                new Color(1.00f, 0.96f, 0.65f, 1f),
                new Color(1.00f, 0.72f, 0.12f, 0f),
                count: 14,
                speedMin: 1.8f,
                speedMax: 4.2f,
                sizeMin: 0.10f,
                sizeMax: 0.22f,
                gravity: -0.4f,
                lifetime: 0.30f);
        }

        public static void SpawnSolarBeam(Vector3 origin, float topY, bool isCrit)
        {
            Vector3 endPos = new Vector3(origin.x, topY, 0f);

            // Outer warm golden beam halo
            GameObject beamObj = new GameObject("VFX_SolarBeam");
            LineRenderer outer = beamObj.AddComponent<LineRenderer>();
            outer.positionCount = 2;
            outer.startWidth = isCrit ? 0.56f : 0.28f;
            outer.endWidth = isCrit ? 0.42f : 0.18f;
            outer.sortingOrder = 36;
            outer.useWorldSpace = true;
            outer.sharedMaterial = GetSharedMaterial();
            outer.startColor = isCrit ? new Color(1.00f, 0.92f, 0.35f, 0.95f) : new Color(1.00f, 0.84f, 0.24f, 0.85f);
            outer.endColor = new Color(1.00f, 0.98f, 0.76f, 0.20f);
            outer.SetPosition(0, origin);
            outer.SetPosition(1, endPos);

            // Bright white-gold core beam
            GameObject coreObj = new GameObject("VFX_SolarBeamCore");
            coreObj.transform.SetParent(beamObj.transform, false);
            LineRenderer core = coreObj.AddComponent<LineRenderer>();
            core.positionCount = 2;
            core.startWidth = isCrit ? 0.22f : 0.10f;
            core.endWidth = isCrit ? 0.14f : 0.06f;
            core.sortingOrder = 37;
            core.useWorldSpace = true;
            core.sharedMaterial = GetSharedMaterial();
            core.startColor = Color.white;
            core.endColor = new Color(1.00f, 0.96f, 0.72f, 0.40f);
            core.SetPosition(0, origin);
            core.SetPosition(1, endPos);

            SolarBeamFadeFX fx = beamObj.AddComponent<SolarBeamFadeFX>();
            fx.Play(outer, core, isCrit ? 0.28f : 0.18f);

            if (isCrit)
            {
                SpawnExpandingRing(origin, new Color(1.00f, 0.90f, 0.28f, 0.95f), 0.30f, 1.85f, 0.28f);
            }
        }

        public static void SpawnSolarCritFlash(Vector3 position)
        {
            SpawnExpandingRing(position, new Color(1.00f, 0.94f, 0.40f, 1f), 0.35f, 2.25f, 0.30f);
            SpawnParticleBurst(
                "VFX_SolarCritFlash",
                position,
                new Color(1.00f, 0.98f, 0.80f, 1f),
                new Color(1.00f, 0.74f, 0.10f, 0f),
                count: 24,
                speedMin: 2.2f,
                speedMax: 5.8f,
                sizeMin: 0.14f,
                sizeMax: 0.30f,
                gravity: 0f,
                lifetime: 0.36f);
        }

        public static void SpawnLeechSplitSplash(Vector3 position)
        {
            SpawnExpandingRing(position, new Color(0.36f, 0.95f, 0.30f, 0.95f), 0.25f, 1.45f, 0.28f);
            SpawnParticleBurst(
                "VFX_LeechSplit",
                position,
                new Color(0.55f, 1.00f, 0.32f, 1f),
                new Color(0.14f, 0.52f, 0.20f, 0f),
                count: 20,
                speedMin: 1.8f,
                speedMax: 4.5f,
                sizeMin: 0.12f,
                sizeMax: 0.28f,
                gravity: 2.5f,
                lifetime: 0.42f);
        }

        public static void SpawnThornSpike(Vector3 from, Vector3 to, System.Action onHitCallback = null)
        {
            // Telegraph launch ring & spark burst at the PorcupineBug so the player sees the source
            SpawnExpandingRing(from, new Color(1.00f, 0.36f, 0.14f, 0.95f), 0.22f, 1.15f, 0.22f);
            SpawnParticleBurst(
                "VFX_SpikeLaunch",
                from,
                new Color(1.00f, 0.48f, 0.16f, 1f),
                new Color(1.00f, 0.88f, 0.26f, 0f),
                count: 8,
                speedMin: 1.0f,
                speedMax: 2.6f,
                sizeMin: 0.08f,
                sizeMax: 0.15f,
                gravity: 0.4f,
                lifetime: 0.20f);

            GameObject spikeObj = new GameObject("VFX_PorcupineSpike");
            spikeObj.transform.position = from;

            LineRenderer lr = spikeObj.AddComponent<LineRenderer>();
            lr.positionCount = 2;
            lr.startWidth = 0.24f;
            lr.endWidth = 0.08f;
            lr.sortingOrder = 38;
            lr.useWorldSpace = true;
            lr.sharedMaterial = GetSharedMaterial();
            lr.startColor = new Color(1.00f, 0.34f, 0.12f, 1f);
            lr.endColor = new Color(0.76f, 0.10f, 0.06f, 0.92f);

            GameObject coreObj = new GameObject("VFX_PorcupineSpikeCore");
            coreObj.transform.SetParent(spikeObj.transform, false);
            LineRenderer core = coreObj.AddComponent<LineRenderer>();
            core.positionCount = 2;
            core.startWidth = 0.09f;
            core.endWidth = 0.03f;
            core.sortingOrder = 39;
            core.useWorldSpace = true;
            core.sharedMaterial = GetSharedMaterial();
            core.startColor = new Color(1.00f, 0.92f, 0.42f, 1f);
            core.endColor = new Color(1.00f, 0.48f, 0.14f, 0.88f);

            ThornFlightFX fx = spikeObj.AddComponent<ThornFlightFX>();
            fx.Play(lr, core, from, to, duration: 0.34f, onHitCallback);
        }

        public static void SpawnShamanChantAura(Vector3 position)
        {
            SpawnExpandingRing(position, new Color(0.76f, 0.26f, 0.98f, 0.95f), 0.30f, 2.20f, 0.40f);
            SpawnParticleBurst(
                "VFX_ShamanChant",
                position,
                new Color(0.92f, 0.42f, 1.00f, 1f),
                new Color(0.42f, 0.14f, 0.68f, 0f),
                count: 18,
                speedMin: 1.4f,
                speedMax: 3.6f,
                sizeMin: 0.12f,
                sizeMax: 0.24f,
                gravity: -1.4f,
                lifetime: 0.45f);
        }

        public static void SpawnHornetLaneDash(Vector3 from, Vector3 to)
        {
            GameObject trailObj = new GameObject("VFX_HornetDash");
            LineRenderer lr = trailObj.AddComponent<LineRenderer>();
            lr.positionCount = 2;
            lr.startWidth = 0.26f;
            lr.endWidth = 0.08f;
            lr.sortingOrder = 34;
            lr.useWorldSpace = true;
            lr.sharedMaterial = GetSharedMaterial();
            lr.startColor = new Color(1.00f, 0.78f, 0.14f, 0.85f);
            lr.endColor = new Color(0.95f, 0.30f, 0.12f, 0.20f);
            lr.SetPosition(0, from);
            lr.SetPosition(1, to);
            Object.Destroy(trailObj, 0.24f);
        }

        public static void SpawnRowShockwave(float bandY)
        {
            GameObject waveObj = new GameObject("VFX_RowShockwave");
            LineRenderer lr = waveObj.AddComponent<LineRenderer>();
            lr.positionCount = 2;
            lr.startWidth = 0.42f;
            lr.endWidth = 0.42f;
            lr.sortingOrder = 37;
            lr.useWorldSpace = true;
            lr.sharedMaterial = GetSharedMaterial();
            lr.startColor = new Color(0.32f, 0.95f, 1.00f, 0.95f);
            lr.endColor = new Color(1.00f, 0.92f, 0.45f, 0.95f);
            lr.SetPosition(0, new Vector3(-2.85f, bandY, 0f));
            lr.SetPosition(1, new Vector3(2.85f, bandY, 0f));

            SolarBeamFadeFX fx = waveObj.AddComponent<SolarBeamFadeFX>();
            fx.Play(lr, null, 0.30f);
            SpawnExpandingRing(new Vector3(0f, bandY, 0f), new Color(0.38f, 0.96f, 1.00f, 0.90f), 0.4f, 3.0f, 0.32f);
        }

        public static void SpawnFrostBreathColumn(float columnX, float fromY, float toY)
        {
            Vector3 start = new Vector3(columnX, fromY, 0f);
            Vector3 end = new Vector3(columnX, toY, 0f);

            GameObject breathObj = new GameObject("VFX_FrostBreath");
            LineRenderer outer = breathObj.AddComponent<LineRenderer>();
            outer.positionCount = 2;
            outer.startWidth = 0.30f;
            outer.endWidth = 0.85f;
            outer.sortingOrder = 37;
            outer.useWorldSpace = true;
            outer.sharedMaterial = GetSharedMaterial();
            outer.startColor = new Color(0.42f, 0.90f, 1.00f, 0.92f);
            outer.endColor = new Color(0.75f, 0.98f, 1.00f, 0.30f);
            outer.SetPosition(0, start);
            outer.SetPosition(1, end);

            SolarBeamFadeFX fx = breathObj.AddComponent<SolarBeamFadeFX>();
            fx.Play(outer, null, 0.45f);
            SpawnIceBurst(new Vector3(columnX, toY, 0f));
        }

        public static void SpawnSporeCloud(Vector3 position)
        {
            SpawnExpandingRing(position, new Color(0.72f, 0.92f, 0.24f, 0.90f), 0.30f, 2.10f, 0.42f);
            SpawnParticleBurst(
                "VFX_SporeCloud",
                position,
                new Color(0.76f, 0.95f, 0.26f, 1f),
                new Color(0.54f, 0.22f, 0.68f, 0f),
                count: 24,
                speedMin: 1.0f,
                speedMax: 3.4f,
                sizeMin: 0.16f,
                sizeMax: 0.34f,
                gravity: -0.35f,
                lifetime: 0.55f);
        }

        public static void SpawnBatSwoopTrail(Vector3 from, Vector3 to)
        {
            GameObject trailObj = new GameObject("VFX_BatSwoop");
            LineRenderer lr = trailObj.AddComponent<LineRenderer>();
            lr.positionCount = 2;
            lr.startWidth = 0.18f;
            lr.endWidth = 0.06f;
            lr.sortingOrder = 34;
            lr.useWorldSpace = true;
            lr.sharedMaterial = GetSharedMaterial();
            lr.startColor = new Color(0.76f, 0.16f, 0.36f, 0.85f);
            lr.endColor = new Color(0.28f, 0.12f, 0.42f, 0.15f);
            lr.SetPosition(0, from);
            lr.SetPosition(1, to);
            Object.Destroy(trailObj, 0.20f);
        }

        public static void SpawnCritSparks(Vector3 position)
        {
            SpawnParticleBurst(
                "VFX_CritSparks",
                position,
                new Color(1.00f, 0.90f, 0.24f, 1f),
                new Color(1.00f, 0.24f, 0.14f, 0f),
                count: 16,
                speedMin: 2.2f,
                speedMax: 5.2f,
                sizeMin: 0.12f,
                sizeMax: 0.24f,
                gravity: 0.5f,
                lifetime: 0.28f);
        }

        public static void SpawnArmorBreakBurst(Vector3 position)
        {
            SoundManager.PlayArmorBreak();

            SpawnExpandingRing(position, new Color(0.85f, 0.88f, 0.96f, 0.9f), 0.3f, 1.45f, 0.25f);
            SpawnParticleBurst(
                "VFX_ArmorShellChunks",
                position,
                new Color(0.62f, 0.68f, 0.78f, 1f),
                new Color(0.24f, 0.28f, 0.36f, 0f),
                count: 20,
                speedMin: 2.4f,
                speedMax: 5.8f,
                sizeMin: 0.16f,
                sizeMax: 0.32f,
                gravity: 5.5f,
                lifetime: 0.48f);
        }

        public static void SpawnZigzagLightning(Vector3 from, Vector3 to, Color boltColor)
        {
            GameObject boltObj = new GameObject("VFX_ZigzagLightning");
            LineRenderer lr = boltObj.AddComponent<LineRenderer>();
            lr.positionCount = 5;
            lr.startWidth = 0.11f;
            lr.endWidth = 0.05f;
            lr.sortingOrder = 35;
            lr.useWorldSpace = true;
            lr.sharedMaterial = GetSharedMaterial();
            lr.startColor = boltColor;
            lr.endColor = Color.white;

            Vector3 dir = to - from;
            Vector3 perp = new Vector3(-dir.y, dir.x, 0f).normalized;

            lr.SetPosition(0, from);
            lr.SetPosition(1, Vector3.Lerp(from, to, 0.25f) + perp * Random.Range(-0.26f, 0.26f));
            lr.SetPosition(2, Vector3.Lerp(from, to, 0.50f) + perp * Random.Range(-0.30f, 0.30f));
            lr.SetPosition(3, Vector3.Lerp(from, to, 0.75f) + perp * Random.Range(-0.22f, 0.22f));
            lr.SetPosition(4, to);

            Object.Destroy(boltObj, 0.11f);
        }

        public static void SpawnBeeSwarmFlight(Vector3 from, Vector3 to)
        {
            GameObject swarmObj = new GameObject("VFX_BeeSwarmFlight");
            LineRenderer lr = swarmObj.AddComponent<LineRenderer>();
            lr.positionCount = 2;
            lr.startWidth = 0.18f;
            lr.endWidth = 0.08f;
            lr.sortingOrder = 38;
            lr.useWorldSpace = true;
            lr.sharedMaterial = GetSharedMaterial();
            lr.startColor = new Color(1.00f, 0.88f, 0.12f, 1f);
            lr.endColor = new Color(0.18f, 0.12f, 0.04f, 0.95f);

            ThornFlightFX fx = swarmObj.AddComponent<ThornFlightFX>();
            fx.Play(lr, from, to, duration: 0.20f);
        }

        public static void SpawnBeeSwarmBuzz(Vector3 position)
        {
            SpawnExpandingRing(position, new Color(1.00f, 0.88f, 0.18f, 0.90f), 0.22f, 1.25f, 0.24f);
            SpawnParticleBurst(
                "VFX_BeeSwarmYellow",
                position,
                new Color(1.00f, 0.90f, 0.14f, 1f),
                new Color(0.95f, 0.65f, 0.08f, 0f),
                count: 14,
                speedMin: 1.5f,
                speedMax: 4.2f,
                sizeMin: 0.10f,
                sizeMax: 0.20f,
                gravity: -0.3f,
                lifetime: 0.34f);

            SpawnParticleBurst(
                "VFX_BeeSwarmBlack",
                position,
                new Color(0.16f, 0.12f, 0.06f, 1f),
                new Color(0.10f, 0.08f, 0.04f, 0f),
                count: 8,
                speedMin: 1.4f,
                speedMax: 3.8f,
                sizeMin: 0.08f,
                sizeMax: 0.16f,
                gravity: -0.2f,
                lifetime: 0.30f);
        }

        public static void SpawnThornSplinters(Vector3 position)
        {
            SpawnExpandingRing(position, new Color(0.46f, 0.84f, 0.24f, 0.92f), 0.28f, 1.55f, 0.28f);
            SpawnParticleBurst(
                "VFX_ThornWoodSplinters",
                position,
                new Color(0.56f, 0.36f, 0.16f, 1f),
                new Color(0.28f, 0.56f, 0.18f, 0f),
                count: 18,
                speedMin: 2.0f,
                speedMax: 5.0f,
                sizeMin: 0.12f,
                sizeMax: 0.24f,
                gravity: 4.2f,
                lifetime: 0.42f);
        }

        public static void SpawnAmberCrystalZap(Vector3 from, Vector3 to)
        {
            GameObject beamObj = new GameObject("VFX_AmberCrystalBeam");
            LineRenderer outer = beamObj.AddComponent<LineRenderer>();
            outer.positionCount = 4;
            outer.startWidth = 0.26f;
            outer.endWidth = 0.14f;
            outer.sortingOrder = 37;
            outer.useWorldSpace = true;
            outer.sharedMaterial = GetSharedMaterial();
            outer.startColor = new Color(1.00f, 0.82f, 0.18f, 0.96f);
            outer.endColor = new Color(1.00f, 0.96f, 0.60f, 0.92f);

            Vector3 dir = to - from;
            Vector3 perp = new Vector3(-dir.y, dir.x, 0f).normalized;
            Vector3 p1 = Vector3.Lerp(from, to, 0.33f) + perp * Random.Range(-0.18f, 0.18f);
            Vector3 p2 = Vector3.Lerp(from, to, 0.66f) + perp * Random.Range(-0.18f, 0.18f);

            outer.SetPosition(0, from);
            outer.SetPosition(1, p1);
            outer.SetPosition(2, p2);
            outer.SetPosition(3, to);

            GameObject coreObj = new GameObject("VFX_AmberCrystalCore");
            coreObj.transform.SetParent(beamObj.transform, false);
            LineRenderer core = coreObj.AddComponent<LineRenderer>();
            core.positionCount = 4;
            core.startWidth = 0.10f;
            core.endWidth = 0.05f;
            core.sortingOrder = 38;
            core.useWorldSpace = true;
            core.sharedMaterial = GetSharedMaterial();
            core.startColor = Color.white;
            core.endColor = new Color(1.00f, 0.98f, 0.72f, 1f);
            core.SetPosition(0, from);
            core.SetPosition(1, p1);
            core.SetPosition(2, p2);
            core.SetPosition(3, to);

            SolarBeamFadeFX fx = beamObj.AddComponent<SolarBeamFadeFX>();
            fx.Play(outer, core, 0.28f);

            SpawnExpandingRing(to, new Color(1.00f, 0.84f, 0.20f, 0.95f), 0.25f, 1.65f, 0.28f);
            SpawnSolarImpact(to);
        }

        public static void SpawnWindTotemBreeze(Vector3 from, Vector3 to)
        {
            // Subtle luminous breeze ring at the Wind Totem origin
            SpawnExpandingRing(
                from,
                new Color(0.76f, 0.98f, 0.90f, 0.58f),
                startScale: 0.20f,
                endScale: 1.15f,
                duration: 0.44f);

            // Flowing translucent wind ribbons curving from totem across the bird grid
            GameObject breezeObj = new GameObject("VFX_WindTotemBreeze");
            breezeObj.transform.position = from;
            WindTotemBreezeFX breezeFx = breezeObj.AddComponent<WindTotemBreezeFX>();
            breezeFx.Play(from, to, GetSharedMaterial(), duration: 1.05f);

            // Delicate drifting leaf / wind motes carried from totem toward the birds
            Vector3 flowDir = to - from;
            float dist = Mathf.Max(0.5f, flowDir.magnitude);
            Vector3 dirNorm = flowDir / dist;
            float baseSpeed = Mathf.Clamp(dist * 0.95f, 1.4f, 3.6f);

            GameObject leafObj = new GameObject("VFX_WindTotemLeaves");
            leafObj.transform.position = new Vector3(from.x, from.y, 0f);

            ParticleSystem ps = leafObj.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            ParticleSystem.MainModule main = ps.main;
            main.duration = 0.45f;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.75f, 1.10f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.25f, 0.65f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.16f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(0.68f, 0.96f, 0.72f, 0.78f),
                new Color(0.88f, 0.99f, 0.94f, 0.72f));
            main.gravityModifier = 0f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 14;

            ParticleSystem.EmissionModule emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[]
            {
                new ParticleSystem.Burst(0.00f, 5),
                new ParticleSystem.Burst(0.18f, 4)
            });

            ParticleSystem.ShapeModule shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.28f;

            ParticleSystem.VelocityOverLifetimeModule vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(dirNorm.x * baseSpeed * 0.85f, dirNorm.x * baseSpeed * 1.15f);
            vel.y = new ParticleSystem.MinMaxCurve(dirNorm.y * baseSpeed * 0.85f, dirNorm.y * baseSpeed * 1.15f);
            vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);

            ParticleSystem.NoiseModule noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.55f;
            noise.frequency = 1.6f;
            noise.scrollSpeed = 0.8f;

            ParticleSystem.ColorOverLifetimeModule col = ps.colorOverLifetime;
            col.enabled = true;
            Gradient grad = new Gradient();
            grad.SetKeys(
                new[]
                {
                    new GradientColorKey(new Color(0.86f, 1.00f, 0.94f), 0f),
                    new GradientColorKey(new Color(0.58f, 0.92f, 0.66f), 0.55f),
                    new GradientColorKey(new Color(0.82f, 0.98f, 0.90f), 1f)
                },
                new[]
                {
                    new GradientAlphaKey(0f, 0f),
                    new GradientAlphaKey(0.75f, 0.18f),
                    new GradientAlphaKey(0.65f, 0.70f),
                    new GradientAlphaKey(0f, 1f)
                });
            col.color = grad;

            ParticleSystem.SizeOverLifetimeModule sizeOverLife = ps.sizeOverLifetime;
            sizeOverLife.enabled = true;
            sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.85f, 1f, 0.25f));

            ParticleSystemRenderer psr = leafObj.GetComponent<ParticleSystemRenderer>();
            psr.sharedMaterial = GetSharedMaterial();
            psr.sortingOrder = 32;

            ps.Play();
            Object.Destroy(leafObj, 1.55f);
        }

        private static void SpawnParticleBurst(
            string objName,
            Vector3 position,
            Color startColor,
            Color endColor,
            int count,
            float speedMin,
            float speedMax,
            float sizeMin,
            float sizeMax,
            float gravity,
            float lifetime)
        {
            int scaledCount = Mathf.Max(2, Mathf.RoundToInt(count * ParticleDensityScale));

            GameObject go = new GameObject(objName);
            go.transform.position = new Vector3(position.x, position.y, 0f);

            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            ParticleSystem.MainModule main = ps.main;
            main.duration = lifetime;
            main.loop = false;
            main.startLifetime = lifetime * 0.88f;
            main.startSpeed = new ParticleSystem.MinMaxCurve(speedMin, speedMax);
            main.startSize = new ParticleSystem.MinMaxCurve(sizeMin * 0.90f, sizeMax * 0.90f);
            main.startColor = startColor;
            main.gravityModifier = gravity;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = scaledCount + 4;

            ParticleSystem.EmissionModule emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)scaledCount) });

            ParticleSystem.ShapeModule shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.12f;

            ParticleSystem.ColorOverLifetimeModule col = ps.colorOverLifetime;
            col.enabled = true;
            Gradient grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(startColor, 0f), new GradientColorKey(endColor, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
            col.color = grad;

            ParticleSystem.SizeOverLifetimeModule sizeOverLife = ps.sizeOverLifetime;
            sizeOverLife.enabled = true;
            sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.15f));

            ParticleSystemRenderer psr = go.GetComponent<ParticleSystemRenderer>();
            psr.sharedMaterial = GetSharedMaterial();
            psr.sortingOrder = 34;

            ps.Play();
            Object.Destroy(go, lifetime + 0.15f);
        }

        private static void SpawnExpandingRing(Vector3 position, Color color, float startScale, float endScale, float duration)
        {
            GameObject ringObj = new GameObject("VFX_FireRing");
            ringObj.transform.position = new Vector3(position.x, position.y, 0f);
            ringObj.transform.localScale = Vector3.one * startScale;

            SpriteRenderer sr = ringObj.AddComponent<SpriteRenderer>();
            sr.sprite = GetSharedRingSprite();
            sr.color = color;
            sr.sortingOrder = 33;

            ExpandingRingFX fx = ringObj.AddComponent<ExpandingRingFX>();
            fx.Play(sr, color, startScale, endScale, duration);
        }

        private static Material GetSharedMaterial()
        {
            if (_sharedParticleMaterial == null)
            {
                Shader shader = Shader.Find("Sprites/Default");
                if (shader != null)
                {
                    _sharedParticleMaterial = new Material(shader);
                }
            }

            return _sharedParticleMaterial;
        }

        private static Sprite GetSharedRingSprite()
        {
            if (_sharedRingSprite != null) return _sharedRingSprite;

            const int size = 64;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color32[] px = new Color32[size * size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(32f, 32f));
                    if (dist >= 20f && dist <= 30f)
                    {
                        float alpha = 1f - Mathf.Abs(dist - 25f) / 5.5f;
                        px[y * size + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(alpha));
                    }
                    else
                    {
                        px[y * size + x] = new Color32(0, 0, 0, 0);
                    }
                }
            }

            tex.SetPixels32(px);
            tex.Apply();
            _sharedRingSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 64f);
            return _sharedRingSprite;
        }

        private static Sprite GetSharedFrostPatchSprite()
        {
            if (_sharedFrostPatchSprite != null) return _sharedFrostPatchSprite;

            const int size = 128;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color32[] px = new Color32[size * size];
            Vector2 center = new Vector2(64f, 64f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 d = new Vector2(x + 0.5f, y + 0.5f) - center;
                    float dist = d.magnitude;
                    float angle = Mathf.Atan2(d.y, d.x);

                    // Slightly organic crystalline jagged edge
                    float edgeR = 56f + Mathf.Sin(angle * 6f) * 3.0f + Mathf.Cos(angle * 12f) * 1.5f;
                    if (dist > edgeR)
                    {
                        px[y * size + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    float normR = dist / edgeR;
                    // Radial crystalline cracks & 6-arm snowflake spokes with crisp outer frost crystal border
                    float spoke = Mathf.Abs(Mathf.Sin(angle * 3f));
                    bool isSnowflakeArm = spoke < 0.095f && normR > 0.08f && normR < 0.88f;
                    bool isCrackRing = Mathf.Abs(normR - 0.50f) < 0.038f || Mathf.Abs(normR - 0.78f) < 0.034f;
                    bool isOuterInkBorder = normR > 0.93f;
                    bool isCrystalRim = normR > 0.84f && normR <= 0.93f;

                    Color col;
                    if (isOuterInkBorder)
                    {
                        col = new Color(0.14f, 0.48f, 0.78f, 0.95f);
                    }
                    else if (isCrystalRim)
                    {
                        col = new Color(0.86f, 0.99f, 1.00f, 0.96f);
                    }
                    else if (isSnowflakeArm || isCrackRing)
                    {
                        col = new Color(0.96f, 1.00f, 1.00f, 0.92f);
                    }
                    else
                    {
                        float centerGlow = Mathf.Clamp01(1f - normR * 0.60f);
                        col = new Color(
                            Mathf.Lerp(0.32f, 0.70f, centerGlow),
                            Mathf.Lerp(0.80f, 0.96f, centerGlow),
                            1.00f,
                            Mathf.Lerp(0.52f, 0.76f, centerGlow));
                    }

                    px[y * size + x] = (Color32)col;
                }
            }

            tex.SetPixels32(px);
            tex.Apply();
            _sharedFrostPatchSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 64f);
            return _sharedFrostPatchSprite;
        }

        private class FrostPatchFX : MonoBehaviour
        {
            private SpriteRenderer _sr;
            private float _radius;
            private float _duration;
            private float _elapsed;
            private float _baseAlpha = 0.90f;

            public bool IsZoneActive => this != null && gameObject.activeInHierarchy && _elapsed < _duration;

            public bool ContainsPoint(Vector2 worldPos)
            {
                Vector2 center = transform.position;
                return (worldPos - center).sqrMagnitude <= (_radius * _radius);
            }

            public void Initialize(SpriteRenderer sr, float radius, float duration)
            {
                _sr = sr;
                _radius = Mathf.Max(0.5f, radius);
                _duration = Mathf.Max(0.5f, duration);
                _elapsed = 0f;
                transform.localScale = Vector3.one * 0.25f;
            }

            private void OnDestroy()
            {
                if (_activeFrostPatch == this)
                {
                    _activeFrostPatch = null;
                }
            }

            private void Update()
            {
                _elapsed += Time.deltaTime;
                if (_elapsed >= _duration)
                {
                    if (_activeFrostPatch == this)
                    {
                        _activeFrostPatch = null;
                    }

                    Destroy(gameObject);
                    return;
                }

                // Target diameter = radius * 2; sprite world size is 2.0 units (128px / 64 PPU), so scale = radius!
                float popT = Mathf.Clamp01(_elapsed / 0.16f);
                float easedPop = 1f - (1f - popT) * (1f - popT);
                float pulse = 1f + Mathf.Sin(Time.time * 4.5f) * 0.025f;
                transform.localScale = Vector3.one * (_radius * Mathf.Lerp(0.25f, 1f, easedPop) * pulse);
                transform.Rotate(0f, 0f, 8f * Time.deltaTime);

                if (_sr != null)
                {
                    float remaining = _duration - _elapsed;
                    float fadeOut = remaining < 0.35f ? Mathf.Clamp01(remaining / 0.35f) : 1f;
                    Color c = _sr.color;
                    c.a = _baseAlpha * fadeOut;
                    _sr.color = c;
                }
            }
        }

        private class ExpandingRingFX : MonoBehaviour
        {
            public void Play(SpriteRenderer sr, Color color, float startScale, float endScale, float duration)
            {
                StartCoroutine(AnimateRoutine(sr, color, startScale, endScale, duration));
            }

            private IEnumerator AnimateRoutine(SpriteRenderer sr, Color color, float startScale, float endScale, float duration)
            {
                float elapsed = 0f;
                while (elapsed < duration)
                {
                    elapsed += Time.deltaTime;
                    float t = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, duration));
                    float eased = 1f - (1f - t) * (1f - t);
                    transform.localScale = Vector3.one * Mathf.Lerp(startScale, endScale, eased);

                    if (sr != null)
                    {
                        Color c = color;
                        c.a = Mathf.Lerp(color.a, 0f, t);
                        sr.color = c;
                    }

                    yield return null;
                }

                Destroy(gameObject);
            }
        }

        private class SolarBeamFadeFX : MonoBehaviour
        {
            public void Play(LineRenderer outer, LineRenderer core, float duration)
            {
                StartCoroutine(FadeRoutine(outer, core, duration));
            }

            private IEnumerator FadeRoutine(LineRenderer outer, LineRenderer core, float duration)
            {
                float outerW0 = outer != null ? outer.startWidth : 0.28f;
                float outerW1 = outer != null ? outer.endWidth : 0.18f;
                float coreW0 = core != null ? core.startWidth : 0.10f;
                float coreW1 = core != null ? core.endWidth : 0.06f;

                float elapsed = 0f;
                while (elapsed < duration)
                {
                    elapsed += Time.deltaTime;
                    float t = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, duration));
                    float inv = 1f - t;

                    if (outer != null)
                    {
                        outer.startWidth = outerW0 * inv;
                        outer.endWidth = outerW1 * inv;
                    }

                    if (core != null)
                    {
                        core.startWidth = coreW0 * inv;
                        core.endWidth = coreW1 * inv;
                    }

                    yield return null;
                }

                Destroy(gameObject);
            }
        }

        private class ThornFlightFX : MonoBehaviour
        {
            public void Play(LineRenderer lr, Vector3 from, Vector3 to, float duration, System.Action onHitCallback = null)
            {
                Play(lr, null, from, to, duration, onHitCallback);
            }

            public void Play(LineRenderer lr, LineRenderer core, Vector3 from, Vector3 to, float duration, System.Action onHitCallback = null)
            {
                StartCoroutine(FlyRoutine(lr, core, from, to, duration, onHitCallback));
            }

            private IEnumerator FlyRoutine(LineRenderer lr, LineRenderer core, Vector3 from, Vector3 to, float duration, System.Action onHitCallback)
            {
                Vector3 dir = (to - from).normalized;
                float trailLength = core != null ? 0.58f : 0.42f;
                float elapsed = 0f;
                while (elapsed < duration)
                {
                    elapsed += Time.deltaTime;
                    float t = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, duration));
                    Vector3 head = Vector3.Lerp(from, to, t);
                    Vector3 tail = head - dir * trailLength;
                    if (lr != null)
                    {
                        lr.SetPosition(0, head);
                        lr.SetPosition(1, tail);
                    }

                    if (core != null)
                    {
                        core.SetPosition(0, head);
                        core.SetPosition(1, head - dir * 0.44f);
                    }

                    yield return null;
                }

                if (core != null)
                {
                    SpawnExpandingRing(to, new Color(1.00f, 0.34f, 0.14f, 0.96f), 0.22f, 1.35f, 0.24f);
                    SpawnParticleBurst(
                        "VFX_SpikeHit",
                        to,
                        new Color(1.00f, 0.36f, 0.16f, 1f),
                        new Color(1.00f, 0.90f, 0.28f, 0f),
                        count: 16,
                        speedMin: 1.5f,
                        speedMax: 3.8f,
                        sizeMin: 0.10f,
                        sizeMax: 0.20f,
                        gravity: 1.2f,
                        lifetime: 0.30f);
                }
                else
                {
                    SpawnParticleBurst(
                        "VFX_SpikeHit",
                        to,
                        new Color(0.95f, 0.30f, 0.22f, 1f),
                        new Color(1.00f, 0.86f, 0.24f, 0f),
                        count: 10,
                        speedMin: 1.2f,
                        speedMax: 3.0f,
                        sizeMin: 0.08f,
                        sizeMax: 0.16f,
                        gravity: 1.2f,
                        lifetime: 0.24f);
                }

                onHitCallback?.Invoke();
                Destroy(gameObject);
            }
        }

        private class WindTotemBreezeFX : MonoBehaviour
        {
            private const int RibbonCount = 3;
            private const int SegmentsPerRibbon = 12;

            public void Play(Vector3 from, Vector3 to, Material sharedMat, float duration)
            {
                StartCoroutine(FlowRoutine(from, to, sharedMat, duration));
            }

            private IEnumerator FlowRoutine(Vector3 from, Vector3 to, Material sharedMat, float duration)
            {
                Vector3 delta = to - from;
                float dist = Mathf.Max(0.8f, delta.magnitude);
                Vector3 dir = delta / dist;
                Vector3 perp = new Vector3(-dir.y, dir.x, 0f);

                // Extend slightly past grid center so the breeze sweeps gracefully over the birds
                Vector3 endPos = to + dir * 1.15f;

                LineRenderer[] ribbons = new LineRenderer[RibbonCount];
                float[] lateralOffsets = { -0.55f, 0.0f, 0.55f };
                float[] phaseOffsets = { 0.0f, 0.12f, 0.24f };
                float[] waveAmps = { 0.22f, 0.16f, 0.24f };

                for (int i = 0; i < RibbonCount; i++)
                {
                    GameObject child = new GameObject($"WindRibbon_{i}");
                    child.transform.SetParent(transform, false);
                    LineRenderer lr = child.AddComponent<LineRenderer>();
                    lr.positionCount = SegmentsPerRibbon;
                    lr.useWorldSpace = true;
                    lr.sortingOrder = 31;
                    lr.sharedMaterial = sharedMat;
                    lr.numCapVertices = 3;
                    lr.startWidth = i == 1 ? 0.11f : 0.08f;
                    lr.endWidth = 0.02f;
                    ribbons[i] = lr;
                }

                float elapsed = 0f;
                while (elapsed < duration)
                {
                    elapsed += Time.deltaTime;
                    float t = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, duration));

                    for (int i = 0; i < RibbonCount; i++)
                    {
                        LineRenderer lr = ribbons[i];
                        if (lr == null) continue;

                        float localT = Mathf.Clamp01((t - phaseOffsets[i] * 0.45f) / (1f - phaseOffsets[i] * 0.45f));
                        float alphaEnv = Mathf.Sin(localT * Mathf.PI);
                        float maxAlpha = i == 1 ? 0.48f : 0.38f;
                        float a = alphaEnv * maxAlpha;

                        Color headColor = new Color(0.84f, 0.99f, 0.94f, a);
                        Color tailColor = new Color(0.62f, 0.94f, 0.78f, a * 0.12f);
                        lr.startColor = headColor;
                        lr.endColor = tailColor;

                        float headU = Mathf.Lerp(0.05f, 1.0f, localT);
                        float ribbonSpan = 0.44f;

                        for (int s = 0; s < SegmentsPerRibbon; s++)
                        {
                            float frac = (float)s / (SegmentsPerRibbon - 1);
                            float u = Mathf.Clamp01(headU - frac * ribbonSpan);
                            Vector3 basePos = Vector3.Lerp(from, endPos, u);
                            float spread = Mathf.SmoothStep(0.15f, 1.0f, u) * lateralOffsets[i];
                            float wave = Mathf.Sin(u * Mathf.PI * 3.0f - elapsed * 6.5f + i * 1.7f) * waveAmps[i] * Mathf.Sin(u * Mathf.PI);
                            lr.SetPosition(s, basePos + perp * (spread + wave));
                        }
                    }

                    yield return null;
                }

                Destroy(gameObject);
            }
        }
    }
}
