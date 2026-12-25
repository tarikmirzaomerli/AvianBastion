using System.Collections.Generic;
using AvianBastion.Combat;
using AvianBastion.Data;
using AvianBastion.Grid;
using UnityEngine;

namespace AvianBastion.Core
{
    /// <summary>
    /// Holds active Roguelite run upgrades, rolls 3-card level-up selections,
    /// applies card effects, and triggers Chaos Synergy merge lightning strikes.
    /// </summary>
    public class RogueliteModifierManager : MonoBehaviour
    {
        private static Material _sharedChaosBoltMaterial;

        [Header("Core References")]
        [SerializeField] private GridManager gridManager;
        [SerializeField] private MergeResolver mergeResolver;
        [SerializeField] private SacredTree sacredTree;
        [SerializeField] private HatchEnergyManager energyManager;

        [Header("Card Icon Visuals")]
        [SerializeField] private Sprite slotExpansionIcon;
        [SerializeField] private Sprite nestFortificationIcon;
        [SerializeField] private Sprite chaosSynergyIcon;

        private readonly Dictionary<BirdElement, float> _elementDamageBonus = new Dictionary<BirdElement, float>();
        private readonly Dictionary<BirdElement, float> _elementAttackSpeedBonus = new Dictionary<BirdElement, float>();
        private float _eraStartingDamageBonus;
        private int _chaosSynergyRank;
        private int _multishotRank;
        private int _globalSlowRank;
        private int _critStrikeRank;
        private int _chainBounceRank;
        private int _cheaperHatchRank;
        private int _knockbackRank;
        private int _xpMagnetRank;
        private int _rowShockwaveRank;
        private float _rowShockwaveTimer = 8.0f;
        private StageManager _stageManager;
        private MetaProgressionManager _metaProgression;
        private float _metaAttackSpeedBonus;

        public int ChaosSynergyRank => _chaosSynergyRank;
        public float MultishotChance => _multishotRank > 0 ? Mathf.Min(0.85f, 0.25f + (_multishotRank - 1) * 0.15f) : 0f;
        public float GlobalEnemySlowMultiplier => _globalSlowRank > 0 ? Mathf.Max(0.45f, 1f - 0.18f * _globalSlowRank) : 1f;
        public float CritChance => _critStrikeRank > 0 ? Mathf.Min(0.65f, 0.18f * _critStrikeRank) : 0f;
        public float CritDamageMultiplier => 2.5f;
        public int ExtraChainBounceCount => _chainBounceRank;
        public bool HasKnockbackStrike => _knockbackRank > 0;
        public float KnockbackPushDistance => 0.55f + Mathf.Max(0, _knockbackRank - 1) * 0.15f;
        public float XpGainMultiplier => 1f + 0.30f * _xpMagnetRank;
        public float XpMagnetSpeedMultiplier => 1f + 0.60f * _xpMagnetRank;
        public int RowShockwaveRank => _rowShockwaveRank;

        public void ResetRunModifiers(float eraStartingDamageBonus = 0f, float metaWindTotemAttackSpeedBonus = 0f)
        {
            _elementDamageBonus.Clear();
            _elementAttackSpeedBonus.Clear();
            _chaosSynergyRank = 0;
            _multishotRank = 0;
            _globalSlowRank = 0;
            _critStrikeRank = 0;
            _chainBounceRank = 0;
            _cheaperHatchRank = 0;
            _knockbackRank = 0;
            _xpMagnetRank = 0;
            _rowShockwaveRank = 0;
            _rowShockwaveTimer = 8.0f;
            _eraStartingDamageBonus = Mathf.Max(0f, eraStartingDamageBonus);
            _metaAttackSpeedBonus = Mathf.Max(0f, metaWindTotemAttackSpeedBonus);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticMaterial()
        {
            _sharedChaosBoltMaterial = null;
        }

        public void ConfigureReferences(
            GridManager manager,
            MergeResolver resolver,
            SacredTree tree,
            HatchEnergyManager energy,
            Sprite slotIcon = null,
            Sprite fortIcon = null,
            Sprite chaosIcon = null)
        {
            gridManager = manager;
            mergeResolver = resolver;
            sacredTree = tree;
            energyManager = energy;
            if (slotIcon != null) slotExpansionIcon = slotIcon;
            if (fortIcon != null) nestFortificationIcon = fortIcon;
            if (chaosIcon != null) chaosSynergyIcon = chaosIcon;
        }

        private void Awake()
        {
            if (gridManager == null)
            {
                gridManager = FindAnyObjectByType<GridManager>();
            }

            if (mergeResolver == null)
            {
                mergeResolver = FindAnyObjectByType<MergeResolver>();
            }

            if (sacredTree == null)
            {
                sacredTree = FindAnyObjectByType<SacredTree>();
            }

            if (energyManager == null)
            {
                energyManager = FindAnyObjectByType<HatchEnergyManager>();
            }

            if (_stageManager == null)
            {
                _stageManager = FindAnyObjectByType<StageManager>();
            }

            if (_metaProgression == null)
            {
                _metaProgression = FindAnyObjectByType<MetaProgressionManager>();
            }
        }

        private void Update()
        {
            if (_rowShockwaveRank <= 0)
            {
                return;
            }

            if (_stageManager != null && !_stageManager.IsCombatActive)
            {
                return;
            }

            if (sacredTree != null && sacredTree.IsDefeated)
            {
                return;
            }

            _rowShockwaveTimer -= Time.deltaTime;
            if (_rowShockwaveTimer <= 0f)
            {
                _rowShockwaveTimer = 8.0f;
                TriggerRowShockwave();
            }
        }

        private void OnEnable()
        {
            GameEvents.OnBirdMerged += HandleBirdMerged;
        }

        private void OnDisable()
        {
            GameEvents.OnBirdMerged -= HandleBirdMerged;
        }

        public float GetDamageMultiplier(BirdDataSO bird)
        {
            if (bird == null)
            {
                return 1f + _eraStartingDamageBonus;
            }

            if (bird.IsBaseBird)
            {
                return 1f + _eraStartingDamageBonus + GetBonus(_elementDamageBonus, bird.Element);
            }

            // Hybrids inherit bonuses from both parent base elements!
            float totalBonus = GetHybridInheritedBonus(bird, _elementDamageBonus);
            return 1f + _eraStartingDamageBonus + totalBonus;
        }

        public float GetAttackSpeedMultiplier(BirdDataSO bird)
        {
            if (bird == null)
            {
                return 1f + _metaAttackSpeedBonus;
            }

            if (bird.IsBaseBird)
            {
                return 1f + _metaAttackSpeedBonus + GetBonus(_elementAttackSpeedBonus, bird.Element);
            }

            float totalBonus = GetHybridInheritedBonus(bird, _elementAttackSpeedBonus);
            return 1f + _metaAttackSpeedBonus + totalBonus;
        }

        public List<UpgradeCardData> RollRandomCards(int count = 3)
        {
            List<UpgradeCardData> pool = BuildAvailableCardPool();
            List<UpgradeCardData> selected = new List<UpgradeCardData>();

            // Fisher-Yates shuffle
            for (int i = pool.Count - 1; i > 0; i--)
            {
                int swapIdx = Random.Range(0, i + 1);
                UpgradeCardData temp = pool[i];
                pool[i] = pool[swapIdx];
                pool[swapIdx] = temp;
            }

            int pickCount = Mathf.Min(count, pool.Count);
            for (int i = 0; i < pickCount; i++)
            {
                selected.Add(pool[i]);
            }

            return selected;
        }

        public void ApplyCard(UpgradeCardData card)
        {
            if (card == null)
            {
                return;
            }

            switch (card.CardType)
            {
                case UpgradeCardType.SlotExpansion:
                    ApplySlotExpansion();
                    break;

                case UpgradeCardType.ElementDamageBoost:
                    AddBonus(_elementDamageBonus, card.TargetElement, card.PrimaryValue);
                    break;

                case UpgradeCardType.ElementAttackSpeedBoost:
                    AddBonus(_elementAttackSpeedBonus, card.TargetElement, card.PrimaryValue);
                    break;

                case UpgradeCardType.NestFortification:
                    if (sacredTree != null)
                    {
                        sacredTree.FortifyMaxHpByPercentage(card.PrimaryValue);
                    }

                    if (energyManager != null)
                    {
                        energyManager.MultiplyRegenSpeed(1f + card.SecondaryValue);
                    }
                    break;

                case UpgradeCardType.ChaosSynergy:
                    _chaosSynergyRank++;
                    break;

                case UpgradeCardType.Multishot:
                    _multishotRank++;
                    break;

                case UpgradeCardType.GlobalSlow:
                    _globalSlowRank++;
                    break;

                case UpgradeCardType.CritStrike:
                    _critStrikeRank++;
                    break;

                case UpgradeCardType.ChainBounce:
                    _chainBounceRank++;
                    break;

                case UpgradeCardType.CheaperHatch:
                    _cheaperHatchRank++;
                    if (energyManager != null)
                    {
                        float nextCost = _cheaperHatchRank == 1 ? 16f : 13f;
                        energyManager.SetHatchCost(nextCost);
                    }
                    break;

                case UpgradeCardType.KnockbackStrike:
                    _knockbackRank++;
                    break;

                case UpgradeCardType.XpMagnetBoost:
                    _xpMagnetRank++;
                    break;

                case UpgradeCardType.RowShockwave:
                    _rowShockwaveRank++;
                    _rowShockwaveTimer = Mathf.Min(_rowShockwaveTimer, 2.0f);
                    break;
            }
        }

        private void ApplySlotExpansion()
        {
            if (gridManager == null || !gridManager.CanExpandTo4x4)
            {
                return;
            }

            // 3x3 -> 3x4 (opens new enemy lane column!) -> 4x4 (adds 4th row)
            if (gridManager.ActiveColumns < gridManager.MaxColumns)
            {
                gridManager.ExpandGrid(gridManager.ActiveRows, gridManager.ActiveColumns + 1);
            }
            else if (gridManager.ActiveRows < gridManager.MaxRows)
            {
                gridManager.ExpandGrid(gridManager.ActiveRows + 1, gridManager.ActiveColumns);
            }
        }

        private List<UpgradeCardData> BuildAvailableCardPool()
        {
            List<UpgradeCardData> pool = new List<UpgradeCardData>();

            // 1. Slot Expansion (removed from pool once grid reaches 4x4)
            if (gridManager != null && gridManager.CanExpandTo4x4)
            {
                bool expandingColumn = gridManager.ActiveColumns < gridManager.MaxColumns;
                string stepText = expandingColumn
                    ? Loc.T(
                        $"+1 YENİ ŞERİT\n{gridManager.ActiveRows}x{gridManager.ActiveColumns} → {gridManager.ActiveRows}x{gridManager.ActiveColumns + 1}",
                        $"+1 NEW LANE\n{gridManager.ActiveRows}x{gridManager.ActiveColumns} → {gridManager.ActiveRows}x{gridManager.ActiveColumns + 1}")
                    : Loc.T(
                        $"+1 YENİ SATIR\n{gridManager.ActiveRows}x{gridManager.ActiveColumns} → {gridManager.ActiveRows + 1}x{gridManager.ActiveColumns}",
                        $"+1 NEW ROW\n{gridManager.ActiveRows}x{gridManager.ActiveColumns} → {gridManager.ActiveRows + 1}x{gridManager.ActiveColumns}");

                pool.Add(new UpgradeCardData(
                    "card_slot_expansion",
                    Loc.T("YUVA GENİŞLET", "EXPAND NEST"),
                    Loc.T("IZGARA", "GRID"),
                    stepText,
                    UpgradeCardType.SlotExpansion,
                    BirdElement.Hybrid,
                    1f,
                    0f,
                    new Color(0.18f, 0.56f, 0.84f, 1f),
                    slotExpansionIcon));
            }

            // 2. Element Boosts (only offer elements of currently unlocked base birds!)
            AddElementCardIfUnlocked(pool, BirdElement.Fire, Loc.T("ATEŞ", "FIRE"), new Color(0.84f, 0.24f, 0.19f, 1f));
            AddElementCardIfUnlocked(pool, BirdElement.Ice, Loc.T("BUZ", "ICE"), new Color(0.18f, 0.58f, 0.86f, 1f));
            AddElementCardIfUnlocked(pool, BirdElement.Lightning, Loc.T("YILDIRIM", "VOLT"), new Color(0.90f, 0.64f, 0.10f, 1f));
            AddElementCardIfUnlocked(pool, BirdElement.Earth, Loc.T("TOPRAK", "EARTH"), new Color(0.54f, 0.36f, 0.20f, 1f));
            AddElementCardIfUnlocked(pool, BirdElement.Venom, Loc.T("ZEHİR", "VENOM"), new Color(0.18f, 0.72f, 0.34f, 1f));
            AddElementCardIfUnlocked(pool, BirdElement.Solar, Loc.T("IŞIK", "SOLAR"), new Color(0.96f, 0.74f, 0.16f, 1f));

            // 3. Nest Fortification
            pool.Add(new UpgradeCardData(
                "card_nest_fortification",
                Loc.T("YUVA TAHKİMATI", "NEST FORTIFICATION"),
                Loc.T("SAVUNMA", "DEFENSE"),
                Loc.T("+%35 CAN\n+%20 DOLUM HIZI", "+35% MAX HP\n+20% RECHARGE"),
                UpgradeCardType.NestFortification,
                BirdElement.Hybrid,
                0.35f,
                0.20f,
                new Color(0.18f, 0.66f, 0.30f, 1f),
                nestFortificationIcon));

            // 4. Chaos Synergy (Birleşme Şimşeği)
            string chaosTitle = _chaosSynergyRank == 0
                ? Loc.T("BİRLEŞME ŞİMŞEĞİ", "MERGE LIGHTNING")
                : Loc.T($"BİRLEŞME ŞİMŞEĞİ Lv.{_chaosSynergyRank + 1}", $"MERGE LIGHTNING Lv.{_chaosSynergyRank + 1}");
            string chaosDesc = _chaosSynergyRank == 0
                ? Loc.T("Her kuş birleştirmede 3 düşmana zincir yıldırım çarpar.", "Every merge strikes 3 foes with chain lightning.")
                : Loc.T($"Birleştirmede 3 düşmana daha güçlü yıldırım çarpar (Lv.{_chaosSynergyRank + 1}).", $"Stronger lightning strikes 3 foes on merge (Lv.{_chaosSynergyRank + 1}).");

            pool.Add(new UpgradeCardData(
                "card_chaos_synergy",
                chaosTitle,
                Loc.T("SİNERJİ", "SYNERGY"),
                chaosDesc,
                UpgradeCardType.ChaosSynergy,
                BirdElement.Lightning,
                3f,
                26f,
                new Color(0.52f, 0.22f, 0.80f, 1f),
                chaosSynergyIcon));

            // 5. Eight Tactical General Roguelite Cards (never show locked bird icons on general cards!)
            int nextMultishotPct = _multishotRank == 0 ? 25 : Mathf.Min(85, 25 + _multishotRank * 15);
            pool.Add(new UpgradeCardData(
                "card_multishot",
                Loc.T("ÇİFTE ATIŞ", "MULTISHOT"),
                Loc.T("SALDIRI", "OFFENSE"),
                Loc.T($"%{nextMultishotPct} ŞANSLA\n2 MERMİ ATAR", $"{nextMultishotPct}% CHANCE\nTO FIRE 2 SHOTS"),
                UpgradeCardType.Multishot,
                BirdElement.Hybrid,
                0.25f,
                0.15f,
                new Color(0.92f, 0.36f, 0.14f, 1f),
                chaosSynergyIcon));

            if (_globalSlowRank < 3)
            {
                pool.Add(new UpgradeCardData(
                    "card_global_slow",
                    Loc.T("BUZUL AURASI", "GLACIAL AURA"),
                    Loc.T("KONTROL", "CONTROL"),
                    Loc.T("TÜM DÜŞMANLAR\n-%18 YAVAŞLAR", "ALL ENEMIES\n-18% MOVE SPEED"),
                    UpgradeCardType.GlobalSlow,
                    BirdElement.Hybrid,
                    0.18f,
                    0f,
                    new Color(0.16f, 0.62f, 0.88f, 1f),
                    nestFortificationIcon));
            }

            pool.Add(new UpgradeCardData(
                "card_crit_strike",
                Loc.T("KRİTİK PENÇE", "CRITICAL CLAW"),
                Loc.T("KRİTİK", "CRIT"),
                Loc.T("+%18 ŞANSLA\n2.5x HASAR!", "+18% CHANCE\nFOR 2.5x DMG!"),
                UpgradeCardType.CritStrike,
                BirdElement.Hybrid,
                0.18f,
                2.5f,
                new Color(0.92f, 0.22f, 0.24f, 1f),
                chaosSynergyIcon));

            pool.Add(new UpgradeCardData(
                "card_chain_bounce",
                Loc.T("ZİNCİRLEME ŞOK", "CHAIN SHOCK"),
                Loc.T("SEKME", "CHAIN"),
                Loc.T($"MERMİ +{_chainBounceRank + 1} HEDEFE\n%50 SEKER", $"SHOTS BOUNCE +{_chainBounceRank + 1}\nFOR 50% DMG"),
                UpgradeCardType.ChainBounce,
                BirdElement.Hybrid,
                1f,
                0.50f,
                new Color(0.92f, 0.72f, 0.12f, 1f),
                chaosSynergyIcon));

            if (_cheaperHatchRank < 2)
            {
                string hatchCostDesc = _cheaperHatchRank == 0
                    ? Loc.T("KULUÇKA BEDELİ\n20 → 16 ENERJİ", "HATCH COST\n20 → 16 ENERGY")
                    : Loc.T("KULUÇKA BEDELİ\n16 → 13 ENERJİ", "HATCH COST\n16 → 13 ENERGY");
                pool.Add(new UpgradeCardData(
                    "card_cheaper_hatch",
                    Loc.T("KULUÇKA USTALIĞI", "HATCH MASTERY"),
                    Loc.T("EKONOMİ", "ECONOMY"),
                    hatchCostDesc,
                    UpgradeCardType.CheaperHatch,
                    BirdElement.Hybrid,
                    _cheaperHatchRank == 0 ? 16f : 13f,
                    0f,
                    new Color(0.22f, 0.70f, 0.44f, 1f),
                    nestFortificationIcon));
            }

            pool.Add(new UpgradeCardData(
                "card_knockback_strike",
                Loc.T("GERİ İTME DARBESİ", "KNOCKBACK STRIKE"),
                Loc.T("KONTROL", "CONTROL"),
                Loc.T("HER 4. ATIŞTA\nGERİYE İTER!", "EVERY 4TH SHOT\nKNOCKS BACK!"),
                UpgradeCardType.KnockbackStrike,
                BirdElement.Hybrid,
                0.55f,
                0f,
                new Color(0.62f, 0.40f, 0.22f, 1f),
                nestFortificationIcon));

            pool.Add(new UpgradeCardData(
                "card_xp_magnet",
                Loc.T("MIKNATIS TÜYÜ", "MAGNET FEATHER"),
                Loc.T("TECRÜBE", "EXPERIENCE"),
                Loc.T("+%30 XP KAZANCI\nHIZLI TOPLAMA", "+30% XP GAIN\nFASTER PICKUP"),
                UpgradeCardType.XpMagnetBoost,
                BirdElement.Hybrid,
                0.30f,
                0.60f,
                new Color(0.96f, 0.74f, 0.14f, 1f),
                slotExpansionIcon));

            pool.Add(new UpgradeCardData(
                "card_row_shockwave",
                Loc.T("ŞERİT PATLAMASI", "ROW SHOCKWAVE"),
                Loc.T("ALAN HASARI", "AOE"),
                Loc.T($"8 SN'DE 1 ÖN HAT\nDALGA (Lv.{_rowShockwaveRank + 1})", $"FRONT-LINE WAVE\nEVERY 8S (Lv.{_rowShockwaveRank + 1})"),
                UpgradeCardType.RowShockwave,
                BirdElement.Hybrid,
                32f,
                8.0f,
                new Color(0.20f, 0.76f, 0.74f, 1f),
                chaosSynergyIcon));

            return pool;
        }

        private bool IsElementUnlockedInMeta(BirdElement element)
        {
            // During active matches, only offer Element cards matching the player's selected 2-bird Tactical Squad!
            if (gridManager != null)
            {
                List<BirdDataSO> squad = gridManager.GetActiveSquadBaseBirds();
                if (squad != null && squad.Count > 0)
                {
                    for (int i = 0; i < squad.Count; i++)
                    {
                        if (squad[i] != null && squad[i].Element == element)
                        {
                            return true;
                        }
                    }

                    return false;
                }
            }

            if (element == BirdElement.Fire)
            {
                return true;
            }

            if (_metaProgression == null)
            {
                _metaProgression = FindAnyObjectByType<MetaProgressionManager>();
            }

            if (_metaProgression == null)
            {
                return false;
            }

            switch (element)
            {
                case BirdElement.Ice: return _metaProgression.IsBirdUnlocked("base_kar_baykusu");
                case BirdElement.Lightning: return _metaProgression.IsBirdUnlocked("base_simsek_ispinozu");
                case BirdElement.Earth: return _metaProgression.IsBirdUnlocked("base_kaya_agackakani");
                case BirdElement.Venom: return _metaProgression.IsBirdUnlocked("base_zehirli_sinek_kusu");
                case BirdElement.Solar: return _metaProgression.IsBirdUnlocked("base_gunes_turnasi");
                default: return false;
            }
        }

        private void AddElementCardIfUnlocked(List<UpgradeCardData> pool, BirdElement element, string turkishName, Color headerColor)
        {
            if (!IsElementUnlockedInMeta(element))
            {
                return;
            }

            pool.Add(CreateElementCard(element, turkishName, headerColor));
        }

        private UpgradeCardData CreateElementCard(BirdElement element, string elementName, Color headerColor)
        {
            Sprite birdIcon = FindBaseBirdIcon(element);
            bool isDamage = Random.value < 0.55f;
            if (isDamage)
            {
                return new UpgradeCardData(
                    $"card_{element}_dmg",
                    Loc.T($"{elementName} GÜCÜ", $"{elementName} POWER"),
                    "ELEMENT",
                    Loc.T($"+%22 {elementName}\nHASARI", $"+22% {elementName}\nDAMAGE"),
                    UpgradeCardType.ElementDamageBoost,
                    element,
                    0.22f,
                    0f,
                    headerColor,
                    birdIcon);
            }

            return new UpgradeCardData(
                $"card_{element}_spd",
                Loc.T($"{elementName} HIZI", $"{elementName} SPEED"),
                "ELEMENT",
                Loc.T($"+%18 {elementName}\nATEŞ HIZI", $"+18% {elementName}\nFIRE RATE"),
                UpgradeCardType.ElementAttackSpeedBoost,
                element,
                0.18f,
                0f,
                headerColor,
                birdIcon);
        }

        private Sprite FindBaseBirdIcon(BirdElement element)
        {
            if (gridManager == null || gridManager.BaseBirds == null)
            {
                return null;
            }

            for (int i = 0; i < gridManager.BaseBirds.Count; i++)
            {
                BirdDataSO b = gridManager.BaseBirds[i];
                if (b != null && b.Element == element)
                {
                    return b.Sprite;
                }
            }

            return null;
        }

        private void HandleBirdMerged(BirdUnit resultBird, NestSlot slot, MergeType mergeType)
        {
            if (_chaosSynergyRank <= 0)
            {
                return;
            }

            if (mergeType != MergeType.LevelUp && mergeType != MergeType.HybridMix)
            {
                return;
            }

            TriggerChaosLightningStrikes();
        }

        private void TriggerChaosLightningStrikes()
        {
            List<EnemyBase> alive = new List<EnemyBase>();
            List<EnemyBase> active = EnemyBase.ActiveEnemies;
            for (int i = 0; i < active.Count; i++)
            {
                if (active[i] != null && active[i].IsAlive)
                {
                    alive.Add(active[i]);
                }
            }

            if (alive.Count == 0)
            {
                return;
            }

            const int strikesCount = 3;
            float strikeDamage = 26f * _chaosSynergyRank;

            for (int s = 0; s < strikesCount && alive.Count > 0; s++)
            {
                int pick = Random.Range(0, alive.Count);
                EnemyBase target = alive[pick];
                if (target == null || !target.IsAlive)
                {
                    alive.RemoveAt(pick);
                    continue;
                }

                Vector3 targetPos = target.transform.position;
                SpawnSkyLightningFX(targetPos);
                target.TakeDamage(strikeDamage, BirdElement.Lightning, BirdAttackTag.AntiAirChain | BirdAttackTag.ArmorShatter);

                if (!target.IsAlive)
                {
                    alive.RemoveAt(pick);
                }
            }

            CameraShaker.TriggerShake(0.14f, 0.09f);
        }

        private void TriggerRowShockwave()
        {
            List<EnemyBase> active = EnemyBase.ActiveEnemies;
            EnemyBase frontMost = null;
            float lowestY = float.MaxValue;

            for (int i = 0; i < active.Count; i++)
            {
                EnemyBase e = active[i];
                if (e != null && e.IsAlive && e.transform.position.y < lowestY)
                {
                    lowestY = e.transform.position.y;
                    frontMost = e;
                }
            }

            if (frontMost == null)
            {
                return;
            }

            float bandY = frontMost.transform.position.y;
            float waveDamage = 32f * _rowShockwaveRank * (1f + _eraStartingDamageBonus);
            CombatVFX.SpawnRowShockwave(bandY);
            SoundManager.PlaySolarBeam(isCrit: false);
            CameraShaker.TriggerShake(0.12f, 0.06f);

            List<EnemyBase> snapshot = new List<EnemyBase>(active);
            for (int i = 0; i < snapshot.Count; i++)
            {
                EnemyBase enemy = snapshot[i];
                if (enemy == null || !enemy.IsAlive) continue;
                if (Mathf.Abs(enemy.transform.position.y - bandY) <= 0.95f)
                {
                    enemy.TakeDamage(waveDamage, BirdElement.Hybrid, BirdAttackTag.AoE | BirdAttackTag.AntiAirChain);
                }
            }
        }

        private static void SpawnSkyLightningFX(Vector3 targetPos)
        {
            GameObject boltObj = new GameObject("ChaosLightningFX");
            LineRenderer lr = boltObj.AddComponent<LineRenderer>();
            lr.positionCount = 4;
            lr.startWidth = 0.14f;
            lr.endWidth = 0.05f;
            lr.sortingOrder = 40;
            lr.useWorldSpace = true;

            if (_sharedChaosBoltMaterial == null)
            {
                Shader shader = Shader.Find("Sprites/Default");
                if (shader != null)
                {
                    _sharedChaosBoltMaterial = new Material(shader);
                }
            }

            if (_sharedChaosBoltMaterial != null)
            {
                lr.sharedMaterial = _sharedChaosBoltMaterial;
            }

            lr.startColor = new Color(1f, 0.94f, 0.28f, 1f);
            lr.endColor = Color.white;

            Vector3 top = new Vector3(targetPos.x + Random.Range(-0.4f, 0.4f), 5.4f, 0f);
            Vector3 p1 = Vector3.Lerp(top, targetPos, 0.33f) + new Vector3(Random.Range(-0.28f, 0.28f), 0f, 0f);
            Vector3 p2 = Vector3.Lerp(top, targetPos, 0.66f) + new Vector3(Random.Range(-0.28f, 0.28f), 0f, 0f);

            lr.SetPosition(0, top);
            lr.SetPosition(1, p1);
            lr.SetPosition(2, p2);
            lr.SetPosition(3, targetPos);

            Destroy(boltObj, 0.14f);
        }

        private float GetHybridInheritedBonus(BirdDataSO hybridBird, Dictionary<BirdElement, float> table)
        {
            if (mergeResolver == null || mergeResolver.Recipes == null)
            {
                return 0f;
            }

            IReadOnlyList<RecipeDataSO> recipes = mergeResolver.Recipes;
            for (int i = 0; i < recipes.Count; i++)
            {
                RecipeDataSO recipe = recipes[i];
                if (recipe == null || recipe.ResultBird == null)
                {
                    continue;
                }

                bool match = ReferenceEquals(recipe.ResultBird, hybridBird)
                    || string.Equals(recipe.ResultBird.BirdId, hybridBird.BirdId, System.StringComparison.OrdinalIgnoreCase);

                if (match)
                {
                    float bonus = 0f;
                    if (recipe.BirdA != null)
                    {
                        bonus += GetBonus(table, recipe.BirdA.Element);
                    }

                    if (recipe.BirdB != null)
                    {
                        bonus += GetBonus(table, recipe.BirdB.Element);
                    }

                    return bonus;
                }
            }

            return 0f;
        }

        private static float GetBonus(Dictionary<BirdElement, float> table, BirdElement element)
        {
            return table.TryGetValue(element, out float value) ? value : 0f;
        }

        private static void AddBonus(Dictionary<BirdElement, float> table, BirdElement element, float delta)
        {
            if (table.ContainsKey(element))
            {
                table[element] += delta;
            }
            else
            {
                table[element] = delta;
            }
        }
    }
}
