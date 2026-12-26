using System;
using System.Collections.Generic;
using AvianBastion.Core;
using AvianBastion.Data;
using AvianBastion.Grid;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AvianBastion.UI
{
    /// <summary>
    /// Non-blocking animated finger/hand interactive tutorial (EN/TR localized).
    /// Phase 1 (Stage 1 Combat): Hatch step -> Drag &amp; Merge step.
    /// Phase 2 (First return to Main Hub after combat tutorial): Aviary -> Upgrade Tree -> Squad.
    /// Existing players with prior progress are automatically marked complete.
    /// </summary>
    public class TutorialManager : MonoBehaviour
    {
        public const string CombatTutorialPrefsKey = "AvianBastion_TutCombat_v1";
        public const string HubTutorialPrefsKey = "AvianBastion_TutHub_v1";

        private const int TutorialCanvasSortingOrder = 150;

        private enum TutorialPhase
        {
            None = 0,
            CombatHatch = 1,
            CombatDragMerge = 2,
            HubAviary = 3,
            HubUpgrades = 4,
            HubSquad = 5
        }

        private static TutorialManager _instance;
        private static Sprite _sharedHandSprite;
        private static Sprite _sharedRingSprite;
        private static Sprite _sharedPillSprite;

        public static TutorialManager Instance => _instance;

        private StageManager _stageManager;
        private MetaProgressionManager _metaProgression;
        private GridManager _gridManager;
        private MergeResolver _mergeResolver;
        private ExperienceManager _experienceManager;
        private Phase1HUDController _combatHud;
        private MainHubUI _mainHubUI;

        private Canvas _overlayCanvas;
        private RectTransform _canvasRect;
        private GameObject _hintBandRoot;
        private TextMeshProUGUI _hintText;
        private Button _nextButton;
        private TextMeshProUGUI _nextButtonLabel;
        private Button _skipButton;
        private TextMeshProUGUI _skipButtonLabel;

        private RectTransform _fingerRoot;
        private Image _fingerImage;
        private RectTransform _rippleRingRect;
        private Image _rippleRingImage;

        private TutorialPhase _phase = TutorialPhase.None;
        private bool _existingProgressChecked;
        private bool _combatReadyForPlayerHatch;
        private float _animTime;
        private bool _subscribedToHub;

        public static bool IsCombatTutorialCompleted => PlayerPrefs.GetInt(CombatTutorialPrefsKey, 0) == 1;
        public static bool IsHubTutorialCompleted => PlayerPrefs.GetInt(HubTutorialPrefsKey, 0) == 1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _instance = null;
            _sharedHandSprite = null;
            _sharedRingSprite = null;
            _sharedPillSprite = null;
        }

        public static TutorialManager EnsureExists()
        {
            if (_instance != null)
            {
                return _instance;
            }

            _instance = FindAnyObjectByType<TutorialManager>(FindObjectsInactive.Include);
            if (_instance != null)
            {
                return _instance;
            }

            GameObject go = new GameObject("TutorialManager");
            _instance = go.AddComponent<TutorialManager>();
            return _instance;
        }

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }

            _instance = this;
            ResolveReferences();
            BuildOverlayUI();
            SetVisualsVisible(false, false);
        }

        private void OnEnable()
        {
            GameEvents.OnBirdSpawned += HandleBirdSpawned;
            GameEvents.OnBirdMerged += HandleBirdMerged;
            LocalizationManager.OnLanguageChanged += HandleLanguageChanged;
            TrySubscribeMainHubEvents();
        }

        private void OnDisable()
        {
            GameEvents.OnBirdSpawned -= HandleBirdSpawned;
            GameEvents.OnBirdMerged -= HandleBirdMerged;
            LocalizationManager.OnLanguageChanged -= HandleLanguageChanged;
            UnsubscribeMainHubEvents();
        }

        private void Start()
        {
            ResolveReferences();
            TrySubscribeMainHubEvents();
            ApplyExistingPlayerProtectionIfNeeded();
            SyncFontFromScene();
            RefreshLocalizedTexts();
        }

        /// <summary>
        /// Marks both tutorials as completed if the player's save already has progress
        /// so existing itch.io players are never interrupted.
        /// </summary>
        public void ApplyExistingPlayerProtectionIfNeeded()
        {
            if (_existingProgressChecked)
            {
                return;
            }

            ResolveReferences();
            if (_metaProgression == null)
            {
                return;
            }

            _existingProgressChecked = true;

            if (IsCombatTutorialCompleted && IsHubTutorialCompleted)
            {
                return;
            }

            bool hasExistingProgress =
                _metaProgression.MaxUnlockedStage > 2
                || _metaProgression.TotalTreeUpgradeLevels > 0
                || _metaProgression.UnlockedBaseBirdCount > 1;

            if (hasExistingProgress)
            {
                MarkCombatCompleted();
                MarkHubCompleted();
                _phase = TutorialPhase.None;
                SetVisualsVisible(false, false);
            }
        }

        /// <summary>
        /// Called by StageManager after Stage initialization (including starter birds) completes.
        /// </summary>
        public void NotifyStageStarted(int stageNumber)
        {
            ResolveReferences();
            ApplyExistingPlayerProtectionIfNeeded();
            SyncFontFromScene();

            _combatReadyForPlayerHatch = false;

            if (!IsCombatTutorialCompleted && stageNumber == 1)
            {
                _phase = TutorialPhase.CombatHatch;
                _animTime = 0f;
                _combatReadyForPlayerHatch = true;
                RefreshLocalizedTexts();
            }
            else if (_phase == TutorialPhase.CombatHatch || _phase == TutorialPhase.CombatDragMerge)
            {
                _phase = TutorialPhase.None;
                SetVisualsVisible(false, false);
            }
        }

        /// <summary>
        /// Called by StageManager when returning to Main Hub.
        /// </summary>
        public void NotifyMainHubEntered()
        {
            ResolveReferences();
            TrySubscribeMainHubEvents();
            ApplyExistingPlayerProtectionIfNeeded();
            SyncFontFromScene();

            _combatReadyForPlayerHatch = false;

            if (IsCombatTutorialCompleted && !IsHubTutorialCompleted)
            {
                if (_phase != TutorialPhase.HubAviary
                    && _phase != TutorialPhase.HubUpgrades
                    && _phase != TutorialPhase.HubSquad)
                {
                    _phase = TutorialPhase.HubAviary;
                    _animTime = 0f;
                }

                RefreshLocalizedTexts();
            }
            else
            {
                if (_phase == TutorialPhase.CombatHatch || _phase == TutorialPhase.CombatDragMerge)
                {
                    _phase = TutorialPhase.None;
                }

                SetVisualsVisible(false, false);
            }
        }

        private void Update()
        {
            if (_phase == TutorialPhase.None)
            {
                SetVisualsVisible(false, false);
                return;
            }

            ResolveReferences();
            _animTime += Time.unscaledDeltaTime;

            switch (_phase)
            {
                case TutorialPhase.CombatHatch:
                case TutorialPhase.CombatDragMerge:
                    UpdateCombatTutorial();
                    break;
                case TutorialPhase.HubAviary:
                case TutorialPhase.HubUpgrades:
                case TutorialPhase.HubSquad:
                    UpdateHubTutorial();
                    break;
            }
        }

        private void UpdateCombatTutorial()
        {
            if (IsCombatTutorialCompleted)
            {
                _phase = TutorialPhase.None;
                SetVisualsVisible(false, false);
                return;
            }

            if (_stageManager == null
                || !_stageManager.IsCombatActive
                || _stageManager.ActiveStageNumber != 1
                || _stageManager.IsPaused
                || (_experienceManager != null && _experienceManager.IsChoosingUpgrade)
                || (_combatHud != null && _combatHud.IsAnyModalOpen))
            {
                SetVisualsVisible(false, false);
                return;
            }

            if (_nextButton != null)
            {
                _nextButton.gameObject.SetActive(false);
            }

            if (_hintText != null)
            {
                _hintText.rectTransform.anchorMax = new Vector2(0.835f, 0.92f);
            }

            if (_phase == TutorialPhase.CombatHatch)
            {
                RectTransform hatchRect = GetHatchButtonRect();
                if (hatchRect == null || !hatchRect.gameObject.activeInHierarchy)
                {
                    SetVisualsVisible(true, false);
                    return;
                }

                SetVisualsVisible(true, true);
                AnimateTapOnUIElement(hatchRect);
                return;
            }

            // Phase: CombatDragMerge
            if (IsAnyBirdBeingDragged())
            {
                // Keep hint band visible, softly hide finger so player has clear sight while dragging
                SetVisualsVisible(true, false);
                return;
            }

            if (TryFindMergeablePair(out BirdUnit birdA, out BirdUnit birdB))
            {
                SetHintText(Loc.T("Aynı kuşları sürükleyip birleştir!", "Drag matching birds to merge!"));
                SetVisualsVisible(true, true);
                AnimateDragBetweenWorldPositions(birdA.transform.position, birdB.transform.position);
            }
            else
            {
                // Zero-softlock fallback: if no mergeable pair currently exists, guide player to hatch another bird
                RectTransform hatchRect = GetHatchButtonRect();
                SetHintText(Loc.T("Yeni kuş çıkar!", "Tap to hatch a bird!"));
                if (hatchRect != null && hatchRect.gameObject.activeInHierarchy)
                {
                    SetVisualsVisible(true, true);
                    AnimateTapOnUIElement(hatchRect);
                }
                else
                {
                    SetVisualsVisible(true, false);
                }
            }
        }

        private void UpdateHubTutorial()
        {
            if (IsHubTutorialCompleted || !IsCombatTutorialCompleted)
            {
                _phase = TutorialPhase.None;
                SetVisualsVisible(false, false);
                return;
            }

            if (_stageManager == null
                || _stageManager.FlowState != GameFlowState.MainHub
                || _mainHubUI == null
                || !_mainHubUI.IsHomeViewActive)
            {
                SetVisualsVisible(false, false);
                return;
            }

            if (_nextButton != null)
            {
                _nextButton.gameObject.SetActive(true);
            }

            if (_hintText != null)
            {
                _hintText.rectTransform.anchorMax = new Vector2(0.68f, 0.92f);
            }

            RectTransform targetRect = GetCurrentHubTargetRect();
            if (targetRect == null || !targetRect.gameObject.activeInHierarchy)
            {
                SetVisualsVisible(true, false);
                return;
            }

            SetVisualsVisible(true, true);
            AnimateTapOnUIElement(targetRect);
        }

        private void HandleBirdSpawned(BirdUnit bird, NestSlot slot)
        {
            if (_phase != TutorialPhase.CombatHatch || !_combatReadyForPlayerHatch)
            {
                return;
            }

            if (_stageManager == null || !_stageManager.IsCombatActive || _stageManager.ActiveStageNumber != 1)
            {
                return;
            }

            _phase = TutorialPhase.CombatDragMerge;
            _animTime = 0f;
            RefreshLocalizedTexts();
        }

        private void HandleBirdMerged(BirdUnit resultBird, NestSlot targetSlot, MergeType mergeType)
        {
            if (_phase != TutorialPhase.CombatHatch && _phase != TutorialPhase.CombatDragMerge)
            {
                return;
            }

            MarkCombatCompleted();
            _phase = TutorialPhase.None;
            _combatReadyForPlayerHatch = false;
            SetVisualsVisible(false, false);
        }

        private void HandleHubAviaryOpened()
        {
            if (_phase == TutorialPhase.HubAviary)
            {
                AdvanceHubStep();
            }
        }

        private void HandleHubUpgradesOpened()
        {
            if (_phase == TutorialPhase.HubUpgrades)
            {
                AdvanceHubStep();
            }
        }

        private void HandleHubSquadOpened()
        {
            if (_phase == TutorialPhase.HubSquad)
            {
                AdvanceHubStep();
            }
        }

        private void HandleNextClicked()
        {
            SoundManager.PlayButtonClick();
            AdvanceHubStep();
        }

        private void HandleSkipClicked()
        {
            SoundManager.PlayButtonClick();

            if (_phase == TutorialPhase.CombatHatch || _phase == TutorialPhase.CombatDragMerge)
            {
                MarkCombatCompleted();
                MarkHubCompleted();
            }
            else if (_phase == TutorialPhase.HubAviary
                     || _phase == TutorialPhase.HubUpgrades
                     || _phase == TutorialPhase.HubSquad)
            {
                MarkHubCompleted();
            }

            _phase = TutorialPhase.None;
            _combatReadyForPlayerHatch = false;
            SetVisualsVisible(false, false);
        }

        private void AdvanceHubStep()
        {
            switch (_phase)
            {
                case TutorialPhase.HubAviary:
                    _phase = TutorialPhase.HubUpgrades;
                    _animTime = 0f;
                    RefreshLocalizedTexts();
                    break;
                case TutorialPhase.HubUpgrades:
                    _phase = TutorialPhase.HubSquad;
                    _animTime = 0f;
                    RefreshLocalizedTexts();
                    break;
                case TutorialPhase.HubSquad:
                    MarkHubCompleted();
                    _phase = TutorialPhase.None;
                    SetVisualsVisible(false, false);
                    break;
            }
        }

        private void HandleLanguageChanged(GameLanguage _)
        {
            RefreshLocalizedTexts();
        }

        private void RefreshLocalizedTexts()
        {
            if (_skipButtonLabel != null)
            {
                _skipButtonLabel.text = Loc.T("ATLA", "SKIP");
            }

            if (_nextButtonLabel != null)
            {
                _nextButtonLabel.text = Loc.T("İLERİ", "NEXT");
            }

            switch (_phase)
            {
                case TutorialPhase.CombatHatch:
                    SetHintText(Loc.T("Yeni kuş çıkar!", "Tap to hatch a bird!"));
                    break;
                case TutorialPhase.CombatDragMerge:
                    SetHintText(Loc.T("Aynı kuşları sürükleyip birleştir!", "Drag matching birds to merge!"));
                    break;
                case TutorialPhase.HubAviary:
                    SetHintText(Loc.T("Kehribarla yeni element kuşları aç!", "Unlock new elemental birds with Amber!"));
                    break;
                case TutorialPhase.HubUpgrades:
                    SetHintText(Loc.T("Kutsal Ağaç'ı ve savunma yapılarını güçlendir!", "Upgrade the Sacred Tree and defenses!"));
                    break;
                case TutorialPhase.HubSquad:
                    SetHintText(Loc.T("Savaşa girecek 2 kuşunu seç, özel hibritini oluştur!", "Pick 2 birds to craft their unique hybrid!"));
                    break;
            }
        }

        private void SetHintText(string text)
        {
            if (_hintText != null && _hintText.text != text)
            {
                _hintText.text = text;
            }
        }

        private void MarkCombatCompleted()
        {
            PlayerPrefs.SetInt(CombatTutorialPrefsKey, 1);
            PlayerPrefs.Save();
        }

        private void MarkHubCompleted()
        {
            PlayerPrefs.SetInt(HubTutorialPrefsKey, 1);
            PlayerPrefs.Save();
        }

        private bool IsAnyBirdBeingDragged()
        {
            if (_gridManager == null || _gridManager.Slots == null)
            {
                return false;
            }

            IReadOnlyList<NestSlot> slots = _gridManager.Slots;
            for (int i = 0; i < slots.Count; i++)
            {
                NestSlot s = slots[i];
                if (s != null && !s.IsEmpty && s.CurrentBird != null && s.CurrentBird.IsDragging)
                {
                    return true;
                }
            }

            return false;
        }

        private bool TryFindMergeablePair(out BirdUnit birdA, out BirdUnit birdB)
        {
            birdA = null;
            birdB = null;

            if (_gridManager == null || _mergeResolver == null || _gridManager.Slots == null)
            {
                return false;
            }

            IReadOnlyList<NestSlot> slots = _gridManager.Slots;
            List<BirdUnit> activeBirds = new List<BirdUnit>(12);
            for (int i = 0; i < slots.Count; i++)
            {
                NestSlot s = slots[i];
                if (s != null && s.IsUnlocked && s.gameObject.activeInHierarchy && !s.IsEmpty && s.CurrentBird != null)
                {
                    activeBirds.Add(s.CurrentBird);
                }
            }

            for (int i = 0; i < activeBirds.Count; i++)
            {
                BirdUnit a = activeBirds[i];
                if (a == null || a.CurrentSlot == null) continue;

                for (int j = i + 1; j < activeBirds.Count; j++)
                {
                    BirdUnit b = activeBirds[j];
                    if (b == null || b.CurrentSlot == null) continue;

                    MergeType mergeType = _mergeResolver.EvaluateInteraction(a, b.CurrentSlot, out _);
                    if (mergeType == MergeType.LevelUp || mergeType == MergeType.HybridMix)
                    {
                        birdA = a;
                        birdB = b;
                        return true;
                    }
                }
            }

            return false;
        }

        private RectTransform GetHatchButtonRect()
        {
            if (_combatHud != null && _combatHud.HatchButton != null)
            {
                return _combatHud.HatchButton.GetComponent<RectTransform>();
            }

            return null;
        }

        private RectTransform GetCurrentHubTargetRect()
        {
            if (_mainHubUI == null) return null;

            switch (_phase)
            {
                case TutorialPhase.HubAviary:
                    return _mainHubUI.OpenAviaryButton != null
                        ? _mainHubUI.OpenAviaryButton.GetComponent<RectTransform>()
                        : null;
                case TutorialPhase.HubUpgrades:
                    return _mainHubUI.OpenUpgradesButton != null
                        ? _mainHubUI.OpenUpgradesButton.GetComponent<RectTransform>()
                        : null;
                case TutorialPhase.HubSquad:
                    return _mainHubUI.OpenSquadSelectButton != null
                        ? _mainHubUI.OpenSquadSelectButton.GetComponent<RectTransform>()
                        : null;
                default:
                    return null;
            }
        }

        private void AnimateTapOnUIElement(RectTransform targetRect)
        {
            if (_fingerRoot == null || _canvasRect == null || targetRect == null)
            {
                return;
            }

            Vector2 centerLocal = GetRectTransformCanvasPosition(targetRect);
            // Slight lower-right offset so the fingertip sits right on the button without hiding its label
            Vector2 tapPoint = centerLocal + new Vector2(18f, -12f);

            const float cycleDuration = 0.95f;
            float phase = (_animTime % cycleDuration) / cycleDuration;

            // Bounce curve: approach -> tap down -> spring up
            float bounceOffsetY;
            float scale;
            float rippleAlpha;
            float rippleScale;

            if (phase < 0.35f)
            {
                float t = phase / 0.35f;
                float ease = t * t;
                bounceOffsetY = Mathf.Lerp(32f, 0f, ease);
                scale = Mathf.Lerp(1.06f, 0.90f, ease);
                rippleAlpha = 0f;
                rippleScale = 0.5f;
            }
            else if (phase < 0.72f)
            {
                float t = (phase - 0.35f) / 0.37f;
                float easeOut = 1f - (1f - t) * (1f - t);
                bounceOffsetY = Mathf.Lerp(0f, 34f, easeOut);
                scale = Mathf.Lerp(0.90f, 1.06f, easeOut);
                rippleAlpha = Mathf.Lerp(0.85f, 0f, easeOut);
                rippleScale = Mathf.Lerp(0.55f, 1.55f, easeOut);
            }
            else
            {
                float t = (phase - 0.72f) / 0.28f;
                bounceOffsetY = Mathf.Lerp(34f, 32f, t);
                scale = 1.06f;
                rippleAlpha = 0f;
                rippleScale = 0.5f;
            }

            _fingerRoot.anchoredPosition = tapPoint + new Vector2(0f, bounceOffsetY);
            _fingerRoot.localScale = Vector3.one * scale;
            _fingerRoot.localRotation = Quaternion.Euler(0f, 0f, 10f);

            if (_fingerImage != null)
            {
                _fingerImage.color = Color.white;
            }

            if (_rippleRingRect != null && _rippleRingImage != null)
            {
                _rippleRingRect.anchoredPosition = tapPoint;
                _rippleRingRect.localScale = Vector3.one * rippleScale;
                _rippleRingImage.color = new Color(1.00f, 0.92f, 0.45f, rippleAlpha);
            }
        }

        private void AnimateDragBetweenWorldPositions(Vector3 worldFrom, Vector3 worldTo)
        {
            if (_fingerRoot == null || _canvasRect == null)
            {
                return;
            }

            Camera cam = Camera.main;
            if (cam == null)
            {
                return;
            }

            Vector2 fromLocal = WorldToCanvasPosition(cam, worldFrom);
            Vector2 toLocal = WorldToCanvasPosition(cam, worldTo);

            const float cycleDuration = 1.65f;
            float phase = (_animTime % cycleDuration) / cycleDuration;

            Vector2 fingerPos;
            float fingerScale = 1f;
            float fingerAlpha = 1f;
            Vector2 ripplePos = fromLocal;
            float rippleAlpha = 0f;
            float rippleScale = 0.6f;

            if (phase < 0.18f)
            {
                // Press down onto bird A
                float t = phase / 0.18f;
                fingerPos = fromLocal + new Vector2(0f, Mathf.Lerp(26f, 0f, t));
                fingerScale = Mathf.Lerp(1.08f, 0.92f, t);
                ripplePos = fromLocal;
                rippleAlpha = Mathf.Lerp(0f, 0.75f, t);
                rippleScale = Mathf.Lerp(0.55f, 1.05f, t);
            }
            else if (phase < 0.72f)
            {
                // Smooth drag glide from bird A to bird B with a gentle arc
                float t = (phase - 0.18f) / 0.54f;
                float smooth = t * t * (3f - 2f * t);
                float arcY = Mathf.Sin(smooth * Mathf.PI) * 28f;
                fingerPos = Vector2.Lerp(fromLocal, toLocal, smooth) + new Vector2(0f, arcY);
                fingerScale = 0.92f;
                ripplePos = fingerPos;
                rippleAlpha = 0.42f;
                rippleScale = 0.85f;
            }
            else if (phase < 0.88f)
            {
                // Release / drop onto bird B with celebratory ring
                float t = (phase - 0.72f) / 0.16f;
                fingerPos = toLocal + new Vector2(0f, Mathf.Lerp(0f, 22f, t));
                fingerScale = Mathf.Lerp(0.92f, 1.08f, t);
                fingerAlpha = Mathf.Lerp(1f, 0.25f, t);
                ripplePos = toLocal;
                rippleAlpha = Mathf.Lerp(0.85f, 0f, t);
                rippleScale = Mathf.Lerp(0.70f, 1.65f, t);
            }
            else
            {
                // Brief fade-back reset to bird A
                float t = (phase - 0.88f) / 0.12f;
                fingerPos = fromLocal + new Vector2(0f, 26f);
                fingerScale = 1.08f;
                fingerAlpha = Mathf.Lerp(0.15f, 1f, t);
                rippleAlpha = 0f;
            }

            _fingerRoot.anchoredPosition = fingerPos;
            _fingerRoot.localScale = Vector3.one * fingerScale;
            _fingerRoot.localRotation = Quaternion.Euler(0f, 0f, 12f);

            if (_fingerImage != null)
            {
                _fingerImage.color = new Color(1f, 1f, 1f, fingerAlpha);
            }

            if (_rippleRingRect != null && _rippleRingImage != null)
            {
                _rippleRingRect.anchoredPosition = ripplePos;
                _rippleRingRect.localScale = Vector3.one * rippleScale;
                _rippleRingImage.color = new Color(0.58f, 0.96f, 1.00f, rippleAlpha);
            }
        }

        private Vector2 GetRectTransformCanvasPosition(RectTransform targetRect)
        {
            Vector3[] corners = new Vector3[4];
            targetRect.GetWorldCorners(corners);
            Vector3 worldCenter = (corners[0] + corners[2]) * 0.5f;

            Canvas targetCanvas = targetRect.GetComponentInParent<Canvas>();
            Camera srcCam = (targetCanvas != null && targetCanvas.renderMode != RenderMode.ScreenSpaceOverlay)
                ? targetCanvas.worldCamera
                : null;

            Vector2 screenPos = RectTransformUtility.WorldToScreenPoint(srcCam, worldCenter);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_canvasRect, screenPos, null, out Vector2 localPos);
            return localPos;
        }

        private Vector2 WorldToCanvasPosition(Camera worldCam, Vector3 worldPos)
        {
            Vector3 screenPos = worldCam.WorldToScreenPoint(worldPos);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_canvasRect, screenPos, null, out Vector2 localPos);
            return localPos;
        }

        private void SetVisualsVisible(bool showBand, bool showFinger)
        {
            if (_hintBandRoot != null && _hintBandRoot.activeSelf != showBand)
            {
                _hintBandRoot.SetActive(showBand);
            }

            if (_fingerRoot != null && _fingerRoot.gameObject.activeSelf != showFinger)
            {
                _fingerRoot.gameObject.SetActive(showFinger);
            }

            if (_rippleRingRect != null && _rippleRingRect.gameObject.activeSelf != showFinger)
            {
                _rippleRingRect.gameObject.SetActive(showFinger);
            }
        }

        private void BuildOverlayUI()
        {
            if (_overlayCanvas != null)
            {
                return;
            }

            GameObject canvasObj = new GameObject("TutorialOverlayCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObj.transform.SetParent(transform, false);

            _overlayCanvas = canvasObj.GetComponent<Canvas>();
            _overlayCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _overlayCanvas.overrideSorting = true;
            _overlayCanvas.sortingOrder = TutorialCanvasSortingOrder;

            CanvasScaler scaler = canvasObj.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            _canvasRect = canvasObj.GetComponent<RectTransform>();

            // 1. Top single-line stylish hint band (positioned cleanly below TopHUD / TopBar)
            _hintBandRoot = new GameObject("TutorialHintBand", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            _hintBandRoot.transform.SetParent(canvasObj.transform, false);

            RectTransform bandRect = _hintBandRoot.GetComponent<RectTransform>();
            bandRect.anchorMin = new Vector2(0.03f, 1f);
            bandRect.anchorMax = new Vector2(0.97f, 1f);
            bandRect.pivot = new Vector2(0.5f, 1f);
            bandRect.sizeDelta = new Vector2(0f, 84f);
            bandRect.anchoredPosition = new Vector2(0f, -132f);

            Image bandBg = _hintBandRoot.GetComponent<Image>();
            bandBg.sprite = GetOrCreatePillSprite();
            bandBg.type = Image.Type.Sliced;
            bandBg.color = new Color(0.14f, 0.09f, 0.06f, 0.94f);
            bandBg.raycastTarget = false;

            // Golden inner border accent
            Outline bandOutline = _hintBandRoot.AddComponent<Outline>();
            bandOutline.effectColor = new Color(0.95f, 0.76f, 0.28f, 0.95f);
            bandOutline.effectDistance = new Vector2(3f, -3f);

            // Hint label (non-blocking)
            GameObject hintTextObj = new GameObject("HintText", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            hintTextObj.transform.SetParent(_hintBandRoot.transform, false);
            RectTransform hintTextRect = hintTextObj.GetComponent<RectTransform>();
            hintTextRect.anchorMin = new Vector2(0.025f, 0.08f);
            hintTextRect.anchorMax = new Vector2(0.68f, 0.92f);
            hintTextRect.offsetMin = Vector2.zero;
            hintTextRect.offsetMax = Vector2.zero;

            _hintText = hintTextObj.GetComponent<TextMeshProUGUI>();
            _hintText.color = new Color(1.00f, 0.96f, 0.84f, 1f);
            _hintText.fontStyle = FontStyles.Bold;
            _hintText.alignment = TextAlignmentOptions.MidlineLeft;
            _hintText.textWrappingMode = TextWrappingModes.NoWrap;
            _hintText.overflowMode = TextOverflowModes.Ellipsis;
            _hintText.enableAutoSizing = true;
            _hintText.fontSizeMin = 17f;
            _hintText.fontSizeMax = 29f;
            _hintText.outlineWidth = 0.20f;
            _hintText.outlineColor = new Color32(18, 10, 6, 255);
            _hintText.raycastTarget = false;

            // NEXT button (visible in Hub tutorial phase)
            _nextButton = CreateBandButton(
                "TutorialNextButton",
                _hintBandRoot.transform,
                anchorMin: new Vector2(0.695f, 0.14f),
                anchorMax: new Vector2(0.835f, 0.86f),
                bgColor: new Color(0.18f, 0.54f, 0.24f, 1f),
                textColor: new Color(0.98f, 1.00f, 0.90f, 1f),
                out _nextButtonLabel);
            _nextButton.onClick.AddListener(HandleNextClicked);
            _nextButton.gameObject.SetActive(false);

            // SKIP button (always available to close tutorial at any moment)
            _skipButton = CreateBandButton(
                "TutorialSkipButton",
                _hintBandRoot.transform,
                anchorMin: new Vector2(0.848f, 0.14f),
                anchorMax: new Vector2(0.980f, 0.86f),
                bgColor: new Color(0.45f, 0.20f, 0.14f, 0.96f),
                textColor: new Color(1.00f, 0.93f, 0.82f, 1f),
                out _skipButtonLabel);
            _skipButton.onClick.AddListener(HandleSkipClicked);

            // 2. Tap / Drag Ripple Ring (non-blocking)
            GameObject ringObj = new GameObject("TutorialRippleRing", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            ringObj.transform.SetParent(canvasObj.transform, false);
            _rippleRingRect = ringObj.GetComponent<RectTransform>();
            _rippleRingRect.anchorMin = new Vector2(0.5f, 0.5f);
            _rippleRingRect.anchorMax = new Vector2(0.5f, 0.5f);
            _rippleRingRect.pivot = new Vector2(0.5f, 0.5f);
            _rippleRingRect.sizeDelta = new Vector2(88f, 88f);
            _rippleRingImage = ringObj.GetComponent<Image>();
            _rippleRingImage.sprite = GetOrCreateRingSprite();
            _rippleRingImage.raycastTarget = false;

            // 3. Animated Pointing Finger / Hand Icon (non-blocking)
            GameObject fingerObj = new GameObject("TutorialFingerIcon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            fingerObj.transform.SetParent(canvasObj.transform, false);
            _fingerRoot = fingerObj.GetComponent<RectTransform>();
            _fingerRoot.anchorMin = new Vector2(0.5f, 0.5f);
            _fingerRoot.anchorMax = new Vector2(0.5f, 0.5f);
            // Pivot sits right at the pointing fingertip near upper-left of the sprite
            _fingerRoot.pivot = new Vector2(0.26f, 0.86f);
            _fingerRoot.sizeDelta = new Vector2(124f, 124f);

            _fingerImage = fingerObj.GetComponent<Image>();
            _fingerImage.sprite = GetOrCreateHandSprite();
            _fingerImage.preserveAspect = true;
            _fingerImage.raycastTarget = false;

            Shadow fingerShadow = fingerObj.AddComponent<Shadow>();
            fingerShadow.effectColor = new Color(0f, 0f, 0f, 0.45f);
            fingerShadow.effectDistance = new Vector2(5f, -7f);
        }

        private static Button CreateBandButton(
            string name,
            Transform parent,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Color bgColor,
            Color textColor,
            out TextMeshProUGUI label)
        {
            GameObject btnObj = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            btnObj.transform.SetParent(parent, false);

            RectTransform rt = btnObj.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            Image bg = btnObj.GetComponent<Image>();
            bg.sprite = GetOrCreatePillSprite();
            bg.type = Image.Type.Sliced;
            bg.color = bgColor;
            bg.raycastTarget = true;

            Button btn = btnObj.GetComponent<Button>();
            btn.targetGraphic = bg;

            GameObject lblObj = new GameObject("Label", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            lblObj.transform.SetParent(btnObj.transform, false);
            RectTransform lblRect = lblObj.GetComponent<RectTransform>();
            lblRect.anchorMin = Vector2.zero;
            lblRect.anchorMax = Vector2.one;
            lblRect.offsetMin = new Vector2(6f, 2f);
            lblRect.offsetMax = new Vector2(-6f, -2f);

            label = lblObj.GetComponent<TextMeshProUGUI>();
            label.color = textColor;
            label.fontStyle = FontStyles.Bold;
            label.alignment = TextAlignmentOptions.Center;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.enableAutoSizing = true;
            label.fontSizeMin = 14f;
            label.fontSizeMax = 24f;
            label.raycastTarget = false;

            return btn;
        }

        private void SyncFontFromScene()
        {
            TMP_FontAsset sceneFont = null;
            TextMeshProUGUI[] existingLabels = FindObjectsByType<TextMeshProUGUI>(FindObjectsInactive.Include);
            for (int i = 0; i < existingLabels.Length; i++)
            {
                TextMeshProUGUI candidate = existingLabels[i];
                if (candidate == null || candidate == _hintText || candidate == _nextButtonLabel || candidate == _skipButtonLabel)
                {
                    continue;
                }

                if (candidate.font != null)
                {
                    sceneFont = candidate.font;
                    break;
                }
            }

            if (sceneFont == null) return;

            ApplyFont(_hintText, sceneFont);
            ApplyFont(_nextButtonLabel, sceneFont);
            ApplyFont(_skipButtonLabel, sceneFont);
        }

        private static void ApplyFont(TextMeshProUGUI label, TMP_FontAsset font)
        {
            if (label != null && font != null && label.font != font)
            {
                label.font = font;
            }
        }

        private void ResolveReferences()
        {
            if (_stageManager == null) _stageManager = FindAnyObjectByType<StageManager>();
            if (_metaProgression == null) _metaProgression = FindAnyObjectByType<MetaProgressionManager>();
            if (_gridManager == null) _gridManager = FindAnyObjectByType<GridManager>();
            if (_mergeResolver == null)
            {
                _mergeResolver = _gridManager != null && _gridManager.MergeResolver != null
                    ? _gridManager.MergeResolver
                    : FindAnyObjectByType<MergeResolver>();
            }

            if (_experienceManager == null) _experienceManager = FindAnyObjectByType<ExperienceManager>();
            if (_combatHud == null) _combatHud = FindAnyObjectByType<Phase1HUDController>(FindObjectsInactive.Include);
            if (_mainHubUI == null) _mainHubUI = FindAnyObjectByType<MainHubUI>(FindObjectsInactive.Include);
        }

        private void TrySubscribeMainHubEvents()
        {
            if (_subscribedToHub) return;
            if (_mainHubUI == null) _mainHubUI = FindAnyObjectByType<MainHubUI>(FindObjectsInactive.Include);
            if (_mainHubUI == null) return;

            _mainHubUI.OnAviaryOpened += HandleHubAviaryOpened;
            _mainHubUI.OnUpgradesOpened += HandleHubUpgradesOpened;
            _mainHubUI.OnSquadOpened += HandleHubSquadOpened;
            _subscribedToHub = true;
        }

        private void UnsubscribeMainHubEvents()
        {
            if (!_subscribedToHub || _mainHubUI == null) return;

            _mainHubUI.OnAviaryOpened -= HandleHubAviaryOpened;
            _mainHubUI.OnUpgradesOpened -= HandleHubUpgradesOpened;
            _mainHubUI.OnSquadOpened -= HandleHubSquadOpened;
            _subscribedToHub = false;
        }

        private static Sprite GetOrCreatePillSprite()
        {
            if (_sharedPillSprite != null) return _sharedPillSprite;

            const int w = 64;
            const int h = 64;
            const float radius = 16f;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            Color32[] px = new Color32[w * h];

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float dx = Mathf.Max(0f, Mathf.Abs((x + 0.5f) - w * 0.5f) - (w * 0.5f - radius));
                    float dy = Mathf.Max(0f, Mathf.Abs((y + 0.5f) - h * 0.5f) - (h * 0.5f - radius));
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = Mathf.Clamp01((radius - dist) * 1.6f);
                    px[y * w + x] = new Color(1f, 1f, 1f, alpha);
                }
            }

            tex.SetPixels32(px);
            tex.Apply();
            _sharedPillSprite = Sprite.Create(
                tex,
                new Rect(0, 0, w, h),
                new Vector2(0.5f, 0.5f),
                64f,
                0,
                SpriteMeshType.FullRect,
                new Vector4(18f, 18f, 18f, 18f));
            return _sharedPillSprite;
        }

        private static Sprite GetOrCreateRingSprite()
        {
            if (_sharedRingSprite != null) return _sharedRingSprite;

            const int size = 96;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            Color32[] px = new Color32[size * size];
            Vector2 center = new Vector2(size * 0.5f, size * 0.5f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), center);
                    float outer = Mathf.Clamp01((42f - dist) * 0.8f);
                    float inner = Mathf.Clamp01((dist - 31f) * 0.8f);
                    float alpha = outer * inner;
                    px[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }

            tex.SetPixels32(px);
            tex.Apply();
            _sharedRingSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
            return _sharedRingSprite;
        }

        /// <summary>
        /// Procedurally renders a clean Indie-Doodle cartoon pointing hand icon (cream/peach fill + dark ink outline).
        /// Fingertip sits near (0.26, 0.86) in UV space.
        /// </summary>
        private static Sprite GetOrCreateHandSprite()
        {
            if (_sharedHandSprite != null) return _sharedHandSprite;

            const int size = 128;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            Color32[] px = new Color32[size * size];

            Color32 ink = new Color32(43, 24, 16, 255);
            Color32 fillLight = new Color32(255, 232, 198, 255);
            Color32 fillShade = new Color32(244, 198, 148, 255);
            Color32 cuffColor = new Color32(236, 174, 58, 255);

            for (int y = 0; y < size; y++)
            {
                float ny = (y + 0.5f) / size;
                for (int x = 0; x < size; x++)
                {
                    float nx = (x + 0.5f) / size;
                    Vector2 p = new Vector2(nx, ny);

                    // Signed distance union of capsules forming a clear pointing hand:
                    // 1. Extended index finger pointing up-left toward (0.26, 0.86)
                    float dIndex = SdCapsule(p, new Vector2(0.27f, 0.85f), new Vector2(0.42f, 0.56f), 0.068f);
                    // 2. Palm body
                    float dPalm = SdCapsule(p, new Vector2(0.48f, 0.52f), new Vector2(0.64f, 0.34f), 0.165f);
                    // 3. Curled middle, ring, pinky knuckles
                    float dMid = SdCapsule(p, new Vector2(0.49f, 0.64f), new Vector2(0.55f, 0.52f), 0.062f);
                    float dRing = SdCapsule(p, new Vector2(0.60f, 0.59f), new Vector2(0.64f, 0.48f), 0.058f);
                    float dPinky = SdCapsule(p, new Vector2(0.70f, 0.51f), new Vector2(0.72f, 0.41f), 0.052f);
                    // 4. Thumb on left side of palm
                    float dThumb = SdCapsule(p, new Vector2(0.28f, 0.50f), new Vector2(0.43f, 0.41f), 0.062f);
                    // 5. Wrist cuff
                    float dWrist = SdCapsule(p, new Vector2(0.62f, 0.25f), new Vector2(0.72f, 0.15f), 0.115f);

                    float dHand = Mathf.Min(dIndex, Mathf.Min(dPalm, Mathf.Min(dMid, Mathf.Min(dRing, Mathf.Min(dPinky, dThumb)))));
                    float dTotal = Mathf.Min(dHand, dWrist);

                    const float outlineThickness = 0.028f;
                    if (dTotal > outlineThickness)
                    {
                        px[y * size + x] = new Color32(0, 0, 0, 0);
                    }
                    else if (dTotal > 0f)
                    {
                        float aa = Mathf.Clamp01((outlineThickness - dTotal) / 0.012f);
                        px[y * size + x] = new Color32(ink.r, ink.g, ink.b, (byte)(aa * 255f));
                    }
                    else
                    {
                        if (dWrist < dHand && ny < 0.27f)
                        {
                            px[y * size + x] = cuffColor;
                        }
                        else
                        {
                            float shadeT = Mathf.Clamp01((nx - ny + 0.35f) * 1.15f);
                            px[y * size + x] = Color32.Lerp(fillLight, fillShade, shadeT);
                        }
                    }
                }
            }

            tex.SetPixels32(px);
            tex.Apply();
            _sharedHandSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.26f, 0.86f), size);
            return _sharedHandSprite;
        }

        private static float SdCapsule(Vector2 p, Vector2 a, Vector2 b, float r)
        {
            Vector2 pa = p - a;
            Vector2 ba = b - a;
            float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Mathf.Max(0.0001f, Vector2.Dot(ba, ba)));
            return (pa - ba * h).magnitude - r;
        }
    }
}
