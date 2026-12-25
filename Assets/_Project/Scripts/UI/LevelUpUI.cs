using System;
using System.Collections.Generic;
using AvianBastion.Core;
using AvianBastion.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AvianBastion.UI
{
    /// <summary>
    /// 3-Card side-by-side Roguelite Level-Up selection modal on an independent ScreenSpaceOverlay
    /// Canvas (sortingOrder = 200) with dark #000000D9 backdrop, parchment cards, big bird/element icons,
    /// and crisp TextMeshProUGUI typography.
    /// </summary>
    public class LevelUpUI : MonoBehaviour
    {
        [Serializable]
        public class UpgradeCardSlotView
        {
            public GameObject rootObject;
            public Button cardButton;
            public Image headerBannerImage;
            public Image cardIconImage;
            public TextMeshProUGUI categoryText;
            public TextMeshProUGUI titleText;
            public TextMeshProUGUI descriptionText;
        }

        [Header("Modal References")]
        [SerializeField] private Canvas modalCanvas;
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private TextMeshProUGUI headerTitleText;
        [SerializeField] private UpgradeCardSlotView[] cardSlots = new UpgradeCardSlotView[3];

        private Action<UpgradeCardData> _onCardSelected;
        private readonly List<UpgradeCardData> _currentOptions = new List<UpgradeCardData>();
        private int _currentLevel = 1;

        public bool IsVisible =>
            panelRoot != null
            && panelRoot.activeInHierarchy
            && (modalCanvas == null || modalCanvas.enabled)
            && (canvasGroup == null || canvasGroup.alpha >= 0.95f);

        public void ConfigureReferences(
            Canvas topCanvas,
            GameObject rootPanel,
            CanvasGroup group,
            TextMeshProUGUI headerLabel,
            UpgradeCardSlotView[] slots)
        {
            modalCanvas = topCanvas;
            panelRoot = rootPanel;
            canvasGroup = group;
            headerTitleText = headerLabel;
            cardSlots = slots;
        }

        private void Awake()
        {
            EnsureTopCanvasSetup();
            Hide();
        }

        public bool Show(int newLevel, List<UpgradeCardData> options, Action<UpgradeCardData> onCardSelected)
        {
            if (options == null || options.Count == 0)
            {
                return false;
            }

            if (!gameObject.activeSelf)
            {
                gameObject.SetActive(true);
            }

            EnsureTopCanvasSetup();

            _onCardSelected = onCardSelected;
            _currentLevel = newLevel;
            _currentOptions.Clear();
            _currentOptions.AddRange(options);

            if (headerTitleText != null)
            {
                headerTitleText.text = Loc.T(
                    $"SEVİYE ATLADIN! (LVL {newLevel})\nBİR GÜÇLENDİRME SEÇ",
                    $"LEVEL UP! (LVL {newLevel})\nCHOOSE AN UPGRADE");
            }

            int visibleCards = 0;
            for (int i = 0; i < cardSlots.Length; i++)
            {
                UpgradeCardSlotView slot = cardSlots[i];
                if (slot == null || slot.rootObject == null)
                {
                    continue;
                }

                if (i >= _currentOptions.Count)
                {
                    slot.rootObject.SetActive(false);
                    continue;
                }

                UpgradeCardData card = _currentOptions[i];
                slot.rootObject.SetActive(true);
                visibleCards++;

                if (slot.headerBannerImage != null)
                {
                    slot.headerBannerImage.color = card.HeaderColor;
                    slot.headerBannerImage.raycastTarget = false;
                }

                if (slot.cardIconImage != null)
                {
                    slot.cardIconImage.sprite = card.Icon;
                    slot.cardIconImage.enabled = card.Icon != null;
                    slot.cardIconImage.color = Color.white;
                    slot.cardIconImage.raycastTarget = false;
                }

                if (slot.categoryText != null)
                {
                    slot.categoryText.text = card.CategoryBadge;
                }

                if (slot.titleText != null)
                {
                    slot.titleText.text = card.Title;
                }

                if (slot.descriptionText != null)
                {
                    slot.descriptionText.text = card.Description;
                }

                if (slot.cardButton != null)
                {
                    int capturedIndex = i;
                    slot.cardButton.interactable = true;
                    slot.cardButton.onClick.RemoveAllListeners();
                    slot.cardButton.onClick.AddListener(() => HandleCardClicked(capturedIndex));

                    // Update static "SEÇ / PICK" button footer label if present on the card
                    TextMeshProUGUI[] childLabels = slot.cardButton.GetComponentsInChildren<TextMeshProUGUI>(true);
                    for (int c = 0; c < childLabels.Length; c++)
                    {
                        TextMeshProUGUI lbl = childLabels[c];
                        if (lbl == null || lbl == slot.categoryText || lbl == slot.titleText || lbl == slot.descriptionText) continue;
                        lbl.text = Loc.T("SEÇ", "PICK");
                    }
                }
            }

            if (visibleCards == 0)
            {
                return false;
            }

            if (modalCanvas != null)
            {
                modalCanvas.enabled = true;
                modalCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
                modalCanvas.overrideSorting = true;
                modalCanvas.sortingOrder = 200;
            }

            if (panelRoot != null)
            {
                Image bg = panelRoot.GetComponent<Image>();
                if (bg != null) bg.raycastTarget = true;
                panelRoot.SetActive(true);
                panelRoot.transform.SetAsLastSibling();
            }

            if (canvasGroup != null)
            {
                canvasGroup.alpha = 1f;
                canvasGroup.interactable = true;
                canvasGroup.blocksRaycasts = true;
            }

            return IsVisible;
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
                Image bg = panelRoot.GetComponent<Image>();
                if (bg != null) bg.raycastTarget = false;
                panelRoot.SetActive(false);
            }

            if (modalCanvas != null)
            {
                modalCanvas.enabled = false;
            }
        }

        private void EnsureTopCanvasSetup()
        {
            if (modalCanvas == null)
            {
                modalCanvas = GetComponent<Canvas>();
                if (modalCanvas == null && panelRoot != null)
                {
                    modalCanvas = panelRoot.GetComponentInParent<Canvas>();
                }
            }

            if (modalCanvas != null)
            {
                modalCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
                modalCanvas.overrideSorting = true;
                modalCanvas.sortingOrder = 200;
            }

            if (panelRoot == null)
            {
                panelRoot = gameObject;
            }

            if (canvasGroup == null && panelRoot != null)
            {
                canvasGroup = panelRoot.GetComponent<CanvasGroup>();
                if (canvasGroup == null)
                {
                    canvasGroup = panelRoot.AddComponent<CanvasGroup>();
                }
            }
        }

        private void HandleCardClicked(int index)
        {
            if (index < 0 || index >= _currentOptions.Count)
            {
                return;
            }

            UpgradeCardData chosen = _currentOptions[index];
            Action<UpgradeCardData> callback = _onCardSelected;
            _onCardSelected = null;
            callback?.Invoke(chosen);
        }
    }
}
