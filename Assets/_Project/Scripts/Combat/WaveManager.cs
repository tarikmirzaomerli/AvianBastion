using System.Collections;
using System.Collections.Generic;
using AvianBastion.Core;
using AvianBastion.Data;
using AvianBastion.Grid;
using UnityEngine;

namespace AvianBastion.Combat
{
    /// <summary>
    /// 6-Wave Stage spawner (~3-4 min per stage):
    /// - Waves 1-2: Single & dual-lane pressures.
    /// - Wave 3 (Mid-Stage Raid): High-HP Elite swarm + Armored vanguard.
    /// - Waves 4-5: Intense simultaneous multi-lane assaults (1.6 - 2.2s intervals).
    /// - Wave 6 (Final): Final wave + Stage Boss (Odd stages: Kadim Orman Golemi, Even stages: Kızıl Kraliçe Eşekarısı).
    /// </summary>
    public class WaveManager : MonoBehaviour
    {
        public const int WavesPerStage = 6;

        [Header("Core References")]
        [SerializeField] private GridManager gridManager;
        [SerializeField] private SacredTree sacredTree;
        [SerializeField] private EnemyBase enemyPrefab;
        [SerializeField] private Transform enemiesRoot;

        [Header("Enemy Archetypes")]
        [SerializeField] private EnemyDataSO fastBugData;
        [SerializeField] private EnemyDataSO armoredBugData;
        [SerializeField] private EnemyDataSO flyingCrowData;
        [SerializeField] private EnemyDataSO forestGolemBossData;
        [SerializeField] private EnemyDataSO swampLeechData;
        [SerializeField] private EnemyDataSO queenHornetBossData;
        [SerializeField] private EnemyDataSO porcupineBugData;
        [SerializeField] private EnemyDataSO shadowShamanData;
        [SerializeField] private EnemyDataSO crystalTortoiseData;
        [SerializeField] private EnemyDataSO vampireBatData;
        [SerializeField] private EnemyDataSO sporePufferData;
        [SerializeField] private EnemyDataSO frostWyvernBossData;
        [SerializeField] private EnemyDataSO mushroomOverlordBossData;

        [Header("Stage Pacing")]
        [SerializeField] private float spawnY = 3.65f;
        [SerializeField] private float initialGraceDelay = 1.6f;
        [SerializeField] private float baseSpawnInterval = 2.15f;
        [SerializeField] private float minSpawnInterval = 1.50f;
        [SerializeField] private float delayBetweenWaves = 2.5f;
        [SerializeField] private int baseEnemiesPerWave = 11;

        private int _currentStage = 1;
        private int _currentWave = 1;
        private int _enemiesSpawnedInWave;
        private int _enemiesTargetForWave;
        private int _totalKilledCount;
        private int _wavePrimaryLane;
        private int _waveSecondaryLane;
        private int _pendingStaggeredSpawns;
        private int _swarmBurstTriggerA;
        private int _swarmBurstTriggerB;
        private int _swarmBurstsTriggeredInWave;
        private float _spawnTimer;
        private float _bossGuardTimer;
        private EnemyBase _activeStageBoss;
        private bool _isStageRunning;
        private bool _isWaitingNextWave;
        private bool _bossPendingAtWaveEnd;
        private bool _allSpawnsCompleted;
        private MetaProgressionManager _metaProgression;

        public int CurrentStage => _currentStage;
        public int CurrentWave => _currentWave;
        public int TotalKilledCount => _totalKilledCount;
        public bool IsStageRunning => _isStageRunning;

        public void ConfigureReferences(
            GridManager manager,
            SacredTree tree,
            EnemyBase prefab,
            Transform container,
            EnemyDataSO fastBug,
            EnemyDataSO armoredBug,
            EnemyDataSO flyingCrow,
            EnemyDataSO bossGolem = null,
            EnemyDataSO swampLeech = null,
            EnemyDataSO bossQueenHornet = null,
            EnemyDataSO porcupineBug = null,
            EnemyDataSO shadowShaman = null,
            EnemyDataSO crystalTortoise = null,
            EnemyDataSO vampireBat = null,
            EnemyDataSO sporePuffer = null,
            EnemyDataSO bossFrostWyvern = null,
            EnemyDataSO bossMushroomOverlord = null)
        {
            gridManager = manager;
            sacredTree = tree;
            enemyPrefab = prefab;
            enemiesRoot = container;
            fastBugData = fastBug;
            armoredBugData = armoredBug;
            flyingCrowData = flyingCrow;
            forestGolemBossData = bossGolem;
            swampLeechData = swampLeech;
            queenHornetBossData = bossQueenHornet;
            porcupineBugData = porcupineBug;
            shadowShamanData = shadowShaman;
            crystalTortoiseData = crystalTortoise;
            vampireBatData = vampireBat;
            sporePufferData = sporePuffer;
            frostWyvernBossData = bossFrostWyvern;
            mushroomOverlordBossData = bossMushroomOverlord;
        }

        public static bool HasStageBoss(int stage)
        {
            return stage >= 1;
        }

        public static EnemyArchetype GetStageBossArchetype(int stage)
        {
            if (stage >= 15 && stage % 10 == 5) return EnemyArchetype.FrostWyvernBoss;       // 15, 25, 35...
            if (stage >= 20 && stage % 10 == 0) return EnemyArchetype.MushroomOverlordBoss;  // 20, 30, 40...
            if (stage > 0 && stage % 2 == 0) return EnemyArchetype.QueenHornetBoss;          // Even: 2, 4, 6, 8, 10...
            return EnemyArchetype.ForestGolemBoss;                                           // Odd: 1, 3, 5, 7, 9...
        }

        public static bool IsQueenHornetStage(int stage)
        {
            return GetStageBossArchetype(stage) == EnemyArchetype.QueenHornetBoss;
        }

        public static string GetStageBossName(int stage)
        {
            if (!HasStageBoss(stage)) return string.Empty;
            switch (GetStageBossArchetype(stage))
            {
                case EnemyArchetype.FrostWyvernBoss: return Loc.T("Buzul Ejderhası", "Frost Wyvern");
                case EnemyArchetype.MushroomOverlordBoss: return Loc.T("Kadim Spor Lordu", "Spore Overlord");
                case EnemyArchetype.QueenHornetBoss: return Loc.T("Kızıl Kraliçe Eşekarısı", "Crimson Queen Hornet");
                default: return Loc.T("Kadim Orman Golemi", "Ancient Forest Golem");
            }
        }

        public static string GetStageMilestoneBadge(int stage)
        {
            switch (stage)
            {
                case 3: return Loc.T("BOSS: ORMAN GOLEMİ", "BOSS: FOREST GOLEM");
                case 4: return Loc.T("YENİ: ZIRHLI GERGEDAN", "NEW: ARMORED RHINO");
                case 6: return Loc.T("BOSS & YENİ: BATAKLIK SÜLÜĞÜ", "BOSS & NEW: SWAMP LEECH");
                case 8: return Loc.T("YENİ: GECE KARGASI (UÇAN)", "NEW: NIGHT CROW (FLYING)");
                case 10: return Loc.T("BÜYÜK BOSS: KRALİÇE EŞEKARISI", "MAJOR BOSS: QUEEN HORNET");
                case 11: return Loc.T("YENİ: DİKENLİ KİRPİ BÖCEĞİ", "NEW: PORCUPINE BUG");
                case 14: return Loc.T("YENİ: GÖLGE ŞAMANI", "NEW: SHADOW SHAMAN");
                case 15: return Loc.T("BÜYÜK BOSS: BUZUL EJDERHASI", "MAJOR BOSS: FROST WYVERN");
                case 18: return Loc.T("YENİ: KRİSTAL KAPLUMBAĞA", "NEW: CRYSTAL TORTOISE");
                case 20: return Loc.T("BÜYÜK BOSS: KADİM SPOR LORDU", "MAJOR BOSS: SPORE OVERLORD");
                case 24: return Loc.T("YENİ: VAMPİR YARASA", "NEW: VAMPIRE BAT");
                case 30: return Loc.T("BOSS & YENİ: SPOR MANTARI", "BOSS & NEW: SPORE PUFFER");
                default:
                    if (stage % 3 == 0) return $"BOSS: {Loc.Upper(GetStageBossName(stage))}";
                    return string.Empty;
            }
        }

        private void Awake()
        {
            if (gridManager == null) gridManager = FindAnyObjectByType<GridManager>();
            if (sacredTree == null) sacredTree = FindAnyObjectByType<SacredTree>();
            if (_metaProgression == null) _metaProgression = FindAnyObjectByType<MetaProgressionManager>();

            if (enemiesRoot == null)
            {
                GameObject go = new GameObject("EnemiesRoot");
                go.transform.SetParent(transform, false);
                enemiesRoot = go.transform;
            }
        }

        private void OnEnable()
        {
            GameEvents.OnEnemyKilled += HandleEnemyKilled;
        }

        private void OnDisable()
        {
            GameEvents.OnEnemyKilled -= HandleEnemyKilled;
        }

        public void BeginStage(int stageNumber)
        {
            StopAllCoroutines();
            _pendingStaggeredSpawns = 0;
            SetEnemiesVisible(true);
            _currentStage = Mathf.Max(1, stageNumber);
            _currentWave = 1;
            _totalKilledCount = 0;
            _enemiesSpawnedInWave = 0;
            _enemiesTargetForWave = CalculateWaveEnemyCount(_currentStage, _currentWave);
            ConfigureWaveSwarmBursts();
            PickWaveFocusLanes();
            _spawnTimer = initialGraceDelay;
            _bossGuardTimer = 4.5f;
            _activeStageBoss = null;
            _isWaitingNextWave = false;
            _bossPendingAtWaveEnd = false;
            _allSpawnsCompleted = false;
            _isStageRunning = true;

            GameEvents.RaiseWaveChanged(_currentWave);
        }

        public void StopStage()
        {
            _isStageRunning = false;
            StopAllCoroutines();
            _pendingStaggeredSpawns = 0;
            _activeStageBoss = null;
        }

        public void SetEnemiesVisible(bool visible)
        {
            if (enemiesRoot != null)
            {
                enemiesRoot.gameObject.SetActive(visible);
            }
        }

        private void Update()
        {
            if (!_isStageRunning)
            {
                return;
            }

            if (sacredTree != null && sacredTree.IsDefeated)
            {
                _isStageRunning = false;
                return;
            }

            if (enemyPrefab == null || gridManager == null)
            {
                return;
            }

            // Once all 6 waves + Boss have spawned, spawn Boss Side-Lane Guards on Stage 3+ (and light support on Stage 2; none on Stage 1!)
            if (_allSpawnsCompleted)
            {
                if (_activeStageBoss != null && _activeStageBoss.IsAlive)
                {
                    if (_currentStage >= 2)
                    {
                        _bossGuardTimer -= Time.deltaTime;
                        if (_bossGuardTimer <= 0f)
                        {
                            _bossGuardTimer = _currentStage >= 3 ? 4.0f : 6.5f;
                            SpawnBossSideLaneGuards(_currentStage >= 3 ? 2 : 1);
                        }
                    }
                }
                else
                {
                    _activeStageBoss = null;
                }

                if (_pendingStaggeredSpawns <= 0 && EnemyBase.ActiveEnemies.Count == 0)
                {
                    _isStageRunning = false;
                    GameEvents.RaiseStageCleared(_currentStage);
                }

                return;
            }

            _spawnTimer -= Time.deltaTime;
            if (_spawnTimer > 0f)
            {
                return;
            }

            if (_bossPendingAtWaveEnd)
            {
                SpawnStageBoss();
                _bossPendingAtWaveEnd = false;
                _allSpawnsCompleted = true;
                return;
            }

            if (_isWaitingNextWave)
            {
                StartNextWave();
                return;
            }

            SpawnNextWaveEnemy();
            _enemiesSpawnedInWave++;

            if (_enemiesSpawnedInWave >= _enemiesTargetForWave)
            {
                if (_currentWave >= WavesPerStage)
                {
                    if (HasStageBoss(_currentStage))
                    {
                        // Boss milestone stage (Stage 3, 10, 15, 20...): spawn the Stage Boss!
                        _bossPendingAtWaveEnd = true;
                        _spawnTimer = 1.6f;
                    }
                    else
                    {
                        // Non-boss stage (Stage 1, 2, 4..9, 11..14...): finish when wave enemies are cleared
                        _allSpawnsCompleted = true;
                    }
                }
                else
                {
                    _isWaitingNextWave = true;
                    _spawnTimer = delayBetweenWaves;
                }
            }
            else
            {
                _spawnTimer = CalculateSpawnInterval(_currentStage, _currentWave);
            }
        }

        public bool HasTargetableEnemyInColumn(int column, BirdAttackTag birdAttackTags, float minY)
        {
            List<EnemyBase> enemies = EnemyBase.ActiveEnemies;
            for (int i = 0; i < enemies.Count; i++)
            {
                EnemyBase enemy = enemies[i];
                if (enemy == null || !enemy.IsAlive)
                {
                    continue;
                }

                if (enemy.LaneColumn != column)
                {
                    continue;
                }

                if (enemy.transform.position.y <= minY)
                {
                    continue;
                }

                if (enemy.CanBeHitBy(birdAttackTags))
                {
                    return true;
                }
            }

            return false;
        }

        private void StartNextWave()
        {
            _currentWave++;
            _enemiesSpawnedInWave = 0;
            _enemiesTargetForWave = CalculateWaveEnemyCount(_currentStage, _currentWave);
            ConfigureWaveSwarmBursts();
            PickWaveFocusLanes();
            _isWaitingNextWave = false;
            _spawnTimer = 0.8f;
            GameEvents.RaiseWaveChanged(_currentWave);
        }

        private void ConfigureWaveSwarmBursts()
        {
            _swarmBurstsTriggeredInWave = 0;

            // Stage 1 Onboarding Shield: Swarm Bursts are completely OFF in Stage 1!
            if (_currentStage <= 1)
            {
                _swarmBurstTriggerA = -1;
                _swarmBurstTriggerB = -1;
                return;
            }

            if (_currentWave == 4 || _currentWave == 5)
            {
                if (_currentStage == 2)
                {
                    // Stage 2 Warmup: at most 1 Swarm Burst per wave
                    _swarmBurstTriggerA = Mathf.Max(4, Mathf.RoundToInt(_enemiesTargetForWave * 0.55f));
                    _swarmBurstTriggerB = -1;
                }
                else
                {
                    // Stage 3+: full 2 Swarm Bursts per wave
                    _swarmBurstTriggerA = Mathf.Max(3, Mathf.RoundToInt(_enemiesTargetForWave * 0.32f));
                    _swarmBurstTriggerB = Mathf.Max(_swarmBurstTriggerA + 3, Mathf.RoundToInt(_enemiesTargetForWave * 0.72f));
                }
            }
            else
            {
                _swarmBurstTriggerA = -1;
                _swarmBurstTriggerB = -1;
            }
        }

        private void PickWaveFocusLanes()
        {
            int activeCols = gridManager != null ? Mathf.Max(1, gridManager.ActiveColumns) : 3;
            _wavePrimaryLane = Random.Range(0, activeCols);
            _waveSecondaryLane = activeCols > 1 ? (_wavePrimaryLane + Random.Range(1, activeCols)) % activeCols : 0;
        }

        private int CalculateWaveEnemyCount(int stage, int wave)
        {
            // Sweet-Spot 6-wave density: 11 -> 13 -> 15 -> 17 -> 19 -> 18 (+ gentle stage & dynamic power bonus)
            int baseCount;
            switch (wave)
            {
                case 1: baseCount = baseEnemiesPerWave; break;         // 11
                case 2: baseCount = baseEnemiesPerWave + 2; break;     // 13
                case 3: baseCount = baseEnemiesPerWave + 4; break;     // 15 (Ara Baskın - Elit +45% HP)
                case 4: baseCount = baseEnemiesPerWave + 6; break;     // 17
                case 5: baseCount = baseEnemiesPerWave + 8; break;     // 19 (Ağır Baskın - Elit +45% HP)
                default: baseCount = baseEnemiesPerWave + 7; break;    // 18 + 6-Kalkanlı Boss
            }

            int stageExtra = Mathf.Min(10, (stage - 1) / 2);
            float extraPower = GetExtraSquadPower();
            int dynamicExtra = extraPower > 0.5f ? Mathf.Clamp(Mathf.CeilToInt(extraPower * 0.30f), 1, 4) : 0;
            return baseCount + stageExtra + dynamicExtra;
        }

        private float GetExtraSquadPower()
        {
            if (gridManager == null) return 0f;
            // Baseline 2 Lv.1 starter birds = 2.0 power; power above that scales threats dynamically
            return Mathf.Max(0f, gridManager.TotalSquadPower - 2.0f);
        }

        private float CalculateDynamicPowerHpMultiplier()
        {
            // Balanced Dynamic Difficulty: +6.5% HP per extra squad power unit, capped at 2.85x so merging always rewards the player!
            return Mathf.Min(2.85f, 1f + GetExtraSquadPower() * 0.065f);
        }

        private float CalculateSpawnInterval(int stage, int wave)
        {
            // Tighter roguelite pressure: 1.50 - 2.15s spawn interval band
            float waveOffset = (wave - 1) * 0.12f;
            float stageOffset = (stage - 1) * 0.028f;
            return Mathf.Clamp(baseSpawnInterval - waveOffset - stageOffset, minSpawnInterval, 2.15f);
        }

        private float CalculateSpeedMultiplier(int stage)
        {
            // Balanced 30-Stage Speed Scaling: +3.0% per stage, capped at 1.48x so Stages 20-30 stay reactable
            return Mathf.Min(1.48f, 1f + Mathf.Max(0, stage - 1) * 0.030f);
        }

        public static float GetStageBaseHpMultiplier(int stage)
        {
            // Verified 30-stage Roguelite difficulty curve:
            // Stage 1: 1.00x (clean onboarding), Stage 2: 1.12x (first friction),
            // Stages 3-10: steeper 1.80x -> 4.18x (+34%/stage) for genuine Amber grind loop,
            // Stages 11-20: +16%/stage, Stages 21-30: +12%/stage (zero impossible walls).
            if (stage <= 1) return 1.00f;
            if (stage == 2) return 1.12f;
            if (stage <= 10)
            {
                return 1.80f + (stage - 3) * 0.34f;
            }
            if (stage <= 20)
            {
                return 1.80f + 7f * 0.34f + (stage - 10) * 0.16f;
            }
            return 1.80f + 7f * 0.34f + 10f * 0.16f + (stage - 20) * 0.12f;
        }

        public static float GetBossToughnessMultiplier(int stage)
        {
            if (stage <= 1) return 1.45f;
            if (stage == 2) return 1.60f;
            bool isMajorMilestoneBoss = (stage % 3 == 0) || (stage % 5 == 0);
            if (stage >= 20)
            {
                return isMajorMilestoneBoss ? 2.45f : 2.10f;
            }
            return isMajorMilestoneBoss ? 2.75f : 2.35f;
        }

        public static int GetBossMagicShieldHits(int stage)
        {
            if (stage <= 1) return 5;
            if (stage == 2) return 6;
            if (stage >= 10 && (stage % 5 == 0 || stage % 3 == 0)) return 9;
            return 8;
        }

        private static float GetIntraWaveHpMultiplier(int stage, int wave)
        {
            // Stage 1 Onboarding (Pyro-only start): fair 1.00x -> 1.52x curve
            if (stage <= 1)
            {
                switch (wave)
                {
                    case 1: return 1.00f;
                    case 2: return 1.06f;
                    case 3: return 1.16f;
                    case 4: return 1.28f;
                    case 5: return 1.40f;
                    default: return 1.52f;
                }
            }

            // Stage 2 Ramp: first real friction (pushes player toward upgrades/2nd bird)
            if (stage == 2)
            {
                switch (wave)
                {
                    case 1: return 1.00f;
                    case 2: return 1.10f;
                    case 3: return 1.22f;
                    case 4: return 1.38f;
                    case 5: return 1.52f;
                    default: return 1.65f;
                }
            }

            // Stage 3+ Roguelite Threat Curve (1-2 notches harder than original)
            switch (wave)
            {
                case 1: return 1.22f;
                case 2: return 1.55f;
                case 3: return 2.15f;
                case 4: return 2.85f;
                case 5: return 3.45f;
                default: return 3.80f;
            }
        }

        private float CalculateHpMultiplier(int stage, int wave)
        {
            float stageMult = GetStageBaseHpMultiplier(stage);
            float waveMult = GetIntraWaveHpMultiplier(stage, wave);
            return stageMult * waveMult * CalculateDynamicPowerHpMultiplier();
        }

        private void SpawnNextWaveEnemy()
        {
            int activeCols = Mathf.Max(1, gridManager.ActiveColumns);
            int laneColumn = PickLaneForCurrentWave(activeCols);

            bool isEliteWave = (_currentWave == 3 || _currentWave == 5);
            bool isArmoredVanguard = _currentStage >= 2 && isEliteWave && (_enemiesSpawnedInWave % 4 == 0) && armoredBugData != null;
            bool isEliteSwarm = isEliteWave && !isArmoredVanguard && (_enemiesSpawnedInWave % 2 == 1);

            EnemyDataSO chosenData = isArmoredVanguard
                ? armoredBugData
                : PickEnemyForStageAndWave(_currentStage, _currentWave, _enemiesSpawnedInWave);

            if (chosenData == null)
            {
                return;
            }

            // Stage 1 elites get +25% HP; Stage 2+ elites get full +45% HP!
            float baseHpScale = CalculateHpMultiplier(_currentStage, _currentWave);
            float eliteBonus = _currentStage <= 1 ? 1.25f : 1.45f;
            float hpScale = baseHpScale * (isEliteSwarm ? eliteBonus : 1f);
            float speedScale = CalculateSpeedMultiplier(_currentStage);

            SpawnSingleEnemy(chosenData, laneColumn, hpScale, speedScale, isElite: isEliteSwarm);

            // Trigger Rapid Swarm Bursts during Waves 4 and 5 (OFF in Stage 1, max 1/wave in Stage 2, 2/wave in Stage 3+!)
            int maxBurstsThisStage = _currentStage <= 1 ? 0 : (_currentStage == 2 ? 1 : 2);
            if ((_currentWave == 4 || _currentWave == 5) && _swarmBurstsTriggeredInWave < maxBurstsThisStage)
            {
                if (_enemiesSpawnedInWave == _swarmBurstTriggerA || _enemiesSpawnedInWave == _swarmBurstTriggerB)
                {
                    _swarmBurstsTriggeredInWave++;
                    int burstLane = PickSmartWeakOrRandomLane(activeCols);
                    int burstCount = _currentStage == 2 ? 3 : Random.Range(3, 5); // 3 in Stage 2, 3-4 in Stage 3+
                    StartCoroutine(SpawnSwarmBurstRoutine(burstLane, burstCount, baseHpScale * 0.85f, speedScale * 1.06f));
                }
            }

            // Staggered Multi-Lane Pressure:
            // - Wave 1: Single-lane focused (no flank spawns)
            // - Waves 2-4: At most 2 lanes, staggered by 0.75s delay!
            // - Waves 5-6: Up to 3 lanes intense pressure (staggered 0.75s / 1.15s)!
            if (_currentWave >= 2 && activeCols > 1)
            {
                int extraLanes = 0;
                if (_currentWave <= 4)
                {
                    // Waves 2-4: max 2 lanes (flank spawns on every 2nd beat with 0.75s delay)
                    extraLanes = (_enemiesSpawnedInWave % 2 == 1) ? 1 : 0;
                }
                else
                {
                    // Waves 5-6: 2 lanes regularly, and 3-lane intense pressure on every 3rd beat!
                    extraLanes = (activeCols >= 3 && _enemiesSpawnedInWave % 3 == 2) ? 2 : ((_enemiesSpawnedInWave % 2 == 1) ? 1 : 0);
                }

                int usedLaneA = laneColumn;
                int usedLaneB = -1;
                for (int e = 0; e < extraLanes; e++)
                {
                    float smartFocusChance = GetWeakLaneFocusChance();
                    int flankLane = (_currentWave >= 3 && smartFocusChance > 0f && Random.value < smartFocusChance)
                        ? PickWeakestDistinctLane(activeCols, usedLaneA, usedLaneB)
                        : PickDistinctLane(activeCols, usedLaneA, usedLaneB);
                    if (flankLane < 0) break;
                    if (usedLaneB < 0) usedLaneB = flankLane;

                    bool flankElite = isEliteWave && (e == 0) && (_enemiesSpawnedInWave % 4 == 3);
                    EnemyDataSO flankData = PickEnemyForStageAndWave(_currentStage, _currentWave, _enemiesSpawnedInWave + e + 1);
                    if (flankData != null)
                    {
                        float flankHp = baseHpScale * (flankElite ? eliteBonus : 0.90f);
                        float staggerDelay = 0.75f + e * 0.40f;
                        StartCoroutine(SpawnDelayedFlankEnemy(flankData, flankLane, flankHp, speedScale, flankElite, staggerDelay));
                    }
                }
            }
        }

        private IEnumerator SpawnSwarmBurstRoutine(int laneColumn, int count, float hpScale, float speedScale)
        {
            _pendingStaggeredSpawns += count;
            int safeLane = Mathf.Clamp(laneColumn, 0, Mathf.Max(0, gridManager.ActiveColumns - 1));

            for (int i = 0; i < count; i++)
            {
                if (i > 0)
                {
                    yield return new WaitForSeconds(0.45f);
                }

                _pendingStaggeredSpawns = Mathf.Max(0, _pendingStaggeredSpawns - 1);

                if (!_isStageRunning || (sacredTree != null && sacredTree.IsDefeated) || gridManager == null || fastBugData == null)
                {
                    _pendingStaggeredSpawns = Mathf.Max(0, _pendingStaggeredSpawns - (count - 1 - i));
                    yield break;
                }

                int liveLane = Mathf.Clamp(safeLane, 0, Mathf.Max(0, gridManager.ActiveColumns - 1));
                SpawnSingleEnemy(fastBugData, liveLane, hpScale, speedScale, isElite: false);
            }
        }

        private void SpawnBossSideLaneGuards(int guardCount = 2)
        {
            if (_activeStageBoss == null || !_activeStageBoss.IsAlive || gridManager == null || guardCount <= 0)
            {
                return;
            }

            int activeCols = Mathf.Max(1, gridManager.ActiveColumns);
            int bossLane = Mathf.Clamp(_activeStageBoss.LaneColumn, 0, activeCols - 1);

            int guardLaneA = activeCols > 1 ? PickWeakestDistinctLane(activeCols, bossLane, -1) : bossLane;
            int guardLaneB = activeCols > 2 ? PickWeakestDistinctLane(activeCols, bossLane, guardLaneA) : guardLaneA;

            float guardHpScale = CalculateHpMultiplier(_currentStage, 3) * 0.90f;
            float speedScale = CalculateSpeedMultiplier(_currentStage);

            EnemyDataSO guardDataA = PickEnemyForStageAndWave(_currentStage, _currentWave, _totalKilledCount + 1);
            EnemyDataSO guardDataB = PickEnemyForStageAndWave(_currentStage, _currentWave, _totalKilledCount + 2);
            if (guardDataA == null) guardDataA = fastBugData;
            if (guardDataB == null) guardDataB = fastBugData;

            if (guardDataA != null && guardLaneA >= 0)
            {
                SpawnSingleEnemy(guardDataA, guardLaneA, guardHpScale, speedScale, isElite: false);
            }

            if (guardCount >= 2 && guardDataB != null && guardLaneB >= 0)
            {
                float delay = guardLaneB == guardLaneA ? 0.55f : 0.22f;
                StartCoroutine(SpawnDelayedFlankEnemy(guardDataB, guardLaneB, guardHpScale, speedScale, isElite: false, delaySeconds: delay));
            }
        }

        private IEnumerator SpawnDelayedFlankEnemy(
            EnemyDataSO data,
            int laneColumn,
            float hpScale,
            float speedScale,
            bool isElite,
            float delaySeconds)
        {
            _pendingStaggeredSpawns++;
            yield return new WaitForSeconds(delaySeconds);
            _pendingStaggeredSpawns = Mathf.Max(0, _pendingStaggeredSpawns - 1);

            if (!_isStageRunning || (sacredTree != null && sacredTree.IsDefeated) || data == null || gridManager == null)
            {
                yield break;
            }

            int safeLane = Mathf.Clamp(laneColumn, 0, Mathf.Max(0, gridManager.ActiveColumns - 1));
            SpawnSingleEnemy(data, safeLane, hpScale, speedScale, isElite);
        }

        private static int PickDistinctLane(int activeCols, int excludedA, int excludedB)
        {
            List<int> candidates = new List<int>(activeCols);
            for (int c = 0; c < activeCols; c++)
            {
                if (c != excludedA && c != excludedB)
                {
                    candidates.Add(c);
                }
            }

            if (candidates.Count == 0) return -1;
            return candidates[Random.Range(0, candidates.Count)];
        }

        private int PickWeakestDistinctLane(int activeCols, int excludedA, int excludedB)
        {
            if (gridManager == null)
            {
                return PickDistinctLane(activeCols, excludedA, excludedB);
            }

            float minPower = float.MaxValue;
            List<int> weakest = new List<int>(activeCols);

            for (int c = 0; c < activeCols; c++)
            {
                if (c == excludedA || c == excludedB)
                {
                    continue;
                }

                float power = gridManager.GetColumnPower(c);
                if (power < minPower - 0.05f)
                {
                    minPower = power;
                    weakest.Clear();
                    weakest.Add(c);
                }
                else if (Mathf.Abs(power - minPower) <= 0.05f)
                {
                    weakest.Add(c);
                }
            }

            if (weakest.Count == 0) return -1;
            return weakest[Random.Range(0, weakest.Count)];
        }

        private float GetWeakLaneFocusChance()
        {
            // Stage 1: OFF (fair random lane distribution)
            // Stage 2: 40% gentle focus
            // Stage 3+: Full 65% smart weak/empty-lane targeting
            if (_currentStage <= 1) return 0f;
            if (_currentStage == 2) return 0.40f;
            return 0.65f;
        }

        private int PickSmartWeakOrRandomLane(int activeCols)
        {
            if (activeCols <= 1) return 0;

            float focusChance = GetWeakLaneFocusChance();
            if (gridManager != null && focusChance > 0f && Random.value < focusChance)
            {
                int weakLane = PickWeakestDistinctLane(activeCols, -1, -1);
                if (weakLane >= 0) return weakLane;
            }

            return Random.Range(0, activeCols);
        }

        private int PickLaneForCurrentWave(int activeCols)
        {
            if (activeCols <= 1) return 0;

            // Wave 1: Single-lane focused!
            if (_currentWave == 1)
            {
                return _wavePrimaryLane % activeCols;
            }

            // Wave 2: Dual-lane alternating pressure
            if (_currentWave == 2)
            {
                return (_enemiesSpawnedInWave % 2 == 0) ? (_wavePrimaryLane % activeCols) : (_waveSecondaryLane % activeCols);
            }

            // Waves 3-6: Smart Weak-Lane Targeting (65% weakest/empty lane, 35% random lane)
            return PickSmartWeakOrRandomLane(activeCols);
        }

        private void SpawnSingleEnemy(EnemyDataSO data, int laneColumn, float hpScale, float speedScale, bool isElite)
        {
            float laneX = gridManager.GetColumnWorldX(laneColumn);
            Vector3 spawnPos = new Vector3(laneX, spawnY, 0f);
            EnemyBase enemy = Instantiate(enemyPrefab, spawnPos, Quaternion.identity, enemiesRoot);
            enemy.Initialize(data, laneColumn, hpScale, gridManager, sacredTree, this, speedScale, isSplitChild: false, laneOffsetX: 0f, isElite: isElite);
        }

        public void SpawnLeechSplitBabies(Vector3 originPos, EnemyDataSO leechData, int laneColumn, float parentMaxHp, float speedScale)
        {
            if (enemyPrefab == null || leechData == null || gridManager == null)
            {
                return;
            }

            float babyHpMultiplier = Mathf.Max(0.25f, (parentMaxHp * 0.42f) / Mathf.Max(1f, leechData.MaxHp));
            float[] offsets = { -0.26f, 0.26f };

            for (int i = 0; i < 2; i++)
            {
                Vector3 pos = originPos + new Vector3(offsets[i], 0.12f, 0f);
                EnemyBase baby = Instantiate(enemyPrefab, pos, Quaternion.identity, enemiesRoot);
                baby.Initialize(leechData, laneColumn, babyHpMultiplier, gridManager, sacredTree, this, speedScale, isSplitChild: true, laneOffsetX: offsets[i]);
            }
        }

        public void SpawnOverlordMinions(Vector3 originPos, int laneColumn, float speedScale)
        {
            if (enemyPrefab == null || fastBugData == null || gridManager == null)
            {
                return;
            }

            float minionHpScale = CalculateHpMultiplier(_currentStage, _currentWave) * 0.55f;
            float[] offsets = { -0.28f, 0.28f };
            for (int i = 0; i < 2; i++)
            {
                Vector3 pos = originPos + new Vector3(offsets[i], -0.18f, 0f);
                EnemyBase minion = Instantiate(enemyPrefab, pos, Quaternion.identity, enemiesRoot);
                minion.Initialize(fastBugData, laneColumn, minionHpScale, gridManager, sacredTree, this, speedScale * 1.15f, isSplitChild: true, laneOffsetX: offsets[i]);
            }
        }

        private void SpawnStageBoss()
        {
            EnemyArchetype bossArchetype = GetStageBossArchetype(_currentStage);
            EnemyDataSO bossData;
            switch (bossArchetype)
            {
                case EnemyArchetype.FrostWyvernBoss:
                    bossData = frostWyvernBossData != null ? frostWyvernBossData : forestGolemBossData;
                    break;
                case EnemyArchetype.MushroomOverlordBoss:
                    bossData = mushroomOverlordBossData != null ? mushroomOverlordBossData : forestGolemBossData;
                    break;
                case EnemyArchetype.QueenHornetBoss:
                    bossData = queenHornetBossData != null ? queenHornetBossData : forestGolemBossData;
                    break;
                default:
                    bossData = forestGolemBossData != null ? forestGolemBossData : armoredBugData;
                    break;
            }

            if (bossData == null)
            {
                return;
            }

            int activeCols = Mathf.Max(1, gridManager.ActiveColumns);
            int laneColumn = Random.Range(0, activeCols);
            float laneX = gridManager.GetColumnWorldX(laneColumn);
            Vector3 spawnPos = new Vector3(laneX, spawnY, 0f);
            float bossHpScale = GetStageBaseHpMultiplier(_currentStage) * GetBossToughnessMultiplier(_currentStage) * CalculateDynamicPowerHpMultiplier();
            float speedScale = CalculateSpeedMultiplier(_currentStage);

            // Prevent soft-lock on early flying bosses if player hasn't unlocked AntiAir Volt yet
            if (_metaProgression == null) _metaProgression = FindAnyObjectByType<MetaProgressionManager>();
            bool hasAntiAirUnlocked = _metaProgression != null && _metaProgression.IsBirdUnlocked("base_simsek_ispinozu");
            bool swoopLow = bossData.IsFlying && _currentStage < 6 && !hasAntiAirUnlocked;

            // Boss Magic Shield scales up so Bosses feel like climactic defensive checks!
            int shieldOverride = GetBossMagicShieldHits(_currentStage);
            EnemyBase boss = Instantiate(enemyPrefab, spawnPos, Quaternion.identity, enemiesRoot);
            boss.Initialize(bossData, laneColumn, bossHpScale, gridManager, sacredTree, this, speedScale, isSplitChild: false, laneOffsetX: 0f, isElite: false, forceGroundTargetable: swoopLow, magicShieldHitsOverride: shieldOverride);
            _activeStageBoss = boss;
            _bossGuardTimer = _currentStage >= 3 ? 4.0f : 6.5f;
            CameraShaker.TriggerShake(0.22f, 0.12f);

            if (bossArchetype == EnemyArchetype.QueenHornetBoss) SoundManager.PlayHornetBuzz();
            else if (bossArchetype == EnemyArchetype.FrostWyvernBoss) SoundManager.PlayFrostBreath();
            else if (bossArchetype == EnemyArchetype.MushroomOverlordBoss) SoundManager.PlaySporeCloud();
        }

        private EnemyDataSO PickEnemyForStageAndWave(int stage, int wave, int spawnIndex)
        {
            EnemyDataSO picked = PickRawEnemyForStage(stage);

            // Hard Rule: NEVER spawn ArmoredBug or heavy armored CrystalTortoise in Wave 1 of ANY stage!
            if (wave <= 1 && picked != null && (picked.IsArmored || picked.Archetype == EnemyArchetype.ArmoredBug || picked.Archetype == EnemyArchetype.CrystalTortoise))
            {
                return fastBugData;
            }

            return picked;
        }

        private EnemyDataSO PickRawEnemyForStage(int stage)
        {
            // Stages 1-3: Shadow Bug base waves (Wave 3 & 5 add Armored Vanguard in SpawnNextWaveEnemy)
            if (stage <= 3)
            {
                return fastBugData;
            }

            // Stage 4-5: Shadow Bug + Armored Bug
            if (stage <= 5)
            {
                float armoredChance = stage == 4 ? 0.26f : 0.34f;
                return (Random.value < armoredChance && armoredBugData != null) ? armoredBugData : fastBugData;
            }

            // Stage 6-7: adds Swamp Leech
            if (stage <= 7)
            {
                float roll = Random.value;
                if (roll < 0.28f && swampLeechData != null) return swampLeechData;
                if (roll < 0.54f && armoredBugData != null) return armoredBugData;
                return fastBugData;
            }

            // Stage 8-10: adds Flying Night Crow
            if (stage <= 10)
            {
                float roll = Random.value;
                if (roll < 0.24f && flyingCrowData != null) return flyingCrowData;
                if (roll < 0.46f && swampLeechData != null) return swampLeechData;
                if (roll < 0.68f && armoredBugData != null) return armoredBugData;
                return fastBugData;
            }

            // Stage 11-13: adds Porcupine Bug
            if (stage <= 13)
            {
                float roll = Random.value;
                if (roll < 0.24f && porcupineBugData != null) return porcupineBugData;
                if (roll < 0.44f && flyingCrowData != null) return flyingCrowData;
                if (roll < 0.62f && swampLeechData != null) return swampLeechData;
                if (roll < 0.80f && armoredBugData != null) return armoredBugData;
                return fastBugData;
            }

            // Stage 14-17: adds Shadow Shaman
            if (stage <= 17)
            {
                float r = Random.value;
                if (r < 0.18f && shadowShamanData != null) return shadowShamanData;
                if (r < 0.36f && porcupineBugData != null) return porcupineBugData;
                if (r < 0.54f && flyingCrowData != null) return flyingCrowData;
                if (r < 0.70f && swampLeechData != null) return swampLeechData;
                if (r < 0.86f && armoredBugData != null) return armoredBugData;
                return fastBugData;
            }

            // Stage 18-23: adds Crystal Tortoise (Heavy elemental-resistant tank)
            if (stage <= 23)
            {
                float r = Random.value;
                if (r < 0.18f && crystalTortoiseData != null) return crystalTortoiseData;
                if (r < 0.34f && shadowShamanData != null) return shadowShamanData;
                if (r < 0.50f && porcupineBugData != null) return porcupineBugData;
                if (r < 0.66f && flyingCrowData != null) return flyingCrowData;
                if (r < 0.80f && swampLeechData != null) return swampLeechData;
                if (r < 0.90f && armoredBugData != null) return armoredBugData;
                return fastBugData;
            }

            // Stage 24-29: adds Vampire Bat (Fast flying lane-shifter)
            if (stage <= 29)
            {
                float r = Random.value;
                if (r < 0.18f && vampireBatData != null) return vampireBatData;
                if (r < 0.34f && crystalTortoiseData != null) return crystalTortoiseData;
                if (r < 0.48f && shadowShamanData != null) return shadowShamanData;
                if (r < 0.62f && porcupineBugData != null) return porcupineBugData;
                if (r < 0.74f && flyingCrowData != null) return flyingCrowData;
                if (r < 0.84f && swampLeechData != null) return swampLeechData;
                if (r < 0.92f && armoredBugData != null) return armoredBugData;
                return fastBugData;
            }

            // Stage 30+: Full 30-Stage Ecosystem — adds Spore Puffer (Toxic spore death cloud!)
            float roll30 = Random.value;
            if (roll30 < 0.16f && sporePufferData != null) return sporePufferData;
            if (roll30 < 0.30f && vampireBatData != null) return vampireBatData;
            if (roll30 < 0.44f && crystalTortoiseData != null) return crystalTortoiseData;
            if (roll30 < 0.56f && shadowShamanData != null) return shadowShamanData;
            if (roll30 < 0.68f && porcupineBugData != null) return porcupineBugData;
            if (roll30 < 0.78f && flyingCrowData != null) return flyingCrowData;
            if (roll30 < 0.86f && swampLeechData != null) return swampLeechData;
            if (roll30 < 0.93f && armoredBugData != null) return armoredBugData;
            return fastBugData;
        }

        private void HandleEnemyKilled(GameObject enemyObj, int reward)
        {
            _totalKilledCount++;
        }
    }
}
