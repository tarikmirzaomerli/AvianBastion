using System.Collections.Generic;
using AvianBastion.Combat;
using AvianBastion.Data;
using AvianBastion.UI;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace AvianBastion.Core
{
    /// <summary>
    /// Spawns golden XP feathers on enemy defeat, accumulates player XP (first level at 30 XP),
    /// triggers Level-Up pauses (Time.timeScale = 0), coordinates the 3-card Roguelite modal,
    /// and supports the 'L' keyboard test shortcut for instant level-up.
    /// </summary>
    public class ExperienceManager : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private XPFeather xpFeatherPrefab;
        [SerializeField] private FloatingCombatText floatingTextPrefab;
        [SerializeField] private Transform effectsRoot;
        [SerializeField] private SacredTree sacredTree;
        [SerializeField] private StageManager stageManager;
        [SerializeField] private RogueliteModifierManager modifierManager;
        [SerializeField] private LevelUpUI levelUpUI;

        [Header("XP Progression")]
        [Min(10)]
        [SerializeField] private int baseXpToLevel = 35;
        [Min(5)]
        [SerializeField] private int xpIncrementPerLevel = 25;

        private int _currentLevel = 1;
        private int _currentXp;
        private int _xpToNextLevel = 35;
        private int _pendingLevelUps;
        private bool _isChoosingUpgrade;

        public int CurrentLevel => _currentLevel;
        public int CurrentXp => _currentXp;
        public int XpToNextLevel => _xpToNextLevel;
        public float NormalizedXp => _xpToNextLevel > 0 ? Mathf.Clamp01((float)_currentXp / _xpToNextLevel) : 0f;
        public bool IsChoosingUpgrade => _isChoosingUpgrade;

        public void ConfigureReferences(
            XPFeather featherPrefab,
            FloatingCombatText textPrefab,
            Transform fxContainer,
            SacredTree tree,
            StageManager stageMgr,
            RogueliteModifierManager modifiers,
            LevelUpUI levelUpScreen)
        {
            xpFeatherPrefab = featherPrefab;
            floatingTextPrefab = textPrefab;
            effectsRoot = fxContainer;
            sacredTree = tree;
            stageManager = stageMgr;
            modifierManager = modifiers;
            levelUpUI = levelUpScreen;
        }

        private void Awake()
        {
            if (floatingTextPrefab != null)
            {
                FloatingCombatText.RegisterPrefab(floatingTextPrefab);
            }

            if (sacredTree == null) sacredTree = FindAnyObjectByType<SacredTree>();
            if (stageManager == null) stageManager = FindAnyObjectByType<StageManager>();
            if (modifierManager == null) modifierManager = FindAnyObjectByType<RogueliteModifierManager>();
            if (levelUpUI == null) levelUpUI = FindAnyObjectByType<LevelUpUI>(FindObjectsInactive.Include);

            if (effectsRoot == null)
            {
                GameObject go = new GameObject("EffectsRoot");
                go.transform.SetParent(transform, false);
                effectsRoot = go.transform;
            }

            ResetForNewStage();
        }

        private void OnEnable()
        {
            GameEvents.OnEnemyKilled += HandleEnemyKilled;
            GameEvents.RaiseExperienceChanged(_currentLevel, _currentXp, _xpToNextLevel);
        }

        private void OnDisable()
        {
            GameEvents.OnEnemyKilled -= HandleEnemyKilled;
            if (_isChoosingUpgrade)
            {
                Time.timeScale = 1f;
                _isChoosingUpgrade = false;
            }
        }

        private void Update()
        {
            // Safety watchdog: never allow the game to stay frozen at Time.timeScale == 0 if LevelUpModal is not visible!
            if (_isChoosingUpgrade)
            {
                if (levelUpUI == null || !levelUpUI.IsVisible)
                {
                    Debug.LogWarning("[ExperienceManager] LevelUpModal görünür değil; kilitlenmeyi önlemek için Time.timeScale = 1f geri yüklendi.");
                    _isChoosingUpgrade = false;
                    _pendingLevelUps = 0;
                    if (stageManager == null || stageManager.IsCombatActive)
                    {
                        Time.timeScale = 1f;
                        Time.fixedDeltaTime = 0.02f;
                    }
                }

                return;
            }

            if (!CanTriggerCombatLevelUp())
            {
                return;
            }

            if (WasDebugLevelUpKeyPressed())
            {
                Debug.Log("[ExperienceManager] 'L' kısayolu ile anında seviye atlandı!");
                TriggerInstantLevelUp();
            }
        }

        public int GetXpRequiredForLevel(int level)
        {
            int n = Mathf.Max(1, level);
            // Exact curve: Lv1->2: 35, Lv2->3: 60, Lv3->4: 95, Lv4->5: 140, Lv5->6: 195...
            return Mathf.Max(10, baseXpToLevel) + (n - 1) * xpIncrementPerLevel + 5 * (n - 1) * (n - 2);
        }

        public void ResetForNewStage()
        {
            _currentLevel = 1;
            _currentXp = 0;
            _xpToNextLevel = GetXpRequiredForLevel(1);
            _pendingLevelUps = 0;
            _isChoosingUpgrade = false;
            GameEvents.RaiseExperienceChanged(_currentLevel, _currentXp, _xpToNextLevel);
        }

        public void TriggerInstantLevelUp()
        {
            if (!CanTriggerCombatLevelUp())
            {
                return;
            }

            int needed = Mathf.Max(1, _xpToNextLevel - _currentXp);
            AddExperience(needed);
        }

        public void AddExperience(int amount)
        {
            if (amount <= 0 || !CanTriggerCombatLevelUp())
            {
                return;
            }

            _currentXp += amount;

            while (_currentXp >= _xpToNextLevel)
            {
                _currentXp -= _xpToNextLevel;
                _currentLevel++;
                _xpToNextLevel = GetXpRequiredForLevel(_currentLevel);
                _pendingLevelUps++;
                GameEvents.RaiseLevelUp(_currentLevel);
            }

            GameEvents.RaiseExperienceChanged(_currentLevel, _currentXp, _xpToNextLevel);

            if (_pendingLevelUps > 0 && !_isChoosingUpgrade)
            {
                OpenNextLevelUpChoice();
            }
        }

        public void CompleteUpgradeSelection(UpgradeCardData chosenCard)
        {
            if (modifierManager != null && chosenCard != null)
            {
                modifierManager.ApplyCard(chosenCard);
            }

            _pendingLevelUps = Mathf.Max(0, _pendingLevelUps - 1);

            if (_pendingLevelUps > 0 && CanTriggerCombatLevelUp())
            {
                OpenNextLevelUpChoice();
            }
            else
            {
                _isChoosingUpgrade = false;
                if (levelUpUI != null)
                {
                    levelUpUI.Hide();
                }

                if (stageManager == null || (stageManager.IsCombatActive && !stageManager.IsPaused))
                {
                    Time.timeScale = 1f;
                    Time.fixedDeltaTime = 0.02f;
                }
            }
        }

        private bool CanTriggerCombatLevelUp()
        {
            if (sacredTree != null && sacredTree.IsDefeated)
            {
                return false;
            }

            if (stageManager != null && !stageManager.IsCombatActive)
            {
                return false;
            }

            return true;
        }

        private void OpenNextLevelUpChoice()
        {
            if (levelUpUI == null)
            {
                levelUpUI = FindAnyObjectByType<LevelUpUI>(FindObjectsInactive.Include);
            }

            if (modifierManager == null)
            {
                modifierManager = FindAnyObjectByType<RogueliteModifierManager>();
            }

            if (levelUpUI == null || modifierManager == null)
            {
                Debug.LogWarning("[ExperienceManager] LevelUpUI veya RogueliteModifierManager bulunamadı; oyun durdurulmadan devam ediliyor.");
                _pendingLevelUps = 0;
                _isChoosingUpgrade = false;
                Time.timeScale = 1f;
                Time.fixedDeltaTime = 0.02f;
                return;
            }

            List<UpgradeCardData> options = modifierManager.RollRandomCards(3);
            if (options.Count == 0)
            {
                _pendingLevelUps = 0;
                _isChoosingUpgrade = false;
                Time.timeScale = 1f;
                Time.fixedDeltaTime = 0.02f;
                return;
            }

            // Guarantee modal is active & visible BEFORE pausing Time.timeScale!
            bool shown = levelUpUI.Show(_currentLevel, options, CompleteUpgradeSelection);
            if (shown)
            {
                _isChoosingUpgrade = true;
                Time.timeScale = 0f;
                Time.fixedDeltaTime = 0.02f;
            }
            else
            {
                Debug.LogWarning("[ExperienceManager] LevelUpModal açılamadı; donmayı önlemek için Time.timeScale = 1f bırakıldı.");
                _pendingLevelUps = 0;
                _isChoosingUpgrade = false;
                Time.timeScale = 1f;
                Time.fixedDeltaTime = 0.02f;
            }
        }

        private void HandleEnemyKilled(GameObject enemyObj, int rewardValue)
        {
            if (enemyObj == null || !CanTriggerCombatLevelUp())
            {
                return;
            }

            EnemyBase enemy = enemyObj.GetComponent<EnemyBase>();
            int baseXp = enemy != null && enemy.Data != null ? enemy.Data.XpReward : 10;
            float xpMult = modifierManager != null ? modifierManager.XpGainMultiplier : 1f;
            float magnetMult = modifierManager != null ? modifierManager.XpMagnetSpeedMultiplier : 1f;
            int totalXp = Mathf.Max(1, Mathf.RoundToInt(baseXp * xpMult));
            bool isBoss = enemy != null && enemy.IsBoss;
            Vector3 deathPos = enemyObj.transform.position;

            if (xpFeatherPrefab == null)
            {
                AddExperience(totalXp);
                return;
            }

            float targetY = sacredTree != null ? sacredTree.BreachLineY : 1.05f;
            Vector3 collectTarget = new Vector3(0f, targetY, 0f);

            if (isBoss)
            {
                int featherCount = 4;
                int baseChunk = totalXp / featherCount;
                int remainder = totalXp % featherCount;

                for (int i = 0; i < featherCount; i++)
                {
                    int chunk = baseChunk + (i == 0 ? remainder : 0);
                    SpawnFeather(deathPos, chunk, collectTarget, scaleMultiplier: 1.45f, magnetSpeedMultiplier: magnetMult);
                }
            }
            else
            {
                float scale = totalXp >= 15 ? 1.25f : 1.0f;
                SpawnFeather(deathPos, totalXp, collectTarget, scale, magnetMult);
            }
        }

        public void SpawnBonusFeather(Vector3 originPos, int xpAmount)
        {
            if (xpAmount <= 0 || !CanTriggerCombatLevelUp())
            {
                return;
            }

            float xpMult = modifierManager != null ? modifierManager.XpGainMultiplier : 1f;
            float magnetMult = modifierManager != null ? modifierManager.XpMagnetSpeedMultiplier : 1f;
            int totalXp = Mathf.Max(1, Mathf.RoundToInt(xpAmount * xpMult));

            if (xpFeatherPrefab == null)
            {
                AddExperience(totalXp);
                return;
            }

            float targetY = sacredTree != null ? sacredTree.BreachLineY : -0.75f;
            Vector3 collectTarget = new Vector3(0f, targetY, 0f);
            SpawnFeather(originPos, totalXp, collectTarget, scaleMultiplier: 1.20f, magnetSpeedMultiplier: magnetMult);
        }

        private void SpawnFeather(Vector3 spawnPos, int xpValue, Vector3 collectTarget, float scaleMultiplier, float magnetSpeedMultiplier = 1f)
        {
            XPFeather feather = Instantiate(xpFeatherPrefab, spawnPos, Quaternion.identity, effectsRoot);
            feather.Initialize(xpValue, collectTarget, this, scaleMultiplier, magnetSpeedMultiplier);
        }

        private static bool WasDebugLevelUpKeyPressed()
        {
#if ENABLE_INPUT_SYSTEM
            return Keyboard.current != null && Keyboard.current.lKey.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.L);
#endif
        }
    }
}
