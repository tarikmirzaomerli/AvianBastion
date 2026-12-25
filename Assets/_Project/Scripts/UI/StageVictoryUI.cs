using System;
using AvianBastion.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AvianBastion.UI
{
    /// <summary>
    /// Stage Victory modal displayed on a dedicated ScreenSpaceOverlay Canvas (sortingOrder = 200)
    /// when all 3 waves and the Stage Boss are defeated. Uses crisp TextMeshProUGUI typography.
    /// </summary>
    public class StageVictoryUI : MonoBehaviour
    {
        [Header("Modal References")]
        [SerializeField] private Canvas modalCanvas;
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private TextMeshProUGUI titleText;
        [SerializeField] private TextMeshProUGUI rewardSummaryText;
        [SerializeField] private Button nextStageButton;
        [SerializeField] private TextMeshProUGUI nextStageButtonLabel;
        [SerializeField] private Button mainHubButton;

        private Action _onNextStage;
        private Action _onMainHub;

        public void ConfigureReferences(
            Canvas topCanvas,
            GameObject rootPanel,
            CanvasGroup group,
            TextMeshProUGUI headerLabel,
            TextMeshProUGUI rewardLabel,
            Button nextBtn,
            TextMeshProUGUI nextBtnLabel,
            Button hubBtn)
        {
            modalCanvas = topCanvas;
            panelRoot = rootPanel;
            canvasGroup = group;
            titleText = headerLabel;
            rewardSummaryText = rewardLabel;
            nextStageButton = nextBtn;
            nextStageButtonLabel = nextBtnLabel;
            mainHubButton = hubBtn;
        }

        private void Awake()
        {
            EnsureCanvasGroup();
            Hide();
        }

        public bool Show(
            int completedStage,
            int nextStage,
            int amberEarned,
            int enemiesDefeated,
            Action onNextStage,
            Action onMainHub)
        {
            if (!gameObject.activeSelf) gameObject.SetActive(true);
            EnsureCanvasGroup();
            _onNextStage = onNextStage;
            _onMainHub = onMainHub;

            if (titleText != null)
            {
                titleText.text = Loc.T($"BÖLÜM {completedStage} TAMAMLANDI!", $"STAGE {completedStage} CLEARED!");
            }

            if (rewardSummaryText != null)
            {
                rewardSummaryText.text = Loc.T(
                    $"<b><color=#A34800>+{amberEarned} KEHRİBAR KAZANILDI!</color></b>\nYok Edilen Düşman: {enemiesDefeated}",
                    $"<b><color=#A34800>AMBER EARNED: +{amberEarned}</color></b>\nEnemies Defeated: {enemiesDefeated}");
            }

            if (nextStageButtonLabel != null)
            {
                nextStageButtonLabel.text = Loc.T($"SONRAKİ ({nextStage})", $"NEXT ({nextStage})");
            }

            if (mainHubButton != null)
            {
                TextMeshProUGUI hubLbl = mainHubButton.GetComponentInChildren<TextMeshProUGUI>(true);
                if (hubLbl != null) hubLbl.text = Loc.T("ANA ÜS", "MAIN HUB");
            }

            if (nextStageButton != null)
            {
                nextStageButton.onClick.RemoveAllListeners();
                nextStageButton.onClick.AddListener(HandleNextStageClicked);
            }

            if (mainHubButton != null)
            {
                mainHubButton.onClick.RemoveAllListeners();
                mainHubButton.onClick.AddListener(HandleMainHubClicked);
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

            return panelRoot != null && panelRoot.activeInHierarchy && (canvasGroup == null || canvasGroup.alpha >= 0.95f);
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

        private void HandleNextStageClicked()
        {
            Time.timeScale = 1f;
            Time.fixedDeltaTime = 0.02f;
            Action cb = _onNextStage;
            _onNextStage = null;
            _onMainHub = null;
            Hide();
            cb?.Invoke();
        }

        private void HandleMainHubClicked()
        {
            Time.timeScale = 1f;
            Time.fixedDeltaTime = 0.02f;
            Action cb = _onMainHub;
            _onNextStage = null;
            _onMainHub = null;
            Hide();
            cb?.Invoke();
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
