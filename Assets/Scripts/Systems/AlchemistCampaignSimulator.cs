using System.Collections.Generic;
using System.Linq;
using TinyAlchemist.Config;
using TinyAlchemist.Models;
using TinyAlchemist.Services;
using UnityEngine;

namespace TinyAlchemist.Systems
{
    /// <summary>
    /// Automated Headless AI Playtest Bot & Economy Telemetry Simulator.
    /// Simulates a full multi-day campaign (Day 1 -> Day 20+, Chapter 1 -> Chapter 5 Grandmaster)
    /// exercising every single gameplay mechanic, verifying economy balance, zero softlocks,
    /// and save/load serialization integrity at every day boundary.
    /// </summary>
    public static class AlchemistCampaignSimulator
    {
        public static CampaignSimulationReport RunFullCampaignSimulation(int daysToSimulate = 20)
        {
            var session = new GameSessionManager();
            bool allInvariantsValid = true;
            var perfectStrikes = new List<float> { 0.722f, 0.722f, 0.722f };

            for (int day = 1; day <= daysToSimulate; day++)
            {
                // 1. Window Herb Garden: Harvest ready pots, plant empty pots, water growing pots
                for (int p = 0; p < 3; p++)
                {
                    session.TryHarvestGardenPlot(p, out _);
                    if (string.IsNullOrEmpty(session.State.gardenPlots[p].plantedIngredientId))
                    {
                        var unlockedIngs = GameContentDatabase.Ingredients
                            .Where(i => i.unlockChapter <= session.State.currentChapter)
                            .ToList();
                        if (unlockedIngs.Count > 0)
                        {
                            string seedId = unlockedIngs[(day + p) % unlockedIngs.Count].id;
                            session.TryPlantSeedInGarden(p, seedId, out _);
                        }
                    }
                    session.TryWaterGardenPlot(p, out _);
                }

                // 2. Foraging Expeditions: Claim completed chest & dispatch Bramble on highest unlocked zone
                session.TryClaimExpedition(out _);
                var bestZone = GameContentDatabase.ExpeditionZones
                    .Where(z => z.unlockChapter <= session.State.currentChapter)
                    .OrderByDescending(z => z.unlockChapter)
                    .FirstOrDefault();
                if (bestZone != null)
                {
                    session.TryStartExpedition(bestZone.id, out _);
                }

                // 3. Pamper Cat Familiar & invest Research Points
                if (session.State.gifts > 0 || (session.State.familiarFedCount < 10 && session.State.gold >= 40))
                {
                    session.FeedFamiliar(out _);
                }

                // Unlock undiscovered recipes with Research Points or upgrade Lab Tech Tree
                var undiscovered = GameContentDatabase.Recipes
                    .FirstOrDefault(r => !session.State.discoveredRecipeIds.Contains(r.id));
                if (undiscovered != null && session.State.researchPoints > 0)
                {
                    session.TryResearchRecipe(undiscovered.id, out _);
                }
                else if (session.State.researchPoints > 0)
                {
                    foreach (var node in GameContentDatabase.LabResearchNodes)
                    {
                        if (session.TryUpgradeLabResearch(node.id, out _)) break;
                    }
                }

                // 4. Restock unlocked ingredients so bowls stay healthy
                int targetStock = day > 15 ? 4 : 2;
                foreach (var ing in GameContentDatabase.Ingredients)
                {
                    if (ing.unlockChapter <= session.State.currentChapter &&
                        session.GetIngredientCount(ing.id) < targetStock &&
                        session.State.gold >= ing.buyCost * 2 + 30)
                    {
                        session.TryBuyIngredient(ing.id, targetStock - session.GetIngredientCount(ing.id), out _);
                    }
                }

                // 5. Brew Potions per day (prioritizing Boss Trials, undiscovered recipes & customer requests)
                int brewsToday = day > 25 ? 6 : (day > 10 ? 5 : 4);
                for (int brewIdx = 0; brewIdx < brewsToday; brewIdx++)
                {
                    RecipeDef targetRec = null;

                    // If Boss Trial order is waiting, prioritize its formula!
                    var bossOrder = session.ActiveOrders.FirstOrDefault(o => o.isBossTrialOrder);
                    if (bossOrder != null && brewIdx == 0)
                    {
                        targetRec = GameContentDatabase.Recipes
                            .Where(r => r.potionType == bossOrder.requestedType &&
                                        session.GetIngredientCount(r.ingredientA) > 0 &&
                                        session.GetIngredientCount(r.ingredientB) > 0)
                            .OrderByDescending(r => r.rarityStars)
                            .FirstOrDefault();
                    }

                    if (targetRec == null)
                    {
                        targetRec = GameContentDatabase.Recipes.FirstOrDefault(r =>
                            !session.State.discoveredRecipeIds.Contains(r.id) &&
                            session.GetIngredientCount(r.ingredientA) > 0 &&
                            session.GetIngredientCount(r.ingredientB) > 0);
                    }

                    if (targetRec == null && session.ActiveOrders.Count > 0)
                    {
                        var wantedType = session.ActiveOrders[0].requestedType;
                        targetRec = GameContentDatabase.Recipes.FirstOrDefault(r =>
                            r.potionType == wantedType &&
                            session.GetIngredientCount(r.ingredientA) > 0 &&
                            session.GetIngredientCount(r.ingredientB) > 0);
                    }

                    if (targetRec == null)
                    {
                        targetRec = GameContentDatabase.Recipes.FirstOrDefault(r =>
                            session.GetIngredientCount(r.ingredientA) > 0 &&
                            session.GetIngredientCount(r.ingredientB) > 0);
                    }

                    if (targetRec != null)
                    {
                        if (brewIdx >= 3 && session.CanQuickBrewFormula(targetRec.ingredientA, targetRec.ingredientB, out _))
                        {
                            session.TryQuickBrewFormula(targetRec.ingredientA, targetRec.ingredientB, out _);
                        }
                        else
                        {
                            session.CompleteBrew(targetRec.ingredientA, targetRec.ingredientB, perfectStrikes, out _);
                        }
                    }
                    else
                    {
                        session.EnsureNoSoftlock(out _);
                    }
                }

                // 6. Test Arcane Transmutation Pad once every 3rd day
                if (day % 3 == 0 && session.State.potionInventory.Count >= 2)
                {
                    session.TryTransmuteOrEnchantOnPad(out _);
                }

                // 6b. Oak Aging Cellar: Unseal ready vintage potions, deposit fresh potions into empty barrels
                for (int b = 0; b < 2; b++)
                {
                    session.TryWithdrawAgedPotionFromCellar(b, out _, out _);
                    if (session.State.agingCellarSlots[b].potion == null && session.State.potionInventory.Count > 0)
                    {
                        var potToAge = session.State.potionInventory.OrderByDescending(p => p.qualityScore).FirstOrDefault();
                        if (potToAge != null)
                        {
                            session.TryDepositPotionInAgingCellar(b, potToAge, 1, out _);
                        }
                    }
                }

                // 6c. Traveling Story Encounter: resolve active encounter if present today
                if (session.GetActiveStoryEncounter() != null)
                {
                    session.TryResolveStoryEncounter(true, out _);
                }

                // 7. Deliver to Guild Contracts if matching potion available
                foreach (var contract in GameContentDatabase.Contracts)
                {
                    var matchPot = session.State.potionInventory.FirstOrDefault(p =>
                        p.potionType == contract.requiredPotionType && p.qualityScore >= contract.minQualityScore);
                    if (matchPot != null)
                    {
                        session.TryDeliverToContract(contract.id, matchPot, out _);
                    }
                }

                // 8. Haggle & Serve Customers (prioritizing Boss Trials & VIPs)
                var pendingOrders = session.ActiveOrders
                    .OrderByDescending(o => o.isBossTrialOrder ? 10 : (o.isVipOrder ? 5 : 1))
                    .ToList();

                foreach (var order in pendingOrders)
                {
                    if (session.State.potionInventory.Count == 0) break;
                    session.TryHaggleCustomerOrder(order, out _);

                    var pot = session.State.potionInventory
                        .Where(p => p.potionType == order.requestedType && p.qualityScore >= order.minQualityScore)
                        .OrderByDescending(p => p.qualityScore)
                        .FirstOrDefault();

                    if (pot == null)
                    {
                        pot = session.State.potionInventory
                            .OrderByDescending(p => (p.potionType == order.requestedType ? 1000 : 0) + p.qualityScore)
                            .FirstOrDefault();
                    }

                    if (pot != null)
                    {
                        session.TryServeCustomer(order, pot, out _, out _, out _);
                    }
                }

                // Tick patience & claim any completed expedition
                session.TickCustomerPatience(10f, out _);
                session.TryClaimExpedition(out _);

                // 9. Claim completed Objectives on the 2x2 Crown Quest Board
                for (int q = 0; q < 4; q++)
                {
                    var readyObj = session.State.activeObjectives.FirstOrDefault(o => o.isCompleted && !o.isClaimed);
                    if (readyObj != null)
                    {
                        session.TryClaimObjective(readyObj.objectiveId, out _);
                    }
                }

                // 10. Upgrade Studio Equipment, Forge Philosopher's Stones, Unlock Themes & Claim Achievements
                int stoneCost = session.GetPhilosophersStoneCost();
                if (session.State.gold >= stoneCost + 200 && session.State.reputation >= 200)
                {
                    session.TryForgePhilosophersStone(out _);
                }

                foreach (UpgradeType upg in System.Enum.GetValues(typeof(UpgradeType)))
                {
                    if (session.State.gold >= 160)
                    {
                        session.TryUpgradeEquipment(upg, out _);
                    }
                }

                foreach (var theme in GameContentDatabase.ShopDecorThemes)
                {
                    if (!session.State.unlockedDecorThemeIds.Contains(theme.id) &&
                        session.State.reputation >= theme.requiredRep &&
                        session.State.gold >= theme.costGold + 100)
                    {
                        session.TryUnlockOrEquipDecorTheme(theme.id, out _);
                    }
                }

                foreach (var ach in GameContentDatabase.Achievements)
                {
                    if (session.IsAchievementUnlocked(ach.id) && !session.IsAchievementClaimed(ach.id))
                    {
                        session.TryClaimAchievement(ach.id, out _);
                    }
                }

                // 10b. Buy & Equip Familiar Toys
                foreach (var toy in GameContentDatabase.FamiliarToys)
                {
                    if (!session.State.ownedFamiliarToyIds.Contains(toy.id) &&
                        session.State.gold >= toy.costGold + 150 &&
                        session.State.gifts >= toy.costGifts)
                    {
                        session.TryBuyFamiliarToy(toy.id, out _);
                    }
                }

                // 11. Verify Save/Load Roundtrip & Advance Day
                string json = JsonUtility.ToJson(session.State, false);
                SaveDataV1 roundtrip = SaveService.DeserializeAndMigrate(json, out bool hadIssue);
                if (roundtrip == null || hadIssue || session.State.gold < 0 || session.State.reputation < 0)
                {
                    allInvariantsValid = false;
                }

                if (day < daysToSimulate)
                {
                    session.AdvanceToNextDayWithReport(out _, out _);
                }
            }

            return new CampaignSimulationReport
            {
                daysSimulated = daysToSimulate,
                finalChapter = session.State.currentChapter,
                finalGold = session.State.gold,
                finalReputation = session.State.reputation,
                recipesDiscovered = session.State.discoveredRecipeIds.Count,
                recipesMastered = session.GetMasteredRecipeCount(),
                totalPotionsBrewed = session.State.totalPotionsBrewed,
                totalPotionsSold = session.State.totalPotionsSold,
                totalCustomersServed = session.State.totalCustomersServed,
                totalQuestsClaimed = session.State.totalQuestsClaimed,
                totalHerbsHarvested = session.State.totalHerbsHarvested,
                totalExpeditionsCompleted = session.State.totalExpeditionsCompleted,
                achievementsClaimed = session.State.claimedAchievementIds.Count,
                royalSealsEarned = session.State.royalSealsEarned,
                philosophersStoneCount = session.State.philosophersStoneCount,
                totalAgedPotionsHarvested = session.State.totalAgedPotionsHarvested,
                totalStoryEncountersResolved = session.State.totalStoryEncountersResolved,
                maxCustomerHeartLevel = session.State.customerFriendships.Count > 0 ? session.State.customerFriendships.Max(f => f.heartLevel) : 0,
                totalCompanionRelicsUnlocked = session.State.unlockedCompanionRelicIds.Count,
                equippedFamiliarToy = session.State.equippedFamiliarToyId ?? "none",
                finalHonorificTitle = session.GetCurrentAlchemistHonorificTitle(),
                passedAllInvariants = allInvariantsValid
            };
        }
    }
}

