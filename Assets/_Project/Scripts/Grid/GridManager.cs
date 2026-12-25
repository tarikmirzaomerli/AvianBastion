using System;
using System.Collections.Generic;
using AvianBastion.Combat;
using AvianBastion.Core;
using AvianBastion.Data;
using UnityEngine;

namespace AvianBastion.Grid
{
    /// <summary>
    /// Manages the dynamic bastion nest grid (3x3 at start, expandable up to 4x4)
    /// and handles hatching random base birds into empty slots.
    /// </summary>
    public class GridManager : MonoBehaviour
    {
        [Header("Grid Dimensions")]
        [Range(1, 4)]
        [SerializeField] private int activeRows = 3;
        [Range(1, 4)]
        [SerializeField] private int activeColumns = 3;
        [Range(3, 6)]
        [SerializeField] private int maxRows = 4;
        [Range(3, 6)]
        [SerializeField] private int maxColumns = 4;

        [Header("Portrait Layout")]
        [SerializeField] private Vector2 gridAreaSize = new Vector2(4.75f, 2.75f);
        [Range(0.02f, 0.3f)]
        [SerializeField] private float slotPaddingRatio = 0.08f;

        [Header("References")]
        [SerializeField] private NestSlot slotPrefab;
        [SerializeField] private BirdUnit birdPrefab;
        [SerializeField] private GameObject gridVisualRoot;
        [SerializeField] private Transform slotsRoot;
        [SerializeField] private Transform birdsRoot;
        [SerializeField] private Transform projectilesRoot;
        [SerializeField] private MergeResolver mergeResolver;
        [SerializeField] private WaveManager waveManager;
        [SerializeField] private SacredTree sacredTree;
        [SerializeField] private MetaProgressionManager metaProgression;
        [SerializeField] private List<BirdDataSO> baseBirds = new List<BirdDataSO>();

        [Header("Active Slots")]
        [SerializeField] private List<NestSlot> slots = new List<NestSlot>();

        private float _currentCellStep = 1.45f;
        private float _currentSlotScale = 1f;
        private string _lastHatchedBirdId;
        private int _consecutiveSameBirdCount;

        public int ActiveRows => activeRows;
        public int ActiveColumns => activeColumns;
        public int MaxRows => maxRows;
        public int MaxColumns => maxColumns;
        public float CurrentCellStep => _currentCellStep;
        public float CurrentSlotScale => _currentSlotScale;
        public MergeResolver MergeResolver => mergeResolver;
        public IReadOnlyList<NestSlot> Slots => slots;
        public IReadOnlyList<BirdDataSO> BaseBirds => baseBirds;

        public bool CanExpandTo4x4 => activeRows < maxRows || activeColumns < maxColumns;
        public bool HasEmptySlot => GetEmptyUnlockedSlots().Count > 0;

        /// <summary>
        /// Live total combat power of all active birds on the bastion grid:
        /// sum(Level^1.8 + HybridBonus) used by WaveManager for dynamic difficulty scaling.
        /// </summary>
        public float TotalSquadPower
        {
            get
            {
                float total = 0f;
                for (int i = 0; i < slots.Count; i++)
                {
                    NestSlot slot = slots[i];
                    if (slot == null || !slot.IsUnlocked || slot.IsEmpty || slot.CurrentBird == null)
                    {
                        continue;
                    }

                    BirdUnit bird = slot.CurrentBird;
                    float levelPower = Mathf.Pow(Mathf.Max(1, bird.Level), 1.8f);
                    float hybridBonus = (bird.Data != null && bird.Data.IsHybrid) ? 1.5f : 0f;
                    total += levelPower + hybridBonus;
                }

                return total;
            }
        }

        /// <summary>
        /// Calculates the live total bird DPS power inside the given grid column (lane).
        /// Used by WaveManager to focus waves onto the player's weakest or empty lanes from Wave 3 onward.
        /// </summary>
        public float GetColumnPower(int col)
        {
            if (col < 0 || col >= activeColumns)
            {
                return 0f;
            }

            float columnDps = 0f;
            for (int i = 0; i < slots.Count; i++)
            {
                NestSlot slot = slots[i];
                if (slot == null || !slot.IsUnlocked || !slot.gameObject.activeSelf || slot.IsEmpty || slot.CurrentBird == null)
                {
                    continue;
                }

                if (slot.Column != col || slot.Row < 0 || slot.Row >= activeRows)
                {
                    continue;
                }

                BirdUnit bird = slot.CurrentBird;
                if (bird.Data == null)
                {
                    continue;
                }

                float scaledDamage = bird.Data.GetDamageForLevel(bird.Level);
                float hybridMult = bird.Data.IsHybrid ? 1.20f : 1f;
                columnDps += scaledDamage * bird.Data.AttackSpeed * hybridMult;
            }

            return columnDps;
        }

        public event Action<int, int> OnGridSizeChanged;

        private void Awake()
        {
            EnsureContainers();

            if (mergeResolver == null)
            {
                mergeResolver = GetComponent<MergeResolver>();
            }

            if (waveManager == null)
            {
                waveManager = GetComponent<WaveManager>();
            }

            if (sacredTree == null)
            {
                sacredTree = GetComponent<SacredTree>();
            }

            if (metaProgression == null)
            {
                metaProgression = FindAnyObjectByType<MetaProgressionManager>();
            }

            if (slots == null)
            {
                slots = new List<NestSlot>();
            }

            slots.RemoveAll(s => s == null);

            if (slots.Count == 0)
            {
                BuildOrEnsureGrid(activeRows, activeColumns);
            }
            else
            {
                RecalculateLayoutMetrics(activeRows, activeColumns);
                RepositionExistingSlotsAndBirds();
            }
        }

        public void ConfigureReferences(
            NestSlot nestSlotPrefab,
            BirdUnit birdUnitPrefab,
            Transform slotContainer,
            Transform birdContainer,
            MergeResolver resolver,
            List<BirdDataSO> starterBaseBirds,
            List<NestSlot> prebuiltSlots = null,
            GameObject visualRoot = null)
        {
            slotPrefab = nestSlotPrefab;
            birdPrefab = birdUnitPrefab;
            gridVisualRoot = visualRoot;
            slotsRoot = slotContainer;
            birdsRoot = birdContainer;
            mergeResolver = resolver;
            baseBirds = starterBaseBirds != null ? new List<BirdDataSO>(starterBaseBirds) : new List<BirdDataSO>();

            if (prebuiltSlots != null)
            {
                slots = new List<NestSlot>(prebuiltSlots);
            }

            RecalculateLayoutMetrics(activeRows, activeColumns);
        }

        public void SetGridVisible(bool visible)
        {
            if (gridVisualRoot != null)
            {
                gridVisualRoot.SetActive(visible);
            }
            else
            {
                if (slotsRoot != null) slotsRoot.gameObject.SetActive(visible);
                if (birdsRoot != null) birdsRoot.gameObject.SetActive(visible);
            }
        }

        public void ConfigureCombatSystems(WaveManager waveMgr, SacredTree tree, Transform projContainer)
        {
            waveManager = waveMgr;
            sacredTree = tree;
            projectilesRoot = projContainer;
        }

        public float GetColumnWorldX(int column)
        {
            int clampedCol = Mathf.Clamp(column, 0, Mathf.Max(0, activeColumns - 1));
            return GetSlotWorldPosition(0, clampedCol, activeRows, activeColumns).x;
        }

        /// <summary>
        /// Dynamically expands the active grid (e.g., from 3x3 to 4x4) while keeping all existing birds intact.
        /// </summary>
        public bool ExpandGrid(int targetRows, int targetColumns)
        {
            int clampedRows = Mathf.Clamp(targetRows, activeRows, maxRows);
            int clampedCols = Mathf.Clamp(targetColumns, activeColumns, maxColumns);

            if (clampedRows == activeRows && clampedCols == activeColumns)
            {
                return false;
            }

            activeRows = clampedRows;
            activeColumns = clampedCols;
            BuildOrEnsureGrid(activeRows, activeColumns);
            OnGridSizeChanged?.Invoke(activeRows, activeColumns);
            return true;
        }

        /// <summary>
        /// Clears all placed birds and resets the grid back to 3x3 for a fresh Stage run.
        /// </summary>
        public void ResetForNewStage()
        {
            for (int i = 0; i < slots.Count; i++)
            {
                NestSlot slot = slots[i];
                if (slot == null) continue;

                if (slot.CurrentBird != null)
                {
                    Destroy(slot.CurrentBird.gameObject);
                    slot.ClearBird();
                }

                slot.SetHighlight(SlotHighlightState.None);
            }

            if (birdsRoot != null)
            {
                for (int i = birdsRoot.childCount - 1; i >= 0; i--)
                {
                    Destroy(birdsRoot.GetChild(i).gameObject);
                }
            }

            activeRows = 3;
            activeColumns = 3;
            _lastHatchedBirdId = null;
            _consecutiveSameBirdCount = 0;
            RecalculateLayoutMetrics(activeRows, activeColumns);

            // Strictly lock & deactivate every slot outside 3x3 so birds NEVER spawn in a ghost 4th column/row!
            for (int i = 0; i < slots.Count; i++)
            {
                NestSlot slot = slots[i];
                if (slot == null) continue;
                bool within3x3 = slot.Row >= 0 && slot.Row < activeRows && slot.Column >= 0 && slot.Column < activeColumns;
                slot.Configure(slot.Row, slot.Column, unlocked: within3x3);
                slot.gameObject.SetActive(within3x3);
            }

            RepositionExistingSlotsAndBirds();
            OnGridSizeChanged?.Invoke(activeRows, activeColumns);
        }

        /// <summary>
        /// Returns all base birds that are currently unlocked via MetaProgressionManager.
        /// Always guarantees at least the starter Pyro bird (Kızılgerdan).
        /// </summary>
        public List<BirdDataSO> GetUnlockedBaseBirds()
        {
            List<BirdDataSO> unlocked = new List<BirdDataSO>();
            if (baseBirds == null || baseBirds.Count == 0)
            {
                return unlocked;
            }

            if (metaProgression == null)
            {
                metaProgression = FindAnyObjectByType<MetaProgressionManager>();
            }

            for (int i = 0; i < baseBirds.Count; i++)
            {
                BirdDataSO b = baseBirds[i];
                if (b == null) continue;

                if (metaProgression == null || metaProgression.IsBirdUnlocked(b.BirdId))
                {
                    unlocked.Add(b);
                }
            }

            if (unlocked.Count == 0 && baseBirds[0] != null)
            {
                unlocked.Add(baseBirds[0]);
            }

            return unlocked;
        }

        /// <summary>
        /// Returns ONLY the 1 or 2 base birds currently selected in the player's pre-match tactical Squad Loadout.
        /// If only 1 bird is unlocked, automatically returns that 1 starter bird.
        /// </summary>
        public List<BirdDataSO> GetActiveSquadBaseBirds()
        {
            List<BirdDataSO> squad = new List<BirdDataSO>(2);
            if (baseBirds == null || baseBirds.Count == 0)
            {
                return squad;
            }

            if (metaProgression == null)
            {
                metaProgression = FindAnyObjectByType<MetaProgressionManager>();
            }

            if (metaProgression != null)
            {
                IReadOnlyList<string> selectedIds = metaProgression.SelectedSquadBirdIds;
                for (int i = 0; i < selectedIds.Count; i++)
                {
                    string id = selectedIds[i];
                    for (int j = 0; j < baseBirds.Count; j++)
                    {
                        BirdDataSO candidate = baseBirds[j];
                        if (candidate != null && string.Equals(candidate.BirdId, id, StringComparison.OrdinalIgnoreCase))
                        {
                            if (!squad.Contains(candidate))
                            {
                                squad.Add(candidate);
                            }
                            break;
                        }
                    }
                }
            }

            if (squad.Count == 0)
            {
                List<BirdDataSO> unlocked = GetUnlockedBaseBirds();
                for (int i = 0; i < unlocked.Count && squad.Count < MetaProgressionManager.MaxSquadBirds; i++)
                {
                    squad.Add(unlocked[i]);
                }
            }

            if (squad.Count == 0 && baseBirds[0] != null)
            {
                squad.Add(baseBirds[0]);
            }

            return squad;
        }

        /// <summary>
        /// Spawns a bird from the active tactical 2-bird squad at stage start (index 0 -> Squad #1, index 1 -> Squad #2).
        /// </summary>
        public bool TryHatchStarterBird(int starterIndex = 0)
        {
            if (birdPrefab == null || baseBirds == null || baseBirds.Count == 0)
            {
                return false;
            }

            List<BirdDataSO> activeSquad = GetActiveSquadBaseBirds();
            BirdDataSO starterBird = activeSquad.Count > 0
                ? activeSquad[Mathf.Abs(starterIndex) % activeSquad.Count]
                : baseBirds[0];

            NestSlot targetSlot = starterIndex == 0 ? GetSlot(1, 1) : GetSlot(1, 0);
            if (targetSlot == null || !targetSlot.IsUnlocked || !targetSlot.IsEmpty)
            {
                List<NestSlot> empty = GetEmptyUnlockedSlots();
                if (empty.Count == 0) return false;
                targetSlot = empty[UnityEngine.Random.Range(0, empty.Count)];
            }

            return SpawnBirdIntoSlot(starterBird, targetSlot);
        }

        /// <summary>
        /// Spawns a random base bird STRICTLY from the player's selected 2-bird Tactical Squad Loadout
        /// into a random empty unlocked slot.
        /// </summary>
        public bool TryHatchRandomBaseBird()
        {
            if (birdPrefab == null)
            {
                Debug.LogWarning("[GridManager] Bird prefab is not assigned.");
                return false;
            }

            List<BirdDataSO> squadPool = GetActiveSquadBaseBirds();
            if (squadPool.Count == 0)
            {
                Debug.LogWarning("[GridManager] Active squad base birds list is empty.");
                return false;
            }

            List<NestSlot> emptySlots = GetEmptyUnlockedSlots();
            if (emptySlots.Count == 0)
            {
                return false;
            }

            NestSlot chosenSlot = emptySlots[UnityEngine.Random.Range(0, emptySlots.Count)];
            BirdDataSO chosenBird = PickRandomSquadBirdWithSoftAntiStreak(squadPool);
            if (!SpawnBirdIntoSlot(chosenBird, chosenSlot))
            {
                return false;
            }

            if (chosenBird != null)
            {
                if (string.Equals(chosenBird.BirdId, _lastHatchedBirdId, StringComparison.OrdinalIgnoreCase))
                {
                    _consecutiveSameBirdCount++;
                }
                else
                {
                    _lastHatchedBirdId = chosenBird.BirdId;
                    _consecutiveSameBirdCount = 1;
                }
            }

            return true;
        }

        private BirdDataSO PickRandomSquadBirdWithSoftAntiStreak(List<BirdDataSO> squadPool)
        {
            if (squadPool.Count <= 1 || string.IsNullOrEmpty(_lastHatchedBirdId))
            {
                return squadPool[UnityEngine.Random.Range(0, squadPool.Count)];
            }

            // Hard cap after 3 consecutive identical hatches: force a different squad bird next
            if (_consecutiveSameBirdCount >= 3)
            {
                List<BirdDataSO> alternatives = new List<BirdDataSO>(squadPool.Count);
                for (int i = 0; i < squadPool.Count; i++)
                {
                    BirdDataSO candidate = squadPool[i];
                    if (candidate != null && !string.Equals(candidate.BirdId, _lastHatchedBirdId, StringComparison.OrdinalIgnoreCase))
                    {
                        alternatives.Add(candidate);
                    }
                }

                if (alternatives.Count > 0)
                {
                    return alternatives[UnityEngine.Random.Range(0, alternatives.Count)];
                }
            }

            // Soft reduction after 2 consecutive identical hatches so streaks stay natural but rarer
            if (_consecutiveSameBirdCount == 2)
            {
                const float sameBirdWeight = 0.35f;
                const float otherBirdWeight = 1.0f;
                float totalWeight = 0f;

                for (int i = 0; i < squadPool.Count; i++)
                {
                    BirdDataSO candidate = squadPool[i];
                    bool isSame = candidate != null && string.Equals(candidate.BirdId, _lastHatchedBirdId, StringComparison.OrdinalIgnoreCase);
                    totalWeight += isSame ? sameBirdWeight : otherBirdWeight;
                }

                float roll = UnityEngine.Random.Range(0f, totalWeight);
                float accum = 0f;
                for (int i = 0; i < squadPool.Count; i++)
                {
                    BirdDataSO candidate = squadPool[i];
                    bool isSame = candidate != null && string.Equals(candidate.BirdId, _lastHatchedBirdId, StringComparison.OrdinalIgnoreCase);
                    accum += isSame ? sameBirdWeight : otherBirdWeight;
                    if (roll <= accum)
                    {
                        return candidate;
                    }
                }
            }

            return squadPool[UnityEngine.Random.Range(0, squadPool.Count)];
        }

        private bool SpawnBirdIntoSlot(BirdDataSO birdData, NestSlot slot)
        {
            if (birdData == null || slot == null)
            {
                return false;
            }

            EnsureContainers();
            BirdUnit spawnedBird = Instantiate(birdPrefab, slot.transform.position, Quaternion.identity, birdsRoot);
            spawnedBird.BindCombatSystems(waveManager, sacredTree, projectilesRoot);
            spawnedBird.Initialize(birdData, startLevel: 1, slot: slot, visualScale: _currentSlotScale);

            BirdDragHandler dragHandler = spawnedBird.GetComponent<BirdDragHandler>();
            if (dragHandler != null)
            {
                dragHandler.Bind(this, mergeResolver);
            }

            GameEvents.RaiseBirdSpawned(spawnedBird, slot);
            return true;
        }

        /// <summary>
        /// Finds the front-most active bird (smallest row index) in the specified column,
        /// falling back to the front-most bird across the grid if the column has no bird.
        /// </summary>
        public BirdUnit GetFrontMostBirdInColumn(int column)
        {
            BirdUnit bestInCol = null;
            int bestColRow = int.MaxValue;
            BirdUnit bestAny = null;
            int bestAnyRow = int.MaxValue;

            for (int i = 0; i < slots.Count; i++)
            {
                NestSlot slot = slots[i];
                if (slot == null || !slot.IsUnlocked || slot.IsEmpty || slot.CurrentBird == null)
                {
                    continue;
                }

                if (slot.Column == column && slot.Row < bestColRow)
                {
                    bestColRow = slot.Row;
                    bestInCol = slot.CurrentBird;
                }

                if (slot.Row < bestAnyRow)
                {
                    bestAnyRow = slot.Row;
                    bestAny = slot.CurrentBird;
                }
            }

            return bestInCol != null ? bestInCol : bestAny;
        }

        /// <summary>
        /// Returns all active BirdUnits currently placed in the given grid column.
        /// </summary>
        public List<BirdUnit> GetAllBirdsInColumn(int column)
        {
            List<BirdUnit> result = new List<BirdUnit>();
            for (int i = 0; i < slots.Count; i++)
            {
                NestSlot slot = slots[i];
                if (slot != null && slot.IsUnlocked && !slot.IsEmpty && slot.CurrentBird != null && slot.Column == column)
                {
                    result.Add(slot.CurrentBird);
                }
            }

            return result;
        }

        public List<NestSlot> GetEmptyUnlockedSlots()
        {
            List<NestSlot> result = new List<NestSlot>();
            for (int i = 0; i < slots.Count; i++)
            {
                NestSlot slot = slots[i];
                if (slot != null
                    && slot.Row >= 0 && slot.Row < activeRows
                    && slot.Column >= 0 && slot.Column < activeColumns
                    && slot.IsUnlocked
                    && slot.gameObject.activeSelf
                    && slot.IsEmpty)
                {
                    result.Add(slot);
                }
            }

            return result;
        }

        public NestSlot GetSlot(int row, int column)
        {
            for (int i = 0; i < slots.Count; i++)
            {
                NestSlot slot = slots[i];
                if (slot != null && slot.Row == row && slot.Column == column)
                {
                    return slot;
                }
            }

            return null;
        }

        public NestSlot FindClosestSlot(Vector3 worldPosition, float maxSnapDistance = -1f)
        {
            return FindClosestSlot(worldPosition, draggedBird: null, resolver: null, maxSnapDistance: maxSnapDistance);
        }

        public NestSlot FindClosestSlot(
            Vector3 worldPosition,
            BirdUnit draggedBird,
            MergeResolver resolver,
            float maxSnapDistance = -1f)
        {
            float threshold = maxSnapDistance > 0f ? maxSnapDistance : _currentCellStep * 0.78f;
            float thresholdSqr = threshold * threshold;
            float bestScore = float.MaxValue;
            NestSlot bestSlot = null;

            const float MergePriorityDistanceFactor = 0.82f;

            for (int i = 0; i < slots.Count; i++)
            {
                NestSlot slot = slots[i];
                if (slot == null
                    || slot.Row < 0 || slot.Row >= activeRows
                    || slot.Column < 0 || slot.Column >= activeColumns
                    || !slot.IsUnlocked
                    || !slot.gameObject.activeInHierarchy)
                {
                    continue;
                }

                Vector2 diff = (Vector2)slot.transform.position - (Vector2)worldPosition;
                float distSqr = diff.sqrMagnitude;
                if (distSqr > thresholdSqr)
                {
                    continue;
                }

                float score = Mathf.Sqrt(distSqr);
                if (draggedBird != null && resolver != null && draggedBird.CurrentSlot != slot)
                {
                    MergeType preview = resolver.EvaluateInteraction(draggedBird, slot, out _);
                    if (preview == MergeType.LevelUp || preview == MergeType.HybridMix)
                    {
                        score *= MergePriorityDistanceFactor;
                    }
                }

                if (score < bestScore)
                {
                    bestScore = score;
                    bestSlot = slot;
                }
            }

            return bestSlot;
        }

        public void ShowSlotsForDrag(BirdUnit draggedBird, MergeResolver resolver)
        {
            for (int i = 0; i < slots.Count; i++)
            {
                NestSlot slot = slots[i];
                if (slot == null || !slot.IsUnlocked || !slot.gameObject.activeInHierarchy)
                {
                    continue;
                }

                slot.SetFrameVisibility(true, visibleAlpha: NestSlot.DragNestAlpha, instant: false);

                if (draggedBird == null || resolver == null || draggedBird.CurrentSlot == slot)
                {
                    slot.SetHighlight(SlotHighlightState.None);
                    continue;
                }

                MergeType preview = resolver.EvaluateInteraction(draggedBird, slot, out _);
                switch (preview)
                {
                    case MergeType.HybridMix:
                        slot.SetHighlight(SlotHighlightState.HybridMix);
                        break;
                    case MergeType.LevelUp:
                        slot.SetHighlight(SlotHighlightState.LevelUp);
                        break;
                    case MergeType.Move:
                        slot.SetHighlight(SlotHighlightState.EmptyAvailable);
                        break;
                    default:
                        slot.SetHighlight(SlotHighlightState.None);
                        break;
                }
            }
        }

        public void HideSlotsAfterDrag()
        {
            for (int i = 0; i < slots.Count; i++)
            {
                NestSlot slot = slots[i];
                if (slot != null)
                {
                    slot.SetFrameVisibility(false, visibleAlpha: NestSlot.DragNestAlpha, instant: false);
                    slot.SetHighlight(SlotHighlightState.None);
                }
            }
        }

        public void ClearAllHighlights()
        {
            for (int i = 0; i < slots.Count; i++)
            {
                if (slots[i] != null)
                {
                    slots[i].SetHighlight(SlotHighlightState.None);
                }
            }
        }

        public Vector3 GetSlotWorldPosition(int row, int column, int totalRows, int totalColumns)
        {
            RecalculateLayoutMetrics(totalRows, totalColumns);
            float startX = -((totalColumns - 1) * _currentCellStep) * 0.5f;
            float startY = ((totalRows - 1) * _currentCellStep) * 0.5f;

            Vector3 origin = slotsRoot != null ? slotsRoot.position : transform.position;
            return new Vector3(
                origin.x + startX + column * _currentCellStep,
                origin.y + startY - row * _currentCellStep,
                0f);
        }

        private void BuildOrEnsureGrid(int rows, int columns)
        {
            EnsureContainers();
            RecalculateLayoutMetrics(rows, columns);

            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < columns; c++)
                {
                    NestSlot existing = GetSlot(r, c);
                    if (existing == null)
                    {
                        if (slotPrefab == null)
                        {
                            Debug.LogWarning("[GridManager] Slot prefab is missing; cannot instantiate NestSlot.");
                            continue;
                        }

                        NestSlot created = Instantiate(slotPrefab, slotsRoot);
                        created.Configure(r, c, unlocked: true);
                        slots.Add(created);
                    }
                    else
                    {
                        existing.Configure(r, c, unlocked: true);
                    }
                }
            }

            RepositionExistingSlotsAndBirds();
        }

        private void RepositionExistingSlotsAndBirds()
        {
            for (int i = 0; i < slots.Count; i++)
            {
                NestSlot slot = slots[i];
                if (slot == null)
                {
                    continue;
                }

                bool withinActive = slot.Row < activeRows && slot.Column < activeColumns;
                slot.gameObject.SetActive(withinActive && slot.IsUnlocked);

                if (!withinActive)
                {
                    continue;
                }

                slot.transform.position = GetSlotWorldPosition(slot.Row, slot.Column, activeRows, activeColumns);
                slot.transform.localScale = Vector3.one * _currentSlotScale;

                if (!slot.IsEmpty && slot.CurrentBird != null)
                {
                    slot.CurrentBird.SetHomeScale(_currentSlotScale);
                    slot.CurrentBird.SnapToSlot();
                }
            }
        }

        private void RecalculateLayoutMetrics(int rows, int columns)
        {
            int safeRows = Mathf.Max(1, rows);
            int safeCols = Mathf.Max(1, columns);

            float stepX = gridAreaSize.x / safeCols;
            float stepY = gridAreaSize.y / safeRows;
            _currentCellStep = Mathf.Min(stepX, stepY);
            _currentSlotScale = _currentCellStep * (1f - slotPaddingRatio);
        }

        private void EnsureContainers()
        {
            if (slotsRoot == null)
            {
                GameObject go = new GameObject("SlotsRoot");
                go.transform.SetParent(transform, false);
                slotsRoot = go.transform;
            }

            if (birdsRoot == null)
            {
                GameObject go = new GameObject("BirdsRoot");
                go.transform.SetParent(transform, false);
                birdsRoot = go.transform;
            }

            if (projectilesRoot == null)
            {
                GameObject go = new GameObject("ProjectilesRoot");
                go.transform.SetParent(transform, false);
                projectilesRoot = go.transform;
            }
        }
    }
}
