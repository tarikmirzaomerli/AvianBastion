using UnityEngine;

namespace AvianBastion.Grid
{
    public enum SlotHighlightState
    {
        None = 0,
        EmptyAvailable = 1,
        MoveOrSwap = 2,
        LevelUp = 3,
        HybridMix = 4
    }

    /// <summary>
    /// Represents a woven Bird Nest cell in the dynamic bastion grid.
    /// Softly visible (alpha = 0.55) during normal play, brightening smoothly to full alpha (1.0)
    /// with vivid merge/mix highlights while dragging a bird in bullet-time.
    /// </summary>
    public class NestSlot : MonoBehaviour
    {
        public const float IdleNestAlpha = 0.55f;
        public const float DragNestAlpha = 1.00f;

        private static readonly Color IdleHighlightColor = new Color(1f, 1f, 1f, 0f);
        private static readonly Color EmptyAvailableColor = new Color(1f, 0.96f, 0.78f, 0.42f);
        private static readonly Color MoveSwapHighlightColor = new Color(1f, 0.88f, 0.24f, 0.68f);
        private static readonly Color LevelUpHighlightColor = new Color(0.20f, 0.95f, 0.44f, 0.78f);
        private static readonly Color HybridMixHighlightColor = new Color(0.86f, 0.34f, 1f, 0.82f);

        [Header("Grid Coordinates")]
        [SerializeField] private int row;
        [SerializeField] private int column;
        [SerializeField] private bool isUnlocked = true;

        [Header("Visuals")]
        [SerializeField] private SpriteRenderer slotRenderer;
        [SerializeField] private SpriteRenderer highlightRenderer;

        private BirdUnit _currentBird;
        private float _currentFrameAlpha = IdleNestAlpha;
        private float _targetFrameAlpha = IdleNestAlpha;

        public int Row => row;
        public int Column => column;
        public bool IsUnlocked => isUnlocked;
        public BirdUnit CurrentBird => _currentBird;
        public bool IsEmpty => _currentBird == null;

        private void Awake()
        {
            SetFrameAlpha(IdleNestAlpha, instant: true);
        }

        private void Update()
        {
            if (slotRenderer == null) return;
            if (Mathf.Approximately(_currentFrameAlpha, _targetFrameAlpha)) return;

            _currentFrameAlpha = Mathf.MoveTowards(_currentFrameAlpha, _targetFrameAlpha, Time.unscaledDeltaTime * 7.5f);
            ApplyFrameAlpha(_currentFrameAlpha);
        }

        public void ConfigureVisualReferences(SpriteRenderer baseRenderer, SpriteRenderer overlayHighlightRenderer)
        {
            slotRenderer = baseRenderer;
            highlightRenderer = overlayHighlightRenderer;
        }

        public void Configure(int slotRow, int slotColumn, bool unlocked = true)
        {
            row = slotRow;
            column = slotColumn;
            isUnlocked = unlocked;
            gameObject.name = $"NestSlot_{row}_{column}";
            gameObject.SetActive(isUnlocked);
            SetHighlight(SlotHighlightState.None);
            SetFrameAlpha(IdleNestAlpha, instant: true);
        }

        public void SetFrameVisibility(bool dragHighlighted, float visibleAlpha = DragNestAlpha, bool instant = false)
        {
            float target = dragHighlighted ? Mathf.Clamp01(visibleAlpha) : IdleNestAlpha;
            SetFrameAlpha(target, instant);
        }

        public void SetFrameAlpha(float targetAlpha, bool instant = false)
        {
            _targetFrameAlpha = Mathf.Clamp01(targetAlpha);
            if (instant)
            {
                _currentFrameAlpha = _targetFrameAlpha;
                ApplyFrameAlpha(_currentFrameAlpha);
            }
        }

        public void AssignBird(BirdUnit bird, bool snapToSlot = true)
        {
            _currentBird = bird;
            if (_currentBird != null)
            {
                _currentBird.AttachToSlot(this, snapToSlot);
            }
        }

        public void ClearBird()
        {
            if (_currentBird != null && _currentBird.CurrentSlot == this)
            {
                _currentBird.DetachFromSlot();
            }

            _currentBird = null;
        }

        public void SetHighlight(SlotHighlightState state)
        {
            if (highlightRenderer == null) return;

            switch (state)
            {
                case SlotHighlightState.EmptyAvailable:
                    highlightRenderer.color = EmptyAvailableColor;
                    break;
                case SlotHighlightState.MoveOrSwap:
                    highlightRenderer.color = MoveSwapHighlightColor;
                    break;
                case SlotHighlightState.LevelUp:
                    highlightRenderer.color = LevelUpHighlightColor;
                    break;
                case SlotHighlightState.HybridMix:
                    highlightRenderer.color = HybridMixHighlightColor;
                    break;
                default:
                    highlightRenderer.color = IdleHighlightColor;
                    break;
            }
        }

        private void ApplyFrameAlpha(float alpha)
        {
            if (slotRenderer == null) return;
            Color c = slotRenderer.color;
            c.a = alpha;
            slotRenderer.color = c;
        }
    }
}
