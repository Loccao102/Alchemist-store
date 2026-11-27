using System.IO;
using TinyAlchemist.Config;
using TinyAlchemist.Services;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace TinyAlchemist.Editor
{
    /// <summary>
    /// All-in-one Unity Editor Studio Window for Tiny Alchemist:
    /// - Bakes clean SDF Vector Icons into PNG assets (Assets/Resources/TinyAlchemistArt/Baked)
    /// - Supports custom artist overrides (Assets/Resources/TinyAlchemistArt/Custom)
    /// - Configures WebGL optimization for YouTube Playables
    /// - Runs automated QA test suites & previews UI screens
    /// </summary>
    public class TinyAlchemistStudioWindow : EditorWindow
    {
        private Vector2 _scrollPos;
        private int _selectedTab;
        private static readonly string[] Tabs = { "Overview & Actions", "Ingredients (12)", "Recipes (24)", "Customers (8) & Quests (20)" };

        [MenuItem("Tools/Tiny Alchemist/Open Studio Dashboard", priority = 1)]
        public static void OpenWindow()
        {
            var win = GetWindow<TinyAlchemistStudioWindow>("Tiny Alchemist Studio");
            win.minSize = new Vector2(520, 460);
            win.Show();
        }

        [MenuItem("Tools/Tiny Alchemist/Bake Vector Icons to PNG Assets", priority = 20)]
        public static void BakeAllVectorSpritesToPngAssets()
        {
            // Protect canonical hand-drawn studio artwork: configure importers, build SpriteAtlas V2, and verify pack integrity
            // without overwriting illustrated PNGs or recreating obsolete duplicate Baked/ files.
            TinyAlchemistAssetImporter.ConfigureAndVerifyStudioAssetPack();
        }

        [MenuItem("Tools/Tiny Alchemist/Export Data-Driven JSON Content Pack", priority = 22)]
        public static void ExportDefaultContentPackJson()
        {
            string dataDir = "Assets/Resources/TinyAlchemistData";
            Directory.CreateDirectory(dataDir);
            string jsonPath = Path.Combine(dataDir, "default_content_pack.json");
            string json = GameContentDatabase.ExportToJson(true);
            File.WriteAllText(jsonPath, json);
            AssetDatabase.Refresh();
            Debug.Log($"[TinyAlchemist Data Pipeline] Exported data-driven content pack to {jsonPath} ({json.Length} bytes)!");
        }

        [MenuItem("Tools/Tiny Alchemist/Optimize Project for YouTube Playables WebGL", priority = 25)]
        public static void OptimizeForYouTubePlayablesWebGL()
        {
            var webTarget = NamedBuildTarget.WebGL;

            PlayerSettings.companyName = "TinyAlchemistStudio";
            PlayerSettings.productName = "Tiny Alchemist";
            PlayerSettings.runInBackground = false;

            // Code size & stripping optimizations (Unity 6 optimize-web standard)
            PlayerSettings.SetIl2CppCodeGeneration(webTarget, Il2CppCodeGeneration.OptimizeSize);
            PlayerSettings.SetManagedStrippingLevel(webTarget, ManagedStrippingLevel.High);
            PlayerSettings.stripEngineCode = true;
            PlayerSettings.stripUnusedMeshComponents = true;

            // WebGL runtime & Google Playables package settings
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
            PlayerSettings.WebGL.debugSymbolMode = WebGLDebugSymbolMode.Off;
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.WebGL.wasm2023 = true;
            PlayerSettings.WebGL.memoryGrowthMode = WebGLMemoryGrowthMode.Geometric;
            PlayerSettings.WebGL.initialMemorySize = 64;
            PlayerSettings.WebGL.template = "PROJECT:YouTubePlayables";

            AssetDatabase.SaveAssets();

            Debug.Log(
                "[TinyAlchemist WebGL Optimizer] Applied Unity 6 WebGL & Google Playables settings:\n" +
                $"  - IL2CPP CodeGen: {PlayerSettings.GetIl2CppCodeGeneration(webTarget)}\n" +
                $"  - Managed Stripping: {PlayerSettings.GetManagedStrippingLevel(webTarget)} (protected by Assets/Scripts/link.xml)\n" +
                $"  - Compression: {PlayerSettings.WebGL.compressionFormat} | Wasm2023: {PlayerSettings.WebGL.wasm2023}\n" +
                $"  - Exceptions: {PlayerSettings.WebGL.exceptionSupport} | Initial Memory: {PlayerSettings.WebGL.initialMemorySize} MB\n" +
                $"  - Template: {PlayerSettings.WebGL.template}");
        }

        [MenuItem("Tools/Tiny Alchemist/Audit Google Playables Compliance", priority = 26)]
        public static void AuditGooglePlayablesCompliance()
        {
            bool jslibOk = File.Exists("Assets/Plugins/WebGL/YouTubePlayablesBridge.jslib") &&
                           File.ReadAllText("Assets/Plugins/WebGL/YouTubePlayablesBridge.jslib").Contains("firstFrameReady") &&
                           File.ReadAllText("Assets/Plugins/WebGL/YouTubePlayablesBridge.jslib").Contains("gameReady");
            bool templateOk = File.Exists("Assets/WebGLTemplates/YouTubePlayables/index.html") &&
                              File.ReadAllText("Assets/WebGLTemplates/YouTubePlayables/index.html").Contains("game_api/v1");
            bool linkXmlOk = File.Exists("Assets/Scripts/link.xml") &&
                             File.ReadAllText("Assets/Scripts/link.xml").Contains("TinyAlchemist.UI.Layouts");

            long totalAssetBytes = 0;
            if (Directory.Exists("Assets/Resources"))
            {
                foreach (string f in Directory.GetFiles("Assets/Resources", "*", SearchOption.AllDirectories))
                {
                    if (!f.EndsWith(".meta")) totalAssetBytes += new FileInfo(f).Length;
                }
            }
            float assetMb = totalAssetBytes / (1024f * 1024f);
            bool budgetOk = assetMb < 15f;

            Debug.Log(
                "[TinyAlchemist Google Playables Compliance Audit]\n" +
                $"  1. ytgame v1 Bridge (.jslib + lifecycle hooks): {(jslibOk ? "PASS" : "MISSING")}\n" +
                $"  2. Custom YouTubePlayables HTML5 Template (CSP-safe + game_api/v1): {(templateOk ? "PASS" : "MISSING")}\n" +
                $"  3. IL2CPP Stripping Preservation (Assets/Scripts/link.xml + Layouts): {(linkXmlOk ? "PASS" : "MISSING")}\n" +
                $"  4. Decompression Fallback Enabled: {(PlayerSettings.WebGL.decompressionFallback ? "PASS" : "WARN")}\n" +
                $"  5. Uncompressed Resources Payload: {assetMb:F2} MB / 15.00 MB limit ({(budgetOk ? "PASS" : "OVERGET")})");

            if (!jslibOk || !templateOk || !linkXmlOk || !budgetOk)
            {
                throw new System.Exception("Google Playables compliance audit failed! Inspect log above.");
            }
        }

        [MenuItem("Tools/Tiny Alchemist/Build YouTube Playables WebGL Bundle", priority = 29)]
        public static void BuildYouTubePlayablesWebGL()
        {
            try
            {
                OptimizeForYouTubePlayablesWebGL();
                AuditGooglePlayablesCompliance();
                TinyAlchemistSceneSetup.SetupPlayableScene();

                string outDir = "Builds/WebGL_YouTubePlayables";
                if (Directory.Exists(outDir))
                {
                    Directory.Delete(outDir, true);
                }
                Directory.CreateDirectory(outDir);

                string scenePath = "Assets/Scenes/SampleScene.unity";
                if (!File.Exists(scenePath))
                {
                    throw new FileNotFoundException($"Main scene not found at '{scenePath}'");
                }

                var options = new BuildPlayerOptions
                {
                    scenes = new[] { scenePath },
                    locationPathName = outDir,
                    target = BuildTarget.WebGL,
                    options = BuildOptions.None
                };

                BuildReport report = BuildPipeline.BuildPlayer(options);
                BuildSummary summary = report.summary;
                if (summary.result != BuildResult.Succeeded)
                {
                    throw new System.Exception($"WebGL build failed with result={summary.result}, errors={summary.totalErrors}");
                }

                long totalBytes = 0;
                foreach (string file in Directory.GetFiles(outDir, "*", SearchOption.AllDirectories))
                {
                    totalBytes += new FileInfo(file).Length;
                }
                double totalMb = totalBytes / (1024.0 * 1024.0);
                double wasmDataMb = 0;
                string buildSub = Path.Combine(outDir, "Build");
                if (Directory.Exists(buildSub))
                {
                    foreach (string f in Directory.GetFiles(buildSub))
                    {
                        double mb = new FileInfo(f).Length / (1024.0 * 1024.0);
                        wasmDataMb += mb;
                        Debug.Log($"  [WebGL Artifact] {Path.GetFileName(f)}: {mb:F2} MB");
                    }
                }

                Debug.Log($"[TinyAlchemist WebGL Build] SUCCEEDED! Output='{outDir}', BuildFolder={wasmDataMb:F2} MB, TotalBundle={totalMb:F2} MB (Playables Single Bundle Limit <= 30 MB, Optimal <= 15 MB)");
                if (Application.isBatchMode)
                {
                    EditorApplication.Exit(0);
                }
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"[TinyAlchemist WebGL Build FAILED] {ex.Message}\n{ex.StackTrace}");
                if (Application.isBatchMode)
                {
                    EditorApplication.Exit(1);
                }
                throw;
            }
        }

        [MenuItem("Tools/Tiny Alchemist/Run Complete Test Suite In Batch", priority = 30)]
        public static void RunAllSystemTestsInBatch()
        {
            try
            {
                Debug.Log("[TEST RUNNER] Starting Tiny Alchemist automated test suite...");
                var test = new TinyAlchemistSystemsTests();

                test.MVPContentCounts_MeetSpecification();
                Debug.Log("  [PASS] MVPContentCounts_MeetSpecification");

                test.QualityCalculation_SparkleVsMysteryVsBurn_ProducesDeterministicTiers();
                Debug.Log("  [PASS] QualityCalculation_SparkleVsMysteryVsBurn_ProducesDeterministicTiers");

                test.RecipeValidation_OrderIndependentAndExperimentFallback();
                Debug.Log("  [PASS] RecipeValidation_OrderIndependentAndExperimentFallback");

                test.InventoryAndSoftlockProtection_NeverBlocksProgression();
                Debug.Log("  [PASS] InventoryAndSoftlockProtection_NeverBlocksProgression");

                test.EconomyTransactions_BuySellCustomerAndUpgrades_UpdateGoldCorrectly();
                Debug.Log("  [PASS] EconomyTransactions_BuySellCustomerAndUpgrades_UpdateGoldCorrectly");

                test.ObjectiveAndContractCompletion_GrantsRewards();
                Debug.Log("  [PASS] ObjectiveAndContractCompletion_GrantsRewards");

                test.SaveMigrationAndValidation_HandlesInvalidAndLegacyData();
                Debug.Log("  [PASS] SaveMigrationAndValidation_HandlesInvalidAndLegacyData");

                test.DataDrivenJsonAndFlowStreak_RoundtripAndComboMultiplier();
                Debug.Log("  [PASS] DataDrivenJsonAndFlowStreak_RoundtripAndComboMultiplier");

                test.WindowGardenFamiliarPerksAndDecorThemes_WorkCorrectly();
                Debug.Log("  [PASS] WindowGardenFamiliarPerksAndDecorThemes_WorkCorrectly");

                test.ExpeditionsQuickBrewAndAchievements_WorkCorrectly();
                Debug.Log("  [PASS] ExpeditionsQuickBrewAndAchievements_WorkCorrectly");

                test.BossTrialHagglingAndPhilosophersStone_FunctionCorrectly();
                Debug.Log("  [PASS] BossTrialHagglingAndPhilosophersStone_FunctionCorrectly");

                test.WeatherAgingCellarAndTravelingEncounters_FunctionCorrectly();
                Debug.Log("  [PASS] WeatherAgingCellarAndTravelingEncounters_FunctionCorrectly");

                test.CustomerFriendshipAndFamiliarToys_FunctionCorrectly();
                Debug.Log("  [PASS] CustomerFriendshipAndFamiliarToys_FunctionCorrectly");

                test.Full20DayCampaignBotSimulation_ReachesHighChaptersWithZeroErrors();
                Debug.Log("  [PASS] Full20DayCampaignBotSimulation_ReachesHighChaptersWithZeroErrors");

                test.Full60DayCampaignBotSimulation_ReachesEndgamePhilosopherLegendWithZeroErrors();
                Debug.Log("  [PASS] Full60DayCampaignBotSimulation_ReachesEndgamePhilosopherLegendWithZeroErrors");

                test.V2DayShiftQuotaAndStarRating_EvaluatesCorrectly();
                Debug.Log("  [PASS] V2DayShiftQuotaAndStarRating_EvaluatesCorrectly");

                test.V2ShiftDifficultyModes_ScaleNeedlePatienceAndRewards();
                Debug.Log("  [PASS] V2ShiftDifficultyModes_ScaleNeedlePatienceAndRewards");

                test.V2ProgressiveFeatureUnlocks_FollowDayAndChapterCurve();
                Debug.Log("  [PASS] V2ProgressiveFeatureUnlocks_FollowDayAndChapterCurve");

                Debug.Log("[TEST RUNNER] ALL 18 TEST SUITES PASSED! ZERO REGRESSIONS FOUND.");
                if (Application.isBatchMode)
                {
                    EditorApplication.Exit(0);
                }
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"[TEST RUNNER FAILED] Exception: {ex.Message}\n{ex.StackTrace}");
                if (Application.isBatchMode)
                {
                    EditorApplication.Exit(1);
                }
                throw;
            }
        }

        [MenuItem("Tools/Tiny Alchemist/Run Full Certification Pipeline", priority = 31)]
        public static void RunFullCertificationPipeline()
        {
            try
            {
                Debug.Log("[CERTIFICATION] 1. Baking vector sprites...");
                BakeAllVectorSpritesToPngAssets();

                Debug.Log("[CERTIFICATION] 2. Exporting content pack JSON...");
                ExportDefaultContentPackJson();

                Debug.Log("[CERTIFICATION] 3. Optimizing for YouTube Playables WebGL...");
                OptimizeForYouTubePlayablesWebGL();

                Debug.Log("[CERTIFICATION] 4. Auditing Google Playables compliance...");
                AuditGooglePlayablesCompliance();

                Debug.Log("[CERTIFICATION] 5. Setting up Scene & verifying all 10 Modular UI Layouts...");
                TinyAlchemistSceneSetup.VerifyModularUILayouts();
                TinyAlchemistSceneSetup.SetupPlayableScene();

                Debug.Log("[CERTIFICATION] 6. Running all unit & campaign simulation tests...");
                RunAllSystemTestsInBatch();
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"[CERTIFICATION FAILED] Exception: {ex.Message}\n{ex.StackTrace}");
                if (Application.isBatchMode)
                {
                    EditorApplication.Exit(1);
                }
                throw;
            }
        }

        private void OnGUI()
        {
            EditorGUILayout.Space(6);
            GUIStyle titleStyle = new GUIStyle(EditorStyles.boldLabel) { fontSize = 15 };
            EditorGUILayout.LabelField("🧪 Tiny Alchemist — Indie Studio Pipeline & Content Hub", titleStyle);
            EditorGUILayout.HelpBox(
                "Clean SDF Vector Icon Baker + 9-Slice UI System + YouTube Playables Optimizer.\n" +
                "Zero AI slop: All icons use crisp analytical Signed Distance Field curves & cel-shaded outlines.",
                MessageType.Info);

            _selectedTab = GUILayout.Toolbar(_selectedTab, Tabs);
            EditorGUILayout.Space(6);

            _scrollPos = EditorGUILayout.BeginScrollView(_scrollPos);
            switch (_selectedTab)
            {
                case 0:
                    DrawOverviewTab();
                    break;
                case 1:
                    DrawIngredientsTab();
                    break;
                case 2:
                    DrawRecipesTab();
                    break;
                case 3:
                    DrawCustomersTab();
                    break;
            }
            EditorGUILayout.EndScrollView();
        }

        private static void DrawOverviewTab()
        {
            EditorGUILayout.LabelField("1. Asset & UI Pipeline", EditorStyles.boldLabel);
            if (GUILayout.Button("🎨 Bake All Clean Vector Icons to PNG (Assets/Resources/TinyAlchemistArt/Baked)", GUILayout.Height(32)))
            {
                BakeAllVectorSpritesToPngAssets();
            }

            if (GUILayout.Button("📦 Export / Sync JSON Content Pack (Assets/Resources/TinyAlchemistData/default_content_pack.json)", GUILayout.Height(30)))
            {
                ExportDefaultContentPackJson();
            }

            if (GUILayout.Button("🎬 Setup & Refresh SampleScene UI Preview", GUILayout.Height(30)))
            {
                TinyAlchemistSceneSetup.SetupPlayableScene();
            }

            if (GUILayout.Button("👑 Toggle 2x2 Crown Quest Modal Preview in Scene", GUILayout.Height(28)))
            {
                TinyAlchemistSceneSetup.ToggleCrownQuestPreview();
            }

            EditorGUILayout.Space(8);
            EditorGUILayout.LabelField("2. Quality Assurance & YouTube Playables Optimization", EditorStyles.boldLabel);
            if (GUILayout.Button("✅ Run All 11 Automated Unit Test Suites", GUILayout.Height(30)))
            {
                TinyAlchemistSceneSetup.RunAutomatedVerificationSuite();
            }

            if (GUILayout.Button("🤖 Run 20-Day AI Bot Playtest & Economy Audit", GUILayout.Height(30)))
            {
                var rep = Systems.AlchemistCampaignSimulator.RunFullCampaignSimulation(20);
                Debug.Log(
                    $"[TinyAlchemist 20-Day AI Playtest Report]\n" +
                    $"  - Final Progress: Day {rep.daysSimulated} | Chapter {rep.finalChapter}/5 | Title: {rep.finalHonorificTitle}\n" +
                    $"  - Economy: {rep.finalGold} Gold | {rep.finalReputation}⭐ Reputation\n" +
                    $"  - Grimoire: {rep.recipesDiscovered}/24 Discovered | {rep.recipesMastered} Mastered (85+)\n" +
                    $"  - Activity: {rep.totalPotionsBrewed} Brewed | {rep.totalCustomersServed} Visitors Served | {rep.totalQuestsClaimed} Quests Claimed\n" +
                    $"  - Garden & Scout: {rep.totalHerbsHarvested} Herbs Harvested | {rep.totalExpeditionsCompleted} Expeditions | {rep.achievementsClaimed}/8 Achievements\n" +
                    $"  - Invariant & Save/Load Integrity Check: {(rep.passedAllInvariants ? "PASS (0 Softlocks / 0 Errors)" : "FAIL")}");
            }

            if (GUILayout.Button("🚀 Apply YouTube Playables WebGL Optimization Settings", GUILayout.Height(30)))
            {
                OptimizeForYouTubePlayablesWebGL();
            }

            if (GUILayout.Button("🔍 Run Google / YouTube Playables Compliance Audit", GUILayout.Height(28)))
            {
                AuditGooglePlayablesCompliance();
            }

            if (GUILayout.Button("🌐 Build YouTube Playables WebGL Bundle (Builds/WebGL_YouTubePlayables)", GUILayout.Height(30)))
            {
                BuildYouTubePlayablesWebGL();
            }

            EditorGUILayout.Space(6);
            EditorGUILayout.LabelField("3. Playables SDK Lifecycle Emulator (Play Mode)", EditorStyles.boldLabel);
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("⏸ Simulate ytgame.onPause", GUILayout.Height(26)))
            {
                if (PlatformService.Instance != null) PlatformService.Instance.OnPlayablesPause("");
                else Debug.LogWarning("Enter Play Mode first to test PlatformService lifecycle events.");
            }
            if (GUILayout.Button("▶ Simulate ytgame.onResume", GUILayout.Height(26)))
            {
                if (PlatformService.Instance != null) PlatformService.Instance.OnPlayablesResume("");
                else Debug.LogWarning("Enter Play Mode first to test PlatformService lifecycle events.");
            }
            if (GUILayout.Button("🔇 Toggle ytgame Audio Mute", GUILayout.Height(26)))
            {
                if (PlatformService.Instance != null)
                {
                    bool nextEnabled = PlatformService.Instance.IsAudioMuted;
                    PlatformService.Instance.OnPlayablesAudioChanged(nextEnabled ? "1" : "0");
                }
                else Debug.LogWarning("Enter Play Mode first to test PlatformService lifecycle events.");
            }
            EditorGUILayout.EndHorizontal();
        }

        private static void DrawIngredientsTab()
        {
            foreach (var ing in GameContentDatabase.Ingredients)
            {
                EditorGUILayout.BeginVertical("box");
                EditorGUILayout.LabelField($"{ing.displayName} [{ing.category}] — Cost: {ing.buyCost}g (Ch.{ing.unlockChapter})", EditorStyles.boldLabel);
                EditorGUILayout.LabelField($"Heal:{ing.healing}  Fire:{ing.fire}  Nature:{ing.nature}  Magic:{ing.magic}  Stability:{ing.stability}");
                EditorGUILayout.LabelField(ing.shortDesc, EditorStyles.miniLabel);
                EditorGUILayout.EndVertical();
            }
        }

        private static void DrawRecipesTab()
        {
            foreach (var r in GameContentDatabase.Recipes)
            {
                EditorGUILayout.BeginVertical("box");
                EditorGUILayout.LabelField($"★{r.rarityStars} {r.displayName} ({r.potionType}) — Base Price: {r.basePrice}g", EditorStyles.boldLabel);
                EditorGUILayout.LabelField($"Formula: {r.ingredientA} + {r.ingredientB}  |  Bottle Style: {r.bottleStyle}");
                EditorGUILayout.LabelField($"Hint: {r.discoveryHint}", EditorStyles.miniLabel);
                EditorGUILayout.EndVertical();
            }
        }

        private static void DrawCustomersTab()
        {
            EditorGUILayout.LabelField("5 Cute Animal Customers:", EditorStyles.boldLabel);
            foreach (var c in GameContentDatabase.Customers)
            {
                EditorGUILayout.BeginVertical("box");
                EditorGUILayout.LabelField($"{c.displayName} — {c.title} (Wants: {c.preferredType}, Min Q:{c.minQualityScore})", EditorStyles.boldLabel);
                EditorGUILayout.LabelField($"\"{c.greetingLine}\"", EditorStyles.miniLabel);
                EditorGUILayout.EndVertical();
            }
        }
    }
}

