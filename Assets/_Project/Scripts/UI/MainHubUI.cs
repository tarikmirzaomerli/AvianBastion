using System;
using System.Collections.Generic;
using AvianBastion.Combat;
using AvianBastion.Core;
using AvianBastion.Data;
using AvianBastion.Grid;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AvianBastion.UI
{
    /// <summary>
    /// Standalone Kutsal Kuşhane (Sacred Aviary) Main Hub screen completely independent
    /// of the combat battlefield. Includes Home Sanctuary, Aviary Bird Unlocks (KUŞHANE),
    /// Campaign Road Map (YOL HARİTASI), Squad Loadout (KADRO), and Sacred Tree Upgrades (AĞACI GELİŞTİR).
    /// </summary>
    public class MainHubUI : MonoBehaviour
    {
        [Serializable]
        public class UpgradeRowView
        {
            public TextMeshProUGUI titleText;
            public TextMeshProUGUI detailText;
            public Button buyButton;
            public TextMeshProUGUI buyButtonLabel;
        }

        [Serializable]
        public class AviaryEntryView
        {
            public GameObject rootObject;
            public Image cardBackground;
            public Image iconImage;
            public TextMeshProUGUI titleText;
            public TextMeshProUGUI abilityText;
            public Button unlockButton;
            public Image unlockButtonImage;
            public TextMeshProUGUI unlockButtonLabel;
        }

        [Serializable]
        public class CampaignNodeView
        {
            public GameObject rootObject;
            public Image cardBackground;
            public TextMeshProUGUI stageTitleText;
            public TextMeshProUGUI milestoneBadgeText;
            public TextMeshProUGUI statusText;
            public Button nodeButton;
        }

        [Serializable]
        public class SquadBirdCardView
        {
            public GameObject rootObject;
            public Image cardBackground;
            public Image iconImage;
            public TextMeshProUGUI nameText;
            public TextMeshProUGUI roleText;
            public TextMeshProUGUI selectionBadgeText;
            public Button selectButton;
        }

        [Header("Core Systems")]
        [SerializeField] private StageManager stageManager;
        [SerializeField] private MetaProgressionManager metaProgression;
        [SerializeField] private GridManager gridManager;
        [SerializeField] private MergeResolver mergeResolver;

        [Header("Root & Top Bar")]
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private TextMeshProUGUI eraTitleText;
        [SerializeField] private TextMeshProUGUI amberAmountText;
        [SerializeField] private Button soundToggleButton;
        [SerializeField] private Image soundToggleIconImage;
        [SerializeField] private Sprite soundOnSprite;
        [SerializeField] private Sprite soundOffSprite;

        [Header("Home View")]
        [SerializeField] private GameObject homeViewRoot;
        [SerializeField] private TextMeshProUGUI stageInfoText;
        [SerializeField] private TextMeshProUGUI treeStatsSummaryText;
        [SerializeField] private Button startStageButton;
        [SerializeField] private TextMeshProUGUI startStageButtonLabel;
        [SerializeField] private Button openSquadSelectButton;
        [SerializeField] private Image homeSquadIcon1;
        [SerializeField] private Image homeSquadIcon2;
        [SerializeField] private TextMeshProUGUI homeSquadSummaryText;
        [SerializeField] private Button openAviaryButton;
        [SerializeField] private Button openCampaignMapButton;
        [SerializeField] private Button openUpgradesButton;
        [SerializeField] private List<Image> perchBirdIcons = new List<Image>();

        [Header("Squad Loadout View (KADRO SEÇİMİ - 2 KUŞ)")]
        [SerializeField] private GameObject squadSelectViewRoot;
        [SerializeField] private TextMeshProUGUI squadHeaderText;
        [SerializeField] private List<SquadBirdCardView> squadBirdCards = new List<SquadBirdCardView>();
        [SerializeField] private Image squadHybridPreviewIcon;
        [SerializeField] private TextMeshProUGUI squadHybridTitleText;
        [SerializeField] private TextMeshProUGUI squadHybridDescText;
        [SerializeField] private Button squadStartBattleButton;
        [SerializeField] private Button closeSquadSelectButton;

        [Header("Campaign Road Map View (YOL HARİTASI)")]
        [SerializeField] private GameObject campaignMapViewRoot;
        [SerializeField] private TextMeshProUGUI campaignMapHeaderText;
        [SerializeField] private ScrollRect campaignMapScrollRect;
        [SerializeField] private List<CampaignNodeView> campaignNodes = new List<CampaignNodeView>();
        [SerializeField] private Button closeCampaignMapButton;

        [Header("Aviary View (KUŞHANE)")]
        [SerializeField] private GameObject aviaryViewRoot;
        [SerializeField] private TextMeshProUGUI aviaryHeaderText;
        [SerializeField] private List<AviaryEntryView> aviaryEntries = new List<AviaryEntryView>();
        [SerializeField] private Button closeAviaryButton;

        [Header("Tree Upgrade View")]
        [SerializeField] private GameObject upgradeViewRoot;
        [SerializeField] private UpgradeRowView trunkUpgradeRow;
        [SerializeField] private UpgradeRowView fastHatchUpgradeRow;
        [SerializeField] private UpgradeRowView beehiveUpgradeRow;
        [SerializeField] private UpgradeRowView thornBarricadeUpgradeRow;
        [SerializeField] private UpgradeRowView amberCrystalUpgradeRow;
        [SerializeField] private UpgradeRowView windTotemUpgradeRow;
        [SerializeField] private UpgradeRowView eraUpgradeRow;
        [SerializeField] private Button closeUpgradesButton;

        public void ConfigureReferences(
            StageManager stageMgr,
            MetaProgressionManager metaMgr,
            GridManager gridMgr,
            MergeResolver resolver,
            GameObject rootObj,
            CanvasGroup group,
            TextMeshProUGUI eraText,
            TextMeshProUGUI amberText,
            GameObject homeRoot,
            TextMeshProUGUI stageLabel,
            TextMeshProUGUI statsSummary,
            Button startBtn,
            TextMeshProUGUI startBtnLabel,
            Button aviaryBtn,
            Button upgradesBtn,
            List<Image> perchIcons,
            GameObject aviaryRoot,
            TextMeshProUGUI aviaryHeader,
            List<AviaryEntryView> aviaryEntryViews,
            Button aviaryBackBtn,
            GameObject upgradesRoot,
            UpgradeRowView trunkRow,
            UpgradeRowView hatchRow,
            UpgradeRowView beehiveRow,
            UpgradeRowView eraRow,
            Button upgradesBackBtn)
        {
            stageManager = stageMgr;
            metaProgression = metaMgr;
            gridManager = gridMgr;
            mergeResolver = resolver;
            panelRoot = rootObj;
            canvasGroup = group;
            eraTitleText = eraText;
            amberAmountText = amberText;
            homeViewRoot = homeRoot;
            stageInfoText = stageLabel;
            treeStatsSummaryText = statsSummary;
            startStageButton = startBtn;
            startStageButtonLabel = startBtnLabel;
            openAviaryButton = aviaryBtn;
            openUpgradesButton = upgradesBtn;
            perchBirdIcons = perchIcons != null ? new List<Image>(perchIcons) : new List<Image>();
            aviaryViewRoot = aviaryRoot;
            aviaryHeaderText = aviaryHeader;
            aviaryEntries = aviaryEntryViews != null ? new List<AviaryEntryView>(aviaryEntryViews) : new List<AviaryEntryView>();
            closeAviaryButton = aviaryBackBtn;
            upgradeViewRoot = upgradesRoot;
            trunkUpgradeRow = trunkRow;
            fastHatchUpgradeRow = hatchRow;
            beehiveUpgradeRow = beehiveRow;
            eraUpgradeRow = eraRow;
            closeUpgradesButton = upgradesBackBtn;
        }

        public void ConfigureSoundToggle(Button toggleBtn, Image iconImage, Sprite onSprite, Sprite offSprite)
        {
            soundToggleButton = toggleBtn;
            soundToggleIconImage = iconImage;
            soundOnSprite = onSprite;
            soundOffSprite = offSprite;
        }

        public void ConfigureExtendedUpgradeRows(
            UpgradeRowView thornRow,
            UpgradeRowView crystalRow,
            UpgradeRowView windTotemRow)
        {
            thornBarricadeUpgradeRow = thornRow;
            amberCrystalUpgradeRow = crystalRow;
            windTotemUpgradeRow = windTotemRow;
        }

        public void ConfigureCampaignMap(
            Button openMapBtn,
            GameObject mapViewRoot,
            TextMeshProUGUI mapHeader,
            ScrollRect mapScroll,
            List<CampaignNodeView> nodes,
            Button closeMapBtn)
        {
            openCampaignMapButton = openMapBtn;
            campaignMapViewRoot = mapViewRoot;
            campaignMapHeaderText = mapHeader;
            campaignMapScrollRect = mapScroll;
            campaignNodes = nodes != null ? new List<CampaignNodeView>(nodes) : new List<CampaignNodeView>();
            closeCampaignMapButton = closeMapBtn;
        }

        public void ConfigureSquadLoadout(
            Button openSquadBtn,
            Image squadHomeIcon1,
            Image squadHomeIcon2,
            TextMeshProUGUI squadHomeSummary,
            GameObject squadViewRoot,
            TextMeshProUGUI squadHeader,
            List<SquadBirdCardView> birdCards,
            Image hybridIcon,
            TextMeshProUGUI hybridTitle,
            TextMeshProUGUI hybridDesc,
            Button squadBattleBtn,
            Button closeSquadBtn)
        {
            openSquadSelectButton = openSquadBtn;
            homeSquadIcon1 = squadHomeIcon1;
            homeSquadIcon2 = squadHomeIcon2;
            homeSquadSummaryText = squadHomeSummary;
            squadSelectViewRoot = squadViewRoot;
            squadHeaderText = squadHeader;
            squadBirdCards = birdCards != null ? new List<SquadBirdCardView>(birdCards) : new List<SquadBirdCardView>();
            squadHybridPreviewIcon = hybridIcon;
            squadHybridTitleText = hybridTitle;
            squadHybridDescText = hybridDesc;
            squadStartBattleButton = squadBattleBtn;
            closeSquadSelectButton = closeSquadBtn;
        }

        private void Awake()
        {
            if (stageManager == null) stageManager = FindAnyObjectByType<StageManager>();
            if (metaProgression == null) metaProgression = FindAnyObjectByType<MetaProgressionManager>();
            if (gridManager == null) gridManager = FindAnyObjectByType<GridManager>();
            if (mergeResolver == null) mergeResolver = FindAnyObjectByType<MergeResolver>();

            EnsureCanvasGroup();
            HideLegacyHubObjects();
            if (eraTitleText != null)
            {
                eraTitleText.alignment = TextAlignmentOptions.Center;
                eraTitleText.textWrappingMode = TextWrappingModes.NoWrap;
                eraTitleText.overflowMode = TextOverflowModes.Ellipsis;
                eraTitleText.enableAutoSizing = true;
                eraTitleText.fontSizeMin = 12f;
                eraTitleText.fontSizeMax = 24f;
                eraTitleText.margin = new Vector4(4f, 2f, 4f, 2f);
                RectTransform eraRect = eraTitleText.rectTransform;
                eraRect.offsetMin = new Vector2(Mathf.Max(48f, eraRect.offsetMin.x), eraRect.offsetMin.y);
                eraRect.offsetMax = new Vector2(Mathf.Min(-48f, eraRect.offsetMax.x), eraRect.offsetMax.y);
            }
            ApplyAllUpgradeRowSafePadding();
            ApplyCampaignMapSafePadding();
            BindButtons();
        }

        private void HideLegacyHubObjects()
        {
            if (stageInfoText != null)
            {
                stageInfoText.text = string.Empty;
                stageInfoText.gameObject.SetActive(false);
            }

            if (treeStatsSummaryText != null)
            {
                treeStatsSummaryText.text = string.Empty;
                treeStatsSummaryText.gameObject.SetActive(false);
            }

            Transform searchRoot = panelRoot != null ? panelRoot.transform : transform;
            Transform[] children = searchRoot.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < children.Length; i++)
            {
                Transform child = children[i];
                if (child == null) continue;
                string n = child.name;
                if (n == "HubResetProgressButton"
                    || n == "ResetConfirmModal"
                    || n == "OpenEncyclopediaButton"
                    || n == "EncyclopediaView"
                    || n == "StageInfoText"
                    || n == "TreeStatsSummary")
                {
                    child.gameObject.SetActive(false);
                }
            }
        }

        private void OnEnable()
        {
            GameEvents.OnMetaProgressChanged += RefreshAll;
            SoundManager.OnMuteStateChanged += HandleMuteStateChanged;
            RefreshSoundToggleIcon(SoundManager.Instance != null && SoundManager.Instance.IsMuted);
        }

        private void OnDisable()
        {
            GameEvents.OnMetaProgressChanged -= RefreshAll;
            SoundManager.OnMuteStateChanged -= HandleMuteStateChanged;
        }

        public void Show()
        {
            EnsureCanvasGroup();
            if (panelRoot != null)
            {
                panelRoot.SetActive(true);
                panelRoot.transform.SetAsLastSibling();
            }

            if (canvasGroup != null)
            {
                canvasGroup.alpha = 1f;
                canvasGroup.interactable = true;
                canvasGroup.blocksRaycasts = true;
            }

            ShowHomeView();
            RefreshAll();
        }

        public void ShowUpgradesViewDirectly()
        {
            EnsureCanvasGroup();
            if (panelRoot != null)
            {
                panelRoot.SetActive(true);
                panelRoot.transform.SetAsLastSibling();
            }

            if (canvasGroup != null)
            {
                canvasGroup.alpha = 1f;
                canvasGroup.interactable = true;
                canvasGroup.blocksRaycasts = true;
            }

            ShowUpgradeView();
            RefreshAll();
        }

        public void Hide()
        {
            if (canvasGroup != null)
            {
                canvasGroup.alpha = 0f;
                canvasGroup.interactable = false;
                canvasGroup.blocksRaycasts = false;
            }

            if (panelRoot != null)
            {
                panelRoot.SetActive(false);
            }
        }

        private void ShowHomeView()
        {
            if (homeViewRoot != null) homeViewRoot.SetActive(true);
            if (squadSelectViewRoot != null) squadSelectViewRoot.SetActive(false);
            if (aviaryViewRoot != null) aviaryViewRoot.SetActive(false);
            if (campaignMapViewRoot != null) campaignMapViewRoot.SetActive(false);
            if (upgradeViewRoot != null) upgradeViewRoot.SetActive(false);
            RefreshAll();
        }

        private void ShowSquadSelectView()
        {
            if (homeViewRoot != null) homeViewRoot.SetActive(false);
            if (squadSelectViewRoot != null) squadSelectViewRoot.SetActive(true);
            if (aviaryViewRoot != null) aviaryViewRoot.SetActive(false);
            if (campaignMapViewRoot != null) campaignMapViewRoot.SetActive(false);
            if (upgradeViewRoot != null) upgradeViewRoot.SetActive(false);
            RefreshSquadSelection();
        }

        private void ShowAviaryView()
        {
            if (homeViewRoot != null) homeViewRoot.SetActive(false);
            if (squadSelectViewRoot != null) squadSelectViewRoot.SetActive(false);
            if (aviaryViewRoot != null) aviaryViewRoot.SetActive(true);
            if (campaignMapViewRoot != null) campaignMapViewRoot.SetActive(false);
            if (upgradeViewRoot != null) upgradeViewRoot.SetActive(false);
            RefreshAviary();
        }

        private void ShowCampaignMapView()
        {
            if (homeViewRoot != null) homeViewRoot.SetActive(false);
            if (squadSelectViewRoot != null) squadSelectViewRoot.SetActive(false);
            if (aviaryViewRoot != null) aviaryViewRoot.SetActive(false);
            if (campaignMapViewRoot != null) campaignMapViewRoot.SetActive(true);
            if (upgradeViewRoot != null) upgradeViewRoot.SetActive(false);
            RefreshCampaignMap();
        }

        private void ShowUpgradeView()
        {
            if (homeViewRoot != null) homeViewRoot.SetActive(false);
            if (squadSelectViewRoot != null) squadSelectViewRoot.SetActive(false);
            if (aviaryViewRoot != null) aviaryViewRoot.SetActive(false);
            if (campaignMapViewRoot != null) campaignMapViewRoot.SetActive(false);
            if (upgradeViewRoot != null) upgradeViewRoot.SetActive(true);
            RefreshUpgradeRows();
        }

        private void BindButtons()
        {
            if (startStageButton != null)
            {
                startStageButton.onClick.RemoveAllListeners();
                startStageButton.onClick.AddListener(() => stageManager?.StartCurrentStage());
            }

            if (openSquadSelectButton != null)
            {
                openSquadSelectButton.onClick.RemoveAllListeners();
                openSquadSelectButton.onClick.AddListener(ShowSquadSelectView);
            }

            if (squadStartBattleButton != null)
            {
                squadStartBattleButton.onClick.RemoveAllListeners();
                squadStartBattleButton.onClick.AddListener(() => stageManager?.StartCurrentStage());
            }

            if (closeSquadSelectButton != null)
            {
                closeSquadSelectButton.onClick.RemoveAllListeners();
                closeSquadSelectButton.onClick.AddListener(ShowHomeView);
            }

            if (openAviaryButton != null)
            {
                openAviaryButton.onClick.RemoveAllListeners();
                openAviaryButton.onClick.AddListener(ShowAviaryView);
            }

            if (openCampaignMapButton != null)
            {
                openCampaignMapButton.onClick.RemoveAllListeners();
                openCampaignMapButton.onClick.AddListener(ShowCampaignMapView);
            }

            if (openUpgradesButton != null)
            {
                openUpgradesButton.onClick.RemoveAllListeners();
                openUpgradesButton.onClick.AddListener(ShowUpgradeView);
            }

            if (closeAviaryButton != null)
            {
                closeAviaryButton.onClick.RemoveAllListeners();
                closeAviaryButton.onClick.AddListener(ShowHomeView);
            }

            if (closeCampaignMapButton != null)
            {
                closeCampaignMapButton.onClick.RemoveAllListeners();
                closeCampaignMapButton.onClick.AddListener(ShowHomeView);
            }

            if (closeUpgradesButton != null)
            {
                closeUpgradesButton.onClick.RemoveAllListeners();
                closeUpgradesButton.onClick.AddListener(ShowHomeView);
            }

            if (trunkUpgradeRow != null && trunkUpgradeRow.buyButton != null)
            {
                trunkUpgradeRow.buyButton.onClick.RemoveAllListeners();
                trunkUpgradeRow.buyButton.onClick.AddListener(() => metaProgression?.TryBuyTreeTrunkUpgrade());
            }

            if (fastHatchUpgradeRow != null && fastHatchUpgradeRow.buyButton != null)
            {
                fastHatchUpgradeRow.buyButton.onClick.RemoveAllListeners();
                fastHatchUpgradeRow.buyButton.onClick.AddListener(() => metaProgression?.TryBuyFastHatchUpgrade());
            }

            if (beehiveUpgradeRow != null && beehiveUpgradeRow.buyButton != null)
            {
                beehiveUpgradeRow.buyButton.onClick.RemoveAllListeners();
                beehiveUpgradeRow.buyButton.onClick.AddListener(() => metaProgression?.TryBuyBeehiveUpgrade());
            }

            if (thornBarricadeUpgradeRow != null && thornBarricadeUpgradeRow.buyButton != null)
            {
                thornBarricadeUpgradeRow.buyButton.onClick.RemoveAllListeners();
                thornBarricadeUpgradeRow.buyButton.onClick.AddListener(() => metaProgression?.TryBuyThornBarricadeUpgrade());
            }

            if (amberCrystalUpgradeRow != null && amberCrystalUpgradeRow.buyButton != null)
            {
                amberCrystalUpgradeRow.buyButton.onClick.RemoveAllListeners();
                amberCrystalUpgradeRow.buyButton.onClick.AddListener(() => metaProgression?.TryBuyAmberCrystalUpgrade());
            }

            if (windTotemUpgradeRow != null && windTotemUpgradeRow.buyButton != null)
            {
                windTotemUpgradeRow.buyButton.onClick.RemoveAllListeners();
                windTotemUpgradeRow.buyButton.onClick.AddListener(() => metaProgression?.TryBuyWindTotemUpgrade());
            }

            if (eraUpgradeRow != null && eraUpgradeRow.buyButton != null)
            {
                eraUpgradeRow.buyButton.onClick.RemoveAllListeners();
                eraUpgradeRow.buyButton.onClick.AddListener(() => metaProgression?.TryEvolveEra());
            }

            if (soundToggleButton != null)
            {
                soundToggleButton.onClick.RemoveAllListeners();
                soundToggleButton.onClick.AddListener(() => SoundManager.Instance?.ToggleMute());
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

        private void RefreshAll()
        {
            if (metaProgression == null) return;

            if (eraTitleText != null)
            {
                eraTitleText.alignment = TextAlignmentOptions.Center;
                eraTitleText.textWrappingMode = TextWrappingModes.NoWrap;
                eraTitleText.overflowMode = TextOverflowModes.Ellipsis;
                eraTitleText.enableAutoSizing = true;
                eraTitleText.fontSizeMin = 12f;
                eraTitleText.fontSizeMax = 24f;
                eraTitleText.text = TurkishText.ToUpper(metaProgression.CurrentEraName);
            }

            if (amberAmountText != null)
            {
                amberAmountText.text = $"{metaProgression.Amber} KEHRİBAR";
            }

            int stage = metaProgression.CurrentStage;
            if (stageInfoText != null)
            {
                stageInfoText.text = string.Empty;
                stageInfoText.gameObject.SetActive(false);
            }

            if (startStageButtonLabel != null)
            {
                startStageButtonLabel.text = $"BÖLÜM {stage} • SAVAŞ";
            }

            if (treeStatsSummaryText != null)
            {
                treeStatsSummaryText.text = string.Empty;
                treeStatsSummaryText.gameObject.SetActive(false);
            }

            RefreshPerchBirds();
            RefreshHomeSquadSummary();
            RefreshSquadSelection();
            RefreshAviary();
            RefreshCampaignMap();
            RefreshUpgradeRows();
            RefreshSoundToggleIcon(SoundManager.Instance != null && SoundManager.Instance.IsMuted);
        }

        private void RefreshHomeSquadSummary()
        {
            if (metaProgression == null) return;
            IReadOnlyList<string> squad = metaProgression.SelectedSquadBirdIds;

            BirdDataSO bird1 = squad.Count > 0 ? FindBaseBirdData(squad[0]) : null;
            BirdDataSO bird2 = squad.Count > 1 ? FindBaseBirdData(squad[1]) : null;

            if (homeSquadIcon1 != null)
            {
                homeSquadIcon1.gameObject.SetActive(bird1 != null && bird1.Sprite != null);
                if (bird1 != null && bird1.Sprite != null)
                {
                    homeSquadIcon1.sprite = bird1.Sprite;
                    homeSquadIcon1.color = Color.white;
                }
            }

            if (homeSquadIcon2 != null)
            {
                homeSquadIcon2.gameObject.SetActive(bird2 != null && bird2.Sprite != null);
                if (bird2 != null && bird2.Sprite != null)
                {
                    homeSquadIcon2.sprite = bird2.Sprite;
                    homeSquadIcon2.color = Color.white;
                }
            }

            if (homeSquadSummaryText != null)
            {
                if (bird1 != null && bird2 != null)
                {
                    RecipeDataSO recipe = mergeResolver != null ? mergeResolver.FindRecipeByIds(bird1.BirdId, bird2.BirdId) : null;
                    string hybridName = (recipe != null && recipe.ResultBird != null)
                        ? recipe.ResultBird.BirdName
                        : "İkili Takım";
                    homeSquadSummaryText.text = $"{bird1.BirdName} + {bird2.BirdName}\nHibrit: {hybridName}";
                }
                else if (bird1 != null)
                {
                    homeSquadSummaryText.text = $"{bird1.BirdName} (1/2)\n2. Kuşu Seç";
                }
            }
        }

        private void RefreshSquadSelection()
        {
            if (metaProgression == null || squadBirdCards == null || squadBirdCards.Count == 0) return;

            var defs = MetaProgressionManager.BaseBirdProgression;
            IReadOnlyList<string> squad = metaProgression.SelectedSquadBirdIds;

            if (squadHeaderText != null)
            {
                squadHeaderText.text = $"KADRO SEÇİMİ ({squad.Count}/{MetaProgressionManager.MaxSquadBirds} KUŞ)";
            }

            for (int i = 0; i < squadBirdCards.Count; i++)
            {
                SquadBirdCardView card = squadBirdCards[i];
                if (card == null || card.rootObject == null) continue;

                if (i >= defs.Length)
                {
                    card.rootObject.SetActive(false);
                    continue;
                }

                var def = defs[i];
                BirdDataSO data = FindBaseBirdData(def.BirdId);
                bool unlocked = metaProgression.IsBirdUnlocked(def.BirdId);
                int slotNum = metaProgression.GetSquadSlotNumber(def.BirdId);
                bool selected = slotNum > 0;

                card.rootObject.SetActive(true);

                if (card.iconImage != null && data != null)
                {
                    card.iconImage.sprite = data.Sprite;
                    card.iconImage.color = unlocked ? Color.white : new Color(0.22f, 0.20f, 0.20f, 0.72f);
                }

                if (card.nameText != null)
                {
                    card.nameText.text = TurkishText.ToUpper(def.DisplayName);
                    card.nameText.color = unlocked
                        ? new Color32(0x2B, 0x18, 0x10, 0xFF)
                        : new Color(0.32f, 0.30f, 0.30f, 0.90f);
                }

                if (card.roleText != null)
                {
                    card.roleText.text = unlocked ? def.ElementTitle : $"KİLİTLİ ({def.Cost})";
                    card.roleText.color = unlocked
                        ? new Color32(0x52, 0x33, 0x1E, 0xFF)
                        : new Color(0.38f, 0.36f, 0.36f, 0.90f);
                }

                if (card.selectionBadgeText != null)
                {
                    if (selected)
                    {
                        card.selectionBadgeText.text = $"★ SEÇİLİ #{slotNum}";
                        card.selectionBadgeText.color = new Color(0.09f, 0.44f, 0.16f, 1f);
                    }
                    else if (unlocked)
                    {
                        card.selectionBadgeText.text = "AÇIK • SEÇ";
                        card.selectionBadgeText.color = new Color(0.16f, 0.48f, 0.24f, 1f);
                    }
                    else
                    {
                        card.selectionBadgeText.text = "KİLİTLİ";
                        card.selectionBadgeText.color = new Color(0.36f, 0.36f, 0.40f, 1f);
                    }
                }

                if (card.cardBackground != null)
                {
                    if (selected) card.cardBackground.color = new Color(0.84f, 0.97f, 0.85f, 1f);
                    else if (unlocked) card.cardBackground.color = new Color(0.99f, 0.96f, 0.88f, 0.98f);
                    else card.cardBackground.color = new Color(0.68f, 0.68f, 0.71f, 0.86f);
                }

                if (card.selectButton != null)
                {
                    string capturedId = def.BirdId;
                    card.selectButton.onClick.RemoveAllListeners();
                    card.selectButton.interactable = unlocked;
                    if (unlocked)
                    {
                        card.selectButton.onClick.AddListener(() => metaProgression?.TryToggleSquadBird(capturedId));
                    }
                }
            }

            // Update Active Duo Hybrid Recipe Preview
            BirdDataSO b1 = squad.Count > 0 ? FindBaseBirdData(squad[0]) : null;
            BirdDataSO b2 = squad.Count > 1 ? FindBaseBirdData(squad[1]) : null;
            RecipeDataSO activeRecipe = (b1 != null && b2 != null && mergeResolver != null)
                ? mergeResolver.FindRecipeByIds(b1.BirdId, b2.BirdId)
                : null;

            if (activeRecipe != null && activeRecipe.ResultBird != null)
            {
                BirdDataSO hyb = activeRecipe.ResultBird;
                if (squadHybridPreviewIcon != null)
                {
                    squadHybridPreviewIcon.gameObject.SetActive(hyb.Sprite != null);
                    squadHybridPreviewIcon.sprite = hyb.Sprite;
                    squadHybridPreviewIcon.color = Color.white;
                }

                if (squadHybridTitleText != null)
                {
                    squadHybridTitleText.text = $"AKTİF HİBRİT: {TurkishText.ToUpper(hyb.BirdName)}";
                }

                if (squadHybridDescText != null)
                {
                    squadHybridDescText.text = hyb.Description;
                }
            }
            else
            {
                if (squadHybridPreviewIcon != null)
                {
                    squadHybridPreviewIcon.gameObject.SetActive(b1 != null && b1.Sprite != null);
                    if (b1 != null) squadHybridPreviewIcon.sprite = b1.Sprite;
                }

                if (squadHybridTitleText != null)
                {
                    squadHybridTitleText.text = "TEK KUŞ MODU — 2. KUŞ SEÇİN";
                }

                if (squadHybridDescText != null)
                {
                    squadHybridDescText.text = "2 farklı kuş seçerek özel hibrit aç.";
                }
            }
        }

        private void RefreshCampaignMap()
        {
            ApplyCampaignMapSafePadding();
            if (metaProgression == null || campaignNodes == null || campaignNodes.Count == 0) return;

            int maxUnlockedStage = metaProgression.MaxUnlockedStage;
            int totalNodes = campaignNodes.Count;
            if (campaignMapHeaderText != null)
            {
                campaignMapHeaderText.text = $"ORMAN YOL HARİTASI (BÖLÜM {Mathf.Min(maxUnlockedStage, totalNodes)}/{totalNodes})";
            }

            for (int i = 0; i < totalNodes; i++)
            {
                CampaignNodeView node = campaignNodes[i];
                if (node == null || node.rootObject == null) continue;

                int stageNum = i + 1;
                bool unlocked = stageNum <= maxUnlockedStage;
                bool completed = stageNum < maxUnlockedStage;
                bool isCurrent = stageNum == maxUnlockedStage;
                string milestone = WaveManager.GetStageMilestoneBadge(stageNum);
                int amberReward = StageManager.CalculateStageAmberReward(stageNum);

                if (node.stageTitleText != null)
                {
                    node.stageTitleText.text = $"BÖLÜM {stageNum} • {TurkishText.ToUpper(StageManager.GetBiomeName(stageNum))}";
                    node.stageTitleText.color = unlocked
                        ? new Color32(0x2B, 0x18, 0x10, 0xFF)
                        : new Color(0.35f, 0.28f, 0.22f, 0.85f);
                }

                if (node.milestoneBadgeText != null)
                {
                    if (!string.IsNullOrEmpty(milestone))
                    {
                        node.milestoneBadgeText.text = $"★ {milestone}";
                        node.milestoneBadgeText.color = milestone.Contains("BOSS")
                            ? new Color(0.68f, 0.14f, 0.10f, 1f)
                            : new Color32(0x2B, 0x18, 0x10, 0xFF);
                    }
                    else
                    {
                        node.milestoneBadgeText.text = $"+{amberReward} KEHRİBAR • {WaveManager.WavesPerStage} DALGA";
                        node.milestoneBadgeText.color = new Color32(0x2B, 0x18, 0x10, 0xFF);
                    }
                }

                if (node.statusText != null)
                {
                    if (completed)
                    {
                        node.statusText.text = "TEKRAR OYNA";
                        node.statusText.color = new Color(0.14f, 0.44f, 0.16f, 1f);
                    }
                    else if (isCurrent)
                    {
                        node.statusText.text = "▶ OYNA";
                        node.statusText.color = new Color32(0x2B, 0x18, 0x10, 0xFF);
                    }
                    else
                    {
                        node.statusText.text = "KİLİTLİ";
                        node.statusText.color = new Color(0.45f, 0.36f, 0.30f, 1f);
                    }
                }

                if (node.cardBackground != null)
                {
                    if (isCurrent) node.cardBackground.color = Color.white;
                    else if (completed) node.cardBackground.color = new Color(0.95f, 0.99f, 0.94f, 1f);
                    else node.cardBackground.color = new Color(0.76f, 0.72f, 0.66f, 0.92f);
                }

                if (node.nodeButton != null)
                {
                    int capturedStage = stageNum;
                    node.nodeButton.onClick.RemoveAllListeners();
                    node.nodeButton.interactable = unlocked;
                    if (unlocked)
                    {
                        node.nodeButton.onClick.AddListener(() => stageManager?.StartStage(capturedStage));
                    }
                }
            }

            if (campaignMapScrollRect != null)
            {
                float norm = 1f - Mathf.Clamp01((maxUnlockedStage - 1f) / Mathf.Max(1f, totalNodes - 1f));
                campaignMapScrollRect.verticalNormalizedPosition = norm;
            }
        }

        private void RefreshPerchBirds()
        {
            if (perchBirdIcons == null || perchBirdIcons.Count == 0 || metaProgression == null) return;

            var defs = MetaProgressionManager.BaseBirdProgression;
            for (int i = 0; i < perchBirdIcons.Count; i++)
            {
                Image img = perchBirdIcons[i];
                if (img == null) continue;

                if (i >= defs.Length)
                {
                    img.gameObject.SetActive(false);
                    continue;
                }

                BirdDataSO data = FindBaseBirdData(defs[i].BirdId);
                bool unlocked = metaProgression.IsBirdUnlocked(defs[i].BirdId);

                // Only unlocked birds perch lively on the Sacred Oak branches & wooden shelves!
                bool show = unlocked && data != null && data.Sprite != null;
                img.gameObject.SetActive(show);
                if (show)
                {
                    img.sprite = data.Sprite;
                    img.color = Color.white;

                    ProceduralAnimationController anim = img.GetComponent<ProceduralAnimationController>();
                    if (anim == null)
                    {
                        anim = img.gameObject.AddComponent<ProceduralAnimationController>();
                        anim.ConfigureStandalone(AnimClip6Id.BirdIdle, 1.35f + i * 0.14f, i * 0.45f, uiPixelsScale: 24f, unscaled: true);
                    }
                    else
                    {
                        anim.SetAnimationEnabled(true);
                    }
                }
            }
        }

        private void RefreshAviary()
        {
            if (metaProgression == null || aviaryEntries == null || aviaryEntries.Count == 0) return;

            var defs = MetaProgressionManager.BaseBirdProgression;
            if (aviaryHeaderText != null)
            {
                aviaryHeaderText.text = $"KUTSAL KUŞHANE ({metaProgression.UnlockedBaseBirdCount}/{defs.Length})";
            }

            for (int i = 0; i < aviaryEntries.Count; i++)
            {
                AviaryEntryView view = aviaryEntries[i];
                if (view == null || view.rootObject == null) continue;

                if (i >= defs.Length)
                {
                    view.rootObject.SetActive(false);
                    continue;
                }

                var def = defs[i];
                BirdDataSO birdData = FindBaseBirdData(def.BirdId);
                bool unlocked = metaProgression.IsBirdUnlocked(def.BirdId);
                bool isNext = metaProgression.IsNextSequentialUnlock(def.BirdId);
                bool canAfford = metaProgression.CanUnlockBird(def.BirdId);

                view.rootObject.SetActive(true);

                Image cardBg = view.cardBackground != null ? view.cardBackground : view.rootObject.GetComponent<Image>();
                if (cardBg != null)
                {
                    if (unlocked)
                    {
                        cardBg.color = new Color(0.90f, 0.98f, 0.91f, 1f);
                    }
                    else if (canAfford)
                    {
                        cardBg.color = new Color(1.00f, 0.96f, 0.84f, 1f);
                    }
                    else
                    {
                        cardBg.color = new Color(0.73f, 0.72f, 0.72f, 0.90f);
                    }
                }

                if (view.iconImage != null && birdData != null)
                {
                    view.iconImage.sprite = birdData.Sprite;
                    view.iconImage.color = unlocked
                        ? Color.white
                        : (canAfford
                            ? new Color(0.82f, 0.78f, 0.72f, 0.96f)
                            : (isNext ? new Color(0.45f, 0.44f, 0.45f, 0.88f) : new Color(0.22f, 0.21f, 0.23f, 0.80f)));
                }

                if (view.titleText != null)
                {
                    string upperName = TurkishText.ToUpper(def.DisplayName);
                    view.titleText.text = unlocked
                        ? $"{upperName} ({def.ElementTitle})"
                        : $"{upperName} — KİLİTLİ";
                    view.titleText.color = unlocked
                        ? new Color(0.10f, 0.36f, 0.16f, 1f)
                        : (canAfford ? new Color32(0x2B, 0x18, 0x10, 0xFF) : new Color(0.32f, 0.31f, 0.33f, 0.92f));
                }

                if (view.abilityText != null)
                {
                    view.abilityText.text = def.ShortAbilityText;
                    view.abilityText.color = unlocked
                        ? new Color(0.22f, 0.34f, 0.22f, 1f)
                        : (canAfford ? new Color32(0x52, 0x33, 0x1E, 0xFF) : new Color(0.36f, 0.35f, 0.37f, 0.88f));
                }

                Image btnImg = view.unlockButtonImage != null
                    ? view.unlockButtonImage
                    : (view.unlockButton != null ? view.unlockButton.GetComponent<Image>() : null);

                if (view.unlockButton != null)
                {
                    string capturedBirdId = def.BirdId;
                    view.unlockButton.onClick.RemoveAllListeners();
                    view.unlockButton.onClick.AddListener(() => metaProgression?.TryUnlockBird(capturedBirdId));
                    view.unlockButton.interactable = !unlocked && canAfford;

                    ColorBlock cb = view.unlockButton.colors;
                    cb.disabledColor = Color.white;
                    view.unlockButton.colors = cb;
                }

                if (btnImg != null)
                {
                    if (unlocked)
                    {
                        btnImg.color = new Color(0.20f, 0.62f, 0.30f, 1f);
                    }
                    else if (canAfford)
                    {
                        btnImg.color = new Color(0.96f, 0.72f, 0.20f, 1f);
                    }
                    else
                    {
                        btnImg.color = new Color(0.42f, 0.44f, 0.49f, 0.96f);
                    }
                }

                if (view.unlockButtonLabel != null)
                {
                    if (unlocked)
                    {
                        view.unlockButtonLabel.text = "AÇIK";
                        view.unlockButtonLabel.color = Color.white;
                    }
                    else if (isNext)
                    {
                        view.unlockButtonLabel.text = canAfford ? $"AÇ ({def.Cost})" : $"{def.Cost} KEHRİBAR";
                        view.unlockButtonLabel.color = canAfford
                            ? new Color32(0x2B, 0x18, 0x10, 0xFF)
                            : new Color(0.92f, 0.93f, 0.96f, 1f);
                    }
                    else
                    {
                        view.unlockButtonLabel.text = $"KİLİTLİ\n({def.Cost})";
                        view.unlockButtonLabel.color = new Color(0.88f, 0.89f, 0.93f, 1f);
                    }
                }
            }
        }

        private void RefreshUpgradeRows()
        {
            ApplyAllUpgradeRowSafePadding();
            if (metaProgression == null) return;

            int amber = metaProgression.Amber;

            if (trunkUpgradeRow != null)
            {
                int lvl = metaProgression.TreeTrunkLevel;
                int max = MetaProgressionManager.MaxTreeTrunkLevel;
                bool isMax = lvl >= max;
                int cost = metaProgression.TrunkUpgradeCost;
                if (trunkUpgradeRow.titleText != null) trunkUpgradeRow.titleText.text = $"YUVA GÖVDESİ Lv.{lvl}/{max}";
                if (trunkUpgradeRow.detailText != null) trunkUpgradeRow.detailText.text = "+25 MAKS CAN";
                if (trunkUpgradeRow.buyButton != null) trunkUpgradeRow.buyButton.interactable = !isMax && amber >= cost;
                if (trunkUpgradeRow.buyButtonLabel != null) trunkUpgradeRow.buyButtonLabel.text = isMax ? "MAKS" : $"{cost} KEHRİBAR";
            }

            if (fastHatchUpgradeRow != null)
            {
                int lvl = metaProgression.FastHatchLevel;
                int max = MetaProgressionManager.MaxFastHatchLevel;
                bool isMax = lvl >= max;
                int cost = metaProgression.FastHatchUpgradeCost;
                if (fastHatchUpgradeRow.titleText != null) fastHatchUpgradeRow.titleText.text = $"HIZLI KULUÇKA Lv.{lvl}/{max}";
                if (fastHatchUpgradeRow.detailText != null)
                {
                    fastHatchUpgradeRow.detailText.text = lvl >= 2
                        ? "+%8 KULUÇKA DOLUM HIZI"
                        : "+10 BAŞ. ENERJİ & +%8 DOLUM";
                }
                if (fastHatchUpgradeRow.buyButton != null) fastHatchUpgradeRow.buyButton.interactable = !isMax && amber >= cost;
                if (fastHatchUpgradeRow.buyButtonLabel != null) fastHatchUpgradeRow.buyButtonLabel.text = isMax ? "MAKS" : $"{cost} KEHRİBAR";
            }

            if (beehiveUpgradeRow != null)
            {
                int lvl = metaProgression.BeehiveLevel;
                int max = MetaProgressionManager.MaxBeehiveLevel;
                bool isMax = lvl >= max;
                int cost = metaProgression.BeehiveUpgradeCost;
                if (beehiveUpgradeRow.titleText != null) beehiveUpgradeRow.titleText.text = $"OTOMATİK ARI KOVANI Lv.{lvl}/{max}";
                if (beehiveUpgradeRow.detailText != null)
                {
                    beehiveUpgradeRow.detailText.text = lvl == 0
                        ? "3.5 SN'DE ARI SÜRÜSÜ ATEŞLER"
                        : $"{BaseDefenseController.GetBeehiveInterval(lvl):0.0} SN • {24 + (lvl - 1) * 14} VIZZ HASAR";
                }

                if (beehiveUpgradeRow.buyButton != null) beehiveUpgradeRow.buyButton.interactable = !isMax && amber >= cost;
                if (beehiveUpgradeRow.buyButtonLabel != null) beehiveUpgradeRow.buyButtonLabel.text = isMax ? "MAKS" : $"{cost} KEHRİBAR";
            }

            if (thornBarricadeUpgradeRow != null)
            {
                int lvl = metaProgression.ThornBarricadeLevel;
                int max = MetaProgressionManager.MaxThornBarricadeLevel;
                bool isMax = lvl >= max;
                int cost = metaProgression.ThornBarricadeUpgradeCost;
                if (thornBarricadeUpgradeRow.titleText != null) thornBarricadeUpgradeRow.titleText.text = $"DİKENLİ KÖK BARİKATI Lv.{lvl}/{max}";
                if (thornBarricadeUpgradeRow.detailText != null)
                {
                    int hits = BaseDefenseController.GetMaxBarricadeHits(lvl);
                    thornBarricadeUpgradeRow.detailText.text = lvl == 0
                        ? "İLK DARBELERİ EMER + DİKEN HASARI"
                        : $"İLK {hits} DARBE • {36 + (lvl - 1) * 22} DİKEN";
                }

                if (thornBarricadeUpgradeRow.buyButton != null) thornBarricadeUpgradeRow.buyButton.interactable = !isMax && amber >= cost;
                if (thornBarricadeUpgradeRow.buyButtonLabel != null) thornBarricadeUpgradeRow.buyButtonLabel.text = isMax ? "MAKS" : $"{cost} KEHRİBAR";
            }

            if (amberCrystalUpgradeRow != null)
            {
                int lvl = metaProgression.AmberCrystalLevel;
                int max = MetaProgressionManager.MaxAmberCrystalLevel;
                bool isMax = lvl >= max;
                int cost = metaProgression.AmberCrystalUpgradeCost;
                if (amberCrystalUpgradeRow.titleText != null) amberCrystalUpgradeRow.titleText.text = $"KEHRİBAR KRİSTAL KULESİ Lv.{lvl}/{max}";
                if (amberCrystalUpgradeRow.detailText != null)
                {
                    amberCrystalUpgradeRow.detailText.text = lvl == 0
                        ? "6 SN'DE EN GÜÇLÜYE IŞIN +1 XP TÜYÜ"
                        : $"{BaseDefenseController.GetCrystalInterval(lvl):0.0} SN • {36 + (lvl - 1) * 22} HASAR +1 XP";
                }

                if (amberCrystalUpgradeRow.buyButton != null) amberCrystalUpgradeRow.buyButton.interactable = !isMax && amber >= cost;
                if (amberCrystalUpgradeRow.buyButtonLabel != null) amberCrystalUpgradeRow.buyButtonLabel.text = isMax ? "MAKS" : $"{cost} KEHRİBAR";
            }

            if (windTotemUpgradeRow != null)
            {
                int lvl = metaProgression.WindTotemLevel;
                int max = MetaProgressionManager.MaxWindTotemLevel;
                bool isMax = lvl >= max;
                int cost = metaProgression.WindTotemUpgradeCost;
                int bonusPct = Mathf.RoundToInt(metaProgression.WindTotemAttackSpeedBonus * 100f);
                if (windTotemUpgradeRow.titleText != null) windTotemUpgradeRow.titleText.text = $"RÜZGÂR TOTEMİ Lv.{lvl}/{max}";
                if (windTotemUpgradeRow.detailText != null)
                {
                    windTotemUpgradeRow.detailText.text = lvl == 0
                        ? "TÜM KUŞLARA KALICI +%5 SALDIRI HIZI"
                        : $"AKTİF: +%{bonusPct} HIZ (+%5 / SV)";
                }

                if (windTotemUpgradeRow.buyButton != null) windTotemUpgradeRow.buyButton.interactable = !isMax && amber >= cost;
                if (windTotemUpgradeRow.buyButtonLabel != null) windTotemUpgradeRow.buyButtonLabel.text = isMax ? "MAKS" : $"{cost} KEHRİBAR";
            }

            if (eraUpgradeRow != null)
            {
                if (!metaProgression.CanEvolveEra)
                {
                    if (eraUpgradeRow.titleText != null) eraUpgradeRow.titleText.text = "SON ÇAĞ AKTİF";
                    if (eraUpgradeRow.detailText != null) eraUpgradeRow.detailText.text = $"+%{Mathf.RoundToInt(metaProgression.EraStartingDamageBonus * 100f)} TABAN KUŞ HASARI";
                    if (eraUpgradeRow.buyButton != null) eraUpgradeRow.buyButton.interactable = false;
                    if (eraUpgradeRow.buyButtonLabel != null) eraUpgradeRow.buyButtonLabel.text = "MAKS";
                }
                else
                {
                    int cost = metaProgression.NextEraCost;
                    int req = metaProgression.NextEraRequiredLevels;
                    int curTotal = metaProgression.TotalTreeUpgradeLevels;
                    bool meetsReq = metaProgression.MeetsEraLevelRequirement;

                    if (eraUpgradeRow.titleText != null) eraUpgradeRow.titleText.text = "ÇAĞ ATLAMA";
                    if (eraUpgradeRow.detailText != null)
                    {
                        eraUpgradeRow.detailText.text = meetsReq
                            ? "YENİ ÇAĞ + %12 KALICI HASAR"
                            : $"KİLİTLİ ({curTotal}/{req} SEVİYE)";
                    }

                    if (eraUpgradeRow.buyButton != null) eraUpgradeRow.buyButton.interactable = meetsReq && amber >= cost;
                    if (eraUpgradeRow.buyButtonLabel != null) eraUpgradeRow.buyButtonLabel.text = meetsReq ? $"{cost} KEHRİBAR" : $"KİLİTLİ {curTotal}/{req}";
                }
            }
        }

        private void ApplyAllUpgradeRowSafePadding()
        {
            if (upgradeViewRoot != null)
            {
                Transform scrollTransform = upgradeViewRoot.transform.Find("UpgradesScrollView");
                if (scrollTransform != null)
                {
                    RectTransform scrollRect = scrollTransform.GetComponent<RectTransform>();
                    if (scrollRect != null)
                    {
                        scrollRect.anchorMin = new Vector2(0.055f, 0.135f);
                        scrollRect.anchorMax = new Vector2(0.945f, 0.880f);
                        scrollRect.offsetMin = Vector2.zero;
                        scrollRect.offsetMax = Vector2.zero;
                    }

                    VerticalLayoutGroup vlg = scrollTransform.GetComponentInChildren<VerticalLayoutGroup>(true);
                    if (vlg != null)
                    {
                        vlg.padding = new RectOffset(22, 22, 18, 18);
                        vlg.spacing = 14f;
                    }
                }
            }

            ApplyUpgradeRowSafePadding(trunkUpgradeRow);
            ApplyUpgradeRowSafePadding(fastHatchUpgradeRow);
            ApplyUpgradeRowSafePadding(beehiveUpgradeRow);
            ApplyUpgradeRowSafePadding(thornBarricadeUpgradeRow);
            ApplyUpgradeRowSafePadding(amberCrystalUpgradeRow);
            ApplyUpgradeRowSafePadding(windTotemUpgradeRow);
            ApplyUpgradeRowSafePadding(eraUpgradeRow);
        }

        private void ApplyCampaignMapSafePadding()
        {
            if (campaignMapHeaderText != null)
            {
                campaignMapHeaderText.textWrappingMode = TextWrappingModes.NoWrap;
                campaignMapHeaderText.overflowMode = TextOverflowModes.Ellipsis;
                campaignMapHeaderText.enableAutoSizing = true;
                campaignMapHeaderText.fontSizeMin = 20f;
                campaignMapHeaderText.fontSizeMax = 40f;
                campaignMapHeaderText.margin = new Vector4(10f, 4f, 10f, 4f);
                RectTransform headerRect = campaignMapHeaderText.rectTransform;
                headerRect.anchorMin = new Vector2(0.08f, 0.875f);
                headerRect.anchorMax = new Vector2(0.92f, 0.955f);
                headerRect.offsetMin = Vector2.zero;
                headerRect.offsetMax = Vector2.zero;
            }

            if (campaignMapViewRoot != null)
            {
                Transform scrollTransform = campaignMapViewRoot.transform.Find("CampaignMapScrollView");
                if (scrollTransform != null)
                {
                    RectTransform scrollRect = scrollTransform.GetComponent<RectTransform>();
                    if (scrollRect != null)
                    {
                        scrollRect.anchorMin = new Vector2(0.055f, 0.135f);
                        scrollRect.anchorMax = new Vector2(0.945f, 0.865f);
                        scrollRect.offsetMin = Vector2.zero;
                        scrollRect.offsetMax = Vector2.zero;
                    }

                    VerticalLayoutGroup vlg = scrollTransform.GetComponentInChildren<VerticalLayoutGroup>(true);
                    if (vlg != null)
                    {
                        vlg.padding = new RectOffset(22, 22, 16, 16);
                    }
                }
            }

            if (campaignNodes == null) return;

            for (int i = 0; i < campaignNodes.Count; i++)
            {
                CampaignNodeView node = campaignNodes[i];
                if (node == null) continue;

                if (node.stageTitleText != null)
                {
                    node.stageTitleText.textWrappingMode = TextWrappingModes.NoWrap;
                    node.stageTitleText.overflowMode = TextOverflowModes.Ellipsis;
                    node.stageTitleText.enableAutoSizing = true;
                    node.stageTitleText.fontSizeMin = 16f;
                    node.stageTitleText.fontSizeMax = 32f;
                    node.stageTitleText.margin = new Vector4(6f, 2f, 6f, 2f);
                    RectTransform stRect = node.stageTitleText.rectTransform;
                    stRect.anchorMin = new Vector2(0.08f, 0.52f);
                    stRect.anchorMax = new Vector2(0.67f, 0.88f);
                    stRect.offsetMin = Vector2.zero;
                    stRect.offsetMax = Vector2.zero;
                }

                if (node.milestoneBadgeText != null)
                {
                    node.milestoneBadgeText.textWrappingMode = TextWrappingModes.NoWrap;
                    node.milestoneBadgeText.overflowMode = TextOverflowModes.Ellipsis;
                    node.milestoneBadgeText.enableAutoSizing = true;
                    node.milestoneBadgeText.fontSizeMin = 14f;
                    node.milestoneBadgeText.fontSizeMax = 24f;
                    node.milestoneBadgeText.margin = new Vector4(6f, 2f, 6f, 2f);
                    RectTransform msRect = node.milestoneBadgeText.rectTransform;
                    msRect.anchorMin = new Vector2(0.08f, 0.13f);
                    msRect.anchorMax = new Vector2(0.67f, 0.49f);
                    msRect.offsetMin = Vector2.zero;
                    msRect.offsetMax = Vector2.zero;
                }

                if (node.statusText != null)
                {
                    node.statusText.textWrappingMode = TextWrappingModes.NoWrap;
                    node.statusText.overflowMode = TextOverflowModes.Ellipsis;
                    node.statusText.enableAutoSizing = true;
                    node.statusText.fontSizeMin = 15f;
                    node.statusText.fontSizeMax = 26f;
                    node.statusText.margin = new Vector4(4f, 2f, 6f, 2f);
                    RectTransform statusRect = node.statusText.rectTransform;
                    statusRect.anchorMin = new Vector2(0.68f, 0.16f);
                    statusRect.anchorMax = new Vector2(0.92f, 0.84f);
                    statusRect.offsetMin = Vector2.zero;
                    statusRect.offsetMax = Vector2.zero;
                }
            }
        }

        private static void ApplyUpgradeRowSafePadding(UpgradeRowView row)
        {
            if (row == null) return;

            if (row.titleText != null)
            {
                row.titleText.enableAutoSizing = true;
                row.titleText.fontSizeMin = 16f;
                row.titleText.fontSizeMax = 32f;
                row.titleText.margin = new Vector4(10f, 4f, 10f, 4f);
                RectTransform titleRect = row.titleText.rectTransform;
                titleRect.anchorMin = new Vector2(0f, 0.52f);
                titleRect.anchorMax = new Vector2(1f, 0.86f);
                titleRect.offsetMin = new Vector2(44f, 0f);
                titleRect.offsetMax = new Vector2(-316f, 0f);
            }

            if (row.detailText != null)
            {
                row.detailText.enableAutoSizing = true;
                row.detailText.fontSizeMin = 14f;
                row.detailText.fontSizeMax = 26f;
                row.detailText.margin = new Vector4(10f, 4f, 10f, 4f);
                RectTransform detailRect = row.detailText.rectTransform;
                detailRect.anchorMin = new Vector2(0f, 0.16f);
                detailRect.anchorMax = new Vector2(1f, 0.50f);
                detailRect.offsetMin = new Vector2(44f, 0f);
                detailRect.offsetMax = new Vector2(-316f, 0f);
            }

            if (row.buyButton != null)
            {
                RectTransform btnRect = row.buyButton.GetComponent<RectTransform>();
                if (btnRect != null)
                {
                    btnRect.anchorMin = new Vector2(1f, 0.18f);
                    btnRect.anchorMax = new Vector2(1f, 0.82f);
                    btnRect.pivot = new Vector2(1f, 0.5f);
                    btnRect.sizeDelta = new Vector2(262f, 0f);
                    btnRect.anchoredPosition = new Vector2(-36f, 0f);
                }
            }

            if (row.buyButtonLabel != null)
            {
                row.buyButtonLabel.textWrappingMode = TextWrappingModes.NoWrap;
                row.buyButtonLabel.overflowMode = TextOverflowModes.Ellipsis;
                row.buyButtonLabel.enableAutoSizing = true;
                row.buyButtonLabel.fontSizeMin = 16f;
                row.buyButtonLabel.fontSizeMax = 30f;
                row.buyButtonLabel.margin = new Vector4(18f, 10f, 18f, 10f);
                RectTransform labelRect = row.buyButtonLabel.rectTransform;
                labelRect.anchorMin = Vector2.zero;
                labelRect.anchorMax = Vector2.one;
                labelRect.offsetMin = new Vector2(12f, 8f);
                labelRect.offsetMax = new Vector2(-12f, -8f);
            }
        }

        private BirdDataSO FindBaseBirdData(string birdId)
        {
            if (gridManager == null || gridManager.BaseBirds == null) return null;
            for (int i = 0; i < gridManager.BaseBirds.Count; i++)
            {
                BirdDataSO b = gridManager.BaseBirds[i];
                if (b != null && string.Equals(b.BirdId, birdId, StringComparison.OrdinalIgnoreCase))
                {
                    return b;
                }
            }

            return null;
        }

        private static string GetElementLabel(BirdElement element)
        {
            switch (element)
            {
                case BirdElement.Fire: return "Ateş";
                case BirdElement.Ice: return "Buz";
                case BirdElement.Lightning: return "Yıldırım";
                case BirdElement.Earth: return "Toprak";
                case BirdElement.Venom: return "Zehir";
                case BirdElement.Solar: return "Işık";
                default: return "Hibrit";
            }
        }

        private void EnsureCanvasGroup()
        {
            if (panelRoot == null) panelRoot = gameObject;
            if (canvasGroup == null && panelRoot != null)
            {
                canvasGroup = panelRoot.GetComponent<CanvasGroup>();
                if (canvasGroup == null)
                {
                    canvasGroup = panelRoot.AddComponent<CanvasGroup>();
                }
            }
        }
    }
}
