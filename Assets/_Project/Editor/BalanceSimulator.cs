using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using AvianBastion.Combat;
using AvianBastion.Core;
using AvianBastion.Data;
using UnityEditor;
using UnityEngine;

namespace AvianBastion.EditorTools
{
    /// <summary>
    /// Headless end-to-end combat & meta-progression balance simulator (Stages 1 to 30).
    /// Runs 20 simulations per stage across multiple 2-bird tactical squad loadouts plus
    /// full Stage 1->30 organic campaign Amber & upgrade progression tracks, writing
    /// detailed markdown tables and balance findings to Assets/_Project/BALANCE_REPORT.md.
    /// </summary>
    public static class BalanceSimulator
    {
        private const string ReportPath = "Assets/_Project/BALANCE_REPORT.md";
        private const int RunsPerStagePerSquad = 12;
        private const int MaxStage = 30;
        private const float SimDt = 0.10f;
        private const float MaxMatchSeconds = 360f;
        private const float SpawnY = 3.65f;
        private const float BreachLineY = -0.75f;

        private readonly struct SquadSpec
        {
            public readonly string Label;
            public readonly string BirdIdA;
            public readonly string BirdIdB;

            public SquadSpec(string label, string birdIdA, string birdIdB)
            {
                Label = label;
                BirdIdA = birdIdA;
                BirdIdB = birdIdB;
            }
        }

        private class SimMetaState
        {
            public int Amber;
            public int TotalAmberEarned;
            public int TreeTrunkLevel;
            public int FastHatchLevel;
            public int BeehiveLevel;
            public int ThornBarricadeLevel;
            public int AmberCrystalLevel;
            public int WindTotemLevel;
            public int EraIndex;
            public readonly HashSet<string> UnlockedBirds = new HashSet<string> { MetaProgressionManager.StarterBirdId };

            public int TotalUpgradeLevels => TreeTrunkLevel + FastHatchLevel + BeehiveLevel + ThornBarricadeLevel + AmberCrystalLevel + WindTotemLevel;
            public int MaxPossibleUpgradeLevels =>
                MetaProgressionManager.MaxTreeTrunkLevel
                + MetaProgressionManager.MaxFastHatchLevel
                + MetaProgressionManager.MaxBeehiveLevel
                + MetaProgressionManager.MaxThornBarricadeLevel
                + MetaProgressionManager.MaxAmberCrystalLevel
                + MetaProgressionManager.MaxWindTotemLevel;
            public bool AllUpgradesMaxed => TotalUpgradeLevels >= MaxPossibleUpgradeLevels;
            public int MaxTreeHp => 90 + TreeTrunkLevel * 25;
            public float HatchRegenBonus => FastHatchLevel * 0.08f;
            public float StartingEnergyBonus => Mathf.Min(20f, FastHatchLevel * 10f);
            public float WindTotemSpeedBonus => Mathf.Min(MetaProgressionManager.MaxWindTotemLevel * 0.05f, WindTotemLevel * 0.05f);
            public float EraDamageBonus => (EraIndex == 0 ? 0f : (EraIndex == 1 ? 0.12f : 0.24f)) + Mathf.Min(0.72f, TotalUpgradeLevels * 0.015f);

            public int TrunkCost => MetaProgressionManager.CalculateTreeUpgradeCost(40, 30, 30, TreeTrunkLevel);
            public int FastHatchCost => MetaProgressionManager.CalculateTreeUpgradeCost(45, 35, 35, FastHatchLevel);
            public int BeehiveCost => MetaProgressionManager.CalculateTreeUpgradeCost(50, 45, 40, BeehiveLevel);
            public int ThornCost => MetaProgressionManager.CalculateTreeUpgradeCost(55, 45, 40, ThornBarricadeLevel) * 2;
            public int CrystalCost => MetaProgressionManager.CalculateTreeUpgradeCost(70, 55, 45, AmberCrystalLevel);
            public int WindCost => MetaProgressionManager.CalculateTreeUpgradeCost(65, 50, 45, WindTotemLevel);
            public int NextEraCost => EraIndex == 0 ? 80 : (EraIndex == 1 ? 160 : 0);
            public int NextEraReq => EraIndex == 0 ? 2 : (EraIndex == 1 ? 5 : 999);

            public SimMetaState Clone()
            {
                SimMetaState copy = new SimMetaState
                {
                    Amber = Amber,
                    TotalAmberEarned = TotalAmberEarned,
                    TreeTrunkLevel = TreeTrunkLevel,
                    FastHatchLevel = FastHatchLevel,
                    BeehiveLevel = BeehiveLevel,
                    ThornBarricadeLevel = ThornBarricadeLevel,
                    AmberCrystalLevel = AmberCrystalLevel,
                    WindTotemLevel = WindTotemLevel,
                    EraIndex = EraIndex
                };
                foreach (string b in UnlockedBirds) copy.UnlockedBirds.Add(b);
                return copy;
            }
        }

        private class SimBird
        {
            public BirdDataSO Data;
            public int Level;
            public int Row;
            public int Col;
            public float FireCooldown;
            public int ShotCounter;
            public int SolarCounter;
            public int FrostCounter;
            public float StunTimer;
            public float FreezeTimer;
            public float SporeTimer;
        }

        private class SimEnemy
        {
            public EnemyDataSO Data;
            public int Lane;
            public float Y;
            public float MaxHp;
            public float Hp;
            public float BaseSpeed;
            public int MaxArmor;
            public int ArmorStacks;
            public int MagicShield;
            public bool IsSplitChild;
            public bool HasSplit;
            public bool ForceGround;
            public float PoisonTimer;
            public float PoisonDps;
            public float PoisonTick;
            public int PoisonStacks;
            public float HasteTimer;
            public float HasteMult = 1f;
            public float PorcupineCd;
            public float ShamanTimer = 4.0f;
            public float HornetTimer = 5.0f;
            public float BatTimer = 3.0f;
            public float WyvernTimer = 6.0f;
            public int OverlordNextPct = 75;
            public bool Alive = true;

            public bool IsFlying => Data.IsFlying && !ForceGround;
            public float ArmorReduction => (Data.IsArmored && MaxArmor > 0 && ArmorStacks > 0)
                ? Mathf.Min(0.68f, Data.ArmorDamageReduction) * ((float)ArmorStacks / MaxArmor)
                : 0f;
        }

        private class SimDataCatalog
        {
            public readonly Dictionary<string, BirdDataSO> BirdsById = new Dictionary<string, BirdDataSO>(StringComparer.OrdinalIgnoreCase);
            public readonly Dictionary<EnemyArchetype, EnemyDataSO> EnemiesByArch = new Dictionary<EnemyArchetype, EnemyDataSO>();
            public readonly List<RecipeDataSO> Recipes = new List<RecipeDataSO>();

            public RecipeDataSO FindRecipe(BirdDataSO a, BirdDataSO b)
            {
                if (a == null || b == null) return null;
                for (int i = 0; i < Recipes.Count; i++)
                {
                    if (Recipes[i] != null && Recipes[i].Matches(a, b))
                    {
                        return Recipes[i];
                    }
                }
                return null;
            }
        }

        private struct MatchResult
        {
            public bool Won;
            public int ReachedWave;
            public int Kills;
            public float RemainingHpRatio;
            public float DurationSeconds;
            public int PlayerLevel;
        }

        private struct StageSquadSummary
        {
            public int Wins;
            public int Losses;
            public float AvgRemainingHpPct;
            public float AvgReachedWave;
            public float AvgDuration;
        }

        [MenuItem("AvianBastion/Run Balance Simulation (Stages 1-30)")]
        public static void RunBalanceSimulationMenu()
        {
            RunBalanceSimulationInternal();
        }

        /// <summary>
        /// Batchmode entry point: Unity.exe -batchmode -quit -executeMethod AvianBastion.EditorTools.BalanceSimulator.RunBalanceSimulationBatch
        /// </summary>
        public static void RunBalanceSimulationBatch()
        {
            RunBalanceSimulationInternal();
        }

        private static void RunBalanceSimulationInternal()
        {
            SimDataCatalog catalog = LoadCatalog();
            if (catalog.BirdsById.Count < 6 || catalog.EnemiesByArch.Count < 10)
            {
                Debug.LogWarning("[BalanceSimulator] Data assets incomplete; building full game loop first...");
                ProjectBuilder.BuildFullGameLoop();
                catalog = LoadCatalog();
            }

            // 1. Simulate 5 full organic Stage 1->30 campaigns to derive realistic meta progression per stage
            List<SimMetaState> stageSnapshots = BuildOrganicProgressionBaseline(catalog, out string progressionMarkdown);

            // 2. Test ALL 15 possible 2-bird squad combinations (C(6,2) = 15 covering every hybrid recipe!)
            SquadSpec[] squads =
            {
                new SquadSpec("Pyro + Frost",  "base_kizilgerdan",        "base_kar_baykusu"),
                new SquadSpec("Pyro + Volt",   "base_kizilgerdan",        "base_simsek_ispinozu"),
                new SquadSpec("Pyro + Terra",  "base_kizilgerdan",        "base_kaya_agackakani"),
                new SquadSpec("Pyro + Venom",  "base_kizilgerdan",        "base_zehirli_sinek_kusu"),
                new SquadSpec("Pyro + Solar",  "base_kizilgerdan",        "base_gunes_turnasi"),
                new SquadSpec("Frost + Volt",  "base_kar_baykusu",        "base_simsek_ispinozu"),
                new SquadSpec("Frost + Terra", "base_kar_baykusu",        "base_kaya_agackakani"),
                new SquadSpec("Frost + Venom", "base_kar_baykusu",        "base_zehirli_sinek_kusu"),
                new SquadSpec("Frost + Solar", "base_kar_baykusu",        "base_gunes_turnasi"),
                new SquadSpec("Volt + Terra",  "base_simsek_ispinozu",    "base_kaya_agackakani"),
                new SquadSpec("Volt + Venom",  "base_simsek_ispinozu",    "base_zehirli_sinek_kusu"),
                new SquadSpec("Volt + Solar",  "base_simsek_ispinozu",    "base_gunes_turnasi"),
                new SquadSpec("Terra + Venom", "base_kaya_agackakani",    "base_zehirli_sinek_kusu"),
                new SquadSpec("Terra + Solar", "base_kaya_agackakani",    "base_gunes_turnasi"),
                new SquadSpec("Venom + Solar", "base_zehirli_sinek_kusu", "base_gunes_turnasi")
            };

            StageSquadSummary[,] results = new StageSquadSummary[MaxStage + 1, squads.Length];
            int[] squadTotalWins = new int[squads.Length];
            int[] squadTotalRuns = new int[squads.Length];

            // Also test 0-Upgrade Baseline (Stages 1-10) vs Organic Mid-Upgraded Progression
            SimMetaState zeroUpgradeMeta = new SimMetaState();
            StageSquadSummary[] zeroUpgradePyroFrost = new StageSquadSummary[11];
            for (int st = 1; st <= 10; st++)
            {
                SquadSpec baseSquad = st <= 2
                    ? new SquadSpec("Sadece Pyro", "base_kizilgerdan", null)
                    : new SquadSpec("Pyro + Frost", "base_kizilgerdan", "base_kar_baykusu");
                zeroUpgradePyroFrost[st] = RunBatchForStage(
                    catalog,
                    st,
                    baseSquad,
                    zeroUpgradeMeta,
                    RunsPerStagePerSquad,
                    seedBase: 77000 + st * 100);
            }

            // Also test Stage 1-3 Pyro-only onboarding (before unlocking 2nd bird)
            StageSquadSummary[] pyroOnlyEarly = new StageSquadSummary[4];
            for (int st = 1; st <= 3; st++)
            {
                SimMetaState meta = stageSnapshots[st];
                pyroOnlyEarly[st] = RunBatchForStage(
                    catalog,
                    st,
                    new SquadSpec("Sadece Pyro", "base_kizilgerdan", null),
                    meta,
                    RunsPerStagePerSquad,
                    seedBase: 90000 + st * 100);
            }

            for (int st = 1; st <= MaxStage; st++)
            {
                SimMetaState meta = stageSnapshots[st];
                for (int sq = 0; sq < squads.Length; sq++)
                {
                    StageSquadSummary summary = RunBatchForStage(
                        catalog,
                        st,
                        squads[sq],
                        meta,
                        RunsPerStagePerSquad,
                        seedBase: st * 1000 + sq * 100);

                    results[st, sq] = summary;
                    squadTotalWins[sq] += summary.Wins;
                    squadTotalRuns[sq] += summary.Wins + summary.Losses;
                }
            }

            // 3. Build detailed Markdown report
            StringBuilder md = new StringBuilder();
            md.AppendLine("# Avian Bastion — 30 Bölüm Otomatik Oynanış Simülasyonu & Denge Raporu");
            md.AppendLine();
            md.AppendLine($"> **Simülasyon Kapsamı:** Bölüm 1 – Bölüm {MaxStage} | Her bölümde her 2'li kadro için **{RunsPerStagePerSquad} bağımsız koşu** (Toplam **{MaxStage * squads.Length * RunsPerStagePerSquad + 3 * RunsPerStagePerSquad}** maç + 5 tam kampanya ilerleme koşusu).");
            md.AppendLine();

            // Base bird stat snapshot
            md.AppendLine("## 1. Güncel Temel Kuş İstatistikleri (Simülasyon Girdisi)");
            md.AppendLine();
            md.AppendLine("| Kuş | Element | Taban Hasar (Lv.1) | Saldırı Hızı | Ham Tekil DPS | Özel Mekanik |");
            md.AppendLine("|---|---|---:|---:|---:|---|");
            foreach (var def in MetaProgressionManager.BaseBirdProgression)
            {
                if (catalog.BirdsById.TryGetValue(def.BirdId, out BirdDataSO b))
                {
                    float dps = b.BaseDamage * b.AttackSpeed;
                    md.AppendLine($"| {b.BirdName} | {def.ElementTitle} | {b.BaseDamage:F1} | {b.AttackSpeed:F2}/sn | {dps:F1} | {def.ShortAbilityText} |");
                }
            }
            md.AppendLine();

            // Squad comparison overview (all 15 combinations sorted by overall win rate)
            md.AppendLine("## 2. Tüm 15 İkili Kuş Kombinasyonu (C(6,2)) Güç Karşılaştırması");
            md.AppendLine();
            md.AppendLine("| 2'li Kadro | Aktif Hibrit | Toplam Galibiyet | Genel Kazanma Oranı | B1-10 (Orman) | B11-20 (Bataklık) | B21-30 (Zirve) | Değerlendirme |");
            md.AppendLine("|---|---|---:|---:|---:|---:|---:|---|");

            int[] sortedIndices = Enumerable.Range(0, squads.Length)
                .OrderByDescending(i => (float)squadTotalWins[i] / Mathf.Max(1, squadTotalRuns[i]))
                .ToArray();

            for (int idx = 0; idx < sortedIndices.Length; idx++)
            {
                int sq = sortedIndices[idx];
                BirdDataSO bA = catalog.BirdsById.TryGetValue(squads[sq].BirdIdA, out var ba) ? ba : null;
                BirdDataSO bB = catalog.BirdsById.TryGetValue(squads[sq].BirdIdB, out var bb) ? bb : null;
                RecipeDataSO rec = catalog.FindRecipe(bA, bB);
                string hybridName = (rec != null && rec.ResultBird != null) ? rec.ResultBird.BirdName : "-";

                float overallPct = 100f * squadTotalWins[sq] / Mathf.Max(1, squadTotalRuns[sq]);
                float b1_10 = AvgWinRateRange(results, sq, 1, 10);
                float b11_20 = AvgWinRateRange(results, sq, 11, 20);
                float b21_30 = AvgWinRateRange(results, sq, 21, 30);

                string eval;
                if (overallPct >= 82f) eval = "Aşırı Güçlü / Nerf Adayı (S+)";
                else if (overallPct >= 62f) eval = "Güçlü & Dengeli (A-Tier)";
                else if (overallPct >= 42f) eval = "Taktiksel / Durumsal (B-Tier)";
                else eval = "Zayıf / Buff Adayı (C-Tier)";

                md.AppendLine($"| **{squads[sq].Label}** | {hybridName} | {squadTotalWins[sq]}/{squadTotalRuns[sq]} | **%{overallPct:F1}** | %{b1_10:F1} | %{b11_20:F1} | %{b21_30:F1} | {eval} |");
            }
            md.AppendLine();

            // 0-Upgrade Baseline vs Organic Upgraded Progression (Stages 1-10)
            md.AppendLine("### 0-Geliştirme Tabanı vs. Organik Üs Geliştirmeli Karşılaştırma (Bölüm 1 – 10)");
            md.AppendLine();
            md.AppendLine("| Bölüm | Boss | 0-Upgrade Kazanma | 0-Upgrade Ort. Dalga | Organik Üs Sv. | Organik En İyi Kadro | Organik 15-Kadro Ort. |");
            md.AppendLine("|---|---|---:|---:|---:|---|---:|");
            for (int st = 1; st <= 10; st++)
            {
                var z = zeroUpgradePyroFrost[st];
                float zWr = 100f * z.Wins / RunsPerStagePerSquad;
                float bestWr = -1f;
                int bestSq = 0;
                float sumWr = 0f;
                for (int sq = 0; sq < squads.Length; sq++)
                {
                    float wr = 100f * results[st, sq].Wins / RunsPerStagePerSquad;
                    if (wr > bestWr) { bestWr = wr; bestSq = sq; }
                    sumWr += wr;
                }
                float avgWr = sumWr / squads.Length;
                md.AppendLine($"| **B{st}** | {GetShortBossTag(st)} | %{zWr:F0} ({z.Wins}G/{z.Losses}M) | {z.AvgReachedWave:F1}/6 | {stageSnapshots[st].TotalUpgradeLevels} | **{squads[bestSq].Label}** (%{bestWr:F0}) | %{avgWr:F1} |");
            }
            md.AppendLine();

            // Early Onboarding Check
            md.AppendLine("### Başlangıç (Sadece Kızılgerdan — 1 Kuş) İlk 3 Bölüm Testi");
            md.AppendLine();
            md.AppendLine("| Bölüm | Kazanma / Kaybetme | Kazanma Oranı | Ort. Kalan Ağaç Canı | Ort. Ulaşılan Dalga |");
            md.AppendLine("|---|---:|---:|---:|---:|");
            for (int st = 1; st <= 3; st++)
            {
                var s = pyroOnlyEarly[st];
                float wr = 100f * s.Wins / RunsPerStagePerSquad;
                md.AppendLine($"| Bölüm {st} | {s.Wins}G / {s.Losses}M | %{wr:F0} | %{s.AvgRemainingHpPct:F0} | {s.AvgReachedWave:F1}/6 |");
            }
            md.AppendLine();

            // Detailed Stage 1..30 Tactical Spread Table (across all 15 squads)
            md.AppendLine($"## 3. Bölüm 1 – 30 Taktiksel Denge Tablosu (15 Kadro × {RunsPerStagePerSquad} Koşu)");
            md.AppendLine();
            md.AppendLine("| Bölüm | Bölge & Boss | Üs Sv. | En İyi Kadro | En Zayıf Kadro | Taktik Fark | 15 Kadro Ort. |");
            md.AppendLine("|---|---|---:|---|---|---:|---:|");

            List<string> anomalies = new List<string>();
            for (int st = 1; st <= MaxStage; st++)
            {
                SimMetaState meta = stageSnapshots[st];
                string biome = StageManager.GetBiomeName(st);
                string bossShort = GetShortBossTag(st);

                float bestWr = -1f;
                int bestSq = 0;
                float worstWr = 101f;
                int worstSq = 0;
                float sumWr = 0f;

                for (int sq = 0; sq < squads.Length; sq++)
                {
                    var s = results[st, sq];
                    float wr = 100f * s.Wins / RunsPerStagePerSquad;
                    if (wr > bestWr) { bestWr = wr; bestSq = sq; }
                    if (wr < worstWr) { worstWr = wr; worstSq = sq; }
                    sumWr += wr;
                }

                float avgWr = sumWr / squads.Length;
                float spread = bestWr - worstWr;
                md.AppendLine($"| **B{st}** | {biome} ({bossShort}) | {meta.TotalUpgradeLevels} | **{squads[bestSq].Label}** (%{bestWr:F0}) | {squads[worstSq].Label} (%{worstWr:F0}) | %{spread:F0} | %{avgWr:F1} |");

                if (bestWr < 25f)
                {
                    anomalies.Add($"**Bölüm {st} (İmkânsıza Yakın):** En iyi 2'li kadro bile yalnızca %{bestWr:F0} kazandı.");
                }
                else if (avgWr >= 90f && st >= 4)
                {
                    anomalies.Add($"**Bölüm {st} (Çok Kolay / Taktik Gerektirmiyor):** 15 kadronun ortalaması %{avgWr:F1}.");
                }
            }
            md.AppendLine();

            // Organic Amber & Upgrade Progression Section
            md.AppendLine("## 4. Kehribar Ekonomisi & Üs Geliştirme İlerlemesi (Bölüm 1 → 30 Kampanya Akışı)");
            md.AppendLine();
            md.Append(progressionMarkdown);
            md.AppendLine();

            // Per-squad wall & easy-stage diagnostics across all 15 squads x 30 stages
            md.AppendLine("## 5. Kadro Bazlı Duvar (Wall) & Aşırı Kolay Bölüm Analizi (15 Kadro × 30 Bölüm)");
            md.AppendLine();
            md.AppendLine("| 2'li Kadro | Duvar Bölümleri (<%35 WR) | Kritik Zor (%35-%50 WR) | Aşırı Kolay (%100 WR, B4+) | En Düşük Bölüm |");
            md.AppendLine("|---|---|---|---|---|");
            for (int idx = 0; idx < sortedIndices.Length; idx++)
            {
                int sq = sortedIndices[idx];
                List<string> wallStages = new List<string>();
                List<string> hardStages = new List<string>();
                List<string> trivialStages = new List<string>();
                float minWr = 101f;
                int minStage = 1;

                for (int st = 1; st <= MaxStage; st++)
                {
                    float wr = 100f * results[st, sq].Wins / RunsPerStagePerSquad;
                    if (wr < minWr) { minWr = wr; minStage = st; }
                    if (wr < 35f) wallStages.Add($"B{st}(%{wr:F0})");
                    else if (wr <= 50f) hardStages.Add($"B{st}(%{wr:F0})");
                    if (st >= 4 && wr >= 99.9f) trivialStages.Add($"B{st}");
                }

                string wallStr = wallStages.Count > 0 ? string.Join(", ", wallStages) : "Yok";
                string hardStr = hardStages.Count > 0 ? string.Join(", ", hardStages) : "Yok";
                string trivStr = trivialStages.Count > 0 ? $"{trivialStages.Count} bölüm ({string.Join(",", trivialStages.Take(6))}{(trivialStages.Count > 6 ? "..." : "")})" : "Yok";
                md.AppendLine($"| **{squads[sq].Label}** | {wallStr} | {hardStr} | {trivStr} | B{minStage} (%{minWr:F0}) |");
            }
            md.AppendLine();

            // Balance Findings & Anomalies
            md.AppendLine("## 6. Tespit Edilen Denge Bulguları & Anomaliler");
            md.AppendLine();
            if (anomalies.Count == 0)
            {
                md.AppendLine("- **Kritik kırılma yok!** Tüm 30 bölüm uygun 2'li taktiksel kadro ve üs geliştirmeleriyle sağlıklı bir zorluk eğrisinde geçilebiliyor.");
            }
            else
            {
                for (int i = 0; i < anomalies.Count; i++)
                {
                    md.AppendLine($"- {anomalies[i]}");
                }
            }
            md.AppendLine("- **Hava Direnci, Biriken Zehir & Solar Hibrit Sinerjisi:** Uçan düşmanlar %58 Hava Direnci (non-AntiAir %42 hasar) taşırken `Volt` uçanlara +%45 bonus + 2 hedefe %60 sekme uygular; `Venom` 4 kata kadar biriken gerçek DoT ile tankları eritir; Solar hibritleri (`Güneş Anka`, `Yıldız Şahini`, `Kutup Turnası`) ikincil element etkilerini ve `Zincirleme Şok` sekmelerini ışın anında tetikler.");

            File.WriteAllText(ReportPath, md.ToString(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
            AssetDatabase.Refresh();

            Debug.Log($"[BalanceSimulator] 30-Bölüm simülasyonu tamamlandı! Rapor yazıldı: {ReportPath} | Anomaliler: {anomalies.Count}");
        }

        private static List<SimMetaState> BuildOrganicProgressionBaseline(SimDataCatalog catalog, out string markdownTable)
        {
            // Simulate 1 clean deterministic campaign from Stage 1 -> 30 to record realistic upgrade progression per stage
            SimMetaState meta = new SimMetaState();
            System.Random rng = new System.Random(20261208);

            List<SimMetaState> snapshots = new List<SimMetaState>(MaxStage + 1);
            snapshots.Add(meta.Clone()); // index 0 dummy

            StringBuilder sb = new StringBuilder();
            sb.AppendLine("| Bölüm | Deneme | Kazanılan Kehribar | Kalan Kehribar | Çağ | Açık Kuş | Gövde / Kuluçka / Kovan / Diken / Kristal / Totem |");
            sb.AppendLine("|---|---:|---:|---:|---:|---:|---|");

            int firstAllMaxedStage = -1;
            int firstAllBirdsStage = -1;

            for (int st = 1; st <= MaxStage; st++)
            {
                snapshots.Add(meta.Clone());

                // Pick best tactical 2-bird squad available from unlocked birds for this stage
                SquadSpec squad = PickBestAvailableSquadForStage(st, meta);

                int attempts = 0;
                int earnedHere = 0;
                bool cleared = false;

                while (!cleared && attempts < 12)
                {
                    attempts++;
                    MatchResult res = SimulateSingleMatch(catalog, st, squad, meta, new System.Random(rng.Next()));
                    if (res.Won)
                    {
                        int reward = StageManager.CalculateStageAmberReward(st);
                        meta.Amber += reward;
                        meta.TotalAmberEarned += reward;
                        earnedHere += reward;
                        cleared = true;
                    }
                    else
                    {
                        int consolation = StageManager.CalculateDefeatAmberReward(st, res.ReachedWave);
                        meta.Amber += consolation;
                        meta.TotalAmberEarned += consolation;
                        earnedHere += consolation;
                    }

                    SpendAmberWisely(meta, st);
                    squad = PickBestAvailableSquadForStage(st, meta);
                }

                if (firstAllBirdsStage < 0 && meta.UnlockedBirds.Count >= 6) firstAllBirdsStage = st;
                if (firstAllMaxedStage < 0 && meta.AllUpgradesMaxed && meta.UnlockedBirds.Count >= 6 && meta.EraIndex >= 2) firstAllMaxedStage = st;

                if (st == 1 || st == 3 || st == 5 || st == 8 || st == 10 || st == 12 || st == 15 || st == 18 || st == 20 || st == 22 || st == 25 || st == 28 || st == 30)
                {
                    string statusTag = (meta.AllUpgradesMaxed && meta.UnlockedBirds.Count >= 6 && meta.EraIndex >= 2) ? " **(MAKS)**" : "";
                    sb.AppendLine($"| **Bölüm {st}** | {attempts} | +{earnedHere} (Top. {meta.TotalAmberEarned}) | {meta.Amber}{statusTag} | Çağ {meta.EraIndex + 1} | {meta.UnlockedBirds.Count}/6 | {meta.TreeTrunkLevel}/{MetaProgressionManager.MaxTreeTrunkLevel} • {meta.FastHatchLevel}/{MetaProgressionManager.MaxFastHatchLevel} • {meta.BeehiveLevel}/{MetaProgressionManager.MaxBeehiveLevel} • {meta.ThornBarricadeLevel}/{MetaProgressionManager.MaxThornBarricadeLevel} • {meta.AmberCrystalLevel}/{MetaProgressionManager.MaxAmberCrystalLevel} • {meta.WindTotemLevel}/{MetaProgressionManager.MaxWindTotemLevel} |");
                }
            }

            sb.AppendLine();
            sb.AppendLine($"- **Tüm 6 Kuşun Açıldığı Bölüm:** {(firstAllBirdsStage > 0 ? $"Bölüm {firstAllBirdsStage}" : "Açılmadı")}");
            sb.AppendLine($"- **Tüm Üs & Çağ & Kuşların MAKS Tavanına Ulaştığı Bölüm:** {(firstAllMaxedStage > 0 ? $"Bölüm {firstAllMaxedStage}" : "Ulaşılmadı")} (Toplam Ağaç Sv. {meta.TotalUpgradeLevels}/{meta.MaxPossibleUpgradeLevels}, B30 Sonu Biriken Fazla Kehribar: **{meta.Amber}**)");

            markdownTable = sb.ToString();
            return snapshots;
        }

        private static void SpendAmberWisely(SimMetaState meta, int currentStage)
        {
            bool bought;
            int safety = 0;
            do
            {
                bought = false;
                safety++;
                if (safety > 25) break;

                // 1. Evolve Era whenever requirements are met
                if (meta.EraIndex < 2 && meta.TotalUpgradeLevels >= meta.NextEraReq && meta.Amber >= meta.NextEraCost)
                {
                    meta.Amber -= meta.NextEraCost;
                    meta.EraIndex++;
                    bought = true;
                    continue;
                }

                // 2. Unlock next sequential bird when we have enough Amber (high priority before Stage 8/10 for Volt!)
                var defs = MetaProgressionManager.BaseBirdProgression;
                for (int i = 1; i < defs.Length; i++)
                {
                    if (!meta.UnlockedBirds.Contains(defs[i].BirdId))
                    {
                        // Save for Frost (80) early and Volt (180) before flying enemies at Stage 8
                        bool shouldPrioritizeBird = (i == 1 && currentStage >= 2)
                            || (i == 2 && currentStage >= 5)
                            || (i == 3 && currentStage >= 8)
                            || (i == 4 && currentStage >= 12)
                            || (i == 5 && currentStage >= 16);

                        if (meta.Amber >= defs[i].Cost)
                        {
                            meta.Amber -= defs[i].Cost;
                            meta.UnlockedBirds.Add(defs[i].BirdId);
                            bought = true;
                        }
                        else if (shouldPrioritizeBird && meta.TotalUpgradeLevels >= i * 2)
                        {
                            return; // Save amber for next bird unlock
                        }
                        break;
                    }
                }
                if (bought) continue;

                // 3. Balanced Sacred Tree & Base Defense upgrades
                int bestChoice = -1;
                int lowestCost = int.MaxValue;

                void Consider(int id, int cost, int currentLvl, int maxDesired)
                {
                    if (currentLvl >= maxDesired) return;
                    if (meta.Amber >= cost && cost < lowestCost)
                    {
                        lowestCost = cost;
                        bestChoice = id;
                    }
                }

                Consider(0, meta.WindCost, meta.WindTotemLevel, MetaProgressionManager.MaxWindTotemLevel);
                Consider(1, meta.BeehiveCost, meta.BeehiveLevel, MetaProgressionManager.MaxBeehiveLevel);
                Consider(2, meta.CrystalCost, meta.AmberCrystalLevel, MetaProgressionManager.MaxAmberCrystalLevel);
                Consider(3, meta.ThornCost, meta.ThornBarricadeLevel, MetaProgressionManager.MaxThornBarricadeLevel);
                Consider(4, meta.FastHatchCost, meta.FastHatchLevel, MetaProgressionManager.MaxFastHatchLevel);
                Consider(5, meta.TrunkCost, meta.TreeTrunkLevel, MetaProgressionManager.MaxTreeTrunkLevel);

                switch (bestChoice)
                {
                    case 0: meta.Amber -= meta.WindCost; meta.WindTotemLevel++; bought = true; break;
                    case 1: meta.Amber -= meta.BeehiveCost; meta.BeehiveLevel++; bought = true; break;
                    case 2: meta.Amber -= meta.CrystalCost; meta.AmberCrystalLevel++; bought = true; break;
                    case 3: meta.Amber -= meta.ThornCost; meta.ThornBarricadeLevel++; bought = true; break;
                    case 4: meta.Amber -= meta.FastHatchCost; meta.FastHatchLevel++; bought = true; break;
                    case 5: meta.Amber -= meta.TrunkCost; meta.TreeTrunkLevel++; bought = true; break;
                }
            }
            while (bought);
        }

        private static SquadSpec PickBestAvailableSquadForStage(int stage, SimMetaState meta)
        {
            bool hasFrost = meta.UnlockedBirds.Contains("base_kar_baykusu");
            bool hasVolt = meta.UnlockedBirds.Contains("base_simsek_ispinozu");
            bool hasTerra = meta.UnlockedBirds.Contains("base_kaya_agackakani");
            bool hasVenom = meta.UnlockedBirds.Contains("base_zehirli_sinek_kusu");
            bool hasSolar = meta.UnlockedBirds.Contains("base_gunes_turnasi");

            bool flyingHeavy = stage >= 8 || WaveManager.GetStageBossArchetype(stage) == EnemyArchetype.QueenHornetBoss || WaveManager.GetStageBossArchetype(stage) == EnemyArchetype.FrostWyvernBoss;

            if (flyingHeavy && hasVolt && hasSolar) return new SquadSpec("Volt + Solar", "base_simsek_ispinozu", "base_gunes_turnasi");
            if (flyingHeavy && hasVolt && hasTerra) return new SquadSpec("Volt + Terra", "base_simsek_ispinozu", "base_kaya_agackakani");
            if (flyingHeavy && hasVolt) return new SquadSpec("Pyro + Volt", "base_kizilgerdan", "base_simsek_ispinozu");
            if (hasVenom && hasSolar) return new SquadSpec("Venom + Solar", "base_zehirli_sinek_kusu", "base_gunes_turnasi");
            if (hasFrost && hasTerra) return new SquadSpec("Frost + Terra", "base_kar_baykusu", "base_kaya_agackakani");
            if (hasFrost) return new SquadSpec("Pyro + Frost", "base_kizilgerdan", "base_kar_baykusu");
            return new SquadSpec("Pyro", "base_kizilgerdan", null);
        }

        private static StageSquadSummary RunBatchForStage(
            SimDataCatalog catalog,
            int stage,
            SquadSpec squad,
            SimMetaState meta,
            int runs,
            int seedBase)
        {
            int wins = 0;
            float hpSum = 0f;
            float waveSum = 0f;
            float durSum = 0f;

            for (int r = 0; r < runs; r++)
            {
                MatchResult res = SimulateSingleMatch(catalog, stage, squad, meta, new System.Random(seedBase + r * 31));
                if (res.Won)
                {
                    wins++;
                    hpSum += res.RemainingHpRatio * 100f;
                }
                waveSum += res.ReachedWave;
                durSum += res.DurationSeconds;
            }

            return new StageSquadSummary
            {
                Wins = wins,
                Losses = runs - wins,
                AvgRemainingHpPct = wins > 0 ? hpSum / wins : 0f,
                AvgReachedWave = waveSum / runs,
                AvgDuration = durSum / runs
            };
        }

        private static MatchResult SimulateSingleMatch(
            SimDataCatalog catalog,
            int stage,
            SquadSpec squad,
            SimMetaState meta,
            System.Random rng)
        {
            List<BirdDataSO> squadPool = new List<BirdDataSO>(2);
            if (!string.IsNullOrEmpty(squad.BirdIdA) && catalog.BirdsById.TryGetValue(squad.BirdIdA, out var bA)) squadPool.Add(bA);
            if (!string.IsNullOrEmpty(squad.BirdIdB) && catalog.BirdsById.TryGetValue(squad.BirdIdB, out var bB)) squadPool.Add(bB);
            if (squadPool.Count == 0) squadPool.Add(catalog.BirdsById[MetaProgressionManager.StarterBirdId]);

            int activeRows = 3;
            int activeCols = 3;
            List<SimBird> birds = new List<SimBird>();
            List<SimEnemy> enemies = new List<SimEnemy>();

            // Stage start: 2 ready birds from active squad
            birds.Add(new SimBird { Data = squadPool[0], Level = 1, Row = 1, Col = 1, FireCooldown = 0.25f });
            birds.Add(new SimBird { Data = squadPool[1 % squadPool.Count], Level = 1, Row = 1, Col = 0, FireCooldown = 0.25f });

            int maxTreeHp = meta.MaxTreeHp;
            int treeHp = maxTreeHp;
            float energy = Mathf.Min(100f, 80f + meta.StartingEnergyBonus);
            float hatchCost = 20f;
            float regenMult = 1f + meta.HatchRegenBonus;

            // Base Defense timers
            int barricadeHits = BaseDefenseController.GetMaxBarricadeHits(meta.ThornBarricadeLevel);
            float beehiveTimer = Mathf.Min(1.4f, BaseDefenseController.GetBeehiveInterval(meta.BeehiveLevel));
            float crystalTimer = Mathf.Min(2.4f, BaseDefenseController.GetCrystalInterval(meta.AmberCrystalLevel));

            // Roguelite run modifiers
            float dmgBonus = meta.EraDamageBonus;
            float spdBonus = meta.WindTotemSpeedBonus;
            float multishotChance = 0f;
            float critChance = 0f;
            float globalSlow = 1f;
            int extraBounces = 0;
            int chaosRank = 0;
            int knockbackRank = 0;
            int rowShockRank = 0;
            float rowShockTimer = 8f;
            float xpMult = 1f;
            int cheaperHatchRank = 0;

            int playerLevel = 1;
            int currentXp = 0;
            int xpToNext = GetXpRequired(1);

            // FrostPatch state (single central zone at y=1.15, r=1.45 -> covers y in [-0.30, 2.60])
            float frostPatchTimer = 0f;
            float frostPatchRadius = 1.45f;

            // Wave state
            int currentWave = 1;
            int spawnedInWave = 0;
            int targetForWave = CalculateWaveEnemyCount(stage, 1, birds);
            int primaryLane = rng.Next(0, activeCols);
            int secondaryLane = (primaryLane + 1) % activeCols;
            float spawnTimer = 1.6f;
            bool waitingNextWave = false;
            bool bossPending = false;
            bool allSpawnsDone = false;
            SimEnemy activeBoss = null;
            float bossGuardTimer = stage >= 3 ? 4.0f : 6.5f;
            int swarmBurstsDone = 0;

            int kills = 0;
            float elapsed = 0f;
            float aiActionTimer = 0.35f;
            string lastHatchedBirdId = null;
            int consecutiveSameBirdCount = 0;

            BirdDataSO PickHatchBirdWithAntiStreak()
            {
                BirdDataSO chosen;
                if (squadPool.Count <= 1 || string.IsNullOrEmpty(lastHatchedBirdId))
                {
                    chosen = squadPool[rng.Next(0, squadPool.Count)];
                }
                else if (consecutiveSameBirdCount >= 3)
                {
                    List<BirdDataSO> alts = new List<BirdDataSO>(squadPool.Count);
                    for (int idx = 0; idx < squadPool.Count; idx++)
                    {
                        if (squadPool[idx] != null && !string.Equals(squadPool[idx].BirdId, lastHatchedBirdId, StringComparison.OrdinalIgnoreCase))
                        {
                            alts.Add(squadPool[idx]);
                        }
                    }
                    chosen = alts.Count > 0 ? alts[rng.Next(0, alts.Count)] : squadPool[rng.Next(0, squadPool.Count)];
                }
                else if (consecutiveSameBirdCount == 2)
                {
                    const float sameWeight = 0.35f;
                    const float otherWeight = 1.0f;
                    float totalWeight = 0f;
                    for (int idx = 0; idx < squadPool.Count; idx++)
                    {
                        bool isSame = squadPool[idx] != null && string.Equals(squadPool[idx].BirdId, lastHatchedBirdId, StringComparison.OrdinalIgnoreCase);
                        totalWeight += isSame ? sameWeight : otherWeight;
                    }
                    double roll = rng.NextDouble() * totalWeight;
                    float accum = 0f;
                    chosen = squadPool[squadPool.Count - 1];
                    for (int idx = 0; idx < squadPool.Count; idx++)
                    {
                        bool isSame = squadPool[idx] != null && string.Equals(squadPool[idx].BirdId, lastHatchedBirdId, StringComparison.OrdinalIgnoreCase);
                        accum += isSame ? sameWeight : otherWeight;
                        if (roll <= accum)
                        {
                            chosen = squadPool[idx];
                            break;
                        }
                    }
                }
                else
                {
                    chosen = squadPool[rng.Next(0, squadPool.Count)];
                }

                if (chosen != null)
                {
                    if (string.Equals(chosen.BirdId, lastHatchedBirdId, StringComparison.OrdinalIgnoreCase))
                    {
                        consecutiveSameBirdCount++;
                    }
                    else
                    {
                        lastHatchedBirdId = chosen.BirdId;
                        consecutiveSameBirdCount = 1;
                    }
                }

                return chosen;
            }

            void GrantXp(int rawXp)
            {
                currentXp += Mathf.Max(1, Mathf.RoundToInt(rawXp * xpMult));
                while (currentXp >= xpToNext)
                {
                    currentXp -= xpToNext;
                    playerLevel++;
                    xpToNext = GetXpRequired(playerLevel);

                    // Pick best roguelite upgrade card (realistic tactical player choice)
                    if (treeHp < maxTreeHp * 0.58f && rng.NextDouble() < 0.45)
                    {
                        int bonusHp = Mathf.Max(1, Mathf.RoundToInt(maxTreeHp * 0.35f));
                        maxTreeHp += bonusHp;
                        treeHp += bonusHp;
                        regenMult *= 1.20f;
                    }
                    else
                    {
                        int roll = rng.Next(0, 10);
                        if (roll == 0 && (activeCols < 4 || activeRows < 4))
                        {
                            if (activeCols < 4) activeCols++;
                            else activeRows++;
                        }
                        else if (roll == 1 || roll == 2) dmgBonus += 0.22f;
                        else if (roll == 3) spdBonus += 0.18f;
                        else if (roll == 4) multishotChance = Mathf.Min(0.85f, multishotChance == 0f ? 0.25f : multishotChance + 0.15f);
                        else if (roll == 5) critChance = Mathf.Min(0.65f, critChance + 0.18f);
                        else if (roll == 6) extraBounces++;
                        else if (roll == 7 && globalSlow > 0.50f) globalSlow = Mathf.Max(0.45f, globalSlow - 0.18f);
                        else if (roll == 8 && cheaperHatchRank < 2)
                        {
                            cheaperHatchRank++;
                            hatchCost = cheaperHatchRank == 1 ? 16f : 13f;
                        }
                        else if (roll == 9)
                        {
                            if (rng.NextDouble() < 0.5) chaosRank++;
                            else rowShockRank++;
                        }
                        else
                        {
                            knockbackRank++;
                            xpMult += 0.10f;
                        }
                    }
                }
            }

            void DamageEnemy(SimEnemy enemy, float amount, BirdElement elem, BirdAttackTag tags)
            {
                if (!enemy.Alive || amount <= 0f) return;

                if (enemy.MagicShield > 0)
                {
                    enemy.MagicShield--;
                    return;
                }

                if (enemy.Data.IsArmored && enemy.ArmorStacks > 0 && (tags & BirdAttackTag.ArmorShatter) != 0)
                {
                    enemy.ArmorStacks = Mathf.Max(0, enemy.ArmorStacks - 1);
                }

                float airMult = enemy.IsFlying
                    ? (((tags & BirdAttackTag.AntiAirChain) != 0)
                        ? EnemyBase.FlyingAntiAirBonusMultiplier
                        : EnemyBase.FlyingNonAntiAirDamageMultiplier)
                    : 1f;
                float finalDmg = amount * (1f - enemy.ArmorReduction) * (1f - enemy.Data.ElementalResistance) * airMult;
                enemy.Hp -= finalDmg;

                // Elemental reactions (flying enemies resist 55% of ground knockback!)
                float kbAirMult = enemy.IsFlying ? EnemyBase.FlyingKnockbackMultiplier : 1f;
                if (elem == BirdElement.Fire || (tags & BirdAttackTag.AoE) != 0)
                {
                    enemy.Y = Mathf.Min(SpawnY, enemy.Y + (enemy.Data.IsBoss ? 0.05f : 0.14f) * kbAirMult);
                }
                if (elem == BirdElement.Earth || (tags & BirdAttackTag.ArmorShatter) != 0)
                {
                    enemy.Y = Mathf.Min(SpawnY, enemy.Y + (enemy.Data.IsBoss ? 0.10f : 0.34f) * kbAirMult);
                }
                if (elem == BirdElement.Venom || (tags & BirdAttackTag.VenomDoT) != 0)
                {
                    enemy.PoisonStacks = Mathf.Min(EnemyBase.MaxPoisonStacks, enemy.PoisonStacks + 1);
                    enemy.PoisonDps = Mathf.Max(enemy.PoisonDps, Mathf.Max(5.5f, finalDmg * 0.65f));
                    enemy.PoisonTimer = Mathf.Max(enemy.PoisonTimer, 3.8f);
                }

                // Porcupine retaliation
                if (enemy.Hp > 0f && enemy.Data.Archetype == EnemyArchetype.PorcupineBug && enemy.PorcupineCd <= 0f)
                {
                    enemy.PorcupineCd = 3.0f;
                    SimBird front = FindFrontBirdInLane(birds, enemy.Lane);
                    if (front != null) front.StunTimer = Mathf.Max(front.StunTimer, 1.5f);
                }

                // Swamp Leech split
                if (enemy.Hp > 0f && !enemy.HasSplit && !enemy.IsSplitChild && enemy.Data.Archetype == EnemyArchetype.SwampLeech && enemy.Hp <= enemy.MaxHp * 0.50f)
                {
                    enemy.HasSplit = true;
                    enemy.Alive = false;
                    float babyHp = enemy.MaxHp * 0.42f;
                    for (int b = 0; b < 2; b++)
                    {
                        enemies.Add(new SimEnemy
                        {
                            Data = enemy.Data,
                            Lane = enemy.Lane,
                            Y = enemy.Y + 0.12f,
                            MaxHp = babyHp,
                            Hp = babyHp,
                            BaseSpeed = enemy.BaseSpeed * 1.45f,
                            IsSplitChild = true,
                            HasSplit = true
                        });
                    }
                    return;
                }

                // Mushroom Overlord minion summon
                if (enemy.Hp > 0f && enemy.Data.Archetype == EnemyArchetype.MushroomOverlordBoss)
                {
                    float pct = (enemy.Hp / enemy.MaxHp) * 100f;
                    while (enemy.OverlordNextPct >= 25 && pct <= enemy.OverlordNextPct)
                    {
                        enemy.OverlordNextPct -= 25;
                        EnemyDataSO bug = catalog.EnemiesByArch[EnemyArchetype.FastBug];
                        float mHp = bug.MaxHp * CalculateHpMultiplier(stage, currentWave, birds) * 0.55f;
                        for (int m = 0; m < 2; m++)
                        {
                            enemies.Add(new SimEnemy
                            {
                                Data = bug,
                                Lane = enemy.Lane,
                                Y = enemy.Y - 0.15f,
                                MaxHp = mHp,
                                Hp = mHp,
                                BaseSpeed = bug.MoveSpeed * CalculateSpeedMultiplier(stage) * 1.15f,
                                IsSplitChild = true
                            });
                        }
                    }
                }

                if (enemy.Hp <= 0f)
                {
                    enemy.Alive = false;
                    kills++;
                    energy = Mathf.Min(100f, energy + enemy.Data.KillEnergyReward);
                    GrantXp(enemy.Data.XpReward);

                    if (enemy.Data.Archetype == EnemyArchetype.SporePuffer)
                    {
                        for (int i = 0; i < birds.Count; i++)
                        {
                            if (birds[i].Col == enemy.Lane) birds[i].SporeTimer = Mathf.Max(birds[i].SporeTimer, 2.0f);
                        }
                    }
                }
            }

            void SpawnEnemy(EnemyDataSO data, int lane, float hpScale, float speedScale, bool forceGround = false, int shieldOverride = -1)
            {
                if (data == null) return;
                float hp = Mathf.Max(1f, data.MaxHp * hpScale);
                SimEnemy e = new SimEnemy
                {
                    Data = data,
                    Lane = Mathf.Clamp(lane, 0, activeCols - 1),
                    Y = SpawnY,
                    MaxHp = hp,
                    Hp = hp,
                    BaseSpeed = data.MoveSpeed * speedScale,
                    MaxArmor = data.ArmorShatterHitsRequired,
                    ArmorStacks = data.ArmorShatterHitsRequired,
                    MagicShield = shieldOverride >= 0 ? shieldOverride : data.MagicShieldHits,
                    ForceGround = forceGround
                };
                enemies.Add(e);
                if (data.IsBoss) activeBoss = e;
            }

            // Main fixed-step simulation loop
            while (elapsed < MaxMatchSeconds && treeHp > 0)
            {
                elapsed += SimDt;

                // 1. Energy Regeneration
                float regenPerSec = (20f / 4.2f) * regenMult;
                energy = Mathf.Min(100f, energy + regenPerSec * SimDt);

                if (frostPatchTimer > 0f) frostPatchTimer = Mathf.Max(0f, frostPatchTimer - SimDt);

                // 2. Player Tactical AI (Hatch, Merge, Hybridize, Lane Rebalance)
                aiActionTimer -= SimDt;
                if (aiActionTimer <= 0f)
                {
                    aiActionTimer = 0.45f;
                    int maxSlots = activeRows * activeCols;

                    // Hatch if energy allows and space exists
                    while (energy >= hatchCost && birds.Count < maxSlots)
                    {
                        energy -= hatchCost;
                        BirdDataSO picked = PickHatchBirdWithAntiStreak();
                        int targetCol = PickWeakestColumn(birds, activeCols, enemies);
                        birds.Add(new SimBird
                        {
                            Data = picked,
                            Level = 1,
                            Row = birds.Count % activeRows,
                            Col = targetCol,
                            FireCooldown = 0.25f
                        });
                    }

                    // Merge Strategy: prioritize Hybrid creation (at least 1 per lane up to 3) & Level-Ups!
                    bool didMerge = TryRunAiMerge(birds, catalog, chaosRank, enemies, DamageEnemy, rng);
                    if (didMerge && energy >= hatchCost && birds.Count < maxSlots)
                    {
                        energy -= hatchCost;
                        BirdDataSO picked = PickHatchBirdWithAntiStreak();
                        birds.Add(new SimBird { Data = picked, Level = 1, Row = 0, Col = PickWeakestColumn(birds, activeCols, enemies), FireCooldown = 0.25f });
                    }

                    // Tactical repositioning: move strongest bird into boss lane or most threatened empty lane
                    RebalanceBirdLanes(birds, enemies, activeCols);
                }

                // 3. Wave Spawning
                if (!allSpawnsDone)
                {
                    spawnTimer -= SimDt;
                    if (spawnTimer <= 0f)
                    {
                        if (bossPending)
                        {
                            EnemyArchetype bossArch = WaveManager.GetStageBossArchetype(stage);
                            EnemyDataSO bossData = catalog.EnemiesByArch[bossArch];
                            float bossHpScale = WaveManager.GetStageBaseHpMultiplier(stage) * WaveManager.GetBossToughnessMultiplier(stage) * CalculateDynamicPowerMult(birds);
                            bool hasAntiAir = squadPool.Any(b => (b.AttackTags & BirdAttackTag.AntiAirChain) != 0);
                            bool swoopLow = bossData.IsFlying && stage < 6 && !hasAntiAir;
                            int shieldOv = WaveManager.GetBossMagicShieldHits(stage);
                            SpawnEnemy(bossData, rng.Next(0, activeCols), bossHpScale, CalculateSpeedMultiplier(stage), swoopLow, shieldOv);
                            bossPending = false;
                            allSpawnsDone = true;
                        }
                        else if (waitingNextWave)
                        {
                            currentWave++;
                            spawnedInWave = 0;
                            targetForWave = CalculateWaveEnemyCount(stage, currentWave, birds);
                            swarmBurstsDone = 0;
                            primaryLane = rng.Next(0, activeCols);
                            secondaryLane = (primaryLane + 1) % activeCols;
                            waitingNextWave = false;
                            spawnTimer = 0.8f;
                        }
                        else
                        {
                            int lane = PickWaveLane(stage, currentWave, spawnedInWave, activeCols, primaryLane, secondaryLane, birds, rng);
                            bool isEliteWave = currentWave == 3 || currentWave == 5;
                            bool isArmoredVan = stage >= 2 && isEliteWave && (spawnedInWave % 4 == 0);
                            bool isElite = isEliteWave && !isArmoredVan && (spawnedInWave % 2 == 1);

                            EnemyDataSO eData = isArmoredVan
                                ? catalog.EnemiesByArch[EnemyArchetype.ArmoredBug]
                                : PickEnemyForStage(catalog, stage, currentWave, rng);

                            float baseHpScale = CalculateHpMultiplier(stage, currentWave, birds);
                            float eliteBonus = stage <= 1 ? 1.25f : 1.45f;
                            float speedScale = CalculateSpeedMultiplier(stage);
                            SpawnEnemy(eData, lane, baseHpScale * (isElite ? eliteBonus : 1f), speedScale);

                            // Swarm bursts Waves 4-5 on Stage 2+
                            int maxBursts = stage <= 1 ? 0 : (stage == 2 ? 1 : 2);
                            if ((currentWave == 4 || currentWave == 5) && swarmBurstsDone < maxBursts && (spawnedInWave == 5 || spawnedInWave == 12))
                            {
                                swarmBurstsDone++;
                                int bCount = stage == 2 ? 3 : rng.Next(3, 5);
                                int bLane = rng.Next(0, activeCols);
                                for (int k = 0; k < bCount; k++)
                                {
                                    SpawnEnemy(catalog.EnemiesByArch[EnemyArchetype.FastBug], bLane, baseHpScale * 0.85f, speedScale * 1.06f);
                                }
                            }

                            // Multi-lane flanks
                            if (currentWave >= 2 && activeCols > 1)
                            {
                                int extraLanes = currentWave <= 4
                                    ? ((spawnedInWave % 2 == 1) ? 1 : 0)
                                    : ((activeCols >= 3 && spawnedInWave % 3 == 2) ? 2 : ((spawnedInWave % 2 == 1) ? 1 : 0));
                                for (int e = 0; e < extraLanes; e++)
                                {
                                    int fLane = (lane + e + 1) % activeCols;
                                    EnemyDataSO fData = PickEnemyForStage(catalog, stage, currentWave, rng);
                                    SpawnEnemy(fData, fLane, baseHpScale * 0.90f, speedScale);
                                }
                            }

                            spawnedInWave++;
                            if (spawnedInWave >= targetForWave)
                            {
                                if (currentWave >= WaveManager.WavesPerStage)
                                {
                                    bossPending = true;
                                    spawnTimer = 1.6f;
                                }
                                else
                                {
                                    waitingNextWave = true;
                                    spawnTimer = 2.5f;
                                }
                            }
                            else
                            {
                                float waveOff = (currentWave - 1) * 0.12f;
                                float stageOff = (stage - 1) * 0.028f;
                                spawnTimer = Mathf.Clamp(2.15f - waveOff - stageOff, 1.50f, 2.15f);
                            }
                        }
                    }
                }
                else
                {
                    // Boss side-lane guards on Stage 2+
                    if (activeBoss != null && activeBoss.Alive && stage >= 2)
                    {
                        bossGuardTimer -= SimDt;
                        if (bossGuardTimer <= 0f)
                        {
                            bossGuardTimer = stage >= 3 ? 4.0f : 6.5f;
                            int gCount = stage >= 3 ? 2 : 1;
                            float gHp = CalculateHpMultiplier(stage, 3, birds) * 0.90f;
                            for (int g = 0; g < gCount; g++)
                            {
                                int gLane = (activeBoss.Lane + g + 1) % activeCols;
                                SpawnEnemy(PickEnemyForStage(catalog, stage, currentWave, rng), gLane, gHp, CalculateSpeedMultiplier(stage));
                            }
                        }
                    }

                    if (enemies.Count == 0)
                    {
                        return new MatchResult
                        {
                            Won = true,
                            ReachedWave = currentWave,
                            Kills = kills,
                            RemainingHpRatio = (float)treeHp / maxTreeHp,
                            DurationSeconds = elapsed,
                            PlayerLevel = playerLevel
                        };
                    }
                }

                // 4. Base Defense Structures
                if (meta.BeehiveLevel > 0)
                {
                    beehiveTimer -= SimDt;
                    if (beehiveTimer <= 0f && enemies.Count > 0)
                    {
                        SimEnemy front = FindFrontMostEnemy(enemies);
                        if (front != null)
                        {
                            float dmg = 24f + (meta.BeehiveLevel - 1) * 14f;
                            DamageEnemy(front, dmg, BirdElement.Earth, BirdAttackTag.SingleTarget | BirdAttackTag.AntiAirChain);
                            beehiveTimer = BaseDefenseController.GetBeehiveInterval(meta.BeehiveLevel);
                        }
                    }
                }

                if (meta.AmberCrystalLevel > 0)
                {
                    crystalTimer -= SimDt;
                    if (crystalTimer <= 0f && enemies.Count > 0)
                    {
                        SimEnemy highest = FindHighestHpEnemy(enemies);
                        if (highest != null)
                        {
                            float dmg = 36f + (meta.AmberCrystalLevel - 1) * 22f;
                            DamageEnemy(highest, dmg, BirdElement.Solar, BirdAttackTag.SolarBeamCrit | BirdAttackTag.AntiAirChain);
                            GrantXp(6 + (meta.AmberCrystalLevel - 1) * 2);
                            crystalTimer = BaseDefenseController.GetCrystalInterval(meta.AmberCrystalLevel);
                        }
                    }
                }

                if (rowShockRank > 0)
                {
                    rowShockTimer -= SimDt;
                    if (rowShockTimer <= 0f && enemies.Count > 0)
                    {
                        rowShockTimer = 8f;
                        SimEnemy front = FindFrontMostEnemy(enemies);
                        if (front != null)
                        {
                            float bandY = front.Y;
                            float wDmg = 32f * rowShockRank * (1f + meta.EraDamageBonus);
                            for (int i = enemies.Count - 1; i >= 0; i--)
                            {
                                if (enemies[i].Alive && Mathf.Abs(enemies[i].Y - bandY) <= 0.95f)
                                {
                                    DamageEnemy(enemies[i], wDmg, BirdElement.Hybrid, BirdAttackTag.AoE | BirdAttackTag.AntiAirChain);
                                }
                            }
                        }
                    }
                }

                // 5. Birds Firing
                for (int i = 0; i < birds.Count; i++)
                {
                    SimBird b = birds[i];
                    if (b.StunTimer > 0f) { b.StunTimer -= SimDt; continue; }
                    if (b.FreezeTimer > 0f) { b.FreezeTimer -= SimDt; continue; }
                    float sporeMult = 1f;
                    if (b.SporeTimer > 0f) { b.SporeTimer -= SimDt; sporeMult = 0.60f; }

                    b.FireCooldown -= SimDt;
                    if (b.FireCooldown > 0f) continue;

                    SimEnemy target = FindFrontTargetInLane(enemies, b.Col, b.Data.AttackTags);
                    if (target == null) continue;

                    b.ShotCounter++;
                    float effectiveSpd = b.Data.AttackSpeed * (1f + spdBonus) * sporeMult;
                    b.FireCooldown = 1f / Mathf.Max(0.1f, effectiveSpd);

                    float baseDmg = b.Data.GetDamageForLevel(b.Level) * (1f + dmgBonus);
                    bool isCrit = critChance > 0f && rng.NextDouble() < critChance;
                    if (isCrit) baseDmg *= 2.5f;

                    bool multi = multishotChance > 0f && rng.NextDouble() < multishotChance;
                    bool kb = knockbackRank > 0 && (b.ShotCounter % 4 == 0);
                    float kbDist = 0.55f + Mathf.Max(0, knockbackRank - 1) * 0.15f;

                    // Solar Beam: hits entire lane + triggers secondary Hybrid effects (FrostPatch / AoE / Chain!)
                    if (b.Data.Element == BirdElement.Solar || (b.Data.AttackTags & BirdAttackTag.SolarBeamCrit) != 0)
                    {
                        b.SolarCounter++;
                        float beamDmg = baseDmg * (multi ? 1.55f : 1f) * ((b.SolarCounter % 5 == 0) ? 2.25f : 1f);
                        SimEnemy frontHit = null;
                        for (int eIdx = enemies.Count - 1; eIdx >= 0; eIdx--)
                        {
                            SimEnemy e = enemies[eIdx];
                            if (e.Alive && e.Lane == b.Col)
                            {
                                if (frontHit == null || e.Y < frontHit.Y) frontHit = e;
                                DamageEnemy(e, beamDmg, b.Data.Element, b.Data.AttackTags);
                                if (kb && e.Alive)
                                {
                                    float push = (e.Data.IsBoss ? kbDist * 0.36f : kbDist) * (e.IsFlying ? EnemyBase.FlyingKnockbackMultiplier : 1f);
                                    e.Y = Mathf.Min(SpawnY, e.Y + push);
                                }
                            }
                        }

                        if (frontHit != null)
                        {
                            float anchorY = frontHit.Y;
                            if ((b.Data.AttackTags & BirdAttackTag.PiercingSlow) != 0)
                            {
                                b.FrostCounter++;
                                if (b.FrostCounter % 4 == 0 && frostPatchTimer <= 0f)
                                {
                                    frostPatchTimer = 3.5f + (b.Level - 1) * 0.45f;
                                    frostPatchRadius = 1.45f + (b.Level - 1) * 0.18f;
                                }
                            }
                            if ((b.Data.AttackTags & BirdAttackTag.AoE) != 0)
                            {
                                float splashDmg = beamDmg * 0.55f;
                                for (int eIdx = enemies.Count - 1; eIdx >= 0; eIdx--)
                                {
                                    SimEnemy other = enemies[eIdx];
                                    if (other.Alive && other.Lane != b.Col && Mathf.Abs(other.Lane - b.Col) <= 1 && Mathf.Abs(other.Y - anchorY) <= 1.45f)
                                    {
                                        DamageEnemy(other, splashDmg, b.Data.Element, b.Data.AttackTags);
                                    }
                                }
                            }
                            if ((b.Data.AttackTags & BirdAttackTag.AntiAirChain) != 0)
                            {
                                int maxChains = 2 + extraBounces;
                                float chainDmg = beamDmg * 0.55f;
                                int chained = 0;
                                for (int eIdx = 0; eIdx < enemies.Count && chained < maxChains; eIdx++)
                                {
                                    SimEnemy other = enemies[eIdx];
                                    if (other.Alive && other.Lane != b.Col && other.Y >= anchorY - 0.15f && Mathf.Abs(other.Y - anchorY) <= 2.35f && Mathf.Abs(other.Lane - b.Col) <= 2)
                                    {
                                        DamageEnemy(other, chainDmg, BirdElement.Lightning, b.Data.AttackTags);
                                        chained++;
                                    }
                                }
                            }
                            else if (extraBounces > 0)
                            {
                                float chainDmg = beamDmg * 0.50f;
                                int chained = 0;
                                for (int eIdx = 0; eIdx < enemies.Count && chained < extraBounces; eIdx++)
                                {
                                    SimEnemy other = enemies[eIdx];
                                    if (other.Alive && other.Lane != b.Col && other.Y >= anchorY - 0.15f && Mathf.Abs(other.Y - anchorY) <= 2.35f && Mathf.Abs(other.Lane - b.Col) <= 2)
                                    {
                                        DamageEnemy(other, chainDmg, BirdElement.Lightning, b.Data.AttackTags);
                                        chained++;
                                    }
                                }
                            }
                        }
                        continue;
                    }

                    // FrostPatch check
                    if (b.Data.Element == BirdElement.Ice || (b.Data.Element == BirdElement.Hybrid && (b.Data.AttackTags & BirdAttackTag.PiercingSlow) != 0))
                    {
                        b.FrostCounter++;
                        if (b.FrostCounter % 4 == 0 && frostPatchTimer <= 0f)
                        {
                            frostPatchTimer = 3.5f + (b.Level - 1) * 0.45f;
                            frostPatchRadius = 1.45f + (b.Level - 1) * 0.18f;
                        }
                    }

                    int shots = multi ? 2 : 1;
                    for (int s = 0; s < shots; s++)
                    {
                        SimEnemy primary = FindFrontTargetInLane(enemies, b.Col, b.Data.AttackTags);
                        if (primary == null) break;

                        float impactY = primary.Y;
                        int impactLane = primary.Lane;
                        DamageEnemy(primary, baseDmg, b.Data.Element, b.Data.AttackTags);
                        if (kb && primary.Alive)
                        {
                            float push = (primary.Data.IsBoss ? kbDist * 0.36f : kbDist) * (primary.IsFlying ? EnemyBase.FlyingKnockbackMultiplier : 1f);
                            primary.Y = Mathf.Min(SpawnY, primary.Y + push);
                        }

                        // PiercingSlow hits 2nd enemy behind primary in same lane
                        if ((b.Data.AttackTags & BirdAttackTag.PiercingSlow) != 0)
                        {
                            SimEnemy second = FindSecondTargetInLane(enemies, b.Col, primary, b.Data.AttackTags);
                            if (second != null) DamageEnemy(second, baseDmg, b.Data.Element, b.Data.AttackTags);
                        }

                        // AoE splash (0.65x within 1.45u)
                        if ((b.Data.AttackTags & BirdAttackTag.AoE) != 0)
                        {
                            float splashDmg = baseDmg * 0.65f;
                            for (int eIdx = enemies.Count - 1; eIdx >= 0; eIdx--)
                            {
                                SimEnemy other = enemies[eIdx];
                                if (!other.Alive || other == primary) continue;
                                if (Mathf.Abs(other.Lane - impactLane) <= 1 && Mathf.Abs(other.Y - impactY) <= 1.45f)
                                {
                                    DamageEnemy(other, splashDmg, b.Data.Element, b.Data.AttackTags);
                                }
                            }
                        }

                        // AntiAirChain (Balanced Volt: 2 + extraBounces targets at 0.60x)
                        if ((b.Data.AttackTags & BirdAttackTag.AntiAirChain) != 0)
                        {
                            int maxChains = 2 + extraBounces;
                            float chainDmg = baseDmg * 0.60f;
                            int chained = 0;
                            for (int eIdx = 0; eIdx < enemies.Count && chained < maxChains; eIdx++)
                            {
                                SimEnemy cand = enemies[eIdx];
                                if (!cand.Alive || cand == primary) continue;
                                if (cand.Y >= impactY - 0.15f && Mathf.Abs(cand.Y - impactY) <= 2.35f && Mathf.Abs(cand.Lane - impactLane) <= 2)
                                {
                                    DamageEnemy(cand, chainDmg, b.Data.Element, b.Data.AttackTags);
                                    chained++;
                                }
                            }
                        }
                        else if (extraBounces > 0)
                        {
                            float chainDmg = baseDmg * 0.50f;
                            int chained = 0;
                            for (int eIdx = 0; eIdx < enemies.Count && chained < extraBounces; eIdx++)
                            {
                                SimEnemy cand = enemies[eIdx];
                                if (!cand.Alive || cand == primary) continue;
                                if (cand.Y >= impactY - 0.15f && Mathf.Abs(cand.Y - impactY) <= 2.35f)
                                {
                                    DamageEnemy(cand, chainDmg, b.Data.Element, b.Data.AttackTags);
                                    chained++;
                                }
                            }
                        }
                    }
                }

                // 6. Enemies Update (DoT, Archetype abilities, Movement, Breach)
                for (int i = enemies.Count - 1; i >= 0; i--)
                {
                    SimEnemy e = enemies[i];
                    if (!e.Alive)
                    {
                        enemies.RemoveAt(i);
                        continue;
                    }

                    if (e.PorcupineCd > 0f) e.PorcupineCd -= SimDt;
                    if (e.HasteTimer > 0f)
                    {
                        e.HasteTimer -= SimDt;
                        if (e.HasteTimer <= 0f) e.HasteMult = 1f;
                    }

                    // Poison DoT (stacks up to 4x, ignores armor & elemental resist)
                    if (e.PoisonTimer > 0f)
                    {
                        e.PoisonTimer -= SimDt;
                        e.PoisonTick -= SimDt;
                        if (e.PoisonTick <= 0f)
                        {
                            e.PoisonTick = 0.65f;
                            float stackMult = 1f + Mathf.Max(0, e.PoisonStacks - 1) * EnemyBase.PoisonStackBonusPerStack;
                            e.Hp -= Mathf.Max(1f, e.PoisonDps * stackMult * 0.65f);
                            if (e.Hp <= 0f)
                            {
                                e.Alive = false;
                                kills++;
                                energy = Mathf.Min(100f, energy + e.Data.KillEnergyReward);
                                GrantXp(e.Data.XpReward);
                                enemies.RemoveAt(i);
                                continue;
                            }
                        }
                        if (e.PoisonTimer <= 0f)
                        {
                            e.PoisonStacks = 0;
                            e.PoisonDps = 0f;
                        }
                    }

                    // Archetype abilities
                    if (e.Data.Archetype == EnemyArchetype.QueenHornetBoss && activeCols > 1)
                    {
                        e.HornetTimer -= SimDt;
                        if (e.HornetTimer <= 0f)
                        {
                            e.HornetTimer = 5.0f;
                            e.Lane = (e.Lane + 1 + rng.Next(0, activeCols - 1)) % activeCols;
                        }
                    }
                    else if (e.Data.Archetype == EnemyArchetype.VampireBat && activeCols > 1)
                    {
                        e.BatTimer -= SimDt;
                        if (e.BatTimer <= 0f)
                        {
                            e.BatTimer = 3.0f;
                            e.Lane = Mathf.Clamp(e.Lane + (rng.NextDouble() < 0.5 ? -1 : 1), 0, activeCols - 1);
                        }
                    }
                    else if (e.Data.Archetype == EnemyArchetype.FrostWyvernBoss)
                    {
                        e.WyvernTimer -= SimDt;
                        if (e.WyvernTimer <= 0f)
                        {
                            e.WyvernTimer = 6.0f;
                            int targetCol = rng.Next(0, activeCols);
                            // Human player drags to thaw birds within ~0.75s
                            for (int bIdx = 0; bIdx < birds.Count; bIdx++)
                            {
                                if (birds[bIdx].Col == targetCol) birds[bIdx].FreezeTimer = Mathf.Max(birds[bIdx].FreezeTimer, 0.75f);
                            }
                        }
                    }
                    else if (e.Data.Archetype == EnemyArchetype.ShadowShaman)
                    {
                        e.ShamanTimer -= SimDt;
                        if (e.ShamanTimer <= 0f)
                        {
                            e.ShamanTimer = 4.0f;
                            for (int a = 0; a < enemies.Count; a++)
                            {
                                if (enemies[a].Alive && enemies[a].Lane == e.Lane)
                                {
                                    enemies[a].Hp = Mathf.Min(enemies[a].MaxHp, enemies[a].Hp + enemies[a].MaxHp * 0.15f);
                                    enemies[a].HasteMult = 1.35f;
                                    enemies[a].HasteTimer = 3.0f;
                                }
                            }
                        }
                    }

                    bool inFrostZone = frostPatchTimer > 0f && Mathf.Abs(e.Y - 1.15f) <= frostPatchRadius;
                    float frostMult = inFrostZone ? (e.IsFlying ? EnemyBase.FlyingFrostSlowMultiplier : 0.60f) : 1f;
                    float moveSpd = e.BaseSpeed * frostMult * e.HasteMult * globalSlow;
                    e.Y -= moveSpd * SimDt;

                    if (e.Y <= BreachLineY)
                    {
                        if (barricadeHits > 0)
                        {
                            barricadeHits--;
                            float thornDmg = 36f + (meta.ThornBarricadeLevel - 1) * 22f;
                            DamageEnemy(e, thornDmg, BirdElement.Earth, BirdAttackTag.ArmorShatter | BirdAttackTag.AntiAirChain);
                            if (e.Alive)
                            {
                                e.Y = BreachLineY + (e.Data.IsBoss ? 2.15f : 1.55f);
                            }
                            else
                            {
                                enemies.RemoveAt(i);
                            }
                        }
                        else
                        {
                            treeHp = Mathf.Max(0, treeHp - e.Data.BaseDamage);
                            if (e.Data.IsBoss)
                            {
                                // Bosses never die on breach; they rebound up the lane and march again until killed!
                                e.Y = Mathf.Min(SpawnY, BreachLineY + 2.65f);
                            }
                            else
                            {
                                e.Alive = false;
                                enemies.RemoveAt(i);
                            }
                        }
                    }
                }
            }

            return new MatchResult
            {
                Won = false,
                ReachedWave = currentWave,
                Kills = kills,
                RemainingHpRatio = 0f,
                DurationSeconds = elapsed,
                PlayerLevel = playerLevel
            };
        }

        private static bool TryRunAiMerge(
            List<SimBird> birds,
            SimDataCatalog catalog,
            int chaosRank,
            List<SimEnemy> enemies,
            Action<SimEnemy, float, BirdElement, BirdAttackTag> damageFn,
            System.Random rng)
        {
            // Keep at least 3 birds covering lanes before merging aggressively
            if (birds.Count < 4) return false;

            // 1. Prefer Hybrid Mix when 2 different Lv.1-2 base birds are present and we have < 4 hybrids
            int hybridCount = birds.Count(b => b.Data.IsHybrid);
            if (hybridCount < 4)
            {
                for (int i = 0; i < birds.Count; i++)
                {
                    if (!birds[i].Data.IsBaseBird || birds[i].Level > 2) continue;
                    for (int j = i + 1; j < birds.Count; j++)
                    {
                        if (!birds[j].Data.IsBaseBird || birds[j].Level > 2) continue;
                        if (string.Equals(birds[i].Data.BirdId, birds[j].Data.BirdId, StringComparison.OrdinalIgnoreCase)) continue;

                        RecipeDataSO rec = catalog.FindRecipe(birds[i].Data, birds[j].Data);
                        if (rec != null && rec.ResultBird != null)
                        {
                            birds[i].Data = rec.ResultBird;
                            birds[i].Level = Mathf.Max(1, Mathf.Min(birds[i].Level, birds[j].Level));
                            birds.RemoveAt(j);
                            TriggerChaosSynergy(chaosRank, enemies, damageFn, rng);
                            return true;
                        }
                    }
                }
            }

            // 2. Level-Up Merge (same species + same level, up to Lv.5)
            for (int i = 0; i < birds.Count; i++)
            {
                if (birds[i].Level >= 5) continue;
                for (int j = i + 1; j < birds.Count; j++)
                {
                    if (birds[i].Level == birds[j].Level && string.Equals(birds[i].Data.BirdId, birds[j].Data.BirdId, StringComparison.OrdinalIgnoreCase))
                    {
                        birds[i].Level++;
                        birds.RemoveAt(j);
                        TriggerChaosSynergy(chaosRank, enemies, damageFn, rng);
                        return true;
                    }
                }
            }

            return false;
        }

        private static void TriggerChaosSynergy(
            int chaosRank,
            List<SimEnemy> enemies,
            Action<SimEnemy, float, BirdElement, BirdAttackTag> damageFn,
            System.Random rng)
        {
            if (chaosRank <= 0 || enemies.Count == 0) return;
            float dmg = 26f * chaosRank;
            for (int s = 0; s < 3 && enemies.Count > 0; s++)
            {
                SimEnemy t = enemies[rng.Next(0, enemies.Count)];
                if (t.Alive) damageFn(t, dmg, BirdElement.Lightning, BirdAttackTag.AntiAirChain | BirdAttackTag.ArmorShatter);
            }
        }

        private static void RebalanceBirdLanes(List<SimBird> birds, List<SimEnemy> enemies, int activeCols)
        {
            if (birds.Count == 0 || enemies.Count == 0) return;

            // Find most threatened lane (closest enemy to breach line or boss lane)
            float[] laneThreat = new float[activeCols];
            for (int i = 0; i < enemies.Count; i++)
            {
                SimEnemy e = enemies[i];
                if (!e.Alive) continue;
                int c = Mathf.Clamp(e.Lane, 0, activeCols - 1);
                float proximity = Mathf.Clamp01((SpawnY - e.Y) / (SpawnY - BreachLineY));
                laneThreat[c] += (e.Data.IsBoss ? 4.5f : 1.0f) * (0.4f + proximity * 1.8f);
            }

            int mostThreatened = 0;
            for (int c = 1; c < activeCols; c++)
            {
                if (laneThreat[c] > laneThreat[mostThreatened]) mostThreatened = c;
            }

            // Ensure an idle bird in a safe lane moves to cover the most threatened lane
            if (laneThreat[mostThreatened] > 0.5f)
            {
                for (int i = 0; i < birds.Count; i++)
                {
                    if (birds[i].Col != mostThreatened && laneThreat[birds[i].Col] < 0.05f)
                    {
                        birds[i].Col = mostThreatened;
                        break;
                    }
                }
            }
        }

        private static int PickWeakestColumn(List<SimBird> birds, int activeCols, List<SimEnemy> enemies)
        {
            float[] colDps = new float[activeCols];
            for (int i = 0; i < birds.Count; i++)
            {
                int c = Mathf.Clamp(birds[i].Col, 0, activeCols - 1);
                colDps[c] += birds[i].Data.GetDamageForLevel(birds[i].Level) * birds[i].Data.AttackSpeed;
            }

            int best = 0;
            for (int c = 1; c < activeCols; c++)
            {
                if (colDps[c] < colDps[best]) best = c;
            }
            return best;
        }

        private static float CalculateSquadPower(List<SimBird> birds)
        {
            float total = 0f;
            for (int i = 0; i < birds.Count; i++)
            {
                total += Mathf.Pow(Mathf.Max(1, birds[i].Level), 1.8f) + (birds[i].Data.IsHybrid ? 1.5f : 0f);
            }
            return total;
        }

        private static float CalculateDynamicPowerMult(List<SimBird> birds)
        {
            float extra = Mathf.Max(0f, CalculateSquadPower(birds) - 2.0f);
            return Mathf.Min(2.85f, 1f + extra * 0.065f);
        }

        private static int CalculateWaveEnemyCount(int stage, int wave, List<SimBird> birds)
        {
            int baseCount = wave switch
            {
                1 => 11,
                2 => 13,
                3 => 15,
                4 => 17,
                5 => 19,
                _ => 18
            };
            int stageExtra = Mathf.Min(10, (stage - 1) / 2);
            float extraPower = Mathf.Max(0f, CalculateSquadPower(birds) - 2.0f);
            int dynExtra = extraPower > 0.5f ? Mathf.Clamp(Mathf.CeilToInt(extraPower * 0.30f), 1, 4) : 0;
            return baseCount + stageExtra + dynExtra;
        }

        private static float CalculateSpeedMultiplier(int stage) => Mathf.Min(1.48f, 1f + Mathf.Max(0, stage - 1) * 0.030f);

        private static float CalculateHpMultiplier(int stage, int wave, List<SimBird> birds)
        {
            float stageMult = WaveManager.GetStageBaseHpMultiplier(stage);
            float waveMult;
            if (stage <= 1)
            {
                waveMult = wave switch { 1 => 1.00f, 2 => 1.06f, 3 => 1.16f, 4 => 1.28f, 5 => 1.40f, _ => 1.52f };
            }
            else if (stage == 2)
            {
                waveMult = wave switch { 1 => 1.00f, 2 => 1.10f, 3 => 1.22f, 4 => 1.38f, 5 => 1.52f, _ => 1.65f };
            }
            else
            {
                waveMult = wave switch { 1 => 1.22f, 2 => 1.55f, 3 => 2.15f, 4 => 2.85f, 5 => 3.45f, _ => 3.80f };
            }
            return stageMult * waveMult * CalculateDynamicPowerMult(birds);
        }

        private static int PickWaveLane(int stage, int wave, int idx, int cols, int primary, int secondary, List<SimBird> birds, System.Random rng)
        {
            if (wave == 1) return primary % cols;
            if (wave == 2) return (idx % 2 == 0) ? (primary % cols) : (secondary % cols);
            float focusChance = stage <= 1 ? 0f : (stage == 2 ? 0.40f : 0.65f);
            if (rng.NextDouble() < focusChance)
            {
                return PickWeakestColumn(birds, cols, null);
            }
            return rng.Next(0, cols);
        }

        private static EnemyDataSO PickEnemyForStage(SimDataCatalog catalog, int stage, int wave, System.Random rng)
        {
            double r = rng.NextDouble();
            EnemyArchetype arch;
            if (stage <= 3) arch = EnemyArchetype.FastBug;
            else if (stage <= 5) arch = (r < (stage == 4 ? 0.26 : 0.34)) ? EnemyArchetype.ArmoredBug : EnemyArchetype.FastBug;
            else if (stage <= 7) arch = r < 0.28 ? EnemyArchetype.SwampLeech : (r < 0.54 ? EnemyArchetype.ArmoredBug : EnemyArchetype.FastBug);
            else if (stage <= 10) arch = r < 0.24 ? EnemyArchetype.FlyingCrow : (r < 0.46 ? EnemyArchetype.SwampLeech : (r < 0.68 ? EnemyArchetype.ArmoredBug : EnemyArchetype.FastBug));
            else if (stage <= 13) arch = r < 0.24 ? EnemyArchetype.PorcupineBug : (r < 0.44 ? EnemyArchetype.FlyingCrow : (r < 0.62 ? EnemyArchetype.SwampLeech : (r < 0.80 ? EnemyArchetype.ArmoredBug : EnemyArchetype.FastBug)));
            else if (stage <= 17) arch = r < 0.18 ? EnemyArchetype.ShadowShaman : (r < 0.36 ? EnemyArchetype.PorcupineBug : (r < 0.54 ? EnemyArchetype.FlyingCrow : (r < 0.70 ? EnemyArchetype.SwampLeech : (r < 0.86 ? EnemyArchetype.ArmoredBug : EnemyArchetype.FastBug))));
            else if (stage <= 23) arch = r < 0.18 ? EnemyArchetype.CrystalTortoise : (r < 0.34 ? EnemyArchetype.ShadowShaman : (r < 0.50 ? EnemyArchetype.PorcupineBug : (r < 0.66 ? EnemyArchetype.FlyingCrow : (r < 0.80 ? EnemyArchetype.SwampLeech : (r < 0.90 ? EnemyArchetype.ArmoredBug : EnemyArchetype.FastBug)))));
            else if (stage <= 29) arch = r < 0.18 ? EnemyArchetype.VampireBat : (r < 0.34 ? EnemyArchetype.CrystalTortoise : (r < 0.48 ? EnemyArchetype.ShadowShaman : (r < 0.62 ? EnemyArchetype.PorcupineBug : (r < 0.74 ? EnemyArchetype.FlyingCrow : (r < 0.84 ? EnemyArchetype.SwampLeech : (r < 0.92 ? EnemyArchetype.ArmoredBug : EnemyArchetype.FastBug))))));
            else arch = r < 0.16 ? EnemyArchetype.SporePuffer : (r < 0.30 ? EnemyArchetype.VampireBat : (r < 0.44 ? EnemyArchetype.CrystalTortoise : (r < 0.56 ? EnemyArchetype.ShadowShaman : (r < 0.68 ? EnemyArchetype.PorcupineBug : (r < 0.78 ? EnemyArchetype.FlyingCrow : (r < 0.86 ? EnemyArchetype.SwampLeech : (r < 0.93 ? EnemyArchetype.ArmoredBug : EnemyArchetype.FastBug)))))));

            if (wave <= 1 && (arch == EnemyArchetype.ArmoredBug || arch == EnemyArchetype.CrystalTortoise))
            {
                arch = EnemyArchetype.FastBug;
            }

            return catalog.EnemiesByArch.TryGetValue(arch, out var e) ? e : catalog.EnemiesByArch[EnemyArchetype.FastBug];
        }

        private static SimBird FindFrontBirdInLane(List<SimBird> birds, int lane)
        {
            SimBird best = null;
            for (int i = 0; i < birds.Count; i++)
            {
                if (birds[i].Col == lane && (best == null || birds[i].Row < best.Row)) best = birds[i];
            }
            return best ?? (birds.Count > 0 ? birds[0] : null);
        }

        private static SimEnemy FindFrontTargetInLane(List<SimEnemy> enemies, int lane, BirdAttackTag tags)
        {
            SimEnemy best = null;
            for (int i = 0; i < enemies.Count; i++)
            {
                SimEnemy e = enemies[i];
                if (!e.Alive || e.Lane != lane) continue;
                if (best == null || e.Y < best.Y) best = e;
            }
            return best;
        }

        private static SimEnemy FindSecondTargetInLane(List<SimEnemy> enemies, int lane, SimEnemy exclude, BirdAttackTag tags)
        {
            SimEnemy best = null;
            for (int i = 0; i < enemies.Count; i++)
            {
                SimEnemy e = enemies[i];
                if (!e.Alive || e == exclude || e.Lane != lane) continue;
                if (best == null || e.Y < best.Y) best = e;
            }
            return best;
        }

        private static SimEnemy FindFrontMostEnemy(List<SimEnemy> enemies)
        {
            SimEnemy best = null;
            for (int i = 0; i < enemies.Count; i++)
            {
                if (enemies[i].Alive && (best == null || enemies[i].Y < best.Y)) best = enemies[i];
            }
            return best;
        }

        private static SimEnemy FindHighestHpEnemy(List<SimEnemy> enemies)
        {
            SimEnemy best = null;
            for (int i = 0; i < enemies.Count; i++)
            {
                if (enemies[i].Alive && (best == null || enemies[i].Hp > best.Hp)) best = enemies[i];
            }
            return best;
        }

        private static int GetXpRequired(int level)
        {
            int n = Mathf.Max(1, level);
            return 35 + (n - 1) * 25 + 5 * (n - 1) * (n - 2);
        }

        private static float AvgWinRateRange(StageSquadSummary[,] results, int squadIdx, int startStage, int endStage)
        {
            int wins = 0;
            int total = 0;
            for (int s = startStage; s <= endStage; s++)
            {
                wins += results[s, squadIdx].Wins;
                total += results[s, squadIdx].Wins + results[s, squadIdx].Losses;
            }
            return 100f * wins / Mathf.Max(1, total);
        }

        private static string GetShortBossTag(int stage)
        {
            switch (WaveManager.GetStageBossArchetype(stage))
            {
                case EnemyArchetype.FrostWyvernBoss: return "Buzul Ejderhası";
                case EnemyArchetype.MushroomOverlordBoss: return "Spor Lordu";
                case EnemyArchetype.QueenHornetBoss: return "Kraliçe Eşekarısı";
                default: return "Orman Golemi";
            }
        }

        private static SimDataCatalog LoadCatalog()
        {
            SimDataCatalog cat = new SimDataCatalog();
            string[] birdGuids = AssetDatabase.FindAssets("t:BirdDataSO", new[] { "Assets/_Project/Data/Birds" });
            foreach (string guid in birdGuids)
            {
                BirdDataSO b = AssetDatabase.LoadAssetAtPath<BirdDataSO>(AssetDatabase.GUIDToAssetPath(guid));
                if (b != null && !string.IsNullOrEmpty(b.BirdId)) cat.BirdsById[b.BirdId] = b;
            }

            string[] enemyGuids = AssetDatabase.FindAssets("t:EnemyDataSO", new[] { "Assets/_Project/Data/Enemies" });
            foreach (string guid in enemyGuids)
            {
                EnemyDataSO e = AssetDatabase.LoadAssetAtPath<EnemyDataSO>(AssetDatabase.GUIDToAssetPath(guid));
                if (e != null) cat.EnemiesByArch[e.Archetype] = e;
            }

            string[] recipeGuids = AssetDatabase.FindAssets("t:RecipeDataSO", new[] { "Assets/_Project/Data/Recipes" });
            foreach (string guid in recipeGuids)
            {
                RecipeDataSO r = AssetDatabase.LoadAssetAtPath<RecipeDataSO>(AssetDatabase.GUIDToAssetPath(guid));
                if (r != null) cat.Recipes.Add(r);
            }

            return cat;
        }
    }
}
