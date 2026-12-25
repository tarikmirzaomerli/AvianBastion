using AvianBastion.Core;
using AvianBastion.Data;
using UnityEngine;
using UnityEngine.EventSystems;

namespace AvianBastion.Grid
{
    /// <summary>
    /// Handles touch/mouse drag-and-drop for a BirdUnit via EventSystem + Physics2DRaycaster.
    /// Reveals NestSlot frames (alpha = 0.85) with tactical merge/mix highlights and triggers
    /// 0.1x bullet-time slow-motion while dragging so players can strategize smoothly.
    /// </summary>
    [RequireComponent(typeof(BirdUnit))]
    [RequireComponent(typeof(Collider2D))]
    public class BirdDragHandler : MonoBehaviour,
        IPointerDownHandler,
        IBeginDragHandler,
        IDragHandler,
        IEndDragHandler,
        IPointerUpHandler
    {
        private const int DragSortingOrder = 60;
        private const float DragScaleMultiplier = 1.15f;
        private const float BulletTimeScale = 0.1f;
        private const float DefaultFixedDeltaTime = 0.02f;
        private const float TouchDragOffsetY = 0.30f;
        private const int NoActivePointer = int.MinValue;

        [SerializeField] private BirdUnit birdUnit;
        [SerializeField] private Collider2D birdCollider;

        private GridManager _gridManager;
        private MergeResolver _mergeResolver;
        private StageManager _stageManager;
        private ExperienceManager _experienceManager;
        private NestSlot _hoveredSlot;
        private bool _isDragging;
        private int _activePointerId = NoActivePointer;

        private void Awake()
        {
            if (birdUnit == null) birdUnit = GetComponent<BirdUnit>();
            if (birdCollider == null) birdCollider = GetComponent<Collider2D>();
        }

        public void Bind(GridManager gridManager, MergeResolver mergeResolver)
        {
            _gridManager = gridManager;
            _mergeResolver = mergeResolver;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            EnsureDependencies();
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            EnsureDependencies();
            if (birdUnit == null || _isDragging) return;

            // Never drag while paused, during a pause modal (LevelUp / Victory / GameOver), or when MainHub is open
            if (_stageManager != null && (!_stageManager.IsCombatActive || _stageManager.IsPaused)) return;
            if (_experienceManager != null && _experienceManager.IsChoosingUpgrade) return;

            _isDragging = true;
            _activePointerId = eventData != null ? eventData.pointerId : NoActivePointer;
            if (birdUnit.IsFrozen)
            {
                birdUnit.BreakFreezeByDrag();
            }

            birdUnit.SetDragging(true);
            birdUnit.SetSortingOrder(DragSortingOrder);
            transform.localScale = birdUnit.HomeScale * DragScaleMultiplier;

            if (birdCollider != null)
            {
                birdCollider.enabled = false;
            }

            // Reveal nest slot frames smoothly and highlight all valid merge/mix/empty targets
            if (_gridManager != null)
            {
                _gridManager.ShowSlotsForDrag(birdUnit, _mergeResolver);
            }

            // Enter 0.1x tactical bullet-time
            Time.timeScale = BulletTimeScale;
            Time.fixedDeltaTime = DefaultFixedDeltaTime * Time.timeScale;

            UpdateDragPosition(eventData);
            UpdateHoverHighlight();
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (!_isDragging || eventData == null || eventData.pointerId != _activePointerId) return;

            UpdateDragPosition(eventData);
            UpdateHoverHighlight();
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (!_isDragging || eventData == null || eventData.pointerId != _activePointerId) return;
            FinishDrag();
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (_isDragging && eventData != null && eventData.pointerId == _activePointerId)
            {
                FinishDrag();
            }
        }

        private void OnDisable()
        {
            if (_isDragging)
            {
                CancelDragVisuals();
            }
        }

        private void FinishDrag()
        {
            NestSlot targetSlot = (_hoveredSlot != null && _hoveredSlot.IsUnlocked && _hoveredSlot.gameObject.activeInHierarchy)
                ? _hoveredSlot
                : (_gridManager != null ? _gridManager.FindClosestSlot(transform.position, birdUnit, _mergeResolver) : null);

            CancelDragVisuals();

            MergeType outcome = MergeType.None;
            if (_mergeResolver != null && targetSlot != null)
            {
                outcome = _mergeResolver.ResolveDrop(birdUnit, targetSlot);
            }

            if (outcome == MergeType.None && birdUnit != null)
            {
                birdUnit.SnapToSlot();
            }
        }

        private void CancelDragVisuals()
        {
            _isDragging = false;
            _activePointerId = NoActivePointer;
            _hoveredSlot = null;

            if (_gridManager != null)
            {
                _gridManager.HideSlotsAfterDrag();
            }

            if (birdCollider != null)
            {
                birdCollider.enabled = true;
            }

            if (birdUnit != null)
            {
                birdUnit.SetDragging(false);
                birdUnit.ResetSortingOrder();
                transform.localScale = birdUnit.HomeScale;
            }

            RestoreTimeScaleAfterDrag();
        }

        private void RestoreTimeScaleAfterDrag()
        {
            EnsureDependencies();

            bool levelUpOpen = _experienceManager != null && _experienceManager.IsChoosingUpgrade;
            bool stagePaused = _stageManager != null && (_stageManager.IsPaused || _stageManager.FlowState == GameFlowState.StageVictory || _stageManager.FlowState == GameFlowState.GameOver);

            if (levelUpOpen || stagePaused)
            {
                Time.timeScale = 0f;
                Time.fixedDeltaTime = DefaultFixedDeltaTime;
            }
            else
            {
                Time.timeScale = 1f;
                Time.fixedDeltaTime = DefaultFixedDeltaTime;
            }
        }

        private void UpdateDragPosition(PointerEventData eventData)
        {
            Camera cam = eventData.pressEventCamera != null ? eventData.pressEventCamera : Camera.main;
            if (cam == null) return;

            float zDistance = Mathf.Abs(cam.transform.position.z);
            Vector3 screenPos = new Vector3(eventData.position.x, eventData.position.y, zDistance);
            Vector3 worldPos = cam.ScreenToWorldPoint(screenPos);
            float touchOffsetY = IsTouchPointer(eventData) ? TouchDragOffsetY : 0f;
            transform.position = new Vector3(worldPos.x, worldPos.y + touchOffsetY, 0f);
        }

        private static bool IsTouchPointer(PointerEventData eventData)
        {
            if (eventData == null) return false;
#if ENABLE_INPUT_SYSTEM
            if (eventData is UnityEngine.InputSystem.UI.ExtendedPointerEventData ext)
            {
                return ext.pointerType == UnityEngine.InputSystem.UI.UIPointerType.Touch;
            }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            return Input.touchCount > 0;
#else
            return false;
#endif
        }

        private void UpdateHoverHighlight()
        {
            if (_gridManager == null) return;

            NestSlot candidate = _gridManager.FindClosestSlot(transform.position, birdUnit, _mergeResolver);
            if (_hoveredSlot != null && _hoveredSlot != candidate)
            {
                // Restore passive drag highlight on previously hovered slot
                ApplySlotDragHighlight(_hoveredSlot, isHovered: false);
            }

            _hoveredSlot = candidate;
            if (_hoveredSlot != null)
            {
                ApplySlotDragHighlight(_hoveredSlot, isHovered: true);
            }
        }

        private void ApplySlotDragHighlight(NestSlot slot, bool isHovered)
        {
            if (slot == null || _mergeResolver == null) return;

            MergeType preview = _mergeResolver.EvaluateInteraction(birdUnit, slot, out _);
            switch (preview)
            {
                case MergeType.HybridMix:
                    slot.SetHighlight(SlotHighlightState.HybridMix);
                    break;
                case MergeType.LevelUp:
                    slot.SetHighlight(SlotHighlightState.LevelUp);
                    break;
                case MergeType.Move:
                    slot.SetHighlight(isHovered ? SlotHighlightState.MoveOrSwap : SlotHighlightState.EmptyAvailable);
                    break;
                case MergeType.Swap:
                    slot.SetHighlight(isHovered ? SlotHighlightState.MoveOrSwap : SlotHighlightState.None);
                    break;
                default:
                    slot.SetHighlight(SlotHighlightState.None);
                    break;
            }
        }

        private void EnsureDependencies()
        {
            if (_gridManager == null) _gridManager = FindAnyObjectByType<GridManager>();
            if (_mergeResolver == null)
            {
                _mergeResolver = _gridManager != null && _gridManager.MergeResolver != null
                    ? _gridManager.MergeResolver
                    : FindAnyObjectByType<MergeResolver>();
            }

            if (_stageManager == null) _stageManager = FindAnyObjectByType<StageManager>();
            if (_experienceManager == null) _experienceManager = FindAnyObjectByType<ExperienceManager>();
        }
    }
}
