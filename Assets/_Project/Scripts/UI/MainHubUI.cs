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

        private Button _languageToggleButton;
        private TextMeshProUGUI _languageToggleLabel;

        public Button OpenAviaryButton => openAviaryButton;
        public Button OpenUpgradesButton => openUpgradesButton;
        public Button OpenSquadSelectButton => openSquadSelectButton;
        public bool IsHomeViewActive =>
            panelRoot != null
            && panelRoot.activeInHierarchy
            && homeViewRoot != null
            && homeViewRoot.activeInHierarchy;

        public event Action OnAviaryOpened;
        public event Action OnUpgradesOpened;
        public event Action OnSquadOpened;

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
            EnsureLanguageToggleButton();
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
            LocalizationManager.OnLanguageChanged += HandleLanguageChanged;
            RefreshSoundToggleIcon(SoundManager.Instance != null && SoundManager.Instance.IsMuted);
            RefreshAll();
        }

        private void OnDisable()
        {
            GameEvents.OnMetaProgressChanged -= RefreshAll;
            SoundManager.OnMuteStateChanged -= HandleMuteStateChanged;
            LocalizationManager.OnLanguageChanged -= HandleLanguageChanged;
        }

        private void HandleLanguageChanged(GameLanguage _)
        {
            RefreshAll();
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
            OnSquadOpened?.Invoke();
        }

        private void ShowAviaryView()
        {
            if (homeViewRoot != null) homeViewRoot.SetActive(false);
            if (squadSelectViewRoot != null) squadSelectViewRoot.SetActive(false);
            if (aviaryViewRoot != null) aviaryViewRoot.SetActive(true);
            if (campaignMapViewRoot != null) campaignMapViewRoot.SetActive(false);
            if (upgradeViewRoot != null) upgradeViewRoot.SetActive(false);
            RefreshAviary();
            OnAviaryOpened?.Invoke();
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
            OnUpgradesOpened?.Invoke();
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

            if (_languageToggleButton != null)
            {
                _languageToggleButton.onClick.RemoveAllListeners();
                _languageToggleButton.onClick.AddListener(() =>
                {
                    SoundManager.PlayButtonClick();
                    LocalizationManager.ToggleLanguage();
                });
            }
        }

        private void EnsureLanguageToggleButton()
        {
            if (_languageToggleButton != null || soundToggleButton == null) return;

            Transform topBar = soundToggleButton.transform.parent;
            if (topBar == null) return;

            Transform existing = topBar.Find("HubLanguageToggleButton");
            if (existing != null)
            {
                _languageToggleButton = existing.GetComponent<Button>();
                _languageToggleLabel = existing.GetComponentInChildren<TextMeshProUGUI>(true);
                return;
            }

            // Slightly narrow AmberGoldBadge so EN/TR sits cleanly beside HubSoundToggleButton with zero overlap
            Transform amberBadge = topBar.Find("AmberGoldBadge");
            if (amberBadge != null)
            {
                RectTransform amberRect = amberBadge.GetComponent<RectTransform>();
                if (amberRect != null)
                {
                    amberRect.anchorMin = new Vector2(0.555f, 0.14f);
                    amberRect.anchorMax = new Vector2(0.775f, 0.86f);
                    amberRect.offsetMin = Vector2.zero;
                    amberRect.offsetMax = Vector2.zero;
                }
            }

            RectTransform soundRect = soundToggleButton.GetComponent<RectTransform>();
            if (soundRect != null)
            {
                soundRect.anchorMin = new Vector2(0.880f, 0.14f);
                soundRect.anchorMax = new Vector2(0.975f, 0.86f);
                soundRect.offsetMin = Vector2.zero;
                soundRect.offsetMax = Vector2.zero;
            }

            GameObject langObj = new GameObject("HubLanguageToggleButton", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            langObj.transform.SetParent(topBar, false);

            RectTransform langRect = langObj.GetComponent<RectTransform>();
            langRect.anchorMin = new Vector2(0.785f, 0.14f);
            langRect.anchorMax = new Vector2(0.872f, 0.86f);
            langRect.offsetMin = Vector2.zero;
            langRect.offsetMax = Vector2.zero;

            Image bg = langObj.GetComponent<Image>();
            Image refImg = soundToggleButton.GetComponent<Image>();
            if (refImg != null)
            {
                bg.sprite = refImg.sprite;
                bg.type = refImg.type;
                bg.color = Color.white;
            }

            _languageToggleButton = langObj.GetComponent<Button>();
            _languageToggleButton.targetGraphic = bg;

            GameObject lblObj = new GameObject("Label", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            lblObj.transform.SetParent(langObj.transform, false);
            RectTransform lblRect = lblObj.GetComponent<RectTransform>();
            lblRect.anchorMin = Vector2.zero;
            lblRect.anchorMax = Vector2.one;
            lblRect.offsetMin = Vector2.zero;
            lblRect.offsetMax = Vector2.zero;

            _languageToggleLabel = lblObj.GetComponent<TextMeshProUGUI>();
            if (amberAmountText != null)
            {
                _languageToggleLabel.font = amberAmountText.font;
                _languageToggleLabel.fontSharedMaterial = amberAmountText.fontSharedMaterial;
            }
            _languageToggleLabel.text = LocalizationManager.ShortCode;
            _languageToggleLabel.fontStyle = FontStyles.Bold;
            _languageToggleLabel.alignment = TextAlignmentOptions.Center;
            _languageToggleLabel.color = new Color32(0x2B, 0x18, 0x10, 0xFF);
            _languageToggleLabel.textWrappingMode = TextWrappingModes.NoWrap;
            _languageToggleLabel.enableAutoSizing = true;
            _languageToggleLabel.fontSizeMin = 12f;
            _languageToggleLabel.fontSizeMax = 24f;
            _languageToggleLabel.margin = new Vector4(4f, 2f, 4f, 2f);
            _languageToggleLabel.raycastTarget = false;
        }

        private static void SetButtonLabel(Button btn, string text)
        {
            if (btn == null) return;
            TextMeshProUGUI lbl = btn.GetComponentInChildren<TextMeshProUGUI>(true);
            if (lbl != null)
            {
                lbl.text = text;
            }
        }

        private void RefreshStaticLabels()
        {
            if (_languageToggleLabel != null)
            {
                _languageToggleLabel.text = LocalizationManager.ShortCode;
            }

            SetButtonLabel(openSquadSelectButton, Loc.T("KADRO", "SQUAD"));
            SetButtonLabel(openAviaryButton, Loc.T("KUŞHANE", "AVIARY"));
            SetButtonLabel(openCampaignMapButton, Loc.T("YOL HARİTASI", "ROAD MAP"));
            SetButtonLabel(openUpgradesButton, Loc.T("AĞACI GELİŞTİR", "UPGRADE TREE"));
            SetButtonLabel(squadStartBattleButton, Loc.T("SAVAŞ", "BATTLE"));
            SetButtonLabel(closeSquadSelectButton, Loc.T("GERİ DÖN", "BACK"));
            SetButtonLabel(closeAviaryButton, Loc.T("GERİ DÖN", "BACK"));
            SetButtonLabel(closeCampaignMapButton, Loc.T("GERİ DÖN", "BACK"));
            SetButtonLabel(closeUpgradesButton, Loc.T("GERİ DÖN", "BACK"));

            if (upgradeViewRoot != null)
            {
                Transform headerT = upgradeViewRoot.transform.Find("UpgradeHeader");
                if (headerT == null) headerT = upgradeViewRoot.transform.Find("UpgradesHeader");
                if (headerT != null)
                {
                    TextMeshProUGUI headerLbl = headerT.GetComponentInChildren<TextMeshProUGUI>(true);
                    if (headerLbl != null) headerLbl.text = Loc.T("AĞACI GELİŞTİR", "UPGRADE TREE");
                }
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
            EnsureLanguageToggleButton();
            RefreshStaticLabels();
            if (metaProgression == null) return;

            if (eraTitleText != null)
            {
                eraTitleText.alignment = TextAlignmentOptions.Center;
                eraTitleText.textWrappingMode = TextWrappingModes.NoWrap;
                eraTitleText.overflowMode = TextOverflowModes.Ellipsis;
                eraTitleText.enableAutoSizing = true;
                eraTitleText.fontSizeMin = 12f;
                eraTitleText.fontSizeMax = 24f;
                eraTitleText.text = Loc.Upper(Loc.GetEraName(metaProgression.EraIndex));
            }

            if (amberAmountText != null)
            {
                amberAmountText.text = $"{metaProgression.Amber} {Loc.T("KEHRİBAR", "AMBER")}";
            }

            int stage = metaProgression.CurrentStage;
            if (stageInfoText != null)
            {
                stageInfoText.text = string.Empty;
                stageInfoText.gameObject.SetActive(false);
            }

            if (startStageButtonLabel != null)
            {
                startStageButtonLabel.text = Loc.T($"BÖLÜM {stage} • SAVAŞ", $"STAGE {stage} • BATTLE");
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
                        ? Loc.GetBirdName(recipe.ResultBird)
                        : Loc.T("İkili Takım", "Duo Squad");
                    homeSquadSummaryText.text = $"{Loc.GetBirdName(bird1)} + {Loc.GetBirdName(bird2)}\n{Loc.T("Hibrit", "Hybrid")}: {hybridName}";
                }
                else if (bird1 != null)
                {
                    homeSquadSummaryText.text = $"{Loc.GetBirdName(bird1)} (1/2)\n{Loc.T("2. Kuşu Seç", "Pick 2nd Bird")}";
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
                squadHeaderText.text = Loc.T(
                    $"KADRO SEÇİMİ ({squad.Count}/{MetaProgressionManager.MaxSquadBirds} KUŞ)",
                    $"SQUAD LOADOUT ({squad.Count}/{MetaProgressionManager.MaxSquadBirds} BIRDS)");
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
                    card.nameText.text = Loc.Upper(Loc.GetBirdNameById(def.BirdId, def.DisplayName));
                    card.nameText.color = unlocked
                        ? new Color32(0x2B, 0x18, 0x10, 0xFF)
                        : new Color(0.32f, 0.30f, 0.30f, 0.90f);
                }

                if (card.roleText != null)
                {
                    card.roleText.text = unlocked
                        ? Loc.GetElementTitle(def.ElementTitle)
                        : $"{Loc.T("KİLİTLİ", "LOCKED")} ({def.Cost})";
                    card.roleText.color = unlocked
                        ? new Color32(0x52, 0x33, 0x1E, 0xFF)
                        : new Color(0.38f, 0.36f, 0.36f, 0.90f);
                }

                if (card.selectionBadgeText != null)
                {
                    if (selected)
                    {
                        card.selectionBadgeText.text = Loc.T($"★ SEÇİLİ #{slotNum}", $"★ SELECTED #{slotNum}");
                        card.selectionBadgeText.color = new Color(0.09f, 0.44f, 0.16f, 1f);
                    }
                    else if (unlocked)
                    {
                        card.selectionBadgeText.text = Loc.T("AÇIK • SEÇ", "OPEN • PICK");
                        card.selectionBadgeText.color = new Color(0.16f, 0.48f, 0.24f, 1f);
                    }
                    else
                    {
                        card.selectionBadgeText.text = Loc.T("KİLİTLİ", "LOCKED");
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
                    squadHybridTitleText.text = $"{Loc.T("AKTİF HİBRİT", "ACTIVE HYBRID")}: {Loc.Upper(Loc.GetBirdName(hyb))}";
                }

                if (squadHybridDescText != null)
                {
                    squadHybridDescText.text = Loc.GetBirdDescription(hyb);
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
                    squadHybridTitleText.text = Loc.T("TEK KUŞ MODU — 2. KUŞ SEÇİN", "SOLO MODE — PICK 2ND BIRD");
                }

                if (squadHybridDescText != null)
                {
                    squadHybridDescText.text = Loc.T("2 farklı kuş seçerek özel hibrit aç.", "Pick 2 different birds to unlock a unique hybrid.");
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
                campaignMapHeaderText.text = Loc.T(
                    $"ORMAN YOL HARİTASI (BÖLÜM {Mathf.Min(maxUnlockedStage, totalNodes)}/{totalNodes})",
                    $"FOREST ROAD MAP (STAGE {Mathf.Min(maxUnlockedStage, totalNodes)}/{totalNodes})");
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
                    node.stageTitleText.text = $"{Loc.T("BÖLÜM", "STAGE")} {stageNum} • {Loc.Upper(StageManager.GetBiomeName(stageNum))}";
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
                        node.milestoneBadgeText.text = $"+{amberReward} {Loc.T("KEHRİBAR", "AMBER")} • {WaveManager.WavesPerStage} {Loc.T("DALGA", "WAVES")}";
                        node.milestoneBadgeText.color = new Color32(0x2B, 0x18, 0x10, 0xFF);
                    }
                }

                if (node.statusText != null)
                {
                    if (completed)
                    {
                        node.statusText.text = Loc.T("TEKRAR OYNA", "REPLAY");
                        node.statusText.color = new Color(0.14f, 0.44f, 0.16f, 1f);
                    }
                    else if (isCurrent)
                    {
                        node.statusText.text = Loc.T("▶ OYNA", "▶ PLAY");
                        node.statusText.color = new Color32(0x2B, 0x18, 0x10, 0xFF);
                    }
                    else
                    {
                        node.statusText.text = Loc.T("KİLİTLİ", "LOCKED");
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
                aviaryHeaderText.text = $"{Loc.T("KUTSAL KUŞHANE", "SACRED AVIARY")} ({metaProgression.UnlockedBaseBirdCount}/{defs.Length})";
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
                    string upperName = Loc.Upper(Loc.GetBirdNameById(def.BirdId, def.DisplayName));
                    string elemTitle = Loc.GetElementTitle(def.ElementTitle);
                    view.titleText.text = unlocked
                        ? $"{upperName} ({elemTitle})"
                        : $"{upperName} — {Loc.T("KİLİTLİ", "LOCKED")}";
                    view.titleText.color = unlocked
                        ? new Color(0.10f, 0.36f, 0.16f, 1f)
                        : (canAfford ? new Color32(0x2B, 0x18, 0x10, 0xFF) : new Color(0.32f, 0.31f, 0.33f, 0.92f));
                }

                if (view.abilityText != null)
                {
                    view.abilityText.text = Loc.GetBirdDescriptionById(def.BirdId, def.ShortAbilityText);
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
                        view.unlockButtonLabel.text = Loc.T("AÇIK", "UNLOCKED");
                        view.unlockButtonLabel.color = Color.white;
                    }
                    else if (isNext)
                    {
                        view.unlockButtonLabel.text = canAfford
                            ? $"{Loc.T("AÇ", "UNLOCK")} ({def.Cost})"
                            : $"{def.Cost} {Loc.T("KEHRİBAR", "AMBER")}";
                        view.unlockButtonLabel.color = canAfford
                            ? new Color32(0x2B, 0x18, 0x10, 0xFF)
                            : new Color(0.92f, 0.93f, 0.96f, 1f);
                    }
                    else
                    {
                        view.unlockButtonLabel.text = $"{Loc.T("KİLİTLİ", "LOCKED")}\n({def.Cost})";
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
            string maxLabel = Loc.T("MAKS", "MAX");
            string amberWord = Loc.T("KEHRİBAR", "AMBER");

            if (trunkUpgradeRow != null)
            {
                int lvl = metaProgression.TreeTrunkLevel;
                int max = MetaProgressionManager.MaxTreeTrunkLevel;
                bool isMax = lvl >= max;
                int cost = metaProgression.TrunkUpgradeCost;
                if (trunkUpgradeRow.titleText != null) trunkUpgradeRow.titleText.text = $"{Loc.T("YUVA GÖVDESİ", "NEST TRUNK")} Lv.{lvl}/{max}";
                if (trunkUpgradeRow.detailText != null) trunkUpgradeRow.detailText.text = Loc.T("+25 MAKS CAN", "+25 MAX HP");
                if (trunkUpgradeRow.buyButton != null) trunkUpgradeRow.buyButton.interactable = !isMax && amber >= cost;
                if (trunkUpgradeRow.buyButtonLabel != null) trunkUpgradeRow.buyButtonLabel.text = isMax ? maxLabel : $"{cost} {amberWord}";
            }

            if (fastHatchUpgradeRow != null)
            {
                int lvl = metaProgression.FastHatchLevel;
                int max = MetaProgressionManager.MaxFastHatchLevel;
                bool isMax = lvl >= max;
                int cost = metaProgression.FastHatchUpgradeCost;
                if (fastHatchUpgradeRow.titleText != null) fastHatchUpgradeRow.titleText.text = $"{Loc.T("HIZLI KULUÇKA", "FAST HATCH")} Lv.{lvl}/{max}";
                if (fastHatchUpgradeRow.detailText != null)
                {
                    fastHatchUpgradeRow.detailText.text = lvl >= 2
                        ? Loc.T("+%8 KULUÇKA DOLUM HIZI", "+8% HATCH RECHARGE")
                        : Loc.T("+10 BAŞ. ENERJİ & +%8 DOLUM", "+10 START ENERGY & +8% RATE");
                }
                if (fastHatchUpgradeRow.buyButton != null) fastHatchUpgradeRow.buyButton.interactable = !isMax && amber >= cost;
                if (fastHatchUpgradeRow.buyButtonLabel != null) fastHatchUpgradeRow.buyButtonLabel.text = isMax ? maxLabel : $"{cost} {amberWord}";
            }

            if (beehiveUpgradeRow != null)
            {
                int lvl = metaProgression.BeehiveLevel;
                int max = MetaProgressionManager.MaxBeehiveLevel;
                bool isMax = lvl >= max;
                int cost = metaProgression.BeehiveUpgradeCost;
                if (beehiveUpgradeRow.titleText != null) beehiveUpgradeRow.titleText.text = $"{Loc.T("OTOMATİK ARI KOVANI", "AUTO BEEHIVE")} Lv.{lvl}/{max}";
                if (beehiveUpgradeRow.detailText != null)
                {
                    beehiveUpgradeRow.detailText.text = lvl == 0
                        ? Loc.T("3.5 SN'DE ARI SÜRÜSÜ ATEŞLER", "FIRES BEE SWARM EVERY 3.5S")
                        : Loc.T(
                            $"{BaseDefenseController.GetBeehiveInterval(lvl):0.0} SN • {24 + (lvl - 1) * 14} VIZZ HASAR",
                            $"{BaseDefenseController.GetBeehiveInterval(lvl):0.0}S • {24 + (lvl - 1) * 14} BEE DMG");
                }

                if (beehiveUpgradeRow.buyButton != null) beehiveUpgradeRow.buyButton.interactable = !isMax && amber >= cost;
                if (beehiveUpgradeRow.buyButtonLabel != null) beehiveUpgradeRow.buyButtonLabel.text = isMax ? maxLabel : $"{cost} {amberWord}";
            }

            if (thornBarricadeUpgradeRow != null)
            {
                int lvl = metaProgression.ThornBarricadeLevel;
                int max = MetaProgressionManager.MaxThornBarricadeLevel;
                bool isMax = lvl >= max;
                int cost = metaProgression.ThornBarricadeUpgradeCost;
                if (thornBarricadeUpgradeRow.titleText != null) thornBarricadeUpgradeRow.titleText.text = $"{Loc.T("DİKENLİ KÖK BARİKATI", "THORN BARRICADE")} Lv.{lvl}/{max}";
                if (thornBarricadeUpgradeRow.detailText != null)
                {
                    int hits = BaseDefenseController.GetMaxBarricadeHits(lvl);
                    thornBarricadeUpgradeRow.detailText.text = lvl == 0
                        ? Loc.T("İLK DARBELERİ EMER + DİKEN HASARI", "BLOCKS FIRST HITS + THORN DMG")
                        : Loc.T(
                            $"İLK {hits} DARBE • {36 + (lvl - 1) * 22} DİKEN",
                            $"FIRST {hits} HITS • {36 + (lvl - 1) * 22} THORN");
                }

                if (thornBarricadeUpgradeRow.buyButton != null) thornBarricadeUpgradeRow.buyButton.interactable = !isMax && amber >= cost;
                if (thornBarricadeUpgradeRow.buyButtonLabel != null) thornBarricadeUpgradeRow.buyButtonLabel.text = isMax ? maxLabel : $"{cost} {amberWord}";
            }

            if (amberCrystalUpgradeRow != null)
            {
                int lvl = metaProgression.AmberCrystalLevel;
                int max = MetaProgressionManager.MaxAmberCrystalLevel;
                bool isMax = lvl >= max;
                int cost = metaProgression.AmberCrystalUpgradeCost;
                if (amberCrystalUpgradeRow.titleText != null) amberCrystalUpgradeRow.titleText.text = $"{Loc.T("KEHRİBAR KRİSTAL KULESİ", "AMBER CRYSTAL SPIRE")} Lv.{lvl}/{max}";
                if (amberCrystalUpgradeRow.detailText != null)
                {
                    amberCrystalUpgradeRow.detailText.text = lvl == 0
                        ? Loc.T("6 SN'DE EN GÜÇLÜYE IŞIN +1 XP TÜYÜ", "ZAPS TOP FOE EVERY 6S +1 XP")
                        : Loc.T(
                            $"{BaseDefenseController.GetCrystalInterval(lvl):0.0} SN • {36 + (lvl - 1) * 22} HASAR +1 XP",
                            $"{BaseDefenseController.GetCrystalInterval(lvl):0.0}S • {36 + (lvl - 1) * 22} DMG +1 XP");
                }

                if (amberCrystalUpgradeRow.buyButton != null) amberCrystalUpgradeRow.buyButton.interactable = !isMax && amber >= cost;
                if (amberCrystalUpgradeRow.buyButtonLabel != null) amberCrystalUpgradeRow.buyButtonLabel.text = isMax ? maxLabel : $"{cost} {amberWord}";
            }

            if (windTotemUpgradeRow != null)
            {
                int lvl = metaProgression.WindTotemLevel;
                int max = MetaProgressionManager.MaxWindTotemLevel;
                bool isMax = lvl >= max;
                int cost = metaProgression.WindTotemUpgradeCost;
                int bonusPct = Mathf.RoundToInt(metaProgression.WindTotemAttackSpeedBonus * 100f);
                if (windTotemUpgradeRow.titleText != null) windTotemUpgradeRow.titleText.text = $"{Loc.T("RÜZGÂR TOTEMİ", "WIND TOTEM")} Lv.{lvl}/{max}";
                if (windTotemUpgradeRow.detailText != null)
                {
                    windTotemUpgradeRow.detailText.text = lvl == 0
                        ? Loc.T("TÜM KUŞLARA KALICI +%5 SALDIRI HIZI", "ALL BIRDS PERMANENT +5% ATK SPD")
                        : Loc.T($"AKTİF: +%{bonusPct} HIZ (+%5 / SV)", $"ACTIVE: +{bonusPct}% SPD (+5% / LV)");
                }

                if (windTotemUpgradeRow.buyButton != null) windTotemUpgradeRow.buyButton.interactable = !isMax && amber >= cost;
                if (windTotemUpgradeRow.buyButtonLabel != null) windTotemUpgradeRow.buyButtonLabel.text = isMax ? maxLabel : $"{cost} {amberWord}";
            }

            if (eraUpgradeRow != null)
            {
                if (!metaProgression.CanEvolveEra)
                {
                    if (eraUpgradeRow.titleText != null) eraUpgradeRow.titleText.text = Loc.T("SON ÇAĞ AKTİF", "FINAL ERA ACTIVE");
                    if (eraUpgradeRow.detailText != null) eraUpgradeRow.detailText.text = Loc.T(
                        $"+%{Mathf.RoundToInt(metaProgression.EraStartingDamageBonus * 100f)} TABAN KUŞ HASARI",
                        $"+{Mathf.RoundToInt(metaProgression.EraStartingDamageBonus * 100f)}% BASE BIRD DMG");
                    if (eraUpgradeRow.buyButton != null) eraUpgradeRow.buyButton.interactable = false;
                    if (eraUpgradeRow.buyButtonLabel != null) eraUpgradeRow.buyButtonLabel.text = maxLabel;
                }
                else
                {
                    int cost = metaProgression.NextEraCost;
                    int req = metaProgression.NextEraRequiredLevels;
                    int curTotal = metaProgression.TotalTreeUpgradeLevels;
                    bool meetsReq = metaProgression.MeetsEraLevelRequirement;

                    if (eraUpgradeRow.titleText != null) eraUpgradeRow.titleText.text = Loc.T("ÇAĞ ATLAMA", "EVOLVE ERA");
                    if (eraUpgradeRow.detailText != null)
                    {
                        eraUpgradeRow.detailText.text = meetsReq
                            ? Loc.T("YENİ ÇAĞ + %12 KALICI HASAR", "NEW ERA + 12% PERMANENT DMG")
                            : Loc.T($"KİLİTLİ ({curTotal}/{req} SEVİYE)", $"LOCKED ({curTotal}/{req} LEVELS)");
                    }

                    if (eraUpgradeRow.buyButton != null) eraUpgradeRow.buyButton.interactable = meetsReq && amber >= cost;
                    if (eraUpgradeRow.buyButtonLabel != null) eraUpgradeRow.buyButtonLabel.text = meetsReq ? $"{cost} {amberWord}" : $"{Loc.T("KİLİTLİ", "LOCKED")} {curTotal}/{req}";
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
