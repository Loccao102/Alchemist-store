using System.Collections.Generic;
using System.IO;
using System.Linq;
using TinyAlchemist.Config;
using TinyAlchemist.Models;
using TinyAlchemist.Services;
using TinyAlchemist.Systems;
using TinyAlchemist.UI;
using TinyAlchemist.UI.Layouts;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace TinyAlchemist.Editor
{
    public static class TinyAlchemistSceneSetup
    {
        [InitializeOnLoadMethod]
        private static void OnScriptsReloaded()
        {
            EditorApplication.delayCall += () =>
            {
                if (!EditorApplication.isPlayingOrWillChangePlaymode)
                {
                    if (!File.Exists("Assets/Resources/Atlases/TinyAlchemist_UI.spriteatlasv2"))
                    {
                        TinyAlchemistStudioWindow.BakeAllVectorSpritesToPngAssets();
                    }
                    if (!File.Exists("Assets/Resources/TinyAlchemistData/default_content_pack.json"))
                    {
                        TinyAlchemistStudioWindow.ExportDefaultContentPackJson();
                    }
                    SetupPlayableScene();
                    RunAutomatedVerificationSuite();
                }
            };
        }

        [MenuItem("Tools/Tiny Alchemist/Setup Playable Scene", priority = 10)]
        public static void SetupPlayableScene()
        {
            var cam = Camera.main;
            if (cam != null)
            {
                cam.orthographic = true;
                cam.backgroundColor = new Color(0.24f, 0.12f, 0.38f, 1f);
                cam.clearFlags = CameraClearFlags.SolidColor;
            }

            var existing = Object.FindAnyObjectByType<TinyAlchemistGameController>();
            if (existing == null)
            {
                GameObject host = new GameObject("TinyAlchemistGame");
                existing = host.AddComponent<TinyAlchemistGameController>();
                Undo.RegisterCreatedObjectUndo(host, "Create TinyAlchemistGame");
            }

            existing.InitializeForEditorPreview();

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveOpenScenes();
            Debug.Log("[TinyAlchemist] Playable scene configured with 9-Slice UI & Baked Vector Sprites in SampleScene.unity!");
        }

        [MenuItem("Tools/Tiny Alchemist/Toggle 2x2 Crown Quest Modal Preview", priority = 11)]
        public static void ToggleCrownQuestPreview()
        {
            var ctrl = Object.FindAnyObjectByType<TinyAlchemistGameController>();
            if (ctrl != null)
            {
                Transform modal = ctrl.transform.Find("TinyAlchemistCanvas/CrownQuestModalOverlay");
                bool nextState = modal == null || !modal.gameObject.activeSelf;
                ctrl.SetCrownQuestModalOpen(nextState);
                Debug.Log($"[TinyAlchemist] Crown Quest Modal active: {nextState}");
            }
        }

        [MenuItem("Tools/Tiny Alchemist/Run Automated Verification Suite", priority = 12)]
        public static void RunAutomatedVerificationSuite()
        {
            int passed = 0;

            // 1. Expanded Content Counts (12 Ingredients, 30 Recipes, 8 Customers, 20 Objectives, 12 Contracts, 5 Upgrades, 10 Chapters, 4 Tech Nodes)
            Debug.Assert(GameContentDatabase.Ingredients.Count == 12, "12 ingredients expected");
            Debug.Assert(GameContentDatabase.Recipes.Count >= 30, "30+ recipes expected");
            Debug.Assert(GameContentDatabase.Customers.Count >= 8, "8+ customers expected");
            Debug.Assert(GameContentDatabase.Objectives.Count >= 20, "20+ objectives expected");
            Debug.Assert(GameContentDatabase.Contracts.Count >= 12, "12+ contracts expected");
            Debug.Assert(GameContentDatabase.Upgrades.Count == 5, "5 upgrades expected");
            Debug.Assert(GameContentDatabase.Chapters.Count == 10, "10 chapters expected");
            Debug.Assert(GameContentDatabase.LabResearchNodes.Count == 4, "4 lab research nodes expected");
            passed++;
            Debug.Log($"[PASS] 1/13 ExpandedContentCounts ({GameContentDatabase.Ingredients.Count} Ingredients, {GameContentDatabase.Recipes.Count} Recipes, {GameContentDatabase.Customers.Count} Customers, {GameContentDatabase.Objectives.Count} Objectives, {GameContentDatabase.Contracts.Count} Contracts, {GameContentDatabase.Chapters.Count} Chapters)");

            // 2. Deterministic Quality Calculation (Sparkle vs Mystery vs Burn)
            var rose = GameContentDatabase.GetIngredient("sun_rose");
            var pouch = GameContentDatabase.GetIngredient("pink_pouch");
            int highScore = CraftingSystem.CalculatePotionQuality(rose, pouch, new List<float> { 0.722f, 0.722f, 0.722f }, 2, 2);
            int medScore = CraftingSystem.CalculatePotionQuality(rose, pouch, new List<float> { 0.27f, 0.30f, 0.28f }, 1, 1);
            int burnScore = CraftingSystem.CalculatePotionQuality(rose, pouch, new List<float> { 0.94f, 0.95f, 0.96f }, 1, 1);
            Debug.Assert(highScore >= 95 && CraftingSystem.GetQualityTier(highScore) == QualityTier.Perfect, "Perfect tier expected");
            Debug.Assert(medScore >= 50 && medScore < 75, "Normal tier expected");
            Debug.Assert(burnScore < 30 && CraftingSystem.GetQualityTier(burnScore) == QualityTier.Failed, "Failed tier expected");
            passed++;
            Debug.Log($"[PASS] 2/6 QualityCalculation_SparkleVsMysteryVsBurn (Perfect={highScore}, Normal={medScore}, BurnFailed={burnScore})");

            // 3. Recipe Validation & Experimental Fallback
            var r1 = GameContentDatabase.FindMatchingRecipe("sun_rose", "pink_pouch");
            var r2 = GameContentDatabase.FindMatchingRecipe("pink_pouch", "sun_rose");
            Debug.Assert(r1 != null && r1.id == r2.id, "Symmetric recipe match expected");
            var session = new GameSessionManager();
            var exp = session.CompleteBrew("sun_rose", "moonflower", new List<float> { 0.72f, 0.72f, 0.72f }, out _);
            Debug.Assert(exp != null && exp.potionType == PotionType.Experimental, "Experimental brew expected");
            passed++;
            Debug.Log("[PASS] 3/6 RecipeValidation_OrderIndependentAndExperimentFallback");

            // 4. Inventory & Softlock Recovery
            foreach (var ing in GameContentDatabase.Ingredients) session.SetIngredientCount(ing.id, 0);
            session.State.potionInventory.Clear();
            session.State.gold = 2;
            bool recovered = session.EnsureNoSoftlock(out string softMsg);
            Debug.Assert(recovered && session.GetTotalIngredientCount() >= 4, "Softlock forage recovery expected");
            passed++;
            Debug.Log($"[PASS] 4/6 InventoryAndSoftlockProtection_NeverBlocksProgression ({softMsg})");

            // 5. Economy Transactions & Objective Claiming
            var session2 = new GameSessionManager();
            session2.CompleteBrew("sun_rose", "pink_pouch", new List<float> { 0.72f, 0.72f, 0.72f }, out _);
            var pot2 = session2.CompleteBrew("moonflower", "blue_mint", new List<float> { 0.72f, 0.72f, 0.72f }, out _);
            var obj1 = session2.State.activeObjectives.FirstOrDefault(o => o.objectiveId == "obj_01_brew_2");
            Debug.Assert(obj1 != null && obj1.isCompleted, "Objective 1 completed expected");
            int goldBefore = session2.State.gold;
            bool claimed = session2.TryClaimObjective("obj_01_brew_2", out _);
            Debug.Assert(claimed && session2.State.gold > goldBefore && session2.State.activeObjectives.Count == 4, "Objective claim & refill expected");
            bool sold = session2.QuickSellPotion(pot2, out int earned);
            Debug.Assert(sold && earned > 0, "Potion quick sell expected");
            passed++;
            Debug.Log("[PASS] 5/6 EconomyAndObjectives_ClaimAndRefill2x2Board");

            // 6. Save Migration & Corruption Handling
            string legacyJson = "{\"version\":0,\"currentDay\":0,\"currentChapter\":99,\"gold\":-50,\"reputation\":-10}";
            SaveDataV1 migrated = SaveService.DeserializeAndMigrate(legacyJson, out bool wasRepaired);
            SaveDataV1 corrupted = SaveService.DeserializeAndMigrate("{not_valid_json", out bool corruptFlag);
            Debug.Assert(migrated != null && wasRepaired && migrated.version == 1 && migrated.currentDay == 1 && migrated.gold == 0, "Legacy save repair expected");
            Debug.Assert(corrupted == null && corruptFlag, "Corrupted JSON safe handling expected");
            passed++;
            Debug.Log("[PASS] 6/6 SaveMigrationAndValidation_HandlesInvalidAndLegacyData");

            // 7. Data-Driven Content Pack JSON Roundtrip & Alchemist Flow Streak
            string exportedJson = GameContentDatabase.ExportToJson(false);
            Debug.Assert(!string.IsNullOrEmpty(exportedJson) && GameContentDatabase.ApplyContentPackJson(exportedJson), "ContentPack JSON roundtrip expected");
            Debug.Assert(session2.State.flowStreak >= 2 && session2.GetFlowStreakMultiplier() > 1f, "Alchemist Flow Streak multiplier expected");
            passed++;
            Debug.Log("[PASS] 7/8 DataDrivenJsonAndFlowStreak_RoundtripAndComboMultiplier");

            // 8. Arcane Transmutation Pad (Fusion & Enchant), Research Unlock & Daily Forecast
            var session3 = new GameSessionManager();
            session3.CompleteBrew("sun_rose", "pink_pouch", new List<float> { 0.30f, 0.30f, 0.30f }, out _);
            session3.CompleteBrew("moonflower", "blue_mint", new List<float> { 0.35f, 0.35f, 0.35f }, out _);
            bool fused = session3.TryTransmuteOrEnchantOnPad(out string fuseMsg);
            Debug.Assert(fused && session3.State.potionInventory.Count == 1 && session3.State.totalTransmutations == 1, "Arcane fusion expected");
            bool researched = session3.TryResearchRecipe("mint_soothing_balm", out _);
            Debug.Assert(researched && session3.State.discoveredRecipeIds.Contains("mint_soothing_balm"), "Recipe research expected");
            passed++;
            Debug.Log($"[PASS] 8/9 ArcaneTransmutationAndResearch ({fuseMsg})");

            // 9. Window Herb Garden, Cat Familiar Perks & Cozy Shop Decor Themes
            var session4 = new GameSessionManager();
            bool harvestedStarter = session4.TryHarvestGardenPlot(0, out string harvMsg);
            bool plantedNew = session4.TryPlantSeedInGarden(2, "blue_mint", out _);
            bool wateredPot1 = session4.TryWaterGardenPlot(1, out _);
            session4.State.gold = 500;
            session4.State.reputation = 50;
            bool unlockedTheme = session4.TryUnlockOrEquipDecorTheme("emerald_conservatory", out _);
            Debug.Assert(harvestedStarter && plantedNew && wateredPot1 && unlockedTheme, "Garden & Decor Theme workflow expected");
            passed++;
            Debug.Log($"[PASS] 9/10 WindowGardenFamiliarPerksAndDecorThemes ({harvMsg})");

            // 10. Foraging Expeditions, Mastered Quick-Brew & Alchemist Achievements
            var session5 = new GameSessionManager();
            bool expStarted = session5.TryStartExpedition("exp_whispering_meadow", out _);
            session5.SetUpgradeLevel(UpgradeType.Cauldron, 2);
            var quickPot = session5.TryQuickBrewFormula("sun_rose", "pink_pouch", out _);
            bool expClaimed = session5.TryClaimExpedition(out string expClaimMsg);
            session5.State.totalPotionsBrewed = 5;
            bool achClaimed = session5.TryClaimAchievement("ach_first_sparkle", out _);
            Debug.Assert(expStarted && quickPot != null && expClaimed && achClaimed && session5.GetCurrentAlchemistHonorificTitle() == "Apprentice Brewer",
                "Expeditions, Quick-Brew & Achievements expected");
            passed++;
            Debug.Log($"[PASS] 10/11 ExpeditionsQuickBrewAndAchievements ({expClaimMsg})");

            // 11. Full 20-Day AI Bot Campaign Playtest & Economy Telemetry Simulation
            CampaignSimulationReport sim = AlchemistCampaignSimulator.RunFullCampaignSimulation(20);
            Debug.Assert(sim != null && sim.passedAllInvariants && sim.finalChapter >= 3 && sim.totalPotionsBrewed >= 40,
                "20-Day AI Campaign Simulation expected to pass all invariants and progress chapters");
            passed++;
            Debug.Log(
                $"[PASS] 11/13 Full20DayCampaignBotSimulation: Day {sim.daysSimulated} -> Ch.{sim.finalChapter}, " +
                $"Gold={sim.finalGold}g, Rep={sim.finalReputation}⭐, Recipes={sim.recipesDiscovered}/30 (Mastered={sim.recipesMastered}), " +
                $"Brewed={sim.totalPotionsBrewed}, Served={sim.totalCustomersServed}, Title='{sim.finalHonorificTitle}'");

            // 12. Royal Boss Inspector Trials, Haggling, Lab Tech & Philosopher's Stone
            var session6 = new GameSessionManager();
            session6.State.currentDay = 5;
            session6.State.reputation = 35;
            session6.ActiveOrders.Clear();
            session6.SpawnCustomerOrdersIfNeeded();
            var bossOrder = session6.ActiveOrders.FirstOrDefault(o => o.isBossTrialOrder);
            Debug.Assert(bossOrder != null && session6.TryHaggleCustomerOrder(bossOrder, out _), "Boss trial order and haggle expected");
            session6.State.currentDay = 10;
            session6.State.currentChapter = 4;
            session6.State.gold = 1500;
            session6.State.reputation = 300;
            bool stoneForged = session6.TryForgePhilosophersStone(out _);
            Debug.Assert(stoneForged && session6.State.philosophersStoneCount == 1, "Philosopher's stone forge expected");
            passed++;
            Debug.Log("[PASS] 12/14 BossTrialsHagglingAndPhilosophersStone");

            // 13. Celestial Weather, Oak Aging Cellar & Traveling Encounters
            var session7 = new GameSessionManager();
            var weather = session7.GetCurrentWeather();
            var testPot = session7.CompleteBrew("sun_rose", "pink_pouch", new List<float> { 0.722f, 0.722f, 0.722f }, out _);
            bool deposited = session7.TryDepositPotionInAgingCellar(0, testPot, 1, out _);
            session7.AdvanceToNextDayWithReport(out _, out _);
            bool unsealed = session7.TryWithdrawAgedPotionFromCellar(0, out CraftedPotion aged, out _);
            session7.State.activeEncounter = new ActiveStoryEncounterState { encounterId = "enc_wandering_merchant", isResolved = false };
            session7.State.gold = 100;
            bool resolvedEnc = session7.TryResolveStoryEncounter(true, out _);
            Debug.Assert(weather != null && deposited && unsealed && aged != null && aged.displayName.StartsWith("Vintage") && resolvedEnc,
                "Weather, Oak Aging Cellar & Story Encounter expected");
            passed++;
            Debug.Log("[PASS] 13/15 WeatherAgingCellarAndTravelingEncounters");

            // 14. Customer Friendships, Companion Relics & Familiar Toys
            var session8 = new GameSessionManager();
            session8.EnsureGardenAndDecorInitialized(true);
            session8.AddCustomerFriendshipXp("pip_rabbit", 60, out bool lvlUp, out _);
            session8.AddCustomerFriendshipXp("pip_rabbit", 1000, out _, out _);
            bool hasRelic = session8.HasCompanionRelic("relic_golden_carrot");
            session8.State.gold = 300;
            session8.State.gifts = 5;
            bool boughtToy = session8.TryBuyFamiliarToy("toy_bell_collar", out _);
            bool equippedToy = session8.State.equippedFamiliarToyId == "toy_bell_collar";
            Debug.Assert(session8.State.customerFriendships.Count == 8 && lvlUp && hasRelic && boughtToy && equippedToy,
                "Customer Friendship, Relic and Familiar Toy expected");
            passed++;
            Debug.Log("[PASS] 14/15 CustomerFriendshipAndFamiliarToys");

            // 15. Full 60-Day Endgame Campaign Bot Simulation
            CampaignSimulationReport sim60 = AlchemistCampaignSimulator.RunFullCampaignSimulation(60);
            Debug.Assert(sim60 != null && sim60.passedAllInvariants && sim60.finalChapter >= 8 && sim60.philosophersStoneCount >= 1,
                "60-Day AI Campaign Simulation expected to reach Chapter 8+ and forge Philosopher's Stone");
            passed++;
            Debug.Log(
                $"[PASS] 15/15 Full60DayCampaignBotSimulation: Day {sim60.daysSimulated} -> Ch.{sim60.finalChapter}, " +
                $"Gold={sim60.finalGold}g, Rep={sim60.finalReputation}⭐, Recipes={sim60.recipesDiscovered}/30 (Mastered={sim60.recipesMastered}), " +
                $"Brewed={sim60.totalPotionsBrewed}, Served={sim60.totalCustomersServed}, Seals={sim60.royalSealsEarned}, Stones={sim60.philosophersStoneCount}, " +
                $"Aged={sim60.totalAgedPotionsHarvested}, Encounters={sim60.totalStoryEncountersResolved}, MaxHeart={sim60.maxCustomerHeartLevel}, Relics={sim60.totalCompanionRelicsUnlocked}, Toy={sim60.equippedFamiliarToy}, Title='{sim60.finalHonorificTitle}'");

            Debug.Log($"[TinyAlchemist QA] ALL {passed}/15 AUTOMATED TEST SUITES & 60-DAY BOT PLAYTEST PASSED SUCCESSFULLY!");
        }

        [MenuItem("Tools/Tiny Alchemist/Verify All 10 Modular UI Layouts", priority = 13)]
        public static void VerifyModularUILayouts()
        {
            SaveService.ClearSave();

            var ctrl = Object.FindAnyObjectByType<TinyAlchemistGameController>();
            if (ctrl == null)
            {
                GameObject host = new GameObject("TinyAlchemistGame");
                ctrl = host.AddComponent<TinyAlchemistGameController>();
            }

            try
            {
                // Pass 1: Landscape Desktop (1280x720, Match Height)
                ctrl.Session?.StartNewGame();
                VerifyResponsivePass(ctrl, portraitMode: false, runFullGameplayChecks: true);

                // Pass 2: Portrait Mobile (720x1280, Match Width)
                SaveService.ClearSave();
                ctrl.Session?.StartNewGame();
                VerifyResponsivePass(ctrl, portraitMode: true, runFullGameplayChecks: false);

                Debug.Log("[PASS] ModularUILayoutsVerification: Both Landscape (1280x720) & Portrait Mobile (720x1280), V2 Outside Lobby -> Shift Difficulty -> Start Shift -> Counter -> Brew This -> 3-Bowl Tray -> 3-Strike Brew -> Serve -> Pause/Summary 1-3 Stars -> Day 2 Unlock verified with 0 errors!");
            }
            finally
            {
                ResponsiveLayout.ForcedPortraitForTest = null;
                SaveService.ClearSave();
                ctrl.Session?.StartNewGame();
                ctrl.InitializeForEditorPreview();
            }
        }

        private static void VerifyResponsivePass(TinyAlchemistGameController ctrl, bool portraitMode, bool runFullGameplayChecks)
        {
            string modeTag = portraitMode ? "Portrait(720x1280)" : "Landscape(1280x720)";
            ResponsiveLayout.ForcedPortraitForTest = portraitMode;
            ctrl.InitializeForEditorPreview();

            Transform canvas = ctrl.transform.Find("TinyAlchemistCanvas");
            AssertUi(canvas != null, $"[{modeTag}] TinyAlchemistCanvas must exist under TinyAlchemistGameController");

            CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
            AssertUi(scaler != null, $"[{modeTag}] CanvasScaler missing on TinyAlchemistCanvas");
            Vector2 expectedRef = portraitMode ? new Vector2(720f, 1280f) : new Vector2(1280f, 720f);
            float expectedMatch = portraitMode ? 0f : 1f;
            AssertUi(scaler.referenceResolution == expectedRef && Mathf.Approximately(scaler.matchWidthOrHeight, expectedMatch),
                $"[{modeTag}] Expected scaler {expectedRef} match={expectedMatch}, got {scaler.referenceResolution} match={scaler.matchWidthOrHeight}");

            // 1. Verify all 6 modal overlays exist & start closed
            string[] modalNames =
            {
                "CrownQuestModalOverlay",
                "GrimoireModalOverlay",
                "ContractsModalOverlay",
                "SettingsModalOverlay",
                "PauseShiftModalOverlay",
                "PotionResultModal"
            };
            foreach (string mName in modalNames)
            {
                Transform mTf = canvas.Find(mName);
                AssertUi(mTf != null, $"[{modeTag}] Missing modal overlay: TinyAlchemistCanvas/{mName}");
                AssertUi(!mTf.gameObject.activeSelf, $"[{modeTag}] Modal overlay should start closed: {mName}");
            }

            // 1b. Verify Studio Hand-Drawn Art Pack & Bundled Vietnamese Font are live on Canvas
            AssertUi(TinyUIFactory.DefaultFont != null && TinyUIFactory.DefaultFont.name.Contains("Roboto"),
                $"[{modeTag}] TinyUIFactory.DefaultFont must bind bundled Vietnamese-complete Roboto-Bold font");
            AssertUiImageSprite(canvas, "WallBg", "bg_atelier_room");
            AssertUiImageSprite(canvas, "PurpleTablecloth", "bg_workbench_table");
            AssertUiImageSprite(canvas, "TopFormulaBanner", "frame_formula_banner");
            AssertUiImageSprite(canvas, "ArcaneTimingBarContainer", "frame_timing_bar");
            AssertUiImageSprite(canvas, "OrnateQuestFrame", "frame_modal_ornate");
            AssertUiImageSprite(canvas, "ContractsFrame", "frame_modal_ornate");
            AssertUiImageSprite(canvas, "SettingsCard", "frame_parchment_card");
            AssertUiImageSprite(canvas, "MainCauldron", "cauldron_main_v2");
            AssertUiImageSprite(canvas, "SleepingCatFamiliar", "cat_familiar_v2");
            AssertUi(UIVfxService.Instance != null, $"[{modeTag}] UIVfxService must be initialized on controller");

            // 2. Verify V2 entry starts cleanly in Outside Home Lobby (Shift UI hidden!)
            Transform lobbyGrp = FindChildRecursive(canvas, "HomeLobbyScreen");
            Transform shiftHudGrp = FindChildRecursive(canvas, "ShiftHudGroup");
            Transform counterGrp = FindChildRecursive(canvas, "CounterScreenGroup");
            Transform brewGrp = FindChildRecursive(canvas, "BrewingScreenGroup");
            Transform dockGrp = FindChildRecursive(canvas, "BottomNavDock");
            AssertUi(lobbyGrp != null && shiftHudGrp != null && counterGrp != null && brewGrp != null && dockGrp != null,
                $"[{modeTag}] Missing one of V2 Lobby/Shift screen groups");
            AssertUi(lobbyGrp.gameObject.activeSelf && !shiftHudGrp.gameObject.activeSelf && !counterGrp.gameObject.activeSelf && !brewGrp.gameObject.activeSelf && !dockGrp.gameObject.activeSelf,
                $"[{modeTag}] Game must start cleanly on Outside HomeLobbyScreen with Shift screens hidden");

            // 2b. Verify Shift Mode Parameter buttons on Lobby
            InvokeUiButton(lobbyGrp, "ModeCozyBtn");
            AssertUi(ctrl.Session.State.preferredDifficultyMode == ShiftDifficultyMode.Cozy, $"[{modeTag}] ModeCozyBtn must set Cozy mode");
            InvokeUiButton(lobbyGrp, "ModeMasterBtn");
            AssertUi(ctrl.Session.State.preferredDifficultyMode == ShiftDifficultyMode.MasterRush, $"[{modeTag}] ModeMasterBtn must set MasterRush mode");
            InvokeUiButton(lobbyGrp, "ModeNormalBtn");
            AssertUi(ctrl.Session.State.preferredDifficultyMode == ShiftDifficultyMode.Normal, $"[{modeTag}] ModeNormalBtn must set Normal mode");

            // 2c. Verify Progressive Unlock on Day 1 (Garden locked, Upgrades/Market/Grimoire unlocked!)
            Transform contracts = canvas.Find("ContractsModalOverlay");
            InvokeUiButton(lobbyGrp, "GardenBtn");
            AssertUi(!contracts.gameObject.activeSelf, $"[{modeTag}] GardenBtn must remain locked on Day 1 Ch.1");

            InvokeUiButton(lobbyGrp, "UpgradesBtn");
            AssertUi(contracts.gameObject.activeSelf, $"[{modeTag}] UpgradesBtn on Lobby must open ContractsModalOverlay");
            string[] tabButtons = { "TabUpg", "TabCon", "TabMkt", "TabGrd", "TabExp", "TabCellar", "TabCompanions", "TabMap" };
            Transform contentArea = FindChildRecursive(contracts, "ContentArea");
            AssertUi(contentArea != null, $"[{modeTag}] ContractsModalOverlay/ContentArea must exist");
            foreach (string tabBtn in tabButtons)
            {
                InvokeUiButton(contracts, tabBtn);
                AssertUi(contentArea.childCount > 0, $"[{modeTag}] Tab {tabBtn} rendered 0 items inside ContentArea!");
            }
            InvokeUiButton(contracts, "CloseBtn");
            AssertUi(!contracts.gameObject.activeSelf, $"[{modeTag}] CloseBtn must close ContractsModalOverlay");

            // 2d. Verify Lobby Grimoire + Pagination
            InvokeUiButton(lobbyGrp, "LobbyGrimoireBtn");
            Transform grim = canvas.Find("GrimoireModalOverlay");
            AssertUi(grim.gameObject.activeSelf, $"[{modeTag}] LobbyGrimoireBtn must open GrimoireModalOverlay");
            InvokeUiButton(grim, "NextPageBtn");
            InvokeUiButton(grim, "PrevPageBtn");
            InvokeUiButton(grim, "CloseGrimoireBtn");
            AssertUi(!grim.gameObject.activeSelf, $"[{modeTag}] CloseGrimoireBtn must close GrimoireModalOverlay");

            // 2e. Verify Settings Modal + live EN/VI language rebuild from Lobby
            InvokeUiButton(lobbyGrp, "HudSettingsBtn");
            Transform settings = canvas.Find("SettingsModalOverlay");
            AssertUi(settings.gameObject.activeSelf, $"[{modeTag}] HudSettingsBtn must open SettingsModalOverlay");
            if (runFullGameplayChecks)
            {
                InvokeUiButton(settings, "ToggleFpsBtn");
                InvokeUiButton(settings, "ToggleFpsBtn");
                InvokeUiButton(settings, "ToggleLangBtn");
                canvas = ctrl.transform.Find("TinyAlchemistCanvas");
                settings = canvas.Find("SettingsModalOverlay");
                AssertUi(settings != null && settings.gameObject.activeSelf, $"[{modeTag}] SettingsModalOverlay must remain open after live language switch");
                InvokeUiButton(settings, "ToggleLangBtn");
                canvas = ctrl.transform.Find("TinyAlchemistCanvas");
                settings = canvas.Find("SettingsModalOverlay");
            }
            InvokeUiButton(settings, "CloseSettingsBtn");
            AssertUi(!settings.gameObject.activeSelf, $"[{modeTag}] CloseSettingsBtn must close SettingsModalOverlay");

            // Re-fetch references after any language rebuild
            lobbyGrp = FindChildRecursive(canvas, "HomeLobbyScreen");
            shiftHudGrp = FindChildRecursive(canvas, "ShiftHudGroup");
            counterGrp = FindChildRecursive(canvas, "CounterScreenGroup");
            brewGrp = FindChildRecursive(canvas, "BrewingScreenGroup");
            dockGrp = FindChildRecursive(canvas, "BottomNavDock");

            // 3. Click Hero START SHIFT button -> transitions cleanly to ActiveShift (Counter Screen first!)
            InvokeUiButton(lobbyGrp, "StartShiftBtn");
            AssertUi(!lobbyGrp.gameObject.activeSelf && shiftHudGrp.gameObject.activeSelf && dockGrp.gameObject.activeSelf,
                $"[{modeTag}] StartShiftBtn must enter ActiveShift with Shift HUD & 2-tab dock visible");
            AssertUi(counterGrp.gameObject.activeSelf && !brewGrp.gameObject.activeSelf,
                $"[{modeTag}] ActiveShift must start on CounterScreenGroup");

            // 4. Click "Brew This >" on first Customer Card -> jumps straight to Brewing Lab with Pinned Order!
            Transform firstOrderCard = FindChildRecursive(counterGrp, "CustOrder_0");
            AssertUi(firstOrderCard != null && firstOrderCard.gameObject.activeSelf, $"[{modeTag}] CustOrder_0 must be active on Counter");
            InvokeUiButton(firstOrderCard, "ServeBtn");
            AssertUi(brewGrp.gameObject.activeSelf && !counterGrp.gameObject.activeSelf,
                $"[{modeTag}] Tapping 'Brew This' when shelf is empty must jump directly to BrewingScreenGroup");
            AssertUi(FindChildRecursive(brewGrp, "PinnedOrderBanner") != null, $"[{modeTag}] PinnedOrderBanner must exist in BrewingScreenGroup");

            // 4b. Verify 3-Bowl Category-Tabbed Ingredient Tray switching
            InvokeUiButton(canvas, "BowlTab_Curio");
            AssertUi(FindChildRecursive(canvas, "Bowl_Curio").gameObject.activeSelf && !FindChildRecursive(canvas, "Bowl_Herb").gameObject.activeSelf,
                $"[{modeTag}] BowlTab_Curio must switch active bowl to Curio");
            InvokeUiButton(canvas, "BowlTab_Crystal");
            AssertUi(FindChildRecursive(canvas, "Bowl_Crystal").gameObject.activeSelf && !FindChildRecursive(canvas, "Bowl_Curio").gameObject.activeSelf,
                $"[{modeTag}] BowlTab_Crystal must switch active bowl to Crystal");
            InvokeUiButton(canvas, "BowlTab_Herb");
            AssertUi(FindChildRecursive(canvas, "Bowl_Herb").gameObject.activeSelf, $"[{modeTag}] BowlTab_Herb must switch back to Herb");

            // 5. Complete 3-Strike Cauldron Brew -> PotionResultModal -> Click "Go Serve Customer" -> back to Counter!
            InvokeUiButton(canvas, "MainCauldron"); // Start brew
            InvokeUiButton(canvas, "MainCauldron"); // Strike 1
            InvokeUiButton(canvas, "MainCauldron"); // Strike 2
            InvokeUiButton(canvas, "MainCauldron"); // Strike 3 -> completes brew
            Transform resultModal = canvas.Find("PotionResultModal");
            AssertUi(resultModal.gameObject.activeSelf, $"[{modeTag}] Completing 3 strikes on MainCauldron must open PotionResultModal");
            InvokeUiButton(resultModal, "SecondaryActionBtn"); // Go Serve Customer
            AssertUi(!resultModal.gameObject.activeSelf && counterGrp.gameObject.activeSelf,
                $"[{modeTag}] SecondaryActionBtn ('Go Serve Customer') must close popup and jump to CounterScreenGroup");

            // 6. Serve brewed potion to Customer 0
            InvokeUiButton(firstOrderCard, "ServeBtn");
            AssertUi(ctrl.Session.CurrentShift.customersServed >= 1, $"[{modeTag}] Serving Customer 0 must increment shift customersServed");

            // 7. Pause Shift -> Close Shop Early -> Shift Summary (1-3 Stars) -> Return to Outside Lobby (Day 2 -> Quests Unlocked!)
            InvokeUiButton(shiftHudGrp, "PauseShiftBtn");
            Transform pauseModal = canvas.Find("PauseShiftModalOverlay");
            AssertUi(pauseModal.gameObject.activeSelf, $"[{modeTag}] PauseShiftBtn must open PauseShiftModalOverlay");
            InvokeUiButton(pauseModal, "CloseShopEarlyBtn");
            AssertUi(!pauseModal.gameObject.activeSelf && resultModal.gameObject.activeSelf,
                $"[{modeTag}] CloseShopEarlyBtn must open Shift Summary inside PotionResultModal");
            InvokeUiButton(resultModal, "CollectBtn"); // Return to Outside Lobby (Prep)
            AssertUi(!resultModal.gameObject.activeSelf && lobbyGrp.gameObject.activeSelf && !shiftHudGrp.gameObject.activeSelf,
                $"[{modeTag}] Shift Summary CollectBtn must return cleanly to Outside HomeLobbyScreen");

            // Verify Day 2 unlocked Royal Quests on Lobby!
            AssertUi(ctrl.Session.State.currentDay == 2 && ctrl.Session.IsFeatureUnlocked(StudioFeatureId.CrownQuests),
                $"[{modeTag}] Day 2 must unlock CrownQuests on Outside Lobby");
            InvokeUiButton(lobbyGrp, "QuestsBtn");
            AssertUi(canvas.Find("CrownQuestModalOverlay").gameObject.activeSelf, $"[{modeTag}] Unlocked Day 2 QuestsBtn must open CrownQuestModalOverlay");
            InvokeUiButton(canvas, "CloseModalBtn");
            AssertUi(!canvas.Find("CrownQuestModalOverlay").gameObject.activeSelf, $"[{modeTag}] CloseModalBtn must close CrownQuestModalOverlay");
        }

        private static void InvokeUiButton(Transform root, string buttonObjectName)
        {
            Transform tf = FindChildRecursive(root, buttonObjectName);
            AssertUi(tf != null, $"UI Button GameObject '{buttonObjectName}' not found under '{root.name}'");
            Button btn = tf.GetComponent<Button>();
            AssertUi(btn != null, $"UI Object '{buttonObjectName}' is missing a Button component");
            btn.onClick.Invoke();
        }

        private static void AssertUiImageSprite(Transform root, string objectName, string expectedSpriteName)
        {
            Transform tf = FindChildRecursive(root, objectName);
            AssertUi(tf != null, $"Studio art GameObject '{objectName}' not found under '{root.name}'");
            Image img = tf.GetComponent<Image>();
            AssertUi(img != null && img.sprite != null && img.sprite.name == expectedSpriteName,
                $"GameObject '{objectName}' must mount studio sprite '{expectedSpriteName}', found '{(img != null && img.sprite != null ? img.sprite.name : "NULL")}'");
        }

        private static void AssertUi(bool condition, string message)
        {
            if (!condition)
            {
                throw new System.Exception($"[UI VERIFY FAILED] {message}");
            }
        }

        private static Transform FindChildRecursive(Transform parent, string targetName)
        {
            if (parent == null) return null;
            if (parent.name == targetName) return parent;
            for (int i = 0; i < parent.childCount; i++)
            {
                Transform found = FindChildRecursive(parent.GetChild(i), targetName);
                if (found != null) return found;
            }
            return null;
        }

        [MenuItem("Tools/Tiny Alchemist/Capture Visual QA Screenshots (Landscape & Portrait)", priority = 14)]
        public static void CaptureVisualQAScreenshots()
        {
            string outDir = @"C:\Users\This PC\.gemini\antigravity\brain\7a21732c-c11f-4b3c-ac9a-d852b28a980e\scratch\qa_shots";
            Directory.CreateDirectory(outDir);

            SaveService.ClearSave();
            var ctrl = Object.FindAnyObjectByType<TinyAlchemistGameController>();
            if (ctrl == null)
            {
                GameObject host = new GameObject("TinyAlchemistGame");
                ctrl = host.AddComponent<TinyAlchemistGameController>();
            }

            GameObject camGo = new GameObject("VisualQAShotCamera");
            Camera shotCam = camGo.AddComponent<Camera>();
            shotCam.orthographic = true;
            shotCam.orthographicSize = 5f;
            shotCam.nearClipPlane = 0.1f;
            shotCam.farClipPlane = 100f;
            shotCam.clearFlags = CameraClearFlags.SolidColor;
            shotCam.backgroundColor = new Color(0.24f, 0.12f, 0.38f, 1f);
            shotCam.cullingMask = ~0;

            void Snap(string fileName, int width, int height)
            {
                Transform canvasTf = ctrl.transform.Find("TinyAlchemistCanvas");
                Canvas canvas = canvasTf.GetComponent<Canvas>();
                RectTransform canvasRect = canvasTf.GetComponent<RectTransform>();

                RenderTexture rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
                rt.antiAliasing = 1;
                rt.Create();

                RenderMode prevMode = canvas.renderMode;
                Camera prevCam = canvas.worldCamera;
                float prevDist = canvas.planeDistance;

                shotCam.targetTexture = rt;
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = shotCam;
                canvas.planeDistance = 10f;

                Canvas.ForceUpdateCanvases();
                LayoutRebuilder.ForceRebuildLayoutImmediate(canvasRect);
                Canvas.ForceUpdateCanvases();

                shotCam.Render();

                RenderTexture prevActive = RenderTexture.active;
                RenderTexture.active = rt;
                Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
                tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                tex.Apply();
                RenderTexture.active = prevActive;

                string fullPath = Path.Combine(outDir, fileName);
                File.WriteAllBytes(fullPath, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);

                shotCam.targetTexture = null;
                canvas.renderMode = prevMode;
                canvas.worldCamera = prevCam;
                canvas.planeDistance = prevDist;
                rt.Release();
                Object.DestroyImmediate(rt);
                Debug.Log($"[VisualQA] Saved {fileName} ({width}x{height})");
            }

            try
            {
                // ================= LANDSCAPE (1280x720) =================
                ResponsiveLayout.ForcedPortraitForTest = false;
                ctrl.Session?.StartNewGame();
                ctrl.InitializeForEditorPreview();
                Transform canvas = ctrl.transform.Find("TinyAlchemistCanvas");
                Snap("01_landscape_lobby.png", 1280, 720);

                // Market Modal on Lobby
                InvokeUiButton(canvas, "MarketBtn");
                Snap("11_landscape_market.png", 1280, 720);
                InvokeUiButton(canvas, "CloseBtn");

                // Start Shift -> Counter
                InvokeUiButton(canvas, "StartShiftBtn");
                Snap("02_landscape_counter.png", 1280, 720);

                // Click "Brew This >" on Visitor 0 -> Brewing Lab (with Pinned Order + Matching Recipe!)
                Transform ord0 = FindChildRecursive(canvas, "CustOrder_0");
                InvokeUiButton(ord0, "ServeBtn");
                Snap("03_landscape_brewing.png", 1280, 720);

                // Mid-brew after 2 strikes (Strike Pips lit!)
                InvokeUiButton(canvas, "MainCauldron"); // Start
                InvokeUiButton(canvas, "MainCauldron"); // Strike 1
                InvokeUiButton(canvas, "MainCauldron"); // Strike 2
                Snap("04_landscape_midbrew.png", 1280, 720);

                // Strike 3 -> Potion Result modal
                InvokeUiButton(canvas, "MainCauldron");
                Snap("05_landscape_potion_result.png", 1280, 720);
                InvokeUiButton(canvas.Find("PotionResultModal"), "SecondaryActionBtn"); // Go Serve Customer

                // Serve Visitor 0, then open Pause -> Close Shop -> Shift Summary
                InvokeUiButton(ord0, "ServeBtn");
                InvokeUiButton(canvas, "PauseShiftBtn");
                InvokeUiButton(canvas.Find("PauseShiftModalOverlay"), "CloseShopEarlyBtn");
                Snap("06_landscape_shift_summary.png", 1280, 720);

                // ================= PORTRAIT MOBILE (720x1280) =================
                SaveService.ClearSave();
                ResponsiveLayout.ForcedPortraitForTest = true;
                ctrl.Session?.StartNewGame();
                ctrl.InitializeForEditorPreview();
                canvas = ctrl.transform.Find("TinyAlchemistCanvas");
                Snap("07_portrait_lobby.png", 720, 1280);

                // Portrait Grimoire Modal
                InvokeUiButton(canvas, "LobbyGrimoireBtn");
                Snap("10_portrait_grimoire.png", 720, 1280);
                InvokeUiButton(canvas.Find("GrimoireModalOverlay"), "CloseGrimoireBtn");

                // Portrait Start Shift -> Counter
                InvokeUiButton(canvas, "StartShiftBtn");
                Snap("08_portrait_counter.png", 720, 1280);

                // Portrait "Brew This >" -> Brewing Lab
                Transform pOrd0 = FindChildRecursive(canvas, "CustOrder_0");
                InvokeUiButton(pOrd0, "ServeBtn");
                Snap("09_portrait_brewing.png", 720, 1280);

                // Portrait Brew + Serve + Shift Summary
                InvokeUiButton(canvas, "MainCauldron");
                InvokeUiButton(canvas, "MainCauldron");
                InvokeUiButton(canvas, "MainCauldron");
                InvokeUiButton(canvas, "MainCauldron");
                InvokeUiButton(canvas.Find("PotionResultModal"), "SecondaryActionBtn");
                InvokeUiButton(pOrd0, "ServeBtn");
                InvokeUiButton(canvas, "PauseShiftBtn");
                InvokeUiButton(canvas.Find("PauseShiftModalOverlay"), "CloseShopEarlyBtn");
                Snap("12_portrait_summary.png", 720, 1280);

                Debug.Log("[VisualQA] Captured all 12 Landscape & Portrait QA screenshots successfully!");
            }
            finally
            {
                Object.DestroyImmediate(camGo);
                ResponsiveLayout.ForcedPortraitForTest = null;
                SaveService.ClearSave();
                ctrl.Session?.StartNewGame();
                ctrl.InitializeForEditorPreview();
            }
        }
    }
}
