using AvianBastion.Combat;
using AvianBastion.Grid;
using AvianBastion.UI;
using UnityEngine;

namespace AvianBastion.Core
{
    public enum GameFlowState
    {
        MainHub = 0,
        Playing = 1,
        StageVictory = 2,
        GameOver = 3
    }

    /// <summary>
    /// Orchestrates the complete Stage-based game loop:
    /// Main Hub -> Active Stage (3 Waves + Boss) -> Victory/GameOver -> Next Stage or Main Hub.
    /// </summary>
    public class StageManager : MonoBehaviour
    {
        [Header("Core Systems")]
        [SerializeField] private MetaProgressionManager metaProgression;
        [SerializeField] private GridManager gridManager;
        [SerializeField] private WaveManager waveManager;
        [SerializeField] private SacredTree sacredTree;
        [SerializeField] private BaseDefenseController baseDefenseController;
        [SerializeField] private HatchEnergyManager energyManager;
        [SerializeField] private ExperienceManager experienceManager;
        [SerializeField] private RogueliteModifierManager modifierManager;

        [Header("Scene Visual Roots & Biome Maps")]
        [SerializeField] private GameObject combatWorldDecorRoot;
        [SerializeField] private SpriteRenderer combatBackgroundRenderer;
        [SerializeField] private Sprite forestBiomeSprite;
        [SerializeField] private Sprite swampBiomeSprite;
        [SerializeField] private Sprite snowBiomeSprite;

        [Header("Stage Start Settings")]
        [Min(0)]
        [SerializeField] private int starterBirdCount = 2;

        [Header("UI Controllers")]
        [SerializeField] private MainHubUI mainHubUI;
        [SerializeField] private StageVictoryUI stageVictoryUI;
        [SerializeField] private LevelUpUI levelUpUI;
        [SerializeField] private Phase1HUDController combatHud;

        private GameFlowState _flowState = GameFlowState.MainHub;
        private bool _isPaused;
        private int _activeStageNumber = 1;
        private int _killsThisStage;
        private SpriteRenderer _vignetteRenderer;
        private static Sprite _sharedVignetteSprite;

        public static Color ActiveBiomeCharacterTint { get; private set; } = new Color(1.00f, 0.98f, 0.94f, 1f);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticVisualState()
        {
            ActiveBiomeCharacterTint = new Color(1.00f, 0.98f, 0.94f, 1f);
            _sharedVignetteSprite = null;
        }

        public GameFlowState FlowState => _flowState;
        public int ActiveStageNumber => _activeStageNumber;
        public bool IsCombatActive => _flowState == GameFlowState.Playing;
        public bool IsPaused => _isPaused;

        public void SetPaused(bool paused)
        {
            if (paused && _flowState != GameFlowState.Playing)
            {
                return;
            }

            _isPaused = paused;
            if (_isPaused)
            {
                Time.timeScale = 0f;
                Time.fixedDeltaTime = 0.02f;
            }
            else
            {
                bool levelUpOpen = experienceManager != null && experienceManager.IsChoosingUpgrade;
                if (!levelUpOpen && _flowState == GameFlowState.Playing)
                {
                    Time.timeScale = 1f;
                    Time.fixedDeltaTime = 0.02f;
                }
            }
        }

        public void ConfigureReferences(
            MetaProgressionManager meta,
            GridManager grid,
            WaveManager waves,
            SacredTree tree,
            HatchEnergyManager energy,
            ExperienceManager exp,
            RogueliteModifierManager modifiers,
            MainHubUI hubUI,
            StageVictoryUI victoryUI,
            LevelUpUI lvlUpUI,
            Phase1HUDController hud,
            GameObject combatDecorRoot = null)
        {
            metaProgression = meta;
            gridManager = grid;
            waveManager = waves;
            sacredTree = tree;
            energyManager = energy;
            experienceManager = exp;
            modifierManager = modifiers;
            mainHubUI = hubUI;
            stageVictoryUI = victoryUI;
            levelUpUI = lvlUpUI;
            combatHud = hud;
            combatWorldDecorRoot = combatDecorRoot;
        }

        public void ConfigureBiomeAndDefenses(
            BaseDefenseController defenses,
            SpriteRenderer bgRenderer,
            Sprite forestBg,
            Sprite swampBg,
            Sprite snowBg)
        {
            baseDefenseController = defenses;
            combatBackgroundRenderer = bgRenderer;
            forestBiomeSprite = forestBg;
            swampBiomeSprite = swampBg;
            snowBiomeSprite = snowBg;
        }

        public static string GetBiomeName(int stage)
        {
            if (stage <= 10) return Loc.T("Kadim Orman", "Ancient Forest");
            if (stage <= 20) return Loc.T("Sisli Bataklık", "Misty Swamp");
            return Loc.T("Kristal Zirve", "Crystal Peak");
        }

        private void Awake()
        {
            if (metaProgression == null) metaProgression = FindAnyObjectByType<MetaProgressionManager>();
            if (gridManager == null) gridManager = FindAnyObjectByType<GridManager>();
            if (waveManager == null) waveManager = FindAnyObjectByType<WaveManager>();
            if (sacredTree == null) sacredTree = FindAnyObjectByType<SacredTree>();
            if (baseDefenseController == null) baseDefenseController = FindAnyObjectByType<BaseDefenseController>();
            if (energyManager == null) energyManager = FindAnyObjectByType<HatchEnergyManager>();
            if (experienceManager == null) experienceManager = FindAnyObjectByType<ExperienceManager>();
            if (modifierManager == null) modifierManager = FindAnyObjectByType<RogueliteModifierManager>();
            if (mainHubUI == null) mainHubUI = FindAnyObjectByType<MainHubUI>(FindObjectsInactive.Include);
            if (stageVictoryUI == null) stageVictoryUI = FindAnyObjectByType<StageVictoryUI>(FindObjectsInactive.Include);
            if (levelUpUI == null) levelUpUI = FindAnyObjectByType<LevelUpUI>(FindObjectsInactive.Include);
            if (combatHud == null) combatHud = FindAnyObjectByType<Phase1HUDController>(FindObjectsInactive.Include);
        }

        private void OnEnable()
        {
            GameEvents.OnStageCleared += HandleStageCleared;
            GameEvents.OnBaseDamaged += HandleBaseDamaged;
            GameEvents.OnEnemyKilled += HandleEnemyKilled;
            GameEvents.OnMetaProgressChanged += HandleMetaProgressChanged;
        }

        private void OnDisable()
        {
            GameEvents.OnStageCleared -= HandleStageCleared;
            GameEvents.OnBaseDamaged -= HandleBaseDamaged;
            GameEvents.OnEnemyKilled -= HandleEnemyKilled;
            GameEvents.OnMetaProgressChanged -= HandleMetaProgressChanged;
        }

        private void Start()
        {
            EnterMainHub();
        }

        public void EnterMainHub()
        {
            _isPaused = false;
            Time.timeScale = 1f;
            Time.fixedDeltaTime = 0.02f;
            _flowState = GameFlowState.MainHub;

            ClearBattlefieldEntities();

            if (waveManager != null)
            {
                waveManager.StopStage();
                waveManager.SetEnemiesVisible(false);
            }

            if (energyManager != null) energyManager.SetCombatActive(false);
            if (sacredTree != null)
            {
                sacredTree.SetCombatActive(false);
                ApplyMetaToSacredTree();
            }

            if (gridManager != null)
            {
                gridManager.ResetForNewStage();
                gridManager.SetGridVisible(false);
            }

            if (combatWorldDecorRoot != null)
            {
                combatWorldDecorRoot.SetActive(false);
            }

            if (_vignetteRenderer != null)
            {
                _vignetteRenderer.gameObject.SetActive(false);
            }

            if (baseDefenseController != null)
            {
                baseDefenseController.SetStructuresVisible(false);
            }

            if (levelUpUI != null) levelUpUI.Hide();
            if (stageVictoryUI != null) stageVictoryUI.Hide();
            if (combatHud != null) combatHud.SetCombatHudVisible(false);

            if (mainHubUI != null)
            {
                mainHubUI.Show();
            }

            TutorialManager.EnsureExists().NotifyMainHubEntered();
        }

        public void EnterMainHubToUpgrades()
        {
            EnterMainHub();
            if (mainHubUI != null)
            {
                mainHubUI.ShowUpgradesViewDirectly();
            }
        }

        public void StartCurrentStage()
        {
            int targetStage = metaProgression != null ? metaProgression.MaxUnlockedStage : 1;
            StartStage(targetStage);
        }

        public void StartStage(int stage)
        {
            _isPaused = false;
            Time.timeScale = 1f;
            Time.fixedDeltaTime = 0.02f;
            _flowState = GameFlowState.Playing;
            _killsThisStage = 0;

            int maxUnlocked = metaProgression != null ? Mathf.Max(1, metaProgression.MaxUnlockedStage) : Mathf.Max(1, stage);
            _activeStageNumber = Mathf.Clamp(stage, 1, maxUnlocked);

            ClearBattlefieldEntities();

            if (mainHubUI != null) mainHubUI.Hide();
            if (stageVictoryUI != null) stageVictoryUI.Hide();
            if (levelUpUI != null) levelUpUI.Hide();

            if (combatWorldDecorRoot != null)
            {
                combatWorldDecorRoot.SetActive(true);
            }

            ApplyBiomeBackground(_activeStageNumber);

            if (gridManager != null)
            {
                gridManager.SetGridVisible(true);
                gridManager.ResetForNewStage();

                // Fair stage start: 2 ready birds from the player's chosen 2-bird Tactical Squad + 80/100 starting energy!
                int count = Mathf.Max(2, starterBirdCount);
                for (int i = 0; i < count; i++)
                {
                    gridManager.TryHatchStarterBird(i);
                }
            }

            if (modifierManager != null)
            {
                float eraBonus = metaProgression != null ? metaProgression.EraStartingDamageBonus : 0f;
                float windTotemBonus = metaProgression != null ? metaProgression.WindTotemAttackSpeedBonus : 0f;
                modifierManager.ResetRunModifiers(eraBonus, windTotemBonus);
            }

            ApplyMetaToSacredTree();
            if (sacredTree != null)
            {
                sacredTree.SetCombatActive(true);
            }

            if (baseDefenseController != null)
            {
                baseDefenseController.ApplyMetaForStage(metaProgression, isCombatActive: true);
            }

            if (energyManager != null)
            {
                float metaHatchBonus = metaProgression != null ? metaProgression.HatchRegenSpeedBonus : 0f;
                float metaStartingEnergy = metaProgression != null ? metaProgression.FastHatchStartingEnergyBonus : 0f;
                energyManager.ResetForNewStage(1f + metaHatchBonus, metaStartingEnergy);
                energyManager.SetCombatActive(true);
            }

            if (experienceManager != null)
            {
                experienceManager.ResetForNewStage();
            }

            if (combatHud != null)
            {
                combatHud.SetCombatHudVisible(true);
                combatHud.BeginStageHud(_activeStageNumber);
            }

            if (waveManager != null)
            {
                waveManager.BeginStage(_activeStageNumber);
            }

            TutorialManager.EnsureExists().NotifyStageStarted(_activeStageNumber);
        }

        public void RetryCurrentStage()
        {
            StartStage(_activeStageNumber);
        }

        public void StartNextStage()
        {
            StartStage(_activeStageNumber + 1);
        }

        private void ApplyMetaToSacredTree()
        {
            if (sacredTree == null)
            {
                return;
            }

            int maxHp = 90 + (metaProgression != null ? metaProgression.MaxTreeHpBonus : 0);
            int beehiveLvl = metaProgression != null ? metaProgression.BeehiveLevel : 0;
            int eraIdx = metaProgression != null ? metaProgression.EraIndex : 0;

            sacredTree.ApplyMetaProgression(maxHp, beehiveLvl, eraIdx);
        }

        private void HandleMetaProgressChanged()
        {
            if (_flowState == GameFlowState.MainHub)
            {
                ApplyMetaToSacredTree();
            }
        }

        private void HandleEnemyKilled(GameObject enemyObj, int rewardValue)
        {
            if (_flowState == GameFlowState.Playing)
            {
                _killsThisStage++;
            }
        }

        private void ApplyBiomeBackground(int stage)
        {
            if (combatBackgroundRenderer == null) return;

            Sprite targetSprite = forestBiomeSprite;
            Color bgCalmTint = Color.white;
            Color charAmbientTint = Color.white;
            Color vignetteColor = new Color(0.08f, 0.06f, 0.04f, 0.06f);

            if (stage >= 21 && snowBiomeSprite != null)
            {
                targetSprite = snowBiomeSprite;
                bgCalmTint = new Color(0.95f, 0.97f, 1.00f, 1f);
                charAmbientTint = new Color(0.96f, 0.98f, 1.00f, 1f);
                vignetteColor = new Color(0.04f, 0.08f, 0.16f, 0.24f);
            }
            else if (stage >= 11 && stage <= 20 && swampBiomeSprite != null)
            {
                targetSprite = swampBiomeSprite;
                bgCalmTint = new Color(0.94f, 0.97f, 0.95f, 1f);
                charAmbientTint = new Color(0.95f, 1.00f, 0.97f, 1f);
                vignetteColor = new Color(0.03f, 0.09f, 0.07f, 0.28f);
            }

            ActiveBiomeCharacterTint = charAmbientTint;

            if (targetSprite == null) return;

            combatBackgroundRenderer.sprite = targetSprite;
            combatBackgroundRenderer.color = bgCalmTint;

            Vector2 size = targetSprite.bounds.size;
            if (size.x > 0.01f && size.y > 0.01f)
            {
                float scaleX = 6.6f / size.x;
                float scaleY = 11.4f / size.y;
                float uniformScale = Mathf.Max(scaleX, scaleY);
                combatBackgroundRenderer.transform.localScale = new Vector3(uniformScale, uniformScale, 1f);
            }

            EnsureBattlefieldVignette(vignetteColor);
        }

        private void EnsureBattlefieldVignette(Color vignetteColor)
        {
            if (combatBackgroundRenderer == null) return;

            if (_vignetteRenderer == null)
            {
                Transform parent = combatWorldDecorRoot != null ? combatWorldDecorRoot.transform : combatBackgroundRenderer.transform.parent;
                GameObject vigObj = new GameObject("BattlefieldVignette");
                vigObj.transform.SetParent(parent, false);
                vigObj.transform.position = new Vector3(
                    combatBackgroundRenderer.transform.position.x,
                    combatBackgroundRenderer.transform.position.y,
                    0f);
                vigObj.transform.localScale = new Vector3(6.8f, 11.8f, 1f);

                _vignetteRenderer = vigObj.AddComponent<SpriteRenderer>();
                _vignetteRenderer.sprite = GetOrCreateVignetteSprite();
                _vignetteRenderer.sortingOrder = 45;
            }

            _vignetteRenderer.color = vignetteColor;
            _vignetteRenderer.gameObject.SetActive(true);
        }

        private static Sprite GetOrCreateVignetteSprite()
        {
            if (_sharedVignetteSprite != null) return _sharedVignetteSprite;

            const int size = 128;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            Color32[] px = new Color32[size * size];

            for (int y = 0; y < size; y++)
            {
                float ny = ((y + 0.5f) / size) * 2f - 1f;
                for (int x = 0; x < size; x++)
                {
                    float nx = ((x + 0.5f) / size) * 2f - 1f;
                    float radial = Mathf.Sqrt(nx * nx * 0.92f + ny * ny * 0.78f);
                    float edge = Mathf.Clamp01((radial - 0.58f) / 0.62f);
                    float alpha = edge * edge * (3f - 2f * edge);
                    px[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }

            tex.SetPixels32(px);
            tex.Apply();
            _sharedVignetteSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
            return _sharedVignetteSprite;
        }

        private void HandleBaseDamaged(int damageAmount, int remainingHp)
        {
            if (_flowState == GameFlowState.Playing && remainingHp <= 0)
            {
                _isPaused = false;
                _flowState = GameFlowState.GameOver;
                if (waveManager != null) waveManager.StopStage();
                if (energyManager != null) energyManager.SetCombatActive(false);
                if (sacredTree != null) sacredTree.SetCombatActive(false);
                if (levelUpUI != null) levelUpUI.Hide();

                // Award stepped wave-based consolation Amber (10% / 20% / 35% / 50% / 65% / 80%)
                int currentWave = waveManager != null ? Mathf.Clamp(waveManager.CurrentWave, 1, WaveManager.WavesPerStage) : 1;
                int consolationAmber = CalculateDefeatAmberReward(_activeStageNumber, currentWave);

                HapticManager.Heavy();

                if (metaProgression != null)
                {
                    metaProgression.AddAmber(consolationAmber);
                }

                bool gameOverVisible = combatHud != null && combatHud.ForceShowGameOver(_activeStageNumber, _killsThisStage, consolationAmber);
                if (gameOverVisible)
                {
                    Time.timeScale = 0f;
                    Time.fixedDeltaTime = 0.02f;
                }
                else
                {
                    Time.timeScale = 1f;
                    Time.fixedDeltaTime = 0.02f;
                }
            }
        }

        private void HandleStageCleared(int completedStage)
        {
            if (_flowState != GameFlowState.Playing)
            {
                return;
            }

            _isPaused = false;
            _flowState = GameFlowState.StageVictory;

            if (waveManager != null) waveManager.StopStage();
            if (energyManager != null) energyManager.SetCombatActive(false);
            if (sacredTree != null) sacredTree.SetCombatActive(false);
            if (levelUpUI != null) levelUpUI.Hide();

            int amberEarned = CalculateStageAmberReward(completedStage);

            HapticManager.Success();

            if (metaProgression != null)
            {
                metaProgression.AddAmber(amberEarned);
                metaProgression.RecordStageCompleted(completedStage);
            }

            if (stageVictoryUI != null)
            {
                int nextStage = Mathf.Max(1, completedStage + 1);
                bool shown = stageVictoryUI.Show(completedStage, nextStage, amberEarned, _killsThisStage, StartNextStage, EnterMainHub);
                Time.timeScale = shown ? 0f : 1f;
                Time.fixedDeltaTime = 0.02f;
            }
            else
            {
                Time.timeScale = 1f;
                Time.fixedDeltaTime = 0.02f;
            }
        }

        public static int CalculateDefeatAmberReward(int stage, int reachedWave)
        {
            int fullReward = CalculateStageAmberReward(stage);
            int clampedWave = Mathf.Clamp(reachedWave, 1, WaveManager.WavesPerStage);
            float ratio;
            switch (clampedWave)
            {
                case 1: ratio = 0.10f; break;
                case 2: ratio = 0.20f; break;
                case 3: ratio = 0.35f; break;
                case 4: ratio = 0.50f; break;
                case 5: ratio = 0.65f; break;
                default: ratio = 0.80f; break;
            }

            int amount = Mathf.RoundToInt(fullReward * ratio);
            return clampedWave == 1 ? Mathf.Max(4, amount) : Mathf.Max(1, amount);
        }

        public static int CalculateStageAmberReward(int stage)
        {
            if (stage <= 1) return 35;
            if (stage == 2) return 45;
            if (stage == 3) return 80; // First Boss: Kadim Orman Golemi
            if (stage < 10) return 55 + (stage - 4) * 10; // 4:55, 5:65, 6:75, 7:85, 8:95, 9:105
            if (stage == 10) return 180; // Second Major Boss: Kızıl Kraliçe Eşekarısı
            int baseReward = 115 + (stage - 11) * 15;
            if (stage % 5 == 0) baseReward += 60; // Recurring major boss bonus
            return baseReward;
        }

        private static void ClearBattlefieldEntities()
        {
            EnemyBase[] enemies = FindObjectsByType<EnemyBase>();
            for (int i = 0; i < enemies.Length; i++)
            {
                if (enemies[i] != null) Destroy(enemies[i].gameObject);
            }

            Projectile[] projectiles = FindObjectsByType<Projectile>();
            for (int i = 0; i < projectiles.Length; i++)
            {
                if (projectiles[i] != null) Destroy(projectiles[i].gameObject);
            }

            XPFeather[] feathers = FindObjectsByType<XPFeather>();
            for (int i = 0; i < feathers.Length; i++)
            {
                if (feathers[i] != null) Destroy(feathers[i].gameObject);
            }

            CombatVFX.ClearActiveFrostPatches();
        }
    }
}
