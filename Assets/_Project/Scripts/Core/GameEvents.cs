using System;
using AvianBastion.Data;
using AvianBastion.Grid;
using UnityEngine;

namespace AvianBastion.Core
{
    /// <summary>
    /// Centralized static C# event bus for decoupled cross-system communication.
    /// </summary>
    public static class GameEvents
    {
        /// <summary>Fired when a bird is spawned onto a nest slot (e.g., via Hatch).</summary>
        public static event Action<BirdUnit, NestSlot> OnBirdSpawned;

        /// <summary>Fired when two birds merge via LevelUp or HybridMix.</summary>
        public static event Action<BirdUnit, NestSlot, MergeType> OnBirdMerged;

        /// <summary>Fired the first time a species is discovered and saved to the Discovery Book.</summary>
        public static event Action<BirdDataSO> OnNewSpeciesDiscovered;

        /// <summary>Fired when the bastion wall takes damage. Parameters: (damageAmount, remainingHp).</summary>
        public static event Action<int, int> OnBaseDamaged;

        /// <summary>Fired when an enemy is defeated. Parameters: (enemyObject, rewardValue).</summary>
        public static event Action<GameObject, int> OnEnemyKilled;

        /// <summary>Fired when hatch energy changes. Parameters: (currentEnergy, maxEnergy).</summary>
        public static event Action<float, float> OnEnergyChanged;

        /// <summary>Fired when a new enemy wave begins. Parameters: (waveNumber).</summary>
        public static event Action<int> OnWaveChanged;

        /// <summary>Fired when player XP or level progresses. Parameters: (currentLevel, currentXp, xpToNextLevel).</summary>
        public static event Action<int, int, int> OnExperienceChanged;

        /// <summary>Fired when player levels up and should choose an upgrade card. Parameters: (newLevel).</summary>
        public static event Action<int> OnLevelUp;

        /// <summary>Fired when the Sacred Tree heals. Parameters: (healAmount, currentHp).</summary>
        public static event Action<int, int> OnBaseHealed;

        /// <summary>Fired when permanent meta progression (Amber, Era, Stage, Tree upgrades) changes.</summary>
        public static event Action OnMetaProgressChanged;

        /// <summary>Fired when all waves and the Stage Boss are defeated. Parameters: (completedStageNumber).</summary>
        public static event Action<int> OnStageCleared;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetEventsOnDomainLoad()
        {
            ClearAllListeners();
        }

        public static void ClearAllListeners()
        {
            OnBirdSpawned = null;
            OnBirdMerged = null;
            OnNewSpeciesDiscovered = null;
            OnBaseDamaged = null;
            OnEnemyKilled = null;
            OnEnergyChanged = null;
            OnWaveChanged = null;
            OnExperienceChanged = null;
            OnLevelUp = null;
            OnBaseHealed = null;
            OnMetaProgressChanged = null;
            OnStageCleared = null;
        }

        public static void RaiseBirdSpawned(BirdUnit bird, NestSlot slot)
        {
            OnBirdSpawned?.Invoke(bird, slot);
        }

        public static void RaiseBirdMerged(BirdUnit resultBird, NestSlot targetSlot, MergeType mergeType)
        {
            OnBirdMerged?.Invoke(resultBird, targetSlot, mergeType);
        }

        public static void RaiseNewSpeciesDiscovered(BirdDataSO discoveredBird)
        {
            OnNewSpeciesDiscovered?.Invoke(discoveredBird);
        }

        public static void RaiseBaseDamaged(int damageAmount, int remainingHp)
        {
            OnBaseDamaged?.Invoke(damageAmount, remainingHp);
        }

        public static void RaiseEnemyKilled(GameObject enemy, int rewardValue)
        {
            OnEnemyKilled?.Invoke(enemy, rewardValue);
        }

        public static void RaiseEnergyChanged(float currentEnergy, float maxEnergy)
        {
            OnEnergyChanged?.Invoke(currentEnergy, maxEnergy);
        }

        public static void RaiseWaveChanged(int waveNumber)
        {
            OnWaveChanged?.Invoke(waveNumber);
        }

        public static void RaiseExperienceChanged(int level, int currentXp, int xpToNextLevel)
        {
            OnExperienceChanged?.Invoke(level, currentXp, xpToNextLevel);
        }

        public static void RaiseLevelUp(int newLevel)
        {
            OnLevelUp?.Invoke(newLevel);
        }

        public static void RaiseBaseHealed(int healAmount, int currentHp)
        {
            OnBaseHealed?.Invoke(healAmount, currentHp);
        }

        public static void RaiseMetaProgressChanged()
        {
            OnMetaProgressChanged?.Invoke();
        }

        public static void RaiseStageCleared(int stageNumber)
        {
            OnStageCleared?.Invoke(stageNumber);
        }
    }
}
