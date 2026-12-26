using System.Collections;
using AvianBastion.Combat;
using AvianBastion.Core;
using AvianBastion.Data;
using AvianBastion.Grid;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace AvianBastion.UI
{
    /// <summary>
    /// Compact Indie Doodle wood-and-parchment in-combat HUD controller powered by TextMeshProUGUI.
    /// </summary>
    public class Phase1HUDController : MonoBehaviour
    {
        private static readonly Color HpGreen = new Color(0.22f, 0.78f, 0.36f, 1f);
        private static readonly Color HpYellow = new Color(0.98f, 0.72f, 0.14f, 1f);
        private static readonly Color HpRed = new Color(0.90f, 0.24f, 0.22f, 1f);

        [Header("Core References")]
        [SerializeField] private StageManager stageManager;
        [SerializeField] private GridManager gridManager;
        [SerializeField] private SacredTree sacredTree;
        [SerializeField] private HatchEnergyManager energyManager;
        [SerializeField] private WaveManager waveManager;
        [SerializeField] private ExperienceManager experienceManager;

        [Header("Combat HUD Container")]
        [SerializeField] private GameObject combatHudRoot;
        [SerializeField] private RectTransform topHudRect;

        [Header("UI Controls")]
        [SerializeField] private Button hatchButton;
        [SerializeField] private TextMeshProUGUI hatchButtonLabel;
        [SerializeField] private Button returnHubButton;
        [SerializeField] private Button restartButton;
        [SerializeField] private Button gameOverHubButton;
        [SerializeField] private Button soundToggleButton;
        [SerializeField] private Image soundToggleIconImage;
        [SerializeField] private Sprite soundOnSprite;
        [SerializeField] private Sprite soundOffSprite;

        [Header("Player Level & XP Bar")]
        [SerializeField] private TextMeshProUGUI playerLevelText;
        [SerializeField] private Image xpBarFill;
        [SerializeField] private TextMeshProUGUI xpValueText;

        [Header("Sacred Tree HP Bar")]
        [SerializeField] private Image sacredTreeHpFill;
        [SerializeField] private TextMeshProUGUI sacredTreeHpText;

        [Header("Hatch Energy Bar")]
        [SerializeField] private Image energyBarFill;
        [SerializeField] private TextMeshProUGUI energyText;

        [Header("HUD Readouts")]
        [SerializeField] private TextMeshProUGUI waveAndKillText;
        [SerializeField] private TextMeshProUGUI statusFeedText;
        [SerializeField] private GameObject statusFeedRoot;
        [SerializeField] private GameObject discoveryBannerRoot;
        [SerializeField] private TextMeshProUGUI discoveryBannerText;

        [Header("Dedicated Game Over Modal (sortingOrder = 200)")]
        [SerializeField] private Canvas gameOverCanvas;
        [SerializeField] private GameObject gameOverPanelRoot;
        [SerializeField] private CanvasGroup gameOverCanvasGroup;
        [SerializeField] private TextMeshProUGUI gameOverSummaryText;

        [Header("Dedicated Pause Modal (sortingOrder = 200)")]
        [SerializeField] private Button pauseButton;
        [SerializeField] private Canvas pauseCanvas;
        [SerializeField] private GameObject pausePanelRoot;
        [SerializeField] private CanvasGroup pauseCanvasGroup;
        [SerializeField] private Button pauseResumeButton;
        [SerializeField] private Button pauseRestartButton;
        [SerializeField] private Button pauseMainHubButton;

        private Coroutine _bannerRoutine;
        private Coroutine _statusRoutine;
        private int _currentStage = 1;
        private int _currentWave = 1;
        private int _killedCount;
        private int _lastGameOverAmber;
        private Button _pauseLanguageButton;
        private TextMeshProUGUI _pauseLanguageLabel;

        public Button HatchButton => hatchButton;
        public bool IsAnyModalOpen =>
            (pausePanelRoot != null && pausePanelRoot.activeInHierarchy)
            || (gameOverPanelRoot != null && gameOverPanelRoot.activeInHierarchy);

        public void ConfigureReferences(
            StageManager stageMgr,
            GridManager manager,
            SacredTree tree,
            HatchEnergyManager energy,
            WaveManager waves,
            ExperienceManager expManager,
            GameObject combatRoot,
            Button hatchBtn,
            TextMeshProUGUI hatchLabel,
            Button hubBtn,
            Button restartBtn,
            Button gameOverToHubBtn,
            TextMeshProUGUI levelLabel,
            Image xpFill,
            TextMeshProUGUI xpLabel,
            Image treeHpFill,
            TextMeshProUGUI treeHpLabel,
            Image energyFill,
            TextMeshProUGUI energyLabel,
            TextMeshProUGUI waveKillLabel,
            GameObject statusRoot,
            TextMeshProUGUI statusFeed,
            GameObject bannerRoot,
            TextMeshProUGUI bannerLabel,
            Canvas goCanvas,
            GameObject gameOverRoot,
            CanvasGroup goCanvasGroup,
            TextMeshProUGUI gameOverSummary)
        {
            stageManager = stageMgr;
            gridManager = manager;
            sacredTree = tree;
            energyManager = energy;
            waveManager = waves;
            experienceManager = expManager;
            combatHudRoot = combatRoot;
            hatchButton = hatchBtn;
            hatchButtonLabel = hatchLabel;
            returnHubButton = hubBtn;
            restartButton = restartBtn;
            gameOverHubButton = gameOverToHubBtn;
            playerLevelText = levelLabel;
            xpBarFill = xpFill;
            xpValueText = xpLabel;
            sacredTreeHpFill = treeHpFill;
            sacredTreeHpText = treeHpLabel;
            energyBarFill = energyFill;
            energyText = energyLabel;
            waveAndKillText = waveKillLabel;
            statusFeedRoot = statusRoot;
            statusFeedText = statusFeed;
            discoveryBannerRoot = bannerRoot;
            discoveryBannerText = bannerLabel;
            gameOverCanvas = goCanvas;
            gameOverPanelRoot = gameOverRoot;
            gameOverCanvasGroup = goCanvasGroup;
            gameOverSummaryText = gameOverSummary;
        }

        public void ConfigureSoundToggle(Button toggleBtn, Image iconImage, Sprite onSprite, Sprite offSprite)
        {
            soundToggleButton = toggleBtn;
            soundToggleIconImage = iconImage;
            soundOnSprite = onSprite;
            soundOffSprite = offSprite;
        }

        public void ConfigureTopHud(RectTransform topBarRect)
        {
            topHudRect = topBarRect;
            LockTopHudToTopEdge();
        }

        public void ConfigurePauseModal(
            Button openPauseBtn,
            Canvas modalCanvas,
            GameObject modalRoot,
            CanvasGroup modalGroup,
            Button resumeBtn,
            Button restartBtn,
            Button mainHubBtn)
        {
            pauseButton = openPauseBtn;
            pauseCanvas = modalCanvas;
            pausePanelRoot = modalRoot;
            pauseCanvasGroup = modalGroup;
            pauseResumeButton = resumeBtn;
            pauseRestartButton = restartBtn;
            pauseMainHubButton = mainHubBtn;
        }

        private void LockTopHudToTopEdge()
        {
            if (topHudRect == null && combatHudRoot != null)
            {
                Transform found = combatHudRoot.transform.Find("TopHUD");
                if (found == null) found = combatHudRoot.transform.Find("WoodenTopHUDStrip");
                if (found != null) topHudRect = found.GetComponent<RectTransform>();
            }

            if (topHudRect == null) return;

            topHudRect.anchorMin = new Vector2(0f, 1f);
            topHudRect.anchorMax = new Vector2(1f, 1f);
            topHudRect.pivot = new Vector2(0.5f, 1f);
            if (topHudRect.sizeDelta.y < 60f)
            {
                topHudRect.sizeDelta = new Vector2(-24f, 110f);
            }
            topHudRect.anchoredPosition = Vector2.zero;
            Canvas.ForceUpdateCanvases();
        }

        private void LateUpdate()
        {
            if (topHudRect == null && combatHudRoot != null)
            {
                Transform found = combatHudRoot.transform.Find("TopHUD");
                if (found != null) topHudRect = found.GetComponent<RectTransform>();
            }

            if (topHudRect != null)
            {
                topHudRect.anchorMin = new Vector2(0f, 1f);
                topHudRect.anchorMax = new Vector2(1f, 1f);
                topHudRect.pivot = new Vector2(0.5f, 1f);
                topHudRect.anchoredPosition = Vector2.zero;
            }
        }

        private void Awake()
        {
            if (stageManager == null) stageManager = FindAnyObjectByType<StageManager>();
            if (gridManager == null) gridManager = FindAnyObjectByType<GridManager>();
            if (sacredTree == null) sacredTree = FindAnyObjectByType<SacredTree>();
            if (energyManager == null) energyManager = FindAnyObjectByType<HatchEnergyManager>();
            if (waveManager == null) waveManager = FindAnyObjectByType<WaveManager>();
            if (experienceManager == null) experienceManager = FindAnyObjectByType<ExperienceManager>();

            LockTopHudToTopEdge();

            if (discoveryBannerRoot != null)
            {
                DisableRaycastsInHierarchy(discoveryBannerRoot);
                discoveryBannerRoot.SetActive(false);
            }
            if (statusFeedRoot != null)
            {
                // Keep wave/status notifications clean floating text with no wooden/parchment frame and zero raycast blocking.
                Image statusBg = statusFeedRoot.GetComponent<Image>();
                if (statusBg != null)
                {
                    statusBg.raycastTarget = false;
                    statusBg.enabled = false;
                }
                DisableRaycastsInHierarchy(statusFeedRoot);
                statusFeedRoot.SetActive(false);
            }
            if (statusFeedText != null)
            {
                statusFeedText.raycastTarget = false;
                statusFeedText.color = new Color(1.00f, 0.98f, 0.92f, 1f);
                statusFeedText.outlineWidth = 0.26f;
                statusFeedText.outlineColor = new Color32(20, 12, 6, 255);
            }

            EnsureHatchButtonWired();
            EnsureEnergyUIRefs();
            EnsureStageBadgeFormatting();
            EnsureGameOverHubButtonLabel();
            EnsurePauseLanguageButton();
            RefreshModalStaticLabels();
            HideGameOver();
            HidePauseModal();
        }

        private void Update()
        {
            if (stageManager == null || !stageManager.IsCombatActive) return;

            // Live-sync Hatch energy bar & text every frame during combat so refill & spending are always visible
            if (energyManager == null) energyManager = FindAnyObjectByType<HatchEnergyManager>();
            if (energyManager != null)
            {
                RefreshEnergyUI(energyManager.CurrentEnergy, energyManager.MaxEnergy);
                RefreshHatchButtonState();
            }

            bool escapePressed = false;
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                escapePressed = true;
            }
#elif ENABLE_LEGACY_INPUT_MANAGER
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                escapePressed = true;
            }
#endif
            if (escapePressed)
            {
                if (stageManager.IsPaused)
                {
                    HandlePauseResumeClicked();
                }
                else
                {
                    HandlePauseClicked();
                }
            }
        }

        private void EnsureHatchButtonWired()
        {
            if (hatchButton == null && combatHudRoot != null)
            {
                Transform found = combatHudRoot.transform.Find("HatchButton");
                if (found != null) hatchButton = found.GetComponent<Button>();
            }

            if (hatchButton != null)
            {
                Image btnImg = hatchButton.GetComponent<Image>();
                if (btnImg != null)
                {
                    btnImg.raycastTarget = true;
                    if (hatchButton.targetGraphic == null) hatchButton.targetGraphic = btnImg;
                }

                hatchButton.onClick.RemoveListener(HandleHatchClicked);
                hatchButton.onClick.AddListener(HandleHatchClicked);
            }
        }

        private void EnsureEnergyUIRefs()
        {
            if (energyManager == null) energyManager = FindAnyObjectByType<HatchEnergyManager>();

            if (combatHudRoot != null)
            {
                if (energyBarFill == null)
                {
                    Transform fillT = combatHudRoot.transform.Find("CompactEnergyBar/EnergyBarFill");
                    if (fillT != null) energyBarFill = fillT.GetComponent<Image>();
                }

                if (energyText == null)
                {
                    Transform textT = combatHudRoot.transform.Find("CompactEnergyBar/EnergyText");
                    if (textT != null) energyText = textT.GetComponent<TextMeshProUGUI>();
                }
            }

            if (energyBarFill != null)
            {
                energyBarFill.type = Image.Type.Filled;
                energyBarFill.fillMethod = Image.FillMethod.Horizontal;
                energyBarFill.fillOrigin = (int)Image.OriginHorizontal.Left;
            }
        }

        private static void DisableRaycastsInHierarchy(GameObject root)
        {
            if (root == null) return;
            Graphic[] graphics = root.GetComponentsInChildren<Graphic>(true);
            for (int i = 0; i < graphics.Length; i++)
            {
                if (graphics[i] != null) graphics[i].raycastTarget = false;
            }
        }

        private void OnEnable()
        {
            EnsureHatchButtonWired();
            if (returnHubButton != null) { returnHubButton.onClick.RemoveListener(HandleReturnHubClicked); returnHubButton.onClick.AddListener(HandleReturnHubClicked); }
            if (restartButton != null) { restartButton.onClick.RemoveListener(HandleRestartClicked); restartButton.onClick.AddListener(HandleRestartClicked); }
            if (gameOverHubButton != null) { gameOverHubButton.onClick.RemoveListener(HandleGameOverToUpgradesClicked); gameOverHubButton.onClick.AddListener(HandleGameOverToUpgradesClicked); }
            if (soundToggleButton != null) { soundToggleButton.onClick.RemoveListener(HandleSoundToggleClicked); soundToggleButton.onClick.AddListener(HandleSoundToggleClicked); }
            if (pauseButton != null) { pauseButton.onClick.RemoveListener(HandlePauseClicked); pauseButton.onClick.AddListener(HandlePauseClicked); }
            if (pauseResumeButton != null) { pauseResumeButton.onClick.RemoveListener(HandlePauseResumeClicked); pauseResumeButton.onClick.AddListener(HandlePauseResumeClicked); }
            if (pauseRestartButton != null) { pauseRestartButton.onClick.RemoveListener(HandlePauseRestartClicked); pauseRestartButton.onClick.AddListener(HandlePauseRestartClicked); }
            if (pauseMainHubButton != null) { pauseMainHubButton.onClick.RemoveListener(HandlePauseMainHubClicked); pauseMainHubButton.onClick.AddListener(HandlePauseMainHubClicked); }

            if (gridManager != null) gridManager.OnGridSizeChanged += HandleGridSizeChanged;
            SoundManager.OnMuteStateChanged += HandleMuteStateChanged;
            LocalizationManager.OnLanguageChanged += HandleLanguageChanged;

            GameEvents.OnBirdSpawned += HandleBirdSpawned;
            GameEvents.OnBirdMerged += HandleBirdMerged;
            GameEvents.OnNewSpeciesDiscovered += HandleNewSpeciesDiscovered;
            GameEvents.OnBaseDamaged += HandleBaseDamaged;
            GameEvents.OnBaseHealed += HandleBaseHealed;
            GameEvents.OnEnemyKilled += HandleEnemyKilled;
            GameEvents.OnEnergyChanged += HandleEnergyChanged;
            GameEvents.OnWaveChanged += HandleWaveChanged;
            GameEvents.OnExperienceChanged += HandleExperienceChanged;

            LockTopHudToTopEdge();
            RefreshAllUI();
        }

        private void OnDisable()
        {
            if (hatchButton != null) hatchButton.onClick.RemoveListener(HandleHatchClicked);
            if (returnHubButton != null) returnHubButton.onClick.RemoveListener(HandleReturnHubClicked);
            if (restartButton != null) restartButton.onClick.RemoveListener(HandleRestartClicked);
            if (gameOverHubButton != null) gameOverHubButton.onClick.RemoveListener(HandleGameOverToUpgradesClicked);
            if (soundToggleButton != null) soundToggleButton.onClick.RemoveListener(HandleSoundToggleClicked);
            if (pauseButton != null) pauseButton.onClick.RemoveListener(HandlePauseClicked);
            if (pauseResumeButton != null) pauseResumeButton.onClick.RemoveListener(HandlePauseResumeClicked);
            if (pauseRestartButton != null) pauseRestartButton.onClick.RemoveListener(HandlePauseRestartClicked);
            if (pauseMainHubButton != null) pauseMainHubButton.onClick.RemoveListener(HandlePauseMainHubClicked);

            if (gridManager != null) gridManager.OnGridSizeChanged -= HandleGridSizeChanged;
            SoundManager.OnMuteStateChanged -= HandleMuteStateChanged;
            LocalizationManager.OnLanguageChanged -= HandleLanguageChanged;

            GameEvents.OnBirdSpawned -= HandleBirdSpawned;
            GameEvents.OnBirdMerged -= HandleBirdMerged;
            GameEvents.OnNewSpeciesDiscovered -= HandleNewSpeciesDiscovered;
            GameEvents.OnBaseDamaged -= HandleBaseDamaged;
            GameEvents.OnBaseHealed -= HandleBaseHealed;
            GameEvents.OnEnemyKilled -= HandleEnemyKilled;
            GameEvents.OnEnergyChanged -= HandleEnergyChanged;
            GameEvents.OnWaveChanged -= HandleWaveChanged;
            GameEvents.OnExperienceChanged -= HandleExperienceChanged;
        }

        public void SetCombatHudVisible(bool visible)
        {
            if (combatHudRoot != null)
            {
                combatHudRoot.SetActive(visible);
            }

            if (visible)
            {
                LockTopHudToTopEdge();
                EnsureHatchButtonWired();
                HideGameOver();
                HidePauseModal();
                RefreshHatchButtonState();
            }
            else
            {
                HideGameOver();
                HidePauseModal();
                if (discoveryBannerRoot != null) discoveryBannerRoot.SetActive(false);
                if (statusFeedRoot != null) statusFeedRoot.SetActive(false);
            }
        }

        public void BeginStageHud(int stageNumber)
        {
            _currentStage = Mathf.Max(1, stageNumber);
            _currentWave = 1;
            _killedCount = 0;

            EnsureHatchButtonWired();
            EnsureEnergyUIRefs();
            EnsureStageBadgeFormatting();
            EnsureGameOverHubButtonLabel();
            EnsurePauseLanguageButton();
            RefreshModalStaticLabels();
            HideGameOver();
            HidePauseModal();
            if (discoveryBannerRoot != null) discoveryBannerRoot.SetActive(false);

            RefreshAllUI();
            ShowTransientStatus(Loc.T("Dalga 1", "Wave 1"));
        }

        public bool ForceShowGameOver(int stageNumber, int kills, int consolationAmber = 0)
        {
            HidePauseModal();
            _currentStage = stageNumber;
            _killedCount = kills;
            _lastGameOverAmber = consolationAmber;
            RefreshHatchButtonState();

            if (gameOverPanelRoot == null) return false;

            if (gameOverCanvas != null)
            {
                if (!gameOverCanvas.gameObject.activeSelf) gameOverCanvas.gameObject.SetActive(true);
                gameOverCanvas.enabled = true;
                gameOverCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
                gameOverCanvas.overrideSorting = true;
                gameOverCanvas.sortingOrder = 200;
            }

            Image goBg = gameOverPanelRoot.GetComponent<Image>();
            if (goBg != null) goBg.raycastTarget = true;
            gameOverPanelRoot.SetActive(true);
            gameOverPanelRoot.transform.SetAsLastSibling();

            if (gameOverCanvasGroup == null)
            {
                gameOverCanvasGroup = gameOverPanelRoot.GetComponent<CanvasGroup>();
                if (gameOverCanvasGroup == null) gameOverCanvasGroup = gameOverPanelRoot.AddComponent<CanvasGroup>();
            }

            gameOverCanvasGroup.alpha = 1f;
            gameOverCanvasGroup.interactable = true;
            gameOverCanvasGroup.blocksRaycasts = true;

            EnsureGameOverHubButtonLabel();
            RefreshModalStaticLabels();
            RefreshGameOverSummaryText();

            return gameOverPanelRoot.activeInHierarchy && gameOverCanvasGroup.alpha >= 0.95f;
        }

        private void RefreshGameOverSummaryText()
        {
            if (gameOverSummaryText == null) return;
            int lvl = experienceManager != null ? experienceManager.CurrentLevel : 1;
            string amberLine = _lastGameOverAmber > 0
                ? $"\n\n<b><color=#A34800>+{_lastGameOverAmber} {Loc.T("KEHRİBAR KAZANILDI!", "AMBER EARNED!")}</color></b>"
                : string.Empty;
            gameOverSummaryText.text = Loc.T(
                $"KUTSAL AĞAÇ DÜŞTÜ!\n\nBölüm {_currentStage} ({StageManager.GetBiomeName(_currentStage)})\nDalga {_currentWave}/{WaveManager.WavesPerStage} • LVL {lvl} • Yok Edilen: {_killedCount}{amberLine}",
                $"THE SACRED TREE FELL!\n\nStage {_currentStage} ({StageManager.GetBiomeName(_currentStage)})\nWave {_currentWave}/{WaveManager.WavesPerStage} • LVL {lvl} • Defeated: {_killedCount}{amberLine}");
        }

        public void HideGameOver()
        {
            if (gameOverCanvasGroup != null)
            {
                gameOverCanvasGroup.alpha = 0f;
                gameOverCanvasGroup.interactable = false;
                gameOverCanvasGroup.blocksRaycasts = false;
            }

            if (gameOverPanelRoot != null)
            {
                Image goBg = gameOverPanelRoot.GetComponent<Image>();
                if (goBg != null) goBg.raycastTarget = false;
                gameOverPanelRoot.SetActive(false);
            }

            if (gameOverCanvas != null)
            {
                gameOverCanvas.enabled = false;
                gameOverCanvas.gameObject.SetActive(false);
            }
        }

        public void HidePauseModal()
        {
            if (pauseCanvasGroup != null)
            {
                pauseCanvasGroup.alpha = 0f;
                pauseCanvasGroup.interactable = false;
                pauseCanvasGroup.blocksRaycasts = false;
            }

            if (pausePanelRoot != null)
            {
                Image pauseBg = pausePanelRoot.GetComponent<Image>();
                if (pauseBg != null) pauseBg.raycastTarget = false;
                pausePanelRoot.SetActive(false);
            }

            if (pauseCanvas != null)
            {
                pauseCanvas.enabled = false;
                pauseCanvas.gameObject.SetActive(false);
            }
        }

        private void HandlePauseClicked()
        {
            if (stageManager == null || !stageManager.IsCombatActive) return;
            if (sacredTree != null && sacredTree.IsDefeated) return;
            if (experienceManager != null && experienceManager.IsChoosingUpgrade) return;
            if (pausePanelRoot == null) return;

            stageManager.SetPaused(true);

            if (pauseCanvas != null)
            {
                if (!pauseCanvas.gameObject.activeSelf) pauseCanvas.gameObject.SetActive(true);
                pauseCanvas.enabled = true;
                pauseCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
                pauseCanvas.overrideSorting = true;
                pauseCanvas.sortingOrder = 200;
            }

            Image pauseBg = pausePanelRoot.GetComponent<Image>();
            if (pauseBg != null) pauseBg.raycastTarget = true;
            pausePanelRoot.SetActive(true);
            pausePanelRoot.transform.SetAsLastSibling();

            if (pauseCanvasGroup == null)
            {
                pauseCanvasGroup = pausePanelRoot.GetComponent<CanvasGroup>();
                if (pauseCanvasGroup == null) pauseCanvasGroup = pausePanelRoot.AddComponent<CanvasGroup>();
            }

            pauseCanvasGroup.alpha = 1f;
            pauseCanvasGroup.interactable = true;
            pauseCanvasGroup.blocksRaycasts = true;
            EnsurePauseLanguageButton();
            RefreshModalStaticLabels();
        }

        private void HandlePauseResumeClicked()
        {
            HidePauseModal();
            if (stageManager != null)
            {
                stageManager.SetPaused(false);
            }
            else
            {
                Time.timeScale = 1f;
                Time.fixedDeltaTime = 0.02f;
            }
        }

        private void HandlePauseRestartClicked()
        {
            HidePauseModal();
            HideGameOver();
            if (stageManager != null)
            {
                stageManager.SetPaused(false);
                stageManager.RetryCurrentStage();
            }
        }

        private void HandlePauseMainHubClicked()
        {
            HidePauseModal();
            HideGameOver();
            if (stageManager != null)
            {
                stageManager.SetPaused(false);
                stageManager.EnterMainHub();
            }
        }

        private void HandleHatchClicked()
        {
            if (gridManager == null) return;
            if (stageManager != null && (!stageManager.IsCombatActive || stageManager.IsPaused)) return;
            if (sacredTree != null && sacredTree.IsDefeated) return;

            if (!gridManager.HasEmptySlot)
            {
                ShowTransientStatus(Loc.T("Yuva dolu! Kuşları sürükleyip birleştir.", "Nest full! Drag birds to merge."));
                return;
            }

            if (energyManager != null)
            {
                if (!energyManager.CanAffordHatch)
                {
                    int req = Mathf.RoundToInt(energyManager.HatchCost);
                    ShowTransientStatus(Loc.T($"Yetersiz enerji! ({req} gerekli)", $"Not enough energy! ({req} needed)"));
                    return;
                }

                if (!energyManager.TrySpendForHatch()) return;
            }

            bool hatched = gridManager.TryHatchRandomBaseBird();
            if (!hatched && energyManager != null)
            {
                energyManager.AddEnergy(energyManager.HatchCost);
            }

            if (energyManager != null)
            {
                RefreshEnergyUI(energyManager.CurrentEnergy, energyManager.MaxEnergy);
            }

            RefreshHatchButtonState();
        }

        private void HandleGridSizeChanged(int rows, int cols)
        {
            RefreshHatchButtonState();
            if (stageManager != null && stageManager.IsCombatActive)
            {
                ShowTransientStatus(Loc.T(
                    $"Yuva genişledi: {rows}x{cols} ({cols} şerit aktif!)",
                    $"Grid expanded: {rows}x{cols} ({cols} lanes active!)"));
            }
        }

        private void HandleReturnHubClicked()
        {
            Time.timeScale = 1f;
            Time.fixedDeltaTime = 0.02f;
            HideGameOver();
            stageManager?.EnterMainHub();
        }

        private void HandleGameOverToUpgradesClicked()
        {
            Time.timeScale = 1f;
            Time.fixedDeltaTime = 0.02f;
            HideGameOver();
            stageManager?.EnterMainHub();
        }

        private void EnsureGameOverHubButtonLabel()
        {
            if (gameOverHubButton == null) return;
            TextMeshProUGUI label = gameOverHubButton.GetComponentInChildren<TextMeshProUGUI>(true);
            if (label != null)
            {
                label.text = Loc.T("ANA ÜS", "MAIN HUB");
            }
        }

        private void EnsurePauseLanguageButton()
        {
            if (_pauseLanguageButton != null || pausePanelRoot == null || pauseMainHubButton == null) return;

            Transform pauseCard = pauseMainHubButton.transform.parent;
            if (pauseCard == null) return;

            Transform existing = pauseCard.Find("PauseLanguageToggleButton");
            if (existing != null)
            {
                _pauseLanguageButton = existing.GetComponent<Button>();
                _pauseLanguageLabel = existing.GetComponentInChildren<TextMeshProUGUI>(true);
            }
            else
            {
                // Reposition the 3 pause buttons neatly to make clean room for the EN/TR language toggle at the bottom
                SetButtonVerticalAnchors(pauseResumeButton, 0.59f, 0.73f);
                SetButtonVerticalAnchors(pauseRestartButton, 0.42f, 0.56f);
                SetButtonVerticalAnchors(pauseMainHubButton, 0.25f, 0.39f);

                GameObject langObj = new GameObject("PauseLanguageToggleButton", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
                langObj.transform.SetParent(pauseCard, false);

                RectTransform langRect = langObj.GetComponent<RectTransform>();
                langRect.anchorMin = new Vector2(0.24f, 0.08f);
                langRect.anchorMax = new Vector2(0.76f, 0.21f);
                langRect.offsetMin = Vector2.zero;
                langRect.offsetMax = Vector2.zero;

                Image bg = langObj.GetComponent<Image>();
                Image refImg = pauseMainHubButton.GetComponent<Image>();
                if (refImg != null)
                {
                    bg.sprite = refImg.sprite;
                    bg.type = refImg.type;
                    bg.color = Color.white;
                }

                _pauseLanguageButton = langObj.GetComponent<Button>();
                _pauseLanguageButton.targetGraphic = bg;

                GameObject lblObj = new GameObject("Label", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
                lblObj.transform.SetParent(langObj.transform, false);
                RectTransform lblRect = lblObj.GetComponent<RectTransform>();
                lblRect.anchorMin = Vector2.zero;
                lblRect.anchorMax = Vector2.one;
                lblRect.offsetMin = Vector2.zero;
                lblRect.offsetMax = Vector2.zero;

                _pauseLanguageLabel = lblObj.GetComponent<TextMeshProUGUI>();
                TextMeshProUGUI refLbl = pauseMainHubButton.GetComponentInChildren<TextMeshProUGUI>(true);
                if (refLbl != null)
                {
                    _pauseLanguageLabel.font = refLbl.font;
                    _pauseLanguageLabel.fontSharedMaterial = refLbl.fontSharedMaterial;
                    _pauseLanguageLabel.color = refLbl.color;
                }
                else
                {
                    _pauseLanguageLabel.color = new Color32(0x2B, 0x18, 0x10, 0xFF);
                }

                _pauseLanguageLabel.fontStyle = FontStyles.Bold;
                _pauseLanguageLabel.alignment = TextAlignmentOptions.Center;
                _pauseLanguageLabel.textWrappingMode = TextWrappingModes.NoWrap;
                _pauseLanguageLabel.enableAutoSizing = true;
                _pauseLanguageLabel.fontSizeMin = 16f;
                _pauseLanguageLabel.fontSizeMax = 28f;
                _pauseLanguageLabel.margin = new Vector4(8f, 4f, 8f, 4f);
                _pauseLanguageLabel.raycastTarget = false;
            }

            if (_pauseLanguageButton != null)
            {
                _pauseLanguageButton.onClick.RemoveAllListeners();
                _pauseLanguageButton.onClick.AddListener(() =>
                {
                    SoundManager.PlayButtonClick();
                    LocalizationManager.ToggleLanguage();
                });
            }
        }

        private static void SetButtonVerticalAnchors(Button btn, float minY, float maxY)
        {
            if (btn == null) return;
            RectTransform rt = btn.GetComponent<RectTransform>();
            if (rt == null) return;
            rt.anchorMin = new Vector2(rt.anchorMin.x, minY);
            rt.anchorMax = new Vector2(rt.anchorMax.x, maxY);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static void SetButtonText(Button btn, string text)
        {
            if (btn == null) return;
            TextMeshProUGUI lbl = btn.GetComponentInChildren<TextMeshProUGUI>(true);
            if (lbl != null) lbl.text = text;
        }

        private void RefreshModalStaticLabels()
        {
            // Pause modal labels
            if (pausePanelRoot != null)
            {
                Transform pauseTitleT = pausePanelRoot.transform.Find("PauseCard/PauseHeader/PauseTitle");
                if (pauseTitleT != null)
                {
                    TextMeshProUGUI titleLbl = pauseTitleT.GetComponent<TextMeshProUGUI>();
                    if (titleLbl != null) titleLbl.text = Loc.T("DURAKLATILDI", "PAUSED");
                }
            }
            SetButtonText(pauseResumeButton, Loc.T("DEVAM ET", "RESUME"));
            SetButtonText(pauseRestartButton, Loc.T("YENİDEN BAŞLAT", "RESTART"));
            SetButtonText(pauseMainHubButton, Loc.T("ANA ÜS", "MAIN HUB"));
            if (_pauseLanguageLabel != null)
            {
                _pauseLanguageLabel.text = Loc.T("DİL: TR / EN", "LANG: EN / TR");
            }

            // Game Over modal labels
            if (gameOverPanelRoot != null)
            {
                Transform goTitleT = gameOverPanelRoot.transform.Find("GameOverCard/GameOverHeader/GameOverTitle");
                if (goTitleT != null)
                {
                    TextMeshProUGUI goTitleLbl = goTitleT.GetComponent<TextMeshProUGUI>();
                    if (goTitleLbl != null) goTitleLbl.text = Loc.T("YENİLGİ!", "DEFEAT!");
                }
            }
            SetButtonText(restartButton, Loc.T("TEKRAR DENE", "RETRY"));
            EnsureGameOverHubButtonLabel();
        }

        private void HandleLanguageChanged(GameLanguage _)
        {
            RefreshAllUI();
            RefreshModalStaticLabels();
            if (gameOverPanelRoot != null && gameOverPanelRoot.activeInHierarchy)
            {
                RefreshGameOverSummaryText();
            }
        }

        private void HandleRestartClicked()
        {
            Time.timeScale = 1f;
            Time.fixedDeltaTime = 0.02f;
            HideGameOver();
            stageManager?.RetryCurrentStage();
        }

        private void HandleSoundToggleClicked()
        {
            if (SoundManager.Instance != null)
            {
                SoundManager.Instance.ToggleMute();
            }
        }

        private void HandleMuteStateChanged(bool isMuted)
        {
            RefreshSoundToggleIcon(isMuted);
        }

        private void RefreshSoundToggleIcon(bool isMuted)
        {
            if (soundToggleIconImage == null) return;
            Sprite target = isMuted ? soundOffSprite : soundOnSprite;
            if (target != null) soundToggleIconImage.sprite = target;
            soundToggleIconImage.color = Color.white;
        }

        private void HandleBirdSpawned(BirdUnit bird, NestSlot slot) => RefreshHatchButtonState();

        private void HandleBirdMerged(BirdUnit resultBird, NestSlot slot, MergeType mergeType)
        {
            if (resultBird != null && resultBird.Data != null)
            {
                string birdName = Loc.GetBirdName(resultBird.Data);
                if (mergeType == MergeType.LevelUp) ShowTransientStatus(Loc.T($"SEVİYE ATLADI: {birdName} Lv.{resultBird.Level}", $"LEVEL UP: {birdName} Lv.{resultBird.Level}"));
                else if (mergeType == MergeType.HybridMix) ShowTransientStatus(Loc.T($"HİBRİT ÜRETİLDİ: {birdName}!", $"HYBRID CRAFTED: {birdName}!"));
            }

            RefreshHatchButtonState();
        }

        private void HandleNewSpeciesDiscovered(BirdDataSO discoveredBird)
        {
            if (discoveredBird == null) return;
            ShowDiscoveryBanner($"{Loc.T("YENİ TÜR KEŞFEDİLDİ!", "NEW SPECIES DISCOVERED!")}\n{Loc.Upper(Loc.GetBirdName(discoveredBird))}");
        }

        private void HandleBaseDamaged(int damageAmount, int remainingHp) => RefreshSacredTreeHp();
        private void HandleBaseHealed(int healAmount, int currentHp) => RefreshSacredTreeHp();

        private void HandleEnemyKilled(GameObject enemy, int rewardValue)
        {
            _killedCount++;
            RefreshWaveAndKills();
        }

        private void HandleEnergyChanged(float currentEnergy, float maxEnergy)
        {
            RefreshEnergyUI(currentEnergy, maxEnergy);
            RefreshHatchButtonState();
        }

        private void HandleWaveChanged(int waveNumber)
        {
            _currentWave = waveNumber;
            RefreshWaveAndKills();

            if (waveNumber >= WaveManager.WavesPerStage && WaveManager.HasStageBoss(_currentStage))
            {
                string bossName = WaveManager.GetStageBossName(_currentStage);
                ShowTransientStatus(Loc.T($"Dalga {waveNumber} • {bossName}", $"Wave {waveNumber} • {bossName}"));
            }
            else if (waveNumber > 1)
            {
                ShowTransientStatus(Loc.T($"Dalga {waveNumber}", $"Wave {waveNumber}"));
            }
        }

        private void HandleExperienceChanged(int level, int currentXp, int xpToNextLevel) => RefreshExperienceUI(level, currentXp, xpToNextLevel);

        private void RefreshAllUI()
        {
            RefreshSacredTreeHp();
            RefreshWaveAndKills();

            if (experienceManager != null) RefreshExperienceUI(experienceManager.CurrentLevel, experienceManager.CurrentXp, experienceManager.XpToNextLevel);
            else RefreshExperienceUI(1, 0, 35);

            if (energyManager != null) RefreshEnergyUI(energyManager.CurrentEnergy, energyManager.MaxEnergy);
            RefreshHatchButtonState();
            RefreshSoundToggleIcon(SoundManager.Instance != null && SoundManager.Instance.IsMuted);
        }

        private void RefreshExperienceUI(int level, int currentXp, int xpToNextLevel)
        {
            if (playerLevelText != null) playerLevelText.text = $"LVL {level}";
            if (xpBarFill != null && xpToNextLevel > 0) xpBarFill.fillAmount = Mathf.Clamp01((float)currentXp / xpToNextLevel);
            if (xpValueText != null) xpValueText.text = $"{currentXp}/{xpToNextLevel}";
        }

        private void RefreshSacredTreeHp()
        {
            if (sacredTree == null) return;

            float normalized = sacredTree.NormalizedHp;
            if (sacredTreeHpFill != null)
            {
                sacredTreeHpFill.fillAmount = normalized;
                if (normalized > 0.55f) sacredTreeHpFill.color = HpGreen;
                else if (normalized > 0.25f) sacredTreeHpFill.color = HpYellow;
                else sacredTreeHpFill.color = HpRed;
            }

            if (sacredTreeHpText != null) sacredTreeHpText.text = $"♥ {sacredTree.CurrentHp}/{sacredTree.MaxHp}";
        }

        private void RefreshEnergyUI(float currentEnergy, float maxEnergy)
        {
            EnsureEnergyUIRefs();

            if (energyBarFill != null && maxEnergy > 0f)
            {
                if (energyBarFill.type != Image.Type.Filled)
                {
                    energyBarFill.type = Image.Type.Filled;
                    energyBarFill.fillMethod = Image.FillMethod.Horizontal;
                    energyBarFill.fillOrigin = (int)Image.OriginHorizontal.Left;
                }

                float ratio = Mathf.Clamp01(currentEnergy / maxEnergy);
                energyBarFill.fillAmount = ratio;

                bool canAfford = energyManager == null || energyManager.CanAffordHatch;
                energyBarFill.color = canAfford
                    ? new Color(0.24f, 0.78f, 0.98f, 1f)
                    : new Color(0.54f, 0.62f, 0.72f, 0.92f);
            }

            if (energyText != null)
            {
                int cur = Mathf.FloorToInt(currentEnergy);
                int max = Mathf.RoundToInt(maxEnergy);
                energyText.text = $"{Loc.T("ENERJİ", "ENERGY")} {cur}/{max}";
            }
        }

        private void RefreshHatchButtonState()
        {
            if (hatchButton == null) return;

            bool activeCombat = stageManager == null || (stageManager.IsCombatActive && !stageManager.IsPaused);
            bool alive = sacredTree == null || !sacredTree.IsDefeated;
            bool canAfford = energyManager == null || energyManager.CanAffordHatch;
            bool hasSpace = gridManager == null || gridManager.HasEmptySlot;

            hatchButton.interactable = activeCombat && alive && canAfford && hasSpace;

            if (hatchButtonLabel != null && energyManager != null)
            {
                int cost = Mathf.RoundToInt(energyManager.HatchCost);
                hatchButtonLabel.text = !hasSpace
                    ? Loc.T("YUVA DOLU", "NEST FULL")
                    : $"{Loc.T("KULUÇKA", "HATCH")} (-{cost})";
            }
        }

        private void EnsureStageBadgeFormatting()
        {
            if (waveAndKillText == null) return;
            waveAndKillText.textWrappingMode = TextWrappingModes.NoWrap;
            waveAndKillText.overflowMode = TextOverflowModes.Ellipsis;
            waveAndKillText.enableAutoSizing = true;
            waveAndKillText.fontSizeMin = 12f;
            waveAndKillText.fontSizeMax = 24f;
            waveAndKillText.margin = new Vector4(12f, 4f, 12f, 4f);
        }

        private void RefreshWaveAndKills()
        {
            if (waveAndKillText != null)
            {
                waveAndKillText.text = $"{Loc.T("BÖLÜM", "STAGE")} {_currentStage}";
            }
        }

        private void ShowTransientStatus(string message)
        {
            if (statusFeedText == null || statusFeedRoot == null) return;
            statusFeedText.text = message;
            if (!gameObject.activeInHierarchy) return;

            if (_statusRoutine != null) StopCoroutine(_statusRoutine);
            _statusRoutine = StartCoroutine(StatusToastRoutine());
        }

        private IEnumerator StatusToastRoutine()
        {
            statusFeedRoot.SetActive(true);
            yield return new WaitForSecondsRealtime(2.2f);
            statusFeedRoot.SetActive(false);
            _statusRoutine = null;
        }

        private void ShowDiscoveryBanner(string message)
        {
            if (discoveryBannerRoot == null || discoveryBannerText == null) return;
            discoveryBannerText.text = message;
            if (!gameObject.activeInHierarchy) return;

            if (_bannerRoutine != null) StopCoroutine(_bannerRoutine);
            _bannerRoutine = StartCoroutine(DiscoveryBannerRoutine());
        }

        private IEnumerator DiscoveryBannerRoutine()
        {
            discoveryBannerRoot.SetActive(true);
            discoveryBannerRoot.transform.SetAsLastSibling();
            yield return new WaitForSecondsRealtime(2.4f);
            discoveryBannerRoot.SetActive(false);
            _bannerRoutine = null;
        }
    }
}
