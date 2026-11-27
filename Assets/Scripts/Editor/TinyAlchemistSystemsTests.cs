using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using TinyAlchemist.Config;
using TinyAlchemist.Models;
using TinyAlchemist.Services;
using TinyAlchemist.Systems;

namespace TinyAlchemist.Editor
{
    public class TinyAlchemistSystemsTests
    {
        [Test]
        public void MVPContentCounts_MeetSpecification()
        {
            Assert.AreEqual(12, GameContentDatabase.Ingredients.Count, "Should have 12 ingredients across 3 categories.");
            Assert.GreaterOrEqual(GameContentDatabase.Recipes.Count, 30, "Should have 30 discoverable recipes.");
            Assert.GreaterOrEqual(GameContentDatabase.Customers.Count, 8, "Should have 8+ customer types.");
            Assert.GreaterOrEqual(GameContentDatabase.Objectives.Count, 20, "Should have 20+ daily objectives.");
            Assert.GreaterOrEqual(GameContentDatabase.Contracts.Count, 12, "Should have 12 guild contracts.");
            Assert.AreEqual(5, GameContentDatabase.Upgrades.Count, "Should have 5 equipment upgrades.");
            Assert.AreEqual(10, GameContentDatabase.Chapters.Count, "Should have 10 progression chapters.");
            Assert.AreEqual(4, GameContentDatabase.LabResearchNodes.Count, "Should have 4 tech research nodes.");
            Assert.AreEqual(3, GameContentDatabase.ExpeditionZones.Count, "Should have 3 expedition zones.");
            Assert.AreEqual(8, GameContentDatabase.Achievements.Count, "Should have 8 permanent achievements.");
        }

        [Test]
        public void QualityCalculation_SparkleVsMysteryVsBurn_ProducesDeterministicTiers()
        {
            var rose = GameContentDatabase.GetIngredient("sun_rose");
            var pouch = GameContentDatabase.GetIngredient("pink_pouch");

            var perfectStrikes = new List<float> { 0.722f, 0.722f, 0.722f };
            int highScore = CraftingSystem.CalculatePotionQuality(rose, pouch, perfectStrikes, cauldronLevel: 2, spoonLevel: 2);
            Assert.GreaterOrEqual(highScore, 95);
            Assert.AreEqual(QualityTier.Perfect, CraftingSystem.GetQualityTier(highScore));

            var mediumStrikes = new List<float> { 0.27f, 0.30f, 0.28f };
            int medScore = CraftingSystem.CalculatePotionQuality(rose, pouch, mediumStrikes, cauldronLevel: 1, spoonLevel: 1);
            Assert.IsTrue(medScore >= 50 && medScore < 75);

            var burnStrikes = new List<float> { 0.94f, 0.95f, 0.96f };
            int burnScore = CraftingSystem.CalculatePotionQuality(rose, pouch, burnStrikes, cauldronLevel: 1, spoonLevel: 1);
            Assert.Less(burnScore, 30);
            Assert.AreEqual(QualityTier.Failed, CraftingSystem.GetQualityTier(burnScore));
        }

        [Test]
        public void RecipeValidation_OrderIndependentAndExperimentFallback()
        {
            var r1 = GameContentDatabase.FindMatchingRecipe("sun_rose", "pink_pouch");
            var r2 = GameContentDatabase.FindMatchingRecipe("pink_pouch", "sun_rose");
            Assert.IsNotNull(r1);
            Assert.AreEqual(r1.id, r2.id);

            var session = new GameSessionManager();
            var exp = session.CompleteBrew("sun_rose", "moonflower", new List<float> { 0.72f, 0.72f, 0.72f }, out _);
            Assert.IsNotNull(exp);
            Assert.AreEqual(PotionType.Experimental, exp.potionType);
        }

        [Test]
        public void InventoryAndSoftlockProtection_NeverBlocksProgression()
        {
            var session = new GameSessionManager();
            foreach (var ing in GameContentDatabase.Ingredients)
            {
                session.SetIngredientCount(ing.id, 0);
            }
            session.State.potionInventory.Clear();
            session.State.gold = 2;

            bool recovered = session.EnsureNoSoftlock(out string msg);
            Assert.IsTrue(recovered);
            Assert.GreaterOrEqual(session.GetTotalIngredientCount(), 4);
            Assert.IsNotEmpty(msg);
        }

        [Test]
        public void EconomyTransactions_BuySellCustomerAndUpgrades_UpdateGoldCorrectly()
        {
            var session = new GameSessionManager();
            int startGold = session.State.gold;

            bool bought = session.TryBuyIngredient("moonflower", 1, out _);
            Assert.IsTrue(bought);
            Assert.Less(session.State.gold, startGold);

            var potion = session.CompleteBrew("moonflower", "blue_mint", new List<float> { 0.72f, 0.72f, 0.72f }, out _);
            Assert.IsNotNull(potion);

            int goldBeforeSale = session.State.gold;
            bool sold = session.QuickSellPotion(potion, out int earned);
            Assert.IsTrue(sold);
            Assert.AreEqual(goldBeforeSale + earned, session.State.gold);
        }

        [Test]
        public void ObjectiveAndContractCompletion_GrantsRewards()
        {
            var session = new GameSessionManager();
            session.CompleteBrew("sun_rose", "pink_pouch", new List<float> { 0.72f, 0.72f, 0.72f }, out _);
            session.CompleteBrew("moonflower", "blue_mint", new List<float> { 0.72f, 0.72f, 0.72f }, out _);

            var brewObj = session.State.activeObjectives.FirstOrDefault(o => o.objectiveId == "obj_01_brew_2");
            Assert.IsNotNull(brewObj);
            Assert.IsTrue(brewObj.isCompleted);

            int goldBefore = session.State.gold;
            bool claimed = session.TryClaimObjective("obj_01_brew_2", out _);
            Assert.IsTrue(claimed);
            Assert.Greater(session.State.gold, goldBefore);
            Assert.AreEqual(4, session.State.activeObjectives.Count);
        }

        [Test]
        public void SaveMigrationAndValidation_HandlesInvalidAndLegacyData()
        {
            string legacyJson = "{\"version\":0,\"currentDay\":0,\"currentChapter\":99,\"gold\":-50,\"reputation\":-10}";
            SaveDataV1 migrated = SaveService.DeserializeAndMigrate(legacyJson, out bool wasRepaired);

            Assert.IsNotNull(migrated);
            Assert.IsTrue(wasRepaired);
            Assert.AreEqual(SaveService.CurrentSaveVersion, migrated.version);
            Assert.AreEqual(1, migrated.currentDay);
            Assert.AreEqual(10, migrated.currentChapter);
            Assert.AreEqual(0, migrated.gold);
            Assert.AreEqual(0, migrated.reputation);

            SaveDataV1 corrupted = SaveService.DeserializeAndMigrate("{not_valid_json", out bool corruptFlag);
            Assert.IsNull(corrupted);
            Assert.IsTrue(corruptFlag);
        }

        [Test]
        public void DataDrivenJsonAndFlowStreak_RoundtripAndComboMultiplier()
        {
            string json = GameContentDatabase.ExportToJson(false);
            Assert.IsNotEmpty(json);
            Assert.IsTrue(GameContentDatabase.ApplyContentPackJson(json));
            Assert.AreEqual(12, GameContentDatabase.Ingredients.Count);

            var session = new GameSessionManager();
            session.CompleteBrew("sun_rose", "pink_pouch", new List<float> { 0.72f, 0.72f, 0.72f }, out _);
            session.CompleteBrew("moonflower", "blue_mint", new List<float> { 0.72f, 0.72f, 0.72f }, out _);
            Assert.AreEqual(2, session.State.flowStreak);
            Assert.Greater(session.GetFlowStreakMultiplier(), 1f);
        }

        [Test]
        public void WindowGardenFamiliarPerksAndDecorThemes_WorkCorrectly()
        {
            var session = new GameSessionManager();
            Assert.AreEqual(3, session.State.gardenPlots.Count);

            // Pot 0 starts ready to harvest
            int moonBefore = session.GetIngredientCount("moonflower");
            Assert.IsTrue(session.TryHarvestGardenPlot(0, out _));
            Assert.Greater(session.GetIngredientCount("moonflower"), moonBefore);

            // Plant & water in Pot 0
            Assert.IsTrue(session.TryPlantSeedInGarden(0, "blue_mint", out _));
            Assert.IsTrue(session.TryWaterGardenPlot(0, out _));
            Assert.AreEqual(1, session.State.gardenPlots[0].growthProgress);

            // Familiar perk tier progression
            session.FeedFamiliar(out _);
            session.FeedFamiliar(out _);
            Assert.GreaterOrEqual(session.GetFamiliarPerkTier(), 1);

            // Shop Decor Theme unlock & equip
            session.State.gold = 500;
            session.State.reputation = 50;
            Assert.IsTrue(session.TryUnlockOrEquipDecorTheme("emerald_conservatory", out _));
            Assert.AreEqual("emerald_conservatory", session.State.activeDecorThemeId);
        }

        [Test]
        public void ExpeditionsQuickBrewAndAchievements_WorkCorrectly()
        {
            var session = new GameSessionManager();

            // Start Whispering Meadow expedition (requires 1 brew)
            Assert.IsTrue(session.TryStartExpedition("exp_whispering_meadow", out _));
            Assert.IsTrue(session.State.activeExpedition.isActive);

            // Unlock Quick-Brew via Cauldron Lv.2 and execute Quick-Brew (also advances expedition!)
            session.SetUpgradeLevel(UpgradeType.Cauldron, 2);
            var quickPotion = session.TryQuickBrewFormula("sun_rose", "pink_pouch", out _);
            Assert.IsNotNull(quickPotion);
            Assert.IsTrue(session.State.activeExpedition.isReadyToClaim);

            // Claim expedition chest
            int totalIngBefore = session.GetTotalIngredientCount();
            Assert.IsTrue(session.TryClaimExpedition(out _));
            Assert.Greater(session.GetTotalIngredientCount(), totalIngBefore);

            // Unlock & claim Apprentice Brewer achievement
            session.State.totalPotionsBrewed = 3;
            Assert.IsTrue(session.IsAchievementUnlocked("ach_first_sparkle"));
            Assert.IsTrue(session.TryClaimAchievement("ach_first_sparkle", out _));
            Assert.AreEqual("Apprentice Brewer", session.GetCurrentAlchemistHonorificTitle());
        }

        [Test]
        public void Full20DayCampaignBotSimulation_ReachesHighChaptersWithZeroErrors()
        {
            CampaignSimulationReport report = AlchemistCampaignSimulator.RunFullCampaignSimulation(20);
            Assert.IsNotNull(report);
            Assert.IsTrue(report.passedAllInvariants);
            Assert.AreEqual(20, report.daysSimulated);
            Assert.GreaterOrEqual(report.finalChapter, 3);
            Assert.GreaterOrEqual(report.totalPotionsBrewed, 40);
            Assert.GreaterOrEqual(report.totalCustomersServed, 15);
            Assert.GreaterOrEqual(report.recipesDiscovered, 5);
        }
        [Test]
        public void BossTrialHagglingAndPhilosophersStone_FunctionCorrectly()
        {
            var session = new GameSessionManager();

            // Set Day 5 (Boss Inspector Trial Day)
            session.State.currentDay = 5;
            session.State.reputation = 35;
            session.ActiveOrders.Clear();
            session.SpawnCustomerOrdersIfNeeded();

            Assert.IsTrue(session.IsBossTrialDay());
            var bossOrder = session.ActiveOrders.FirstOrDefault(o => o.isBossTrialOrder);
            Assert.IsNotNull(bossOrder, "Day 5 must spawn a Royal Boss Inspector trial order.");

            // Test Haggling
            Assert.IsFalse(bossOrder.isHaggled);
            Assert.IsTrue(session.TryHaggleCustomerOrder(bossOrder, out string haggleMsg));
            Assert.IsTrue(bossOrder.isHaggled);
            Assert.IsFalse(session.TryHaggleCustomerOrder(bossOrder, out _), "Cannot haggle same order twice.");

            // Fulfill Boss Trial Order
            var matchRec = GameContentDatabase.Recipes.First(r => r.potionType == bossOrder.requestedType);
            session.SetIngredientCount(matchRec.ingredientA, 5);
            session.SetIngredientCount(matchRec.ingredientB, 5);
            var perfectPot = session.CompleteBrew(matchRec.ingredientA, matchRec.ingredientB, new List<float> { 0.722f, 0.722f, 0.722f }, out _);
            Assert.GreaterOrEqual(perfectPot.qualityScore, 90);

            int startSeals = session.State.royalSealsEarned;
            Assert.IsTrue(session.TryServeCustomer(bossOrder, perfectPot, out _, out _, out _));
            Assert.AreEqual(startSeals + 1, session.State.royalSealsEarned);
            Assert.Greater(session.GetRoyalSealSellMultiplier(), 1.0f);

            // Test Lab Tech Tree Upgrade
            session.State.researchPoints = 3;
            Assert.IsTrue(session.TryUpgradeLabResearch("res_thermal_stabilizer", out _));
            Assert.AreEqual(1, session.GetLabResearchLevel("res_thermal_stabilizer"));

            // Test Philosopher's Stone Forge
            session.State.currentDay = 10;
            session.State.currentChapter = 4;
            session.State.gold = 1500;
            session.State.reputation = 300;
            Assert.IsTrue(session.TryForgePhilosophersStone(out _));
            Assert.AreEqual(1, session.State.philosophersStoneCount);
            Assert.Greater(session.GetPhilosophersStoneBoostMultiplier(), 1.0f);
        }

        [Test]
        public void WeatherAgingCellarAndTravelingEncounters_FunctionCorrectly()
        {
            var session = new GameSessionManager();

            // 1. Weather Forecast verification
            Assert.AreEqual(5, GameContentDatabase.Weathers.Count, "Should have 5 distinct celestial weather types.");
            var weather = session.GetCurrentWeather();
            Assert.IsNotNull(weather);
            Assert.IsNotEmpty(weather.displayName);

            // 2. Oak Aging Cellar
            var testPot = session.CompleteBrew("sun_rose", "pink_pouch", new List<float> { 0.2f, 0.2f, 0.2f }, out _);
            Assert.IsNotNull(testPot);
            testPot.qualityScore = 70;
            testPot.sellValue = 50;
            int origQ = testPot.qualityScore;
            int origVal = testPot.sellValue;

            Assert.IsTrue(session.TryDepositPotionInAgingCellar(0, testPot, 1, out string depositMsg));
            Assert.IsFalse(session.State.potionInventory.Contains(testPot));
            Assert.IsNotNull(session.State.agingCellarSlots[0].potion);

            // Advance day to mature cellar
            session.AdvanceToNextDayWithReport(out DayEndSummaryReport rep, out _);
            Assert.IsTrue(session.State.agingCellarSlots[0].isReady);
            Assert.GreaterOrEqual(session.GetReadyAgedPotionCount(), 1);

            // Withdraw aged potion
            Assert.IsTrue(session.TryWithdrawAgedPotionFromCellar(0, out CraftedPotion aged, out string unsealMsg));
            Assert.IsNotNull(aged);
            Assert.IsTrue(session.State.potionInventory.Contains(aged));
            Assert.Greater(aged.qualityScore, origQ, "Aged potion must gain quality points.");
            Assert.Greater(aged.sellValue, origVal, "Aged potion must gain sell value.");
            Assert.IsTrue(aged.displayName.StartsWith("Vintage"));
            Assert.AreEqual(1, session.State.totalAgedPotionsHarvested);

            // 3. Traveling Story Encounter
            session.State.activeEncounter = new ActiveStoryEncounterState
            {
                encounterId = "enc_wandering_merchant",
                isResolved = false
            };
            session.State.gold = 100;
            var enc = session.GetActiveStoryEncounter();
            Assert.IsNotNull(enc);
            Assert.AreEqual("enc_wandering_merchant", enc.id);

            int opalBefore = session.GetIngredientCount("star_opal");
            Assert.IsTrue(session.TryResolveStoryEncounter(true, out string resMsg));
            Assert.Greater(session.GetIngredientCount("star_opal"), opalBefore, "Merchant should give Star Opal.");
            Assert.IsTrue(session.State.activeEncounter.isResolved);
            Assert.AreEqual(1, session.State.totalStoryEncountersResolved);
        }

        [Test]
        public void CustomerFriendshipAndFamiliarToys_FunctionCorrectly()
        {
            var session = new GameSessionManager();
            session.EnsureGardenAndDecorInitialized(true);

            // 1. Initial State
            Assert.AreEqual(8, session.State.customerFriendships.Count, "Should initialize friendship states for all 8 customers.");
            var pipFriendship = session.GetCustomerFriendship("pip_rabbit");
            Assert.IsNotNull(pipFriendship);
            Assert.AreEqual(0, pipFriendship.heartLevel);

            // 2. Add Friendship XP & Heart Level Up
            bool leveled = session.AddCustomerFriendshipXp("pip_rabbit", 60, out bool lvlUp, out string notice);
            Assert.IsTrue(leveled);
            Assert.IsTrue(lvlUp);
            Assert.AreEqual(1, pipFriendship.heartLevel);
            Assert.GreaterOrEqual(session.State.totalHeartLevelUps, 1);

            // Level up to Heart 5 (Max) to unlock Companion Relic
            session.AddCustomerFriendshipXp("pip_rabbit", 1000, out bool maxLvlUp, out string maxNotice);
            Assert.AreEqual(5, pipFriendship.heartLevel);
            Assert.IsTrue(pipFriendship.isMaxLevel);
            Assert.IsTrue(session.HasCompanionRelic("relic_golden_carrot"));
            Assert.IsTrue(session.State.unlockedCompanionRelicIds.Contains("relic_golden_carrot"));

            // 3. Familiar Toys (Buy & Equip)
            session.State.gold = 500;
            session.State.gifts = 10;
            Assert.IsTrue(session.TryBuyFamiliarToy("toy_bell_collar", out string buyMsg));
            Assert.IsTrue(session.State.ownedFamiliarToyIds.Contains("toy_bell_collar"));
            Assert.AreEqual("toy_bell_collar", session.State.equippedFamiliarToyId);

            var equippedToy = session.GetEquippedFamiliarToy();
            Assert.IsNotNull(equippedToy);
            Assert.AreEqual("toy_bell_collar", equippedToy.id);

            // Buy second toy and swap equip
            Assert.IsTrue(session.TryBuyFamiliarToy("toy_velvet_cushion", out _));
            Assert.IsTrue(session.TryEquipFamiliarToy("toy_velvet_cushion", out string eqMsg));
            Assert.AreEqual("toy_velvet_cushion", session.State.equippedFamiliarToyId);
        }

        [Test]
        public void Full60DayCampaignBotSimulation_ReachesEndgamePhilosopherLegendWithZeroErrors()
        {
            CampaignSimulationReport report = AlchemistCampaignSimulator.RunFullCampaignSimulation(60);
            Assert.IsNotNull(report);
            Assert.IsTrue(report.passedAllInvariants, "All 60 days must satisfy simulation invariants without economy errors.");
            Assert.AreEqual(60, report.daysSimulated);
            Assert.GreaterOrEqual(report.finalChapter, 8, "A 60-day campaign should reach Chapter 8+ Sovereign/Archmage.");
            Assert.GreaterOrEqual(report.royalSealsEarned, 3, "Should pass at least 3 Royal Boss Inspector trials over 60 days.");
            Assert.GreaterOrEqual(report.totalPotionsBrewed, 120, "Should brew 120+ masterwork potions.");
            Assert.GreaterOrEqual(report.totalCustomersServed, 60, "Should serve 60+ customers.");
            Assert.GreaterOrEqual(report.recipesDiscovered, 12, "Should discover 12+ recipes.");
            Assert.GreaterOrEqual(report.philosophersStoneCount, 1, "Should forge at least 1 Philosopher's Stone endgame artifact.");
        }

        [Test]
        public void V2DayShiftQuotaAndStarRating_EvaluatesCorrectly()
        {
            var session = new GameSessionManager();
            Assert.AreEqual(3, session.GetShiftCustomerQuota(1, 1), "Day 1 Ch.1 shift quota should be 3 visitors.");
            Assert.AreEqual(4, session.GetShiftCustomerQuota(4, 2), "Ch.2 shift quota should be 4 visitors.");
            Assert.AreEqual(5, session.GetShiftCustomerQuota(12, 4), "Ch.4 shift quota should be 5 visitors.");
            Assert.AreEqual(6, session.GetShiftCustomerQuota(25, 7), "Ch.7+ shift quota should be 6 visitors.");

            session.StartDayShift(ShiftDifficultyMode.Normal);
            Assert.IsTrue(session.CurrentShift.isActive);
            Assert.AreEqual(3, session.CurrentShift.targetCustomers);
            Assert.AreEqual(2, session.ActiveOrders.Count);

            // Serve all 3 visitors in Day 1 Shift
            for (int i = 0; i < 3; i++)
            {
                Assert.Greater(session.ActiveOrders.Count, 0, $"Visitor {i + 1} should be waiting in shift queue.");
                var order = session.ActiveOrders[0];
                var rec = GameContentDatabase.Recipes.First(r => r.potionType == order.requestedType);
                session.SetIngredientCount(rec.ingredientA, 4);
                session.SetIngredientCount(rec.ingredientB, 4);
                var pot = session.CompleteBrew(rec.ingredientA, rec.ingredientB, new List<float> { 0.722f, 0.722f, 0.722f }, out _);
                Assert.IsTrue(session.TryServeCustomer(order, pot, out _, out _, out _));
            }

            Assert.IsTrue(session.CurrentShift.IsShiftQuotaComplete, "Shift quota must complete after serving 3/3 visitors.");
            int stars = session.EvaluateCurrentShiftStars();
            Assert.GreaterOrEqual(stars, 2, "Serving 3/3 high-quality potions should earn 2-3 shift stars.");

            var report = session.CompleteCurrentShiftAndAdvanceDay(out _);
            Assert.IsNotNull(report);
            Assert.AreEqual(1, report.completedDay);
            Assert.AreEqual(2, report.nextDay);
            Assert.AreEqual(stars, report.shiftStarsEarned);
            Assert.AreEqual(stars, session.State.totalShiftStars);
            Assert.IsFalse(session.CurrentShift.isActive);
            Assert.IsTrue(report.newlyUnlockedFeatureNotice.Contains("Royal Quests"), "Advancing Day 1 -> Day 2 must announce Royal Quests unlock.");
        }

        [Test]
        public void V2ShiftDifficultyModes_ScaleNeedlePatienceAndRewards()
        {
            var session = new GameSessionManager();

            session.SetPreferredDifficulty(ShiftDifficultyMode.Cozy);
            Assert.Less(session.GetShiftNeedleSpeedMultiplier(), 1.0f);
            Assert.Greater(session.GetShiftPatienceMultiplier(), 1.0f);
            Assert.AreEqual(1.0f, session.GetShiftRewardMultiplier(), 0.001f);

            session.SetPreferredDifficulty(ShiftDifficultyMode.MasterRush);
            Assert.Greater(session.GetShiftNeedleSpeedMultiplier(), 1.0f);
            Assert.Less(session.GetShiftPatienceMultiplier(), 1.0f);
            Assert.Greater(session.GetShiftRewardMultiplier(), 1.25f);

            // Compare payout Normal vs MasterRush on identical order & potion
            var sNormal = new GameSessionManager();
            sNormal.StartDayShift(ShiftDifficultyMode.Normal);
            var potN = sNormal.CompleteBrew("sun_rose", "pink_pouch", new List<float> { 0.722f, 0.722f, 0.722f }, out _);
            sNormal.TryServeCustomer(sNormal.ActiveOrders[0], potN, out int goldNormal, out _, out _);

            var sMaster = new GameSessionManager();
            sMaster.StartDayShift(ShiftDifficultyMode.MasterRush);
            var potM = sMaster.CompleteBrew("sun_rose", "pink_pouch", new List<float> { 0.722f, 0.722f, 0.722f }, out _);
            sMaster.TryServeCustomer(sMaster.ActiveOrders[0], potM, out int goldMaster, out _, out _);

            Assert.Greater(goldMaster, goldNormal, "MasterRush shift mode must pay higher gold reward than Normal.");
        }

        [Test]
        public void V2ProgressiveFeatureUnlocks_FollowDayAndChapterCurve()
        {
            // Day 1 Ch.1: Only core prep unlocked
            Assert.IsTrue(GameSessionManager.IsFeatureUnlockedAt(StudioFeatureId.Market, 1, 1));
            Assert.IsTrue(GameSessionManager.IsFeatureUnlockedAt(StudioFeatureId.Upgrades, 1, 1));
            Assert.IsTrue(GameSessionManager.IsFeatureUnlockedAt(StudioFeatureId.Grimoire, 1, 1));
            Assert.IsFalse(GameSessionManager.IsFeatureUnlockedAt(StudioFeatureId.CrownQuests, 1, 1));
            Assert.IsFalse(GameSessionManager.IsFeatureUnlockedAt(StudioFeatureId.Garden, 1, 1));
            Assert.IsFalse(GameSessionManager.IsFeatureUnlockedAt(StudioFeatureId.TransmutationPad, 1, 1));
            Assert.IsFalse(GameSessionManager.IsFeatureUnlockedAt(StudioFeatureId.AgingCellar, 1, 1));

            // Day 2 Ch.1: Royal Quests unlocks
            Assert.IsTrue(GameSessionManager.IsFeatureUnlockedAt(StudioFeatureId.CrownQuests, 2, 1));
            Assert.IsFalse(GameSessionManager.IsFeatureUnlockedAt(StudioFeatureId.Garden, 2, 1));

            // Ch.2: Garden & Cat Familiar unlock
            Assert.IsTrue(GameSessionManager.IsFeatureUnlockedAt(StudioFeatureId.Garden, 3, 2));
            Assert.IsTrue(GameSessionManager.IsFeatureUnlockedAt(StudioFeatureId.CatFamiliar, 3, 2));
            Assert.IsFalse(GameSessionManager.IsFeatureUnlockedAt(StudioFeatureId.GuildContracts, 3, 2));

            // Ch.3: Guild, Expeditions & Transmutation Pad unlock
            Assert.IsTrue(GameSessionManager.IsFeatureUnlockedAt(StudioFeatureId.GuildContracts, 5, 3));
            Assert.IsTrue(GameSessionManager.IsFeatureUnlockedAt(StudioFeatureId.Expeditions, 5, 3));
            Assert.IsTrue(GameSessionManager.IsFeatureUnlockedAt(StudioFeatureId.TransmutationPad, 5, 3));
            Assert.IsFalse(GameSessionManager.IsFeatureUnlockedAt(StudioFeatureId.AgingCellar, 5, 3));

            // Ch.4+: Cellar, Friends & World Map unlock
            Assert.IsTrue(GameSessionManager.IsFeatureUnlockedAt(StudioFeatureId.AgingCellar, 8, 4));
            Assert.IsTrue(GameSessionManager.IsFeatureUnlockedAt(StudioFeatureId.FriendsAndRelics, 8, 4));
            Assert.IsTrue(GameSessionManager.IsFeatureUnlockedAt(StudioFeatureId.ChapterMap, 8, 4));
        }
    }
}

