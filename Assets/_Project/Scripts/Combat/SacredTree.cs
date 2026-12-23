using System.Collections.Generic;
using AvianBastion.Core;
using AvianBastion.Data;
using UnityEngine;

namespace AvianBastion.Combat
{
    /// <summary>
    /// Manages Sacred Tree (Kutsal Ağaç) health, visual Era evolution (Çalı Yuvası -> Rünlü Meşe -> Gök Tapınağı),
    /// and the permanent Auto-Beehive Turret that fires arrows at the front-most enemy every 4 seconds.
    /// </summary>
    public class SacredTree : MonoBehaviour
    {
        private static readonly Color[] EraWallTints =
        {
            Color.white,                             // Çağ 1: Çalı Yuvası (Doğal yeşil/ahşap)
            new Color(0.62f, 0.96f, 0.88f, 1f),      // Çağ 2: Rünlü Meşe (Mistik rün yeşili/camgöbeği)
            new Color(1.00f, 0.93f, 0.65f, 1f)       // Çağ 3: Gök Tapınağı (Altın tapınak ışıltısı)
        };

        private static readonly Color[] EraFloorTints =
        {
            new Color(0.95f, 0.90f, 0.78f, 1f),
            new Color(0.84f, 0.93f, 0.88f, 1f),
            new Color(0.96f, 0.94f, 0.86f, 1f)
        };

        private static readonly Color[] EraTreeCanopyTints =
        {
            new Color(0.32f, 0.74f, 0.30f, 1f),
            new Color(0.20f, 0.84f, 0.78f, 1f),
            new Color(1.00f, 0.84f, 0.28f, 1f)
        };

        [Header("Health Settings")]
        [Min(1)]
        [SerializeField] private int maxHp = 90;
        [SerializeField] private float breachLineY = 1.05f;

        [Header("Era Visual Renderers")]
        [SerializeField] private SpriteRenderer bastionWallRenderer;
        [SerializeField] private SpriteRenderer nestFloorRenderer;
        [SerializeField] private SpriteRenderer sacredTreeVisualRenderer;

        private int _currentHp;
        private int _beehiveLevel;
        private int _eraIndex;

        public int MaxHp => maxHp;
        public int CurrentHp => _currentHp;
        public float NormalizedHp => maxHp > 0 ? Mathf.Clamp01((float)_currentHp / maxHp) : 0f;
        public float BreachLineY => breachLineY;
        public bool IsDefeated => _currentHp <= 0;
        public int BeehiveLevel => _beehiveLevel;
        public int EraIndex => _eraIndex;

        private void Awake()
        {
            _currentHp = maxHp;
        }

        public void Configure(
            int maxHealth,
            float defenseBreachY,
            Projectile beehiveProjPrefab = null,
            Transform projContainer = null,
            SpriteRenderer wallRenderer = null,
            SpriteRenderer floorRenderer = null,
            SpriteRenderer treeEmblemRenderer = null)
        {
            maxHp = Mathf.Max(1, maxHealth);
            breachLineY = defenseBreachY;
            if (wallRenderer != null) bastionWallRenderer = wallRenderer;
            if (floorRenderer != null) nestFloorRenderer = floorRenderer;
            if (treeEmblemRenderer != null) sacredTreeVisualRenderer = treeEmblemRenderer;
            _currentHp = maxHp;
        }

        public void ApplyMetaProgression(int newMaxHp, int beehiveLvl, int eraIdx)
        {
            maxHp = Mathf.Max(1, newMaxHp);
            _currentHp = maxHp;
            _beehiveLevel = Mathf.Max(0, beehiveLvl);
            _eraIndex = Mathf.Clamp(eraIdx, 0, EraWallTints.Length - 1);

            ApplyEraVisuals(_eraIndex);
            GameEvents.RaiseBaseDamaged(0, _currentHp);
        }

        public void SetCombatActive(bool active)
        {
            // Physical defense turrets (Beehive, Thorn Barricade, Amber Crystal, Wind Totem)
            // are managed by BaseDefenseController.
        }

        public void TakeBaseDamage(int damageAmount)
        {
            if (IsDefeated || damageAmount <= 0)
            {
                return;
            }

            _currentHp = Mathf.Max(0, _currentHp - damageAmount);
            HapticManager.Heavy();
            GameEvents.RaiseBaseDamaged(damageAmount, _currentHp);
        }

        public int HealPercentage(float percentage)
        {
            if (IsDefeated || percentage <= 0f)
            {
                return 0;
            }

            int healAmount = Mathf.Max(1, Mathf.RoundToInt(maxHp * percentage));
            int before = _currentHp;
            _currentHp = Mathf.Min(maxHp, _currentHp + healAmount);
            int actualHealed = _currentHp - before;
            GameEvents.RaiseBaseHealed(actualHealed, _currentHp);
            return actualHealed;
        }

        public int FortifyMaxHpByPercentage(float percentage)
        {
            if (IsDefeated || percentage <= 0f)
            {
                return 0;
            }

            int bonusHp = Mathf.Max(1, Mathf.RoundToInt(maxHp * percentage));
            maxHp += bonusHp;
            _currentHp += bonusHp;
            GameEvents.RaiseBaseHealed(bonusHp, _currentHp);
            return bonusHp;
        }

        public void ResetHealth()
        {
            _currentHp = maxHp;
            GameEvents.RaiseBaseDamaged(0, _currentHp);
        }

        private void ApplyEraVisuals(int era)
        {
            int idx = Mathf.Clamp(era, 0, EraWallTints.Length - 1);

            if (bastionWallRenderer != null)
            {
                bastionWallRenderer.color = EraWallTints[idx];
            }

            if (nestFloorRenderer != null)
            {
                nestFloorRenderer.color = EraFloorTints[idx];
            }

            if (sacredTreeVisualRenderer != null)
            {
                sacredTreeVisualRenderer.color = EraTreeCanopyTints[idx];
            }
        }
    }
}
