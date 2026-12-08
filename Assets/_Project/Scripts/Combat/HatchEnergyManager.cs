using AvianBastion.Core;
using UnityEngine;

namespace AvianBastion.Combat
{
    /// <summary>
    /// Manages the Hatch (Kuluçka) energy pool: starts at 100, spends 20 per hatch,
    /// and regenerates 20 energy every 2 seconds (10 energy/sec).
    /// </summary>
    public class HatchEnergyManager : MonoBehaviour
    {
        [Header("Energy Settings")]
        [Min(1f)]
        [SerializeField] private float maxEnergy = 100f;
        [Min(0f)]
        [SerializeField] private float startingEnergy = 80f;
        [Min(1f)]
        [SerializeField] private float hatchCost = 20f;
        [Min(0.1f)]
        [SerializeField] private float secondsPerHatchRefill = 4.2f;
        [SerializeField] private bool grantBonusEnergyOnKill = true;

        [Header("Optional Reference")]
        [SerializeField] private SacredTree sacredTree;

        private float _baseHatchCost = 20f;
        private float _currentEnergy;
        private float _regenSpeedMultiplier = 1f;
        private bool _isCombatActive;

        public float MaxEnergy => maxEnergy;
        public float CurrentEnergy => _currentEnergy;
        public float HatchCost => hatchCost;
        public float RegenSpeedMultiplier => _regenSpeedMultiplier;
        public float NormalizedEnergy => maxEnergy > 0f ? Mathf.Clamp01(_currentEnergy / maxEnergy) : 0f;
        public float NextHatchProgress => hatchCost > 0f ? Mathf.Clamp01(_currentEnergy / hatchCost) : 1f;
        public bool CanAffordHatch => _currentEnergy >= hatchCost;

        private void Awake()
        {
            if (sacredTree == null)
            {
                sacredTree = FindAnyObjectByType<SacredTree>();
            }

            _baseHatchCost = Mathf.Max(1f, hatchCost);
            _currentEnergy = Mathf.Clamp(startingEnergy, 0f, maxEnergy);
        }

        private void OnEnable()
        {
            GameEvents.OnEnemyKilled += HandleEnemyKilled;
            GameEvents.RaiseEnergyChanged(_currentEnergy, maxEnergy);
        }

        private void OnDisable()
        {
            GameEvents.OnEnemyKilled -= HandleEnemyKilled;
        }

        public void SetCombatActive(bool active)
        {
            _isCombatActive = active;
        }

        public void ResetForNewStage(float baseRegenMultiplier = 1f, float bonusStartingEnergy = 0f)
        {
            hatchCost = Mathf.Max(1f, _baseHatchCost);
            _regenSpeedMultiplier = Mathf.Max(0.1f, baseRegenMultiplier);
            _currentEnergy = Mathf.Clamp(startingEnergy + Mathf.Max(0f, bonusStartingEnergy), 0f, maxEnergy);
            GameEvents.RaiseEnergyChanged(_currentEnergy, maxEnergy);
        }

        public void SetHatchCost(float newCost)
        {
            hatchCost = Mathf.Max(1f, newCost);
            GameEvents.RaiseEnergyChanged(_currentEnergy, maxEnergy);
        }

        private void Update()
        {
            if (!_isCombatActive || (sacredTree != null && sacredTree.IsDefeated))
            {
                return;
            }

            if (_currentEnergy >= maxEnergy)
            {
                return;
            }

            // Steady base energy refill rate: 20 energy per 5.5s (~3.64/sec), independent of CheaperHatch discounts!
            float regenPerSecond = (_baseHatchCost / Mathf.Max(0.1f, secondsPerHatchRefill)) * _regenSpeedMultiplier;
            AddEnergy(regenPerSecond * Time.deltaTime);
        }

        public void MultiplyRegenSpeed(float multiplier)
        {
            if (multiplier > 0f)
            {
                _regenSpeedMultiplier *= multiplier;
            }
        }

        public void Configure(SacredTree tree, float maxPool = 100f, float startPool = 80f, float costPerHatch = 20f, float refillSeconds = 4.2f)
        {
            sacredTree = tree;
            maxEnergy = Mathf.Max(1f, maxPool);
            startingEnergy = Mathf.Clamp(startPool, 0f, maxEnergy);
            hatchCost = Mathf.Max(1f, costPerHatch);
            _baseHatchCost = hatchCost;
            secondsPerHatchRefill = Mathf.Max(0.1f, refillSeconds);
            _currentEnergy = startingEnergy;
        }

        public bool TrySpendForHatch()
        {
            if (!CanAffordHatch)
            {
                return false;
            }

            _currentEnergy = Mathf.Max(0f, _currentEnergy - hatchCost);
            GameEvents.RaiseEnergyChanged(_currentEnergy, maxEnergy);
            return true;
        }

        public void AddEnergy(float amount)
        {
            if (amount <= 0f)
            {
                return;
            }

            float previous = _currentEnergy;
            _currentEnergy = Mathf.Min(maxEnergy, _currentEnergy + amount);
            if (!Mathf.Approximately(previous, _currentEnergy))
            {
                GameEvents.RaiseEnergyChanged(_currentEnergy, maxEnergy);
            }
        }

        private void HandleEnemyKilled(GameObject enemy, int rewardValue)
        {
            if (grantBonusEnergyOnKill && rewardValue > 0)
            {
                AddEnergy(rewardValue);
            }
        }
    }
}
