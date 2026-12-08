using System;
using System.Collections.Generic;
using System.Linq;
using TinyAlchemist.Config;
using TinyAlchemist.Core;
using TinyAlchemist.Models;
using UnityEngine;

namespace TinyAlchemist.Systems
{
    public class GameSessionManager
    {
        public SaveDataV1 State { get; private set; }
        public List<ActiveCustomerOrder> ActiveOrders { get; private set; } = new List<ActiveCustomerOrder>();
        public ActiveShiftState CurrentShift { get; private set; } = new ActiveShiftState();

        public event Action OnStateChanged;

        // =====================================================================
        // V2 DAY SHIFT RULES, DIFFICULTY MODES & PROGRESSIVE FEATURE UNLOCKS
        // =====================================================================

        public void SetPreferredDifficulty(ShiftDifficultyMode mode)
        {
            if (State == null) return;
            State.preferredDifficultyMode = mode;
            if (CurrentShift != null && !CurrentShift.isActive)
            {
                CurrentShift.difficultyMode = mode;
            }
            NotifyStateChanged(StateChangeFlags.Currencies);
        }

        public float GetShiftNeedleSpeedMultiplier()
        {
            ShiftDifficultyMode mode = CurrentShift != null && CurrentShift.isActive
                ? CurrentShift.difficultyMode
                : (State != null ? State.preferredDifficultyMode : ShiftDifficultyMode.Normal);
            return mode switch
            {
                ShiftDifficultyMode.Cozy => 0.85f,
                ShiftDifficultyMode.MasterRush => 1.20f,
                _ => 1.0f
            };
        }

        public float GetShiftPatienceMultiplier()
        {
            ShiftDifficultyMode mode = CurrentShift != null && CurrentShift.isActive
                ? CurrentShift.difficultyMode
                : (State != null ? State.preferredDifficultyMode : ShiftDifficultyMode.Normal);
            return mode switch
            {
                ShiftDifficultyMode.Cozy => 1.50f,
                ShiftDifficultyMode.MasterRush => 0.78f,
                _ => 1.0f
            };
        }

        public float GetShiftRewardMultiplier()
        {
            ShiftDifficultyMode mode = CurrentShift != null && CurrentShift.isActive
                ? CurrentShift.difficultyMode
                : (State != null ? State.preferredDifficultyMode : ShiftDifficultyMode.Normal);
            return mode == ShiftDifficultyMode.MasterRush ? 1.35f : 1.0f;
        }

        public int GetShiftCustomerQuota(int day, int chapter)
        {
            if (chapter >= 7 || day >= 25) return 6;
            if (chapter >= 4 || day >= 12) return 5;
            if (chapter >= 2 || day >= 4) return 4;
            return 3;
        }

        public (int star1, int star2, int star3) GetShiftStarGoldTargets(int day, int chapter, ShiftDifficultyMode? modeOverride = null)
        {
            ShiftDifficultyMode mode = modeOverride ?? (State != null ? State.preferredDifficultyMode : ShiftDifficultyMode.Normal);
            float rewardMult = mode == ShiftDifficultyMode.MasterRush ? 1.35f : 1.0f;
            int quota = GetShiftCustomerQuota(day, chapter);
            int avgOrderGold = Mathf.RoundToInt((56 + chapter * 14 + Mathf.Min(day, 20) * 2) * rewardMult);
            int s1 = Mathf.Max(40, Mathf.RoundToInt(avgOrderGold * 0.85f));
            int s2 = Mathf.Max(s1 + 40, Mathf.RoundToInt(avgOrderGold * quota * 0.65f));
            int s3 = Mathf.Max(s2 + 45, Mathf.RoundToInt(avgOrderGold * quota * 0.96f));
            return (s1, s2, s3);
        }

        public int EvaluateCurrentShiftStars()
        {
            if (CurrentShift == null) return 0;
            if (CurrentShift.customersServed >= CurrentShift.targetCustomers &&
                CurrentShift.customersMissed == 0 &&
                CurrentShift.shiftGoldEarned >= CurrentShift.star3GoldTarget)
            {
                return 3;
            }
            if (CurrentShift.customersServed >= Mathf.Max(1, CurrentShift.targetCustomers - 1) &&
                CurrentShift.shiftGoldEarned >= CurrentShift.star2GoldTarget)
            {
                return 2;
            }
            if (CurrentShift.customersServed >= 1 || CurrentShift.shiftGoldEarned >= CurrentShift.star1GoldTarget)
            {
                return 1;
            }
            return 0;
        }

        public void StartDayShift(ShiftDifficultyMode? overrideMode = null)
        {
            if (State == null) return;
            ShiftDifficultyMode mode = overrideMode ?? State.preferredDifficultyMode;
            State.preferredDifficultyMode = mode;

            int quota = GetShiftCustomerQuota(State.currentDay, State.currentChapter);
            var (s1, s2, s3) = GetShiftStarGoldTargets(State.currentDay, State.currentChapter, mode);

            CurrentShift = new ActiveShiftState
            {
                isActive = true,
                dayNumber = State.currentDay,
                difficultyMode = mode,
                targetCustomers = quota,
                customersServed = 0,
                customersMissed = 0,
                shiftGoldEarned = 0,
                star1GoldTarget = s1,
                star2GoldTarget = s2,
                star3GoldTarget = s3
            };

            EnsureNoSoftlock(out _);
            ActiveOrders.Clear();
            SpawnCustomerOrdersIfNeeded();
            NotifyStateChanged(StateChangeFlags.All);
        }

        public DayEndSummaryReport CompleteCurrentShiftAndAdvanceDay(out string summaryMessage)
        {
            int prevDay = State.currentDay;
            int prevChapter = State.currentChapter;

            int stars = CurrentShift != null && CurrentShift.isActive ? EvaluateCurrentShiftStars() : 0;
            int targetCust = CurrentShift != null && CurrentShift.isActive
                ? CurrentShift.targetCustomers
                : GetShiftCustomerQuota(State.currentDay, State.currentChapter);
            int missedCust = CurrentShift != null && CurrentShift.isActive ? CurrentShift.customersMissed : 0;
            ShiftDifficultyMode mode = CurrentShift != null && CurrentShift.isActive
                ? CurrentShift.difficultyMode
                : State.preferredDifficultyMode;

            int bonusGold = 0;
            if (stars >= 3)
            {
                bonusGold = 60 + State.currentChapter * 20;
                State.gold += bonusGold;
                State.dayGoldEarned += bonusGold;
                State.gifts += 1;
            }
            else if (stars == 2)
            {
                bonusGold = 25 + State.currentChapter * 10;
                State.gold += bonusGold;
                State.dayGoldEarned += bonusGold;
            }
            State.totalShiftStars += stars;

            if (CurrentShift != null)
            {
                CurrentShift.isActive = false;
            }

            AdvanceToNextDayWithReport(out DayEndSummaryReport report, out summaryMessage);
            if (report != null)
            {
                report.shiftStarsEarned = stars;
                report.shiftTargetCustomers = targetCust;
                report.shiftCustomersMissed = missedCust;
                report.shiftStarBonusGold = bonusGold;
                report.shiftDifficulty = mode;
                report.newlyUnlockedFeatureNotice = BuildNewlyUnlockedNotice(prevDay, prevChapter, State.currentDay, State.currentChapter);
            }
            return report;
        }

        public bool IsFeatureUnlocked(StudioFeatureId feature)
        {
            if (State == null) return true;
            return IsFeatureUnlockedAt(feature, State.currentDay, State.currentChapter);
        }

        public static bool IsFeatureUnlockedAt(StudioFeatureId feature, int day, int chapter)
        {
            return feature switch
            {
                StudioFeatureId.Market => true,
                StudioFeatureId.Upgrades => true,
                StudioFeatureId.Grimoire => true,
                StudioFeatureId.CrownQuests => day >= 2 || chapter >= 2,
                StudioFeatureId.Garden => chapter >= 2,
                StudioFeatureId.CatFamiliar => chapter >= 2,
                StudioFeatureId.GuildContracts => chapter >= 3,
                StudioFeatureId.Expeditions => chapter >= 3,
                StudioFeatureId.TransmutationPad => chapter >= 3,
                StudioFeatureId.AgingCellar => chapter >= 4,
                StudioFeatureId.FriendsAndRelics => chapter >= 4,
                StudioFeatureId.ChapterMap => chapter >= 4,
                _ => true
            };
        }

        public static string GetFeatureUnlockRequirementText(StudioFeatureId feature, bool vi)
        {
            return feature switch
            {
                StudioFeatureId.CrownQuests => vi ? "Mở Ngày 2" : "Unlocks Day 2",
                StudioFeatureId.Garden => vi ? "Mở Chương 2" : "Unlocks Ch.2",
                StudioFeatureId.CatFamiliar => vi ? "Mở Chương 2" : "Unlocks Ch.2",
                StudioFeatureId.GuildContracts => vi ? "Mở Chương 3" : "Unlocks Ch.3",
                StudioFeatureId.Expeditions => vi ? "Mở Chương 3" : "Unlocks Ch.3",
                StudioFeatureId.TransmutationPad => vi ? "Mở Chương 3" : "Unlocks Ch.3",
                StudioFeatureId.AgingCellar => vi ? "Mở Chương 4" : "Unlocks Ch.4",
                StudioFeatureId.FriendsAndRelics => vi ? "Mở Chương 4" : "Unlocks Ch.4",
                StudioFeatureId.ChapterMap => vi ? "Mở Chương 4" : "Unlocks Ch.4",
                _ => ""
            };
        }

        private static string BuildNewlyUnlockedNotice(int prevDay, int prevChapter, int nextDay, int nextChapter)
        {
            var unlockedNames = new List<string>();
            if (!IsFeatureUnlockedAt(StudioFeatureId.CrownQuests, prevDay, prevChapter) &&
                IsFeatureUnlockedAt(StudioFeatureId.CrownQuests, nextDay, nextChapter))
            {
                unlockedNames.Add("Royal Quests");
            }
            if (!IsFeatureUnlockedAt(StudioFeatureId.Garden, prevDay, prevChapter) &&
                IsFeatureUnlockedAt(StudioFeatureId.Garden, nextDay, nextChapter))
            {
                unlockedNames.Add("Herb Garden & Cat Familiar");
            }
            if (!IsFeatureUnlockedAt(StudioFeatureId.GuildContracts, prevDay, prevChapter) &&
                IsFeatureUnlockedAt(StudioFeatureId.GuildContracts, nextDay, nextChapter))
            {
                unlockedNames.Add("Guild Contracts, Expeditions & Transmute Pad");
            }
            if (!IsFeatureUnlockedAt(StudioFeatureId.AgingCellar, prevDay, prevChapter) &&
                IsFeatureUnlockedAt(StudioFeatureId.AgingCellar, nextDay, nextChapter))
            {
                unlockedNames.Add("Aging Cellar, Friends & World Map");
            }
            return unlockedNames.Count > 0 ? $"NEW UNLOCK: {string.Join(" + ", unlockedNames)}!" : string.Empty;
        }

        public RecipeDef FindBestKnownRecipeForCustomer(ActiveCustomerOrder order)
        {
            if (order == null || State == null) return null;

            // Prefer discovered recipes of the exact requested type where the player owns both ingredients
            RecipeDef craftableKnown = GameContentDatabase.Recipes.FirstOrDefault(r =>
                r.potionType == order.requestedType &&
                IsRecipeDiscovered(r.id) &&
                GetIngredientCount(r.ingredientA) > 0 &&
                GetIngredientCount(r.ingredientB) > 0);
            if (craftableKnown != null) return craftableKnown;

            // Fallback: any discovered recipe of the requested type
            RecipeDef anyKnown = GameContentDatabase.Recipes.FirstOrDefault(r =>
                r.potionType == order.requestedType && IsRecipeDiscovered(r.id));
            if (anyKnown != null) return anyKnown;

            // Fallback: any unlocked chapter recipe matching requested type whose ingredients are owned
            return GameContentDatabase.Recipes.FirstOrDefault(r =>
                r.potionType == order.requestedType &&
                r.unlockChapter <= State.currentChapter &&
                GetIngredientCount(r.ingredientA) > 0 &&
                GetIngredientCount(r.ingredientB) > 0);
        }

        public GameSessionManager(SaveDataV1 initialState = null)
        {
            GameContentDatabase.EnsureInitialized();
            if (initialState != null)
            {
                LoadFromSaveData(initialState);
            }
            else
            {
                StartNewGame();
            }
        }

        public float GetFlowStreakMultiplier()
        {
            if (State == null || State.flowStreak <= 0) return 1f;
            return 1f + Mathf.Min(7, State.flowStreak) * 0.05f;
        }

        public DailyMarketModifierDef GetCurrentDailyModifier()
        {
            return GameContentDatabase.GetDailyModifier(State != null ? State.currentDay : 1);
        }

        public bool IsBossTrialDay()
        {
            return State != null && State.currentDay >= 5 && State.currentDay % 5 == 0;
        }

        public float GetRoyalSealSellMultiplier() => State != null ? 1f + State.royalSealsEarned * 0.05f : 1f;

        public float GetPhilosophersStoneBoostMultiplier() => State != null ? 1f + State.philosophersStoneCount * 0.25f : 1f;

        public int GetPhilosophersStoneCost()
        {
            int count = State != null ? State.philosophersStoneCount : 0;
            return 900 + count * 650;
        }

        public bool TryForgePhilosophersStone(out string message)
        {
            if (State == null)
            {
                message = "No active session.";
                return false;
            }
            if (State.currentChapter < 4 && State.currentDay < 10)
            {
                message = "Philosopher's Stone Ascension unlocks at Chapter 4 (or Day 10)!";
                return false;
            }

            int cost = GetPhilosophersStoneCost();
            if (State.gold < cost)
            {
                message = $"Need {cost} Gold to forge a 💎 Philosopher's Stone (+25% Permanent Gold & Rep)!";
                return false;
            }

            State.gold -= cost;
            State.philosophersStoneCount++;
            State.reputation += 120;
            State.researchPoints += 2;
            State.gifts += 2;
            UpdateChapterProgression();

            message = $"💎 PHILOSOPHER'S STONE #{State.philosophersStoneCount} FORGED! Permanent +{State.philosophersStoneCount * 25}% Gold/Rep, +120⭐, +2🔬 & +2🎁!";
            NotifyStateChanged(StateChangeFlags.All);
            return true;
        }

        public int GetFamiliarPerkTier()
        {
            if (State == null) return 0;
            if (State.familiarFedCount >= 10) return 3;
            if (State.familiarFedCount >= 5) return 2;
            if (State.familiarFedCount >= 2) return 1;
            return 0;
        }

        public string GetFamiliarPerkSummary()
        {
            int tier = GetFamiliarPerkTier();
            switch (tier)
            {
                case 3:
                    return "🐱 Familiar Lv.3 [Astral Whiskers]: +20% Patience, +12% Tips & +5 Brew Quality!";
                case 2:
                    return $"🐱 Familiar Lv.2 [Golden Bell]: +20% Patience & +12% Gold Tips! (Next Lv at {State.familiarFedCount}/10 treats)";
                case 1:
                    return $"🐱 Familiar Lv.1 [Purr of Calm]: +20% Customer Patience! (Next Lv at {State.familiarFedCount}/5 treats)";
                default:
                    return $"🐱 Familiar Lv.0: Feed {Mathf.Max(0, 2 - State.familiarFedCount)} more times to unlock Purr of Calm (+20% Patience)!";
            }
        }

        public int GetMasteredRecipeCount()
        {
            if (State?.bestRecipeQuality == null) return 0;
            int count = 0;
            for (int i = 0; i < State.bestRecipeQuality.Count; i++)
            {
                if (State.bestRecipeQuality[i].value >= 85) count++;
            }
            return count;
        }

        public ShopDecorThemeDef GetActiveDecorTheme()
        {
            return GameContentDatabase.GetShopDecorTheme(State != null ? State.activeDecorThemeId : "twilight_plum");
        }

        public bool TryUnlockOrEquipDecorTheme(string themeId, out string message)
        {
            var theme = GameContentDatabase.GetShopDecorTheme(themeId);
            if (theme == null)
            {
                message = "Theme not found.";
                return false;
            }

            if (State.unlockedDecorThemeIds == null)
                State.unlockedDecorThemeIds = new List<string>();

            if (!State.unlockedDecorThemeIds.Contains("twilight_plum"))
                State.unlockedDecorThemeIds.Add("twilight_plum");

            if (State.unlockedDecorThemeIds.Contains(theme.id))
            {
                State.activeDecorThemeId = theme.id;
                message = $"🎨 Applied Studio Theme: {theme.displayName}!";
                NotifyStateChanged(StateChangeFlags.All);
                return true;
            }

            if (State.reputation < theme.requiredRep)
            {
                message = $"Requires {theme.requiredRep}⭐ Reputation to unlock {theme.displayName}.";
                return false;
            }

            if (State.gold < theme.costGold)
            {
                message = $"Need {theme.costGold} Gold to unlock {theme.displayName}.";
                return false;
            }

            State.gold -= theme.costGold;
            State.unlockedDecorThemeIds.Add(theme.id);
            State.activeDecorThemeId = theme.id;
            State.reputation += 10;
            UpdateChapterProgression();
            message = $"🎨 Unlocked & Equipped {theme.displayName} (+{Mathf.RoundToInt(theme.bonusTipMultiplier * 100)}% Customer Tips & +10⭐)!";
            NotifyStateChanged(StateChangeFlags.All);
            return true;
        }

        public void EnsureGardenAndDecorInitialized(bool isFreshNewGame = false)
        {
            if (State.unlockedDecorThemeIds == null)
                State.unlockedDecorThemeIds = new List<string>();
            if (!State.unlockedDecorThemeIds.Contains("twilight_plum"))
                State.unlockedDecorThemeIds.Add("twilight_plum");
            if (string.IsNullOrEmpty(State.activeDecorThemeId))
                State.activeDecorThemeId = "twilight_plum";
            if (State.activeExpedition == null)
                State.activeExpedition = new ActiveExpeditionState();
            if (State.claimedAchievementIds == null)
                State.claimedAchievementIds = new List<string>();
            if (State.labResearchLevels == null)
                State.labResearchLevels = new List<KeyValueInt>();
            if (string.IsNullOrEmpty(State.currentWeatherId))
                State.currentWeatherId = "weather_sunny_solstice";
            if (State.resolvedEncounterIds == null)
                State.resolvedEncounterIds = new List<string>();

            if (State.customerFriendships == null)
                State.customerFriendships = new List<CustomerFriendshipState>();
            if (State.ownedFamiliarToyIds == null)
                State.ownedFamiliarToyIds = new List<string>();
            if (State.unlockedCompanionRelicIds == null)
                State.unlockedCompanionRelicIds = new List<string>();

            foreach (var c in GameContentDatabase.Customers)
            {
                if (c != null && !State.customerFriendships.Any(f => f.customerId == c.id))
                {
                    State.customerFriendships.Add(new CustomerFriendshipState
                    {
                        customerId = c.id,
                        heartLevel = 0,
                        currentXp = 0,
                        xpToNextLevel = 50,
                        unlockedRelicId = "",
                        isMaxLevel = false
                    });
                }
            }

            if (State.agingCellarSlots == null)
                State.agingCellarSlots = new List<AgingCellarSlotState>();
            for (int s = 0; s < 2; s++)
            {
                if (!State.agingCellarSlots.Any(sl => sl.slotIndex == s))
                {
                    State.agingCellarSlots.Add(new AgingCellarSlotState { slotIndex = s });
                }
            }
            State.agingCellarSlots.Sort((a, b) => a.slotIndex.CompareTo(b.slotIndex));

            if (State.gardenPlots == null)
                State.gardenPlots = new List<GardenPlotState>();

            for (int i = 0; i < 3; i++)
            {
                if (!State.gardenPlots.Any(p => p.plotIndex == i))
                {
                    State.gardenPlots.Add(new GardenPlotState
                    {
                        plotIndex = i,
                        plantedIngredientId = (isFreshNewGame && i == 0) ? "moonflower" : (isFreshNewGame && i == 1 ? "sun_rose" : ""),
                        growthProgress = (isFreshNewGame && i == 0) ? 2 : (isFreshNewGame && i == 1 ? 1 : 0),
                        isWateredToday = false,
                        bonusYield = 0
                    });
                }
            }
            State.gardenPlots.Sort((a, b) => a.plotIndex.CompareTo(b.plotIndex));
        }

        public int GetReadyGardenPlotCount()
        {
            if (State?.gardenPlots == null) return 0;
            int ready = 0;
            for (int i = 0; i < State.gardenPlots.Count; i++)
            {
                var p = State.gardenPlots[i];
                if (!string.IsNullOrEmpty(p.plantedIngredientId) && p.growthProgress >= 2)
                    ready++;
            }
            return ready;
        }

        public bool TryPlantSeedInGarden(int plotIndex, string ingredientId, out string message)
        {
            EnsureGardenAndDecorInitialized();
            var plot = State.gardenPlots.FirstOrDefault(p => p.plotIndex == plotIndex);
            if (plot == null)
            {
                message = "Invalid garden pot.";
                return false;
            }
            if (!string.IsNullOrEmpty(plot.plantedIngredientId))
            {
                message = "This window pot already has a growing plant!";
                return false;
            }

            var def = GameContentDatabase.GetIngredient(ingredientId);
            if (def == null)
            {
                message = "Choose a valid ingredient seed.";
                return false;
            }
            if (def.unlockChapter > State.currentChapter)
            {
                message = $"{def.displayName} seeds unlock in Chapter {def.unlockChapter}.";
                return false;
            }

            int seedCost = Mathf.Max(6, def.buyCost / 2);
            if (State.gold < seedCost)
            {
                message = $"Need {seedCost} Gold to plant {def.displayName} spores.";
                return false;
            }

            State.gold -= seedCost;
            plot.plantedIngredientId = def.id;
            plot.growthProgress = 0;
            plot.isWateredToday = false;
            plot.bonusYield = 0;

            message = $"🌱 Planted {def.displayName} in Window Pot #{plotIndex + 1} (-{seedCost}g)! Water it to accelerate growth!";
            NotifyStateChanged(StateChangeFlags.Currencies | StateChangeFlags.ContractsAndUpgrades);
            return true;
        }

        public bool TryWaterGardenPlot(int plotIndex, out string message)
        {
            EnsureGardenAndDecorInitialized();
            var plot = State.gardenPlots.FirstOrDefault(p => p.plotIndex == plotIndex);
            if (plot == null || string.IsNullOrEmpty(plot.plantedIngredientId))
            {
                message = "Plant a seed in this pot first!";
                return false;
            }
            if (plot.isWateredToday)
            {
                message = "Already watered with Moon-Dew today!";
                return false;
            }

            var def = GameContentDatabase.GetIngredient(plot.plantedIngredientId);
            string name = def != null ? def.displayName : plot.plantedIngredientId;

            plot.isWateredToday = true;
            plot.bonusYield += 1;
            if (plot.growthProgress < 2)
            {
                plot.growthProgress++;
            }

            message = plot.growthProgress >= 2
                ? $"💧 Watered {name} with Moon-Dew — it bloomed and is READY TO HARVEST (+1 Bonus Yield)!"
                : $"💧 Watered {name} with Moon-Dew (+1 Growth & +1 Bonus Yield)!";
            NotifyStateChanged(StateChangeFlags.ContractsAndUpgrades);
            return true;
        }

        public bool TryHarvestGardenPlot(int plotIndex, out string message)
        {
            EnsureGardenAndDecorInitialized();
            var plot = State.gardenPlots.FirstOrDefault(p => p.plotIndex == plotIndex);
            if (plot == null || string.IsNullOrEmpty(plot.plantedIngredientId))
            {
                message = "Nothing planted in this pot.";
                return false;
            }
            if (plot.growthProgress < 2)
            {
                message = "This plant is still growing — water it or advance to the next day!";
                return false;
            }

            var def = GameContentDatabase.GetIngredient(plot.plantedIngredientId);
            string name = def != null ? def.displayName : plot.plantedIngredientId;
            int bowlBonus = Mathf.Max(0, GetUpgradeLevel(UpgradeType.IngredientBowls) - 1);
            int carrotBonus = HasCompanionRelic("relic_golden_carrot") ? 1 : 0;
            int harvestYield = 3 + plot.bonusYield + (bowlBonus / 2) + carrotBonus;

            AddIngredient(plot.plantedIngredientId, harvestYield);
            State.totalHerbsHarvested += harvestYield;
            State.reputation += 4;

            plot.plantedIngredientId = "";
            plot.growthProgress = 0;
            plot.isWateredToday = false;
            plot.bonusYield = 0;

            UpdateChapterProgression();
            message = $"🌿 HARVESTED +{harvestYield} fresh {name} from Window Pot #{plotIndex + 1} (+4⭐ Rep)!";
            NotifyStateChanged(StateChangeFlags.Currencies | StateChangeFlags.Ingredients | StateChangeFlags.ContractsAndUpgrades);
            return true;
        }

        // =====================================================================
        // FORAGING EXPEDITION SYSTEM (Scouted by Bramble the Hedgehog Apprentice)
        // =====================================================================
        public bool TryStartExpedition(string zoneId, out string message)
        {
            EnsureGardenAndDecorInitialized();
            if (State.activeExpedition.isActive)
            {
                message = State.activeExpedition.isReadyToClaim
                    ? "Claim your completed Foraging Expedition chest first!"
                    : "Bramble the Scout is already out on a Foraging Expedition!";
                return false;
            }

            var zone = GameContentDatabase.GetExpeditionZone(zoneId);
            if (zone == null)
            {
                message = "Unknown expedition region.";
                return false;
            }
            if (zone.unlockChapter > State.currentChapter)
            {
                message = $"{zone.displayName} unlocks in Chapter {zone.unlockChapter}.";
                return false;
            }
            if (State.gold < zone.costGold)
            {
                message = $"Need {zone.costGold} Gold to pack supplies for {zone.displayName}.";
                return false;
            }

            State.gold -= zone.costGold;
            State.activeExpedition = new ActiveExpeditionState
            {
                zoneId = zone.id,
                currentProgress = 0,
                requiredProgress = Mathf.Max(1, zone.requiredBrews),
                isActive = true,
                isReadyToClaim = false
            };

            message = $"🧭 Dispatched Bramble the Scout to {zone.displayName} (-{zone.costGold}g)! Brew {zone.requiredBrews} potion(s) or End Day to complete!";
            NotifyStateChanged(StateChangeFlags.Currencies | StateChangeFlags.ContractsAndUpgrades);
            return true;
        }

        public void AdvanceExpeditionProgress(int steps = 1)
        {
            if (State?.activeExpedition == null || !State.activeExpedition.isActive || State.activeExpedition.isReadyToClaim)
                return;

            State.activeExpedition.currentProgress = Mathf.Min(
                State.activeExpedition.requiredProgress,
                State.activeExpedition.currentProgress + Mathf.Max(1, steps));

            if (State.activeExpedition.currentProgress >= State.activeExpedition.requiredProgress)
            {
                State.activeExpedition.isReadyToClaim = true;
            }
        }

        public bool TryClaimExpedition(out string message)
        {
            EnsureGardenAndDecorInitialized();
            if (!State.activeExpedition.isActive || !State.activeExpedition.isReadyToClaim)
            {
                message = "No completed expedition ready to claim yet.";
                return false;
            }

            var zone = GameContentDatabase.GetExpeditionZone(State.activeExpedition.zoneId);
            int totalCount = (zone.minYield + zone.maxYield) / 2 + (State.totalExpeditionsCompleted % 2);
            var gatheredSummary = new List<string>();

            for (int i = 0; i < totalCount; i++)
            {
                string pickId = zone.possibleIngredientIds[(State.currentDay + State.totalExpeditionsCompleted + i) % zone.possibleIngredientIds.Length];
                AddIngredient(pickId, 1);
                var ingDef = GameContentDatabase.GetIngredient(pickId);
                if (ingDef != null && !gatheredSummary.Contains(ingDef.displayName))
                {
                    gatheredSummary.Add(ingDef.displayName);
                }
            }

            State.reputation += zone.bonusRep;
            State.researchPoints += zone.bonusResearchPoints;
            State.totalExpeditionsCompleted++;
            State.activeExpedition.isActive = false;
            State.activeExpedition.isReadyToClaim = false;
            State.activeExpedition.currentProgress = 0;

            UpdateChapterProgression();
            string rpBonus = zone.bonusResearchPoints > 0 ? $" & +{zone.bonusResearchPoints}🔬 RP" : "";
            message = $"🎒 EXPEDITION COMPLETE ({zone.displayName}): Gathered +{totalCount} items ({string.Join(", ", gatheredSummary)}), +{zone.bonusRep}⭐{rpBonus}!";
            NotifyStateChanged(StateChangeFlags.Currencies | StateChangeFlags.Ingredients | StateChangeFlags.ContractsAndUpgrades);
            return true;
        }

        // =====================================================================
        // ALCHEMIST ACHIEVEMENTS & HONORIFIC TITLES (8 MILESTONES)
        // =====================================================================
        public bool IsAchievementUnlocked(string achId)
        {
            if (State == null) return false;
            switch (achId)
            {
                case "ach_first_sparkle": return State.totalPotionsBrewed >= 3;
                case "ach_recipe_scholar": return State.discoveredRecipeIds.Count >= 6;
                case "ach_greenhouse_botanist": return State.totalHerbsHarvested >= 6;
                case "ach_cat_whisperer": return State.familiarFedCount >= 5;
                case "ach_flow_virtuoso": return State.bestFlowStreak >= 3;
                case "ach_transmute_savant": return State.totalTransmutations >= 2;
                case "ach_royal_merchant": return State.totalCustomersServed >= 8;
                case "ach_grandmaster_alchemist": return State.discoveredRecipeIds.Count >= 14 && GetMasteredRecipeCount() >= 5;
                default: return false;
            }
        }

        public bool IsAchievementClaimed(string achId)
        {
            return State?.claimedAchievementIds != null && State.claimedAchievementIds.Contains(achId);
        }

        public bool TryClaimAchievement(string achId, out string message)
        {
            EnsureGardenAndDecorInitialized();
            var def = GameContentDatabase.Achievements.FirstOrDefault(a => a.id == achId);
            if (def == null)
            {
                message = "Achievement not found.";
                return false;
            }
            if (IsAchievementClaimed(achId))
            {
                message = "Already claimed this milestone!";
                return false;
            }
            if (!IsAchievementUnlocked(achId))
            {
                message = $"Locked: {def.description}";
                return false;
            }

            State.claimedAchievementIds.Add(achId);
            State.gold += def.rewardGold;
            State.dayGoldEarned += def.rewardGold;
            State.reputation += def.rewardRep;
            State.researchPoints += def.rewardResearchPoints;
            State.gifts += def.rewardGifts;
            UpdateChapterProgression();

            message = $"🏅 MILESTONE UNLOCKED [{def.honorificTitle}]: +{def.rewardGold}g, +{def.rewardRep}⭐" +
                      (def.rewardResearchPoints > 0 ? $", +{def.rewardResearchPoints}🔬" : "") +
                      (def.rewardGifts > 0 ? $", +{def.rewardGifts}🎁" : "") + "!";
            NotifyStateChanged(StateChangeFlags.Currencies | StateChangeFlags.ContractsAndUpgrades);
            return true;
        }

        public string GetCurrentAlchemistHonorificTitle()
        {
            if (State?.claimedAchievementIds == null || State.claimedAchievementIds.Count == 0)
                return "Novice Alchemist";

            for (int i = GameContentDatabase.Achievements.Count - 1; i >= 0; i--)
            {
                var ach = GameContentDatabase.Achievements[i];
                if (State.claimedAchievementIds.Contains(ach.id))
                    return ach.honorificTitle;
            }
            return "Novice Alchemist";
        }

        // =====================================================================
        // MASTERED RECIPE QUICK-BREW (Cozy Mid/Late-Game Convenience)
        // =====================================================================
        public bool CanQuickBrewFormula(string ingA, string ingB, out RecipeDef matchedRecipe)
        {
            matchedRecipe = GameContentDatabase.FindMatchingRecipe(ingA, ingB);
            if (matchedRecipe == null || State == null) return false;
            string recId = matchedRecipe.id;
            if (!State.discoveredRecipeIds.Contains(recId)) return false;

            var best = State.bestRecipeQuality.FirstOrDefault(k => k.key == recId);
            bool hasHighRecord = best != null && best.value >= 75;
            bool hasUpgradedCauldron = GetUpgradeLevel(UpgradeType.Cauldron) >= 2;
            return hasHighRecord || hasUpgradedCauldron;
        }

        public CraftedPotion TryQuickBrewFormula(string ingA, string ingB, out string brewFeedback)
        {
            if (!CanQuickBrewFormula(ingA, ingB, out _))
            {
                brewFeedback = "Discover and brew this formula manually first (or upgrade Cauldron to Lv.2) to unlock ⚡ Quick-Brew!";
                return null;
            }
            // Simulate 3 reliable Sparkle-edge strikes (0.64f, 0.70f, 0.66f) for Quick-Brew
            return CompleteBrew(ingA, ingB, new List<float> { 0.64f, 0.70f, 0.66f }, out brewFeedback);
        }

        // =====================================================================
        // ARCANE RESEARCH LAB TECH TREE (4 Permanent Laboratory Breakthroughs)
        // =====================================================================
        public int GetLabResearchLevel(string nodeId)
        {
            if (State?.labResearchLevels == null) return 0;
            for (int i = 0; i < State.labResearchLevels.Count; i++)
            {
                if (State.labResearchLevels[i].key == nodeId)
                    return Mathf.Max(0, State.labResearchLevels[i].value);
            }
            return 0;
        }

        public bool TryUpgradeLabResearch(string nodeId, out string message)
        {
            EnsureGardenAndDecorInitialized();
            var def = GameContentDatabase.LabResearchNodes.FirstOrDefault(n => n.id == nodeId);
            if (def == null)
            {
                message = "Lab research node not found.";
                return false;
            }

            int curLv = GetLabResearchLevel(nodeId);
            if (curLv >= def.maxLevel)
            {
                message = $"{def.title} is already at Max Level ({def.maxLevel})!";
                return false;
            }

            if (State.researchPoints < def.costResearchPoints)
            {
                message = $"Need {def.costResearchPoints}🔬 Research Point(s) to unlock {def.title} Lv.{curLv + 1}.";
                return false;
            }

            State.researchPoints -= def.costResearchPoints;
            var existing = State.labResearchLevels.FirstOrDefault(k => k.key == nodeId);
            if (existing != null) existing.value = curLv + 1;
            else State.labResearchLevels.Add(new KeyValueInt(nodeId, curLv + 1));

            State.reputation += 8;
            UpdateChapterProgression();
            message = $"🔬 LAB BREAKTHROUGH: {def.title} upgraded to Lv.{curLv + 1}/{def.maxLevel} (+8⭐)!";
            NotifyStateChanged(StateChangeFlags.Currencies | StateChangeFlags.ContractsAndUpgrades);
            return true;
        }

        // =====================================================================
        // DAILY WEATHER FORECAST SYSTEM (Dự Báo Khí Tượng & Tinh Tú Cổ Đại)
        // =====================================================================
        public DailyWeatherDef GetCurrentWeather()
        {
            EnsureGardenAndDecorInitialized();
            if (State == null || string.IsNullOrEmpty(State.currentWeatherId))
                return GameContentDatabase.Weathers[0];
            return GameContentDatabase.GetWeather(State.currentWeatherId);
        }

        // =====================================================================
        // POTION AGING & MATURATION CELLAR (Hầm Ủ Dược Phẩm Thượng Hạng)
        // =====================================================================
        public bool TryDepositPotionInAgingCellar(int slotIndex, CraftedPotion potion, int targetDays, out string message)
        {
            EnsureGardenAndDecorInitialized();
            if (slotIndex < 0 || slotIndex >= State.agingCellarSlots.Count)
            {
                message = "Invalid cellar barrel slot.";
                return false;
            }
            if (potion == null || !State.potionInventory.Contains(potion))
            {
                message = "Select a valid potion from your shelf to place into the oak maturation barrel.";
                return false;
            }
            var slot = State.agingCellarSlots[slotIndex];
            if (slot.potion != null)
            {
                message = "This oak barrel is already occupied!";
                return false;
            }

            State.potionInventory.Remove(potion);
            slot.potion = potion;
            slot.daysAged = 0;
            slot.targetDays = Mathf.Clamp(targetDays, 1, 2);
            slot.isReady = false;

            string tierDesc = slot.targetDays == 1 ? "Vintage (+12Q, +40% Gold)" : "Ancient Reserve (+24Q, +100% Gold)";
            message = $"Placed {potion.displayName} into Oak Barrel #{slotIndex + 1} for {slot.targetDays} day(s) to age into {tierDesc}!";
            NotifyStateChanged(StateChangeFlags.PotionShelf | StateChangeFlags.Ingredients);
            return true;
        }

        public bool TryWithdrawAgedPotionFromCellar(int slotIndex, out CraftedPotion agedPotion, out string message)
        {
            EnsureGardenAndDecorInitialized();
            agedPotion = null;
            if (slotIndex < 0 || slotIndex >= State.agingCellarSlots.Count)
            {
                message = "Invalid cellar barrel slot.";
                return false;
            }
            var slot = State.agingCellarSlots[slotIndex];
            if (slot.potion == null)
            {
                message = "This barrel is currently empty.";
                return false;
            }
            if (!slot.isReady)
            {
                int left = Mathf.Max(1, slot.targetDays - slot.daysAged);
                message = $"Still maturing! Requires {left} more day(s) to finish aging.";
                return false;
            }

            agedPotion = slot.potion;
            int qualityBoost = slot.targetDays >= 2 ? 24 : 12;
            float valMult = slot.targetDays >= 2 ? 2.0f : 1.4f;

            agedPotion.qualityScore = Mathf.Clamp(agedPotion.qualityScore + qualityBoost, 0, 100);
            agedPotion.qualityTier = CraftingSystem.GetQualityTier(agedPotion.qualityScore);
            agedPotion.starRating = CraftingSystem.GetStarRating(agedPotion.qualityScore);
            agedPotion.sellValue = Mathf.RoundToInt(agedPotion.sellValue * valMult);

            string prefix = slot.targetDays >= 2 ? "Ancient Reserve" : "Vintage";
            if (!agedPotion.displayName.StartsWith(prefix))
            {
                agedPotion.displayName = $"{prefix} {agedPotion.displayName}";
            }

            State.potionInventory.Add(agedPotion);
            slot.potion = null;
            slot.daysAged = 0;
            slot.isReady = false;
            State.totalAgedPotionsHarvested++;

            message = $"Unsealed barrel! Retrieved {agedPotion.displayName} (Quality {agedPotion.qualityScore}, Value {agedPotion.sellValue}g)!";
            NotifyStateChanged(StateChangeFlags.PotionShelf | StateChangeFlags.Ingredients);
            return true;
        }

        public int GetReadyAgedPotionCount()
        {
            if (State?.agingCellarSlots == null) return 0;
            int ready = 0;
            for (int i = 0; i < State.agingCellarSlots.Count; i++)
            {
                if (State.agingCellarSlots[i].potion != null && State.agingCellarSlots[i].isReady)
                    ready++;
            }
            return ready;
        }

        // =====================================================================
        // TRAVELING STORY ENCOUNTERS (Sự Kiện Khách Quý & Du Mục)
        // =====================================================================
        public StoryEncounterDef GetActiveStoryEncounter()
        {
            if (State?.activeEncounter == null || State.activeEncounter.isResolved) return null;
            return GameContentDatabase.GetEncounter(State.activeEncounter.encounterId);
        }

        public bool TryResolveStoryEncounter(bool chooseOptionA, out string message)
        {
            EnsureGardenAndDecorInitialized();
            var enc = GetActiveStoryEncounter();
            if (enc == null)
            {
                message = "No active visitor or story event today.";
                return false;
            }

            if (chooseOptionA)
            {
                if (enc.id == "enc_wandering_merchant")
                {
                    if (State.gold < 50)
                    {
                        message = "Need 50 Gold to purchase Jasper's botanical seed pack!";
                        return false;
                    }
                    State.gold -= 50;
                    AddIngredient("sun_rose", 1);
                    AddIngredient("moonflower", 1);
                    AddIngredient("star_opal", 1);
                    message = "Purchased Jasper's Traveler Pack (+1 Sun Rose, +1 Moonflower, +1 Star Opal)!";
                }
                else if (enc.id == "enc_royal_envoy")
                {
                    var highQPot = State.potionInventory.FirstOrDefault(p => p.qualityScore >= 70);
                    if (highQPot == null)
                    {
                        message = "Need at least one high quality potion (Q70+) in inventory to fulfill the Imperial Decree!";
                        return false;
                    }
                    State.potionInventory.Remove(highQPot);
                    State.gold += 350;
                    State.reputation += 60;
                    State.royalSealsEarned++;
                    message = $"Imperial Decree fulfilled! Received +350g, +60⭐ Rep & Royal Seal #{State.royalSealsEarned}!";
                }
                else if (enc.id == "enc_injured_sprite")
                {
                    var healPot = State.potionInventory.FirstOrDefault(p => p.potionType == PotionType.Healing);
                    if (healPot == null)
                    {
                        message = "Need a Healing potion to soothe the woodland sprite's wing!";
                        return false;
                    }
                    State.potionInventory.Remove(healPot);
                    State.reputation += 60;
                    State.gifts += 1;
                    AddIngredient("sun_rose", 1);
                    AddIngredient("blue_mint", 1);
                    message = "The sprite's wing healed brilliantly! She blessed you with +60⭐, +1🎁 Gift & 2 Rare Seeds!";
                }
                else if (enc.id == "enc_potion_critic")
                {
                    var bestPot = State.potionInventory.OrderByDescending(p => p.qualityScore).FirstOrDefault();
                    if (bestPot == null || bestPot.qualityScore < 70)
                    {
                        message = "Need a Good or Masterwork potion (Q70+) to present to Madame Whisker!";
                        return false;
                    }
                    State.potionInventory.Remove(bestPot);
                    State.reputation += 80;
                    State.researchPoints += 2;
                    message = $"Madame Whisker was enthralled! Conclave Award granted: +80⭐ Rep & +2🔬 Research Points!";
                }
                else
                {
                    message = "Event resolved successfully.";
                }
            }
            else
            {
                if (enc.id == "enc_injured_sprite")
                {
                    if (State.gold >= 10)
                    {
                        State.gold -= 10;
                        State.reputation += 20;
                        message = "Offered warm goat's milk and a soft wool bandage (-10g, +20⭐ Rep).";
                    }
                    else
                    {
                        message = "Offered comfort and warm shelter (+5⭐ Rep).";
                        State.reputation += 5;
                    }
                }
                else
                {
                    message = "Politely declined the request with mutual respect.";
                }
            }

            State.activeEncounter.isResolved = true;
            if (!State.resolvedEncounterIds.Contains(enc.id))
            {
                State.resolvedEncounterIds.Add(enc.id);
            }
            State.totalStoryEncountersResolved++;

            NotifyStateChanged(StateChangeFlags.All);
            return true;
        }

        // =====================================================================
        // CUSTOMER FRIENDSHIP & COMPANION RELICS (Hệ Thống Tình Bạn & Cấp Độ Trái Tim)
        // =====================================================================
        public CustomerFriendshipState GetCustomerFriendship(string customerId)
        {
            EnsureGardenAndDecorInitialized();
            return State.customerFriendships.FirstOrDefault(f => f.customerId == customerId);
        }

        public bool HasCompanionRelic(string relicId)
        {
            return State?.unlockedCompanionRelicIds != null && State.unlockedCompanionRelicIds.Contains(relicId);
        }

        public bool AddCustomerFriendshipXp(string customerId, int xpAmount, out bool leveledUp, out string perkNotice)
        {
            EnsureGardenAndDecorInitialized();
            leveledUp = false;
            perkNotice = string.Empty;
            var f = GetCustomerFriendship(customerId);
            if (f == null || f.isMaxLevel) return false;

            f.currentXp += xpAmount;
            f.totalOrdersFulfilled++;

            int[] thresholds = new int[] { 50, 100, 175, 275, 400 };

            while (f.heartLevel < 5 && f.currentXp >= f.xpToNextLevel)
            {
                f.currentXp -= f.xpToNextLevel;
                f.heartLevel++;
                leveledUp = true;
                State.totalHeartLevelUps++;

                var custDef = GameContentDatabase.GetCustomer(customerId);
                string cname = custDef != null ? custDef.displayName : customerId;

                if (f.heartLevel >= 5)
                {
                    f.isMaxLevel = true;
                    f.xpToNextLevel = 999;
                    var relic = GameContentDatabase.GetCompanionRelicForCustomer(customerId);
                    if (relic != null)
                    {
                        f.unlockedRelicId = relic.id;
                        if (!State.unlockedCompanionRelicIds.Contains(relic.id))
                        {
                            State.unlockedCompanionRelicIds.Add(relic.id);
                        }
                        perkNotice = $"💖 MAX FRIENDSHIP (Heart 5) with {cname}! Unlocked Legendary Relic: {relic.displayName} ({relic.permanentPassiveVi})!";
                    }
                    else
                    {
                        perkNotice = $"💖 MAX FRIENDSHIP (Heart 5) with {cname}!";
                    }
                }
                else
                {
                    f.xpToNextLevel = thresholds[Mathf.Min(f.heartLevel, thresholds.Length - 1)];
                    perkNotice = $"❤️ Friendship with {cname} reached Heart {f.heartLevel}/5 (+Bonus Tips & Daily Patron Perks)!";
                }
            }

            NotifyStateChanged(StateChangeFlags.CustomerOrders);
            return true;
        }

        // =====================================================================
        // FAMILIAR TOYS & WARDROBE (Tủ Đồ & Phụ Kiện Cho Mèo Cưng)
        // =====================================================================
        public bool TryBuyFamiliarToy(string toyId, out string message)
        {
            EnsureGardenAndDecorInitialized();
            var toy = GameContentDatabase.GetFamiliarToy(toyId);
            if (toy == null)
            {
                message = "Unknown accessory.";
                return false;
            }
            if (State.ownedFamiliarToyIds.Contains(toyId))
            {
                message = $"{toy.displayName} is already in your Toy Chest!";
                return false;
            }
            if (State.gold < toy.costGold || State.gifts < toy.costGifts)
            {
                message = $"Requires {toy.costGold}g and {toy.costGifts}🎁 Familiar Treats!";
                return false;
            }

            State.gold -= toy.costGold;
            State.gifts -= toy.costGifts;
            State.ownedFamiliarToyIds.Add(toyId);
            if (string.IsNullOrEmpty(State.equippedFamiliarToyId))
            {
                State.equippedFamiliarToyId = toyId;
            }

            message = $"🎀 Bought {toy.displayName}! Equipped to your Familiar Cat ({toy.perkDescriptionVi})!";
            NotifyStateChanged(StateChangeFlags.Currencies | StateChangeFlags.ContractsAndUpgrades);
            return true;
        }

        public bool TryEquipFamiliarToy(string toyId, out string message)
        {
            EnsureGardenAndDecorInitialized();
            if (string.IsNullOrEmpty(toyId))
            {
                State.equippedFamiliarToyId = "";
                message = "Unequipped familiar accessory.";
                NotifyStateChanged(StateChangeFlags.ContractsAndUpgrades);
                return true;
            }

            var toy = GameContentDatabase.GetFamiliarToy(toyId);
            if (toy == null || !State.ownedFamiliarToyIds.Contains(toyId))
            {
                message = "You do not own this accessory.";
                return false;
            }

            State.equippedFamiliarToyId = toyId;
            message = $"Equipped {toy.displayName} ({toy.perkDescriptionVi})!";
            NotifyStateChanged(StateChangeFlags.ContractsAndUpgrades);
            return true;
        }

        public FamiliarToyDef GetEquippedFamiliarToy()
        {
            if (string.IsNullOrEmpty(State?.equippedFamiliarToyId)) return null;
            return GameContentDatabase.GetFamiliarToy(State.equippedFamiliarToyId);
        }

        public bool TryHaggleCustomerOrder(ActiveCustomerOrder order, out string message)
        {
            if (order == null || !ActiveOrders.Contains(order))
            {
                message = "No active customer order to haggle.";
                return false;
            }
            if (order.isHaggled)
            {
                message = "Already negotiated a higher price with this visitor!";
                return false;
            }

            bool hasCharmPotion = State.potionInventory.Any(p => p.potionType == PotionType.CharmLuck);
            if (State.reputation < 20 && !hasCharmPotion)
            {
                message = "Need 20⭐ Reputation or a Charm/Luck potion on your shelf to Haggle (+25% Gold)!";
                return false;
            }

            order.isHaggled = true;
            float haggleRate = HasCompanionRelic("relic_gilded_abacus") ? 1.35f : 1.25f;
            order.offeredGold = Mathf.RoundToInt(order.offeredGold * haggleRate);
            message = $"💬 Charming Negotiation! Visitor agreed to pay higher (~{order.offeredGold}g)!";
            NotifyStateChanged(StateChangeFlags.CustomerOrders);
            return true;
        }

        public bool AdvanceTutorialStepIfMatched(int expectedStep, out string bonusMessage)
        {
            bonusMessage = string.Empty;
            if (State == null || State.tutorialStep != expectedStep) return false;

            State.tutorialStep = expectedStep + 1;
            if (State.tutorialStep >= 3)
            {
                State.gold += 50;
                State.dayGoldEarned += 50;
                State.researchPoints += 1;
                bonusMessage = " [🎉 Apprentice Tutorial Complete: +50g & +1🔬 Research!]";
            }
            NotifyStateChanged(StateChangeFlags.Currencies);
            return true;
        }

        /// <summary>
        /// Interactive Arcane Transmutation Pad mechanic (Right side of the Alchemy Table):
        /// - If 2+ potions are on the shelf: Fuses the 2 lowest-quality potions into 1 Empowered Potion (+18 Quality, +40% Value, +1🔬).
        /// - If 1 potion is on the shelf: Starlight-enchants it using 1 Crystal or 25 Gold (+14 Quality, +25% Value).
        /// </summary>
        public bool TryTransmuteOrEnchantOnPad(out string message)
        {
            if (State.potionInventory == null || State.potionInventory.Count == 0)
            {
                message = "Place at least 1 brewed potion on the shelf to Enchant or Fuse on the Transmutation Pad!";
                return false;
            }

            if (State.potionInventory.Count >= 2)
            {
                var sorted = State.potionInventory.OrderBy(p => p.qualityScore).ToList();
                CraftedPotion first = sorted[0];
                CraftedPotion second = sorted[1];

                State.potionInventory.Remove(first);
                State.potionInventory.Remove(second);

                int fusedQuality = Mathf.Clamp(Mathf.Max(first.qualityScore, second.qualityScore) + 18, 0, 100);
                QualityTier fusedTier = CraftingSystem.GetQualityTier(fusedQuality);
                int fusedValue = Mathf.RoundToInt(Mathf.Max(first.sellValue, second.sellValue) * 1.40f);

                CraftedPotion survivor = second.sellValue >= first.sellValue ? second : first;
                survivor.qualityScore = fusedQuality;
                survivor.qualityTier = fusedTier;
                survivor.starRating = CraftingSystem.GetStarRating(fusedQuality);
                survivor.sellValue = fusedValue;
                if (!survivor.displayName.StartsWith("✦ "))
                {
                    survivor.displayName = "✦ " + survivor.displayName;
                }

                State.potionInventory.Add(survivor);
                State.totalTransmutations++;
                State.reputation += 8;
                State.researchPoints += 1;
                IncrementQualityObjectives(fusedQuality);
                UpdateChapterProgression();

                message = $"🔮 ARCANE FUSION! Fused 2 potions into {survivor.displayName} ({fusedTier} {fusedQuality}/100, Worth {fusedValue}g) +1🔬 & +8⭐!";
                NotifyStateChanged(StateChangeFlags.Currencies | StateChangeFlags.PotionShelf | StateChangeFlags.CustomerOrders | StateChangeFlags.Objectives);
                return true;
            }
            else
            {
                CraftedPotion target = State.potionInventory[0];
                if (target.qualityScore >= 100)
                {
                    message = $"{target.displayName} is already at 100/100 Perfect resonance!";
                    return false;
                }

                if (GetIngredientCount("crystal_dust") > 0)
                {
                    AddIngredient("crystal_dust", -1);
                }
                else if (State.gold >= 25)
                {
                    State.gold -= 25;
                }
                else
                {
                    message = "Need 1 Amethyst Prism or 25 Gold to Starlight-Enchant a potion on the Pad.";
                    return false;
                }

                target.qualityScore = Mathf.Clamp(target.qualityScore + 14, 0, 100);
                target.qualityTier = CraftingSystem.GetQualityTier(target.qualityScore);
                target.starRating = CraftingSystem.GetStarRating(target.qualityScore);
                target.sellValue = Mathf.RoundToInt(target.sellValue * 1.25f);
                if (!target.displayName.StartsWith("✦ "))
                {
                    target.displayName = "✦ " + target.displayName;
                }

                State.totalTransmutations++;
                State.reputation += 5;
                IncrementQualityObjectives(target.qualityScore);
                UpdateChapterProgression();

                message = $"✨ STARLIGHT ENCHANT! Boosted {target.displayName} to {target.qualityTier} ({target.qualityScore}/100, {target.sellValue}g)!";
                NotifyStateChanged(StateChangeFlags.Currencies | StateChangeFlags.Ingredients | StateChangeFlags.PotionShelf | StateChangeFlags.CustomerOrders | StateChangeFlags.Objectives);
                return true;
            }
        }

        public void StartNewGame()
        {
            State = new SaveDataV1
            {
                version = 1,
                currentDay = 1,
                currentChapter = 1,
                gold = 150,
                reputation = 15,
                gifts = 3,
                researchPoints = 0,
                familiarFedCount = 0
            };

            // Starter ingredients across all 3 bowls
            SetIngredientCount("sun_rose", 4);
            SetIngredientCount("moonflower", 4);
            SetIngredientCount("blue_mint", 4);
            SetIngredientCount("pink_pouch", 3);
            SetIngredientCount("fire_mushroom", 3);
            SetIngredientCount("skull_charm", 2);
            SetIngredientCount("crystal_dust", 3);

            // Starter known recipes (including Rose + Pink Pouch from Reference Image 1)
            State.discoveredRecipeIds.Add("rose_charm_elixir");
            State.discoveredRecipeIds.Add("moon_healing_draught");

            // Initialize all 5 upgrades at level 1
            foreach (UpgradeType upg in Enum.GetValues(typeof(UpgradeType)))
            {
                SetUpgradeLevel(upg, 1);
            }

            // Initialize all 5 guild contracts
            foreach (var c in GameContentDatabase.Contracts)
            {
                State.contractStates.Add(new ContractRuntimeState
                {
                    contractId = c.id,
                    deliveredCount = 0,
                    totalQualityAccumulated = 0,
                    isCompleted = false
                });
            }

            CurrentShift = new ActiveShiftState();
            EnsureGardenAndDecorInitialized(true);
            RefillActiveObjectives();
            SpawnCustomerOrdersIfNeeded();
            NotifyStateChanged();
        }

        public void LoadFromSaveData(SaveDataV1 data)
        {
            CurrentShift = new ActiveShiftState();
            State = data ?? new SaveDataV1();
            if (State.ingredientInventory == null) State.ingredientInventory = new List<KeyValueInt>();
            if (State.potionInventory == null) State.potionInventory = new List<CraftedPotion>();
            if (State.discoveredRecipeIds == null) State.discoveredRecipeIds = new List<string>();
            if (State.bestRecipeQuality == null) State.bestRecipeQuality = new List<KeyValueInt>();
            if (State.upgradeLevels == null) State.upgradeLevels = new List<KeyValueInt>();
            if (State.customerAffinity == null) State.customerAffinity = new List<KeyValueInt>();
            if (State.activeObjectives == null) State.activeObjectives = new List<ObjectiveRuntimeState>();
            if (State.completedObjectiveHistory == null) State.completedObjectiveHistory = new List<string>();
            if (State.contractStates == null) State.contractStates = new List<ContractRuntimeState>();
            EnsureGardenAndDecorInitialized(false);

            foreach (UpgradeType upg in Enum.GetValues(typeof(UpgradeType)))
            {
                if (GetUpgradeLevel(upg) < 1) SetUpgradeLevel(upg, 1);
            }

            foreach (var c in GameContentDatabase.Contracts)
            {
                if (!State.contractStates.Any(cs => cs.contractId == c.id))
                {
                    State.contractStates.Add(new ContractRuntimeState
                    {
                        contractId = c.id,
                        deliveredCount = 0,
                        totalQualityAccumulated = 0,
                        isCompleted = false
                    });
                }
            }

            RefillActiveObjectives();
            EnsureNoSoftlock(out _);
            SpawnCustomerOrdersIfNeeded();
            NotifyStateChanged();
        }

        public int GetIngredientCount(string ingredientId)
        {
            var entry = State.ingredientInventory.FirstOrDefault(k => k.key == ingredientId);
            return entry != null ? Mathf.Max(0, entry.value) : 0;
        }

        public void SetIngredientCount(string ingredientId, int count)
        {
            var entry = State.ingredientInventory.FirstOrDefault(k => k.key == ingredientId);
            if (entry != null)
            {
                entry.value = Mathf.Max(0, count);
            }
            else
            {
                State.ingredientInventory.Add(new KeyValueInt(ingredientId, Mathf.Max(0, count)));
            }
        }

        public void AddIngredient(string ingredientId, int delta)
        {
            int current = GetIngredientCount(ingredientId);
            SetIngredientCount(ingredientId, Mathf.Max(0, current + delta));
            NotifyStateChanged();
        }

        public int GetTotalIngredientCount()
        {
            int sum = 0;
            foreach (var item in State.ingredientInventory)
            {
                sum += Mathf.Max(0, item.value);
            }
            return sum;
        }

        public int GetCategoryTotalCount(IngredientCategory category)
        {
            if (State == null) return 0;
            int total = 0;
            foreach (var ing in GameContentDatabase.Ingredients)
            {
                if (ing.category == category)
                {
                    total += GetIngredientCount(ing.id);
                }
            }
            return total;
        }

        public bool IsRecipeDiscovered(string recipeId)
        {
            return State != null && State.discoveredRecipeIds != null && State.discoveredRecipeIds.Contains(recipeId);
        }

        public int GetBestRecipeQuality(string recipeId)
        {
            if (State?.bestRecipeQuality == null) return 0;
            var kv = State.bestRecipeQuality.FirstOrDefault(k => k.key == recipeId);
            return kv != null ? kv.value : 0;
        }

        public int GetUpgradeLevel(UpgradeType type)
        {
            string key = type.ToString();
            var entry = State.upgradeLevels.FirstOrDefault(k => k.key == key);
            return entry != null ? Mathf.Clamp(entry.value, 1, 10) : 1;
        }

        public void SetUpgradeLevel(UpgradeType type, int level)
        {
            string key = type.ToString();
            var entry = State.upgradeLevels.FirstOrDefault(k => k.key == key);
            if (entry != null)
            {
                entry.value = Mathf.Clamp(level, 1, 10);
            }
            else
            {
                State.upgradeLevels.Add(new KeyValueInt(key, Mathf.Clamp(level, 1, 10)));
            }
        }

        public int GetEffectiveIngredientBuyCost(string ingredientId)
        {
            var def = GameContentDatabase.GetIngredient(ingredientId);
            if (def == null) return 20;
            int bowlLevel = GetUpgradeLevel(UpgradeType.IngredientBowls);
            float discount = 1f - Mathf.Max(0, bowlLevel - 1) * 0.10f;
            if (HasCompanionRelic("relic_gilded_abacus")) discount -= 0.12f;
            discount = Mathf.Clamp(discount, 0.40f, 1.0f);
            return Mathf.Max(5, Mathf.RoundToInt(def.buyCost * discount));
        }

        public bool TryBuyIngredient(string ingredientId, int quantity, out string message)
        {
            var def = GameContentDatabase.GetIngredient(ingredientId);
            if (def == null)
            {
                message = "Unknown ingredient.";
                return false;
            }
            if (def.unlockChapter > State.currentChapter)
            {
                message = $"Unlocks in Chapter {def.unlockChapter}.";
                return false;
            }

            // Clamp once so the price charged, the amount added and the message always agree
            // (previously quantity <= 0 charged for 1 unit but added 0 / a negative amount).
            quantity = Mathf.Max(1, quantity);
            int unitCost = GetEffectiveIngredientBuyCost(ingredientId);
            int totalCost = unitCost * quantity;
            if (State.gold < totalCost)
            {
                message = $"Need {totalCost} Gold to restock {def.displayName}.";
                return false;
            }

            State.gold -= totalCost;
            AddIngredient(ingredientId, quantity);
            message = $"Purchased +{quantity} {def.displayName} (-{totalCost}g).";
            NotifyStateChanged();
            return true;
        }

        /// <summary>
        /// Softlock prevention: if the player is low on ingredients, has no potions to sell,
        /// and lacks gold to buy a pair of herbs, Pip the Rabbit gifts a free Forage Basket.
        /// </summary>
        public bool EnsureNoSoftlock(out string recoveryMessage)
        {
            int totalIngredients = GetTotalIngredientCount();
            int cheapestPairCost = GetEffectiveIngredientBuyCost("blue_mint") + GetEffectiveIngredientBuyCost("moonflower");

            if (totalIngredients < 2 && State.potionInventory.Count == 0 && State.gold < cheapestPairCost)
            {
                AddIngredient("moonflower", 2);
                AddIngredient("blue_mint", 2);
                AddIngredient("sun_rose", 1);
                recoveryMessage = "Pip the Gardener brought you a free basket of fresh herbs (+2 Moonflower, +2 Blue Mint, +1 Mystic Rose)!";
                NotifyStateChanged();
                return true;
            }

            recoveryMessage = string.Empty;
            return false;
        }

        public bool CanBrew(string ingA, string ingB, out string reason)
        {
            if (string.IsNullOrEmpty(ingA) || string.IsNullOrEmpty(ingB))
            {
                reason = "Select 2 ingredients from the bowls first.";
                return false;
            }

            if (ingA == ingB)
            {
                if (GetIngredientCount(ingA) < 2)
                {
                    reason = "You need at least 2 of the same ingredient to double-brew.";
                    return false;
                }
            }
            else
            {
                if (GetIngredientCount(ingA) < 1 || GetIngredientCount(ingB) < 1)
                {
                    reason = "Not enough of the selected ingredients in your bowls.";
                    return false;
                }
            }

            reason = string.Empty;
            return true;
        }

        public CraftedPotion CompleteBrew(string ingA, string ingB, IList<float> normalizedStrikes, out string brewFeedback)
        {
            if (!CanBrew(ingA, ingB, out brewFeedback))
            {
                return null;
            }

            // Consume ingredients
            AddIngredient(ingA, -1);
            AddIngredient(ingB, -1);

            // Convert bestRecipeQuality list to dictionary for lookup
            var bestDict = new Dictionary<string, int>();
            foreach (var kv in State.bestRecipeQuality)
            {
                bestDict[kv.key] = kv.value;
            }

            CraftedPotion crafted = CraftingSystem.CreateCraftedPotion(
                ingA,
                ingB,
                normalizedStrikes,
                GetUpgradeLevel(UpgradeType.Cauldron),
                GetUpgradeLevel(UpgradeType.StirringSpoon),
                GetUpgradeLevel(UpgradeType.GrimoireStand),
                State.currentChapter,
                State.discoveredRecipeIds,
                bestDict);

            // Sync bestRecipeQuality back
            State.bestRecipeQuality.Clear();
            foreach (var kvp in bestDict)
            {
                State.bestRecipeQuality.Add(new KeyValueInt(kvp.Key, kvp.Value));
            }

            // Apply Cat Familiar Lv.3 [Astral Whiskers], Lab Research, Weather & Grandmaster Recipe Mastery bonuses
            int stabilizerLv = GetLabResearchLevel("res_thermal_stabilizer");
            var weather = GetCurrentWeather();
            int weatherQual = weather != null ? weather.qualityBonusPoints : 0;
            int bonusQual = (GetFamiliarPerkTier() >= 3 ? 5 : 0) + stabilizerLv * 4 + weatherQual;
            if (bonusQual > 0)
            {
                crafted.qualityScore = Mathf.Clamp(crafted.qualityScore + bonusQual, 0, 100);
                crafted.qualityTier = CraftingSystem.GetQualityTier(crafted.qualityScore);
                crafted.starRating = CraftingSystem.GetStarRating(crafted.qualityScore);
            }

            int appraisalLv = GetLabResearchLevel("res_royal_appraisal");
            int masteredCount = GetMasteredRecipeCount();
            float sealBonus = State.royalSealsEarned * 0.05f;
            float stoneBonus = State.philosophersStoneCount * 0.25f;
            float weatherSellBonus = weather != null ? weather.potionSellBonusPercent * 0.01f : 0f;
            float valueMult = 1f + masteredCount * 0.015f + appraisalLv * 0.12f + sealBonus + stoneBonus + weatherSellBonus;
            if (valueMult > 1.001f)
            {
                crafted.sellValue = Mathf.RoundToInt(crafted.sellValue * valueMult);
            }

            int distillationLv = GetLabResearchLevel("res_astral_distillation");
            if (distillationLv > 0 && crafted.qualityScore >= 85)
            {
                int bonusG = distillationLv * 20;
                State.gold += bonusG;
                State.dayGoldEarned += bonusG;
            }

            int cloningLv = GetLabResearchLevel("res_botanical_cloning");
            if (cloningLv > 0 && (State.totalPotionsBrewed + 1) % 3 == 0)
            {
                AddIngredient("moonflower", cloningLv);
            }

            // Apply Daily Moon & Market Forecast modifier if matching potion type
            var dailyMod = GetCurrentDailyModifier();
            if (dailyMod != null && crafted.potionType == dailyMod.boostedPotionType)
            {
                crafted.qualityScore = Mathf.Clamp(crafted.qualityScore + dailyMod.bonusQuality, 0, 100);
                crafted.qualityTier = CraftingSystem.GetQualityTier(crafted.qualityScore);
                crafted.starRating = CraftingSystem.GetStarRating(crafted.qualityScore);
                crafted.sellValue = Mathf.RoundToInt(crafted.sellValue * dailyMod.sellPriceMultiplier);
            }

            // Alchemist Flow Streak: consecutive Good/Excellent/Perfect brews build a streak multiplier
            if (crafted.qualityScore >= 70)
            {
                State.flowStreak++;
                if (State.flowStreak > State.bestFlowStreak)
                {
                    State.bestFlowStreak = State.flowStreak;
                }
                if (State.flowStreak > 1)
                {
                    crafted.sellValue = Mathf.RoundToInt(crafted.sellValue * GetFlowStreakMultiplier());
                }
                if (State.flowStreak % 3 == 0)
                {
                    State.reputation += 3;
                }
            }
            else if (crafted.qualityScore < 30)
            {
                State.flowStreak = 0;
            }

            State.potionInventory.Add(crafted);
            State.totalPotionsBrewed++;
            State.dayPotionsBrewed++;
            AdvanceExpeditionProgress(1);

            // Progress objectives
            IncrementObjectives(ObjectiveType.BrewCount, 1);
            IncrementQualityObjectives(crafted.qualityScore);
            UpdateRecipeDiscoveryObjectives();

            if (crafted.potionType == PotionType.Experimental || crafted.recipeId == "thief_hex_tonic")
            {
                IncrementObjectives(ObjectiveType.BrewExperiment, 1);
            }

            if (crafted.isNewDiscovery)
            {
                State.reputation += 8;
                State.researchPoints += 1;
            }

            UpdateChapterProgression();
            EnsureNoSoftlock(out string softlockMsg);
            if (State.tutorialStep < 2)
            {
                State.tutorialStep = 2;
            }

            string streakTag = State.flowStreak >= 2 ? $" [🔥 Streak x{State.flowStreak}]" : "";
            brewFeedback = crafted.isNewDiscovery
                ? $"NEW RECIPE DISCOVERED: {crafted.displayName} ({crafted.qualityTier} - {crafted.qualityScore}/100){streakTag}!"
                : $"Brewed {crafted.displayName} ({crafted.qualityTier} - {crafted.qualityScore}/100){streakTag}!";
            if (!string.IsNullOrEmpty(softlockMsg))
            {
                brewFeedback += " " + softlockMsg;
            }

            NotifyStateChanged(StateChangeFlags.Currencies | StateChangeFlags.Ingredients | StateChangeFlags.PotionShelf | StateChangeFlags.Objectives | StateChangeFlags.FormulaPreview);
            return crafted;
        }

        public int GetCustomerAffinity(string customerId)
        {
            if (State?.customerAffinity == null) return 0;
            for (int i = 0; i < State.customerAffinity.Count; i++)
            {
                if (State.customerAffinity[i].key == customerId)
                    return Mathf.Max(0, State.customerAffinity[i].value);
            }
            return 0;
        }

        public void IncrementCustomerAffinity(string customerId, int delta = 1)
        {
            if (State.customerAffinity == null) State.customerAffinity = new List<KeyValueInt>();
            for (int i = 0; i < State.customerAffinity.Count; i++)
            {
                if (State.customerAffinity[i].key == customerId)
                {
                    State.customerAffinity[i].value = Mathf.Max(0, State.customerAffinity[i].value + delta);
                    return;
                }
            }
            State.customerAffinity.Add(new KeyValueInt(customerId, Mathf.Max(0, delta)));
        }

        public bool TickCustomerPatience(float deltaTime, out string rotatedCustomerMessage)
        {
            rotatedCustomerMessage = string.Empty;
            if (ActiveOrders == null || ActiveOrders.Count == 0 || deltaTime <= 0f) return false;

            float familiarCalmFactor = GetFamiliarPerkTier() >= 1 ? 0.80f : 1.0f;
            var curWeather = GetCurrentWeather();
            float weatherPatienceMult = (curWeather != null && curWeather.customerPatienceMultiplier > 0.05f) ? (1f / curWeather.customerPatienceMultiplier) : 1f;
            float effectiveDelta = deltaTime * familiarCalmFactor * weatherPatienceMult;

            bool anyExpired = false;
            for (int i = ActiveOrders.Count - 1; i >= 0; i--)
            {
                var order = ActiveOrders[i];
                order.remainingPatience = Mathf.Max(0f, order.remainingPatience - effectiveDelta);
                if (order.remainingPatience <= 0f)
                {
                    var cust = GameContentDatabase.GetCustomer(order.customerId);
                    string cname = cust != null ? cust.displayName : "A visitor";
                    rotatedCustomerMessage = $"{cname} had to head home, and a new visitor stepped into the shop!";
                    ActiveOrders.RemoveAt(i);
                    if (CurrentShift != null && CurrentShift.isActive)
                    {
                        CurrentShift.customersMissed++;
                    }
                    anyExpired = true;
                }
            }

            if (anyExpired)
            {
                SpawnCustomerOrdersIfNeeded();
                NotifyStateChanged(StateChangeFlags.CustomerOrders);
            }
            return anyExpired;
        }

        public bool TryResearchRecipe(string recipeId, out string message)
        {
            var r = GameContentDatabase.GetRecipe(recipeId);
            if (r == null)
            {
                message = "Recipe not found.";
                return false;
            }
            if (State.discoveredRecipeIds.Contains(recipeId))
            {
                message = $"{r.displayName} is already discovered!";
                return false;
            }

            const int goldFallbackCost = 45;
            if (State.researchPoints > 0)
            {
                State.researchPoints--;
            }
            else if (State.gold >= goldFallbackCost)
            {
                State.gold -= goldFallbackCost;
            }
            else
            {
                message = $"Need 1 Research Point (🔬) or {goldFallbackCost} Gold to research this formula.";
                return false;
            }

            State.discoveredRecipeIds.Add(recipeId);
            State.reputation += 6;
            UpdateRecipeDiscoveryObjectives();
            UpdateChapterProgression();
            message = $"🔬 Researched & Unlocked Formula: {r.displayName} ({r.ingredientA} + {r.ingredientB})!";
            NotifyStateChanged(StateChangeFlags.Currencies | StateChangeFlags.FormulaPreview | StateChangeFlags.Objectives);
            return true;
        }

        public bool TryServeCustomer(ActiveCustomerOrder order, CraftedPotion potion, out int goldEarned, out int repEarned, out string message)
        {
            goldEarned = 0;
            repEarned = 0;

            if (order == null || potion == null || !State.potionInventory.Contains(potion))
            {
                message = "Select a valid potion from your shelf.";
                return false;
            }

            var customer = GameContentDatabase.GetCustomer(order.customerId);
            bool exactTypeMatch = potion.potionType == order.requestedType;
            bool secondaryMatch = customer != null && potion.potionType == customer.secondaryType;
            bool qualityMet = potion.qualityScore >= order.minQualityScore;

            int affinityLv = GetCustomerAffinity(order.customerId);
            float affinityBonus = 1f + Mathf.Min(10, affinityLv) * 0.04f;
            float matchFactor = exactTypeMatch ? 1.25f : (secondaryMatch ? 1.05f : 0.80f);
            float qualityFactor = qualityMet ? 1.15f : 0.75f;
            float cushionTipBonus = 1f + Mathf.Max(0, GetUpgradeLevel(UpgradeType.FamiliarCushion) - 1) * 0.10f;
            float familiarTipBonus = GetFamiliarPerkTier() >= 2 ? 1.12f : 1.0f;
            float decorTipBonus = 1f + GetActiveDecorTheme().bonusTipMultiplier;
            float vipGoldMult = (order.isVipOrder && exactTypeMatch && qualityMet) ? 1.65f : 1.0f;
            float haggleMult = order.isHaggled ? 1.25f : 1.0f;
            bool isSpeedy = order.maxPatience > 0.1f && (order.remainingPatience / order.maxPatience) >= 0.65f;
            float speedyMult = isSpeedy ? 1.15f : 1.0f;
            float customerBudget = customer != null ? customer.budgetMultiplier : 1.1f;
            float toyTipBonus = (State.equippedFamiliarToyId == "toy_velvet_cushion") ? 1.12f : 1.0f;
            float relicGoldBonus = HasCompanionRelic("relic_gilded_abacus") ? 1.10f : 1.0f;

            float shiftRewardMult = (CurrentShift != null && CurrentShift.isActive) ? GetShiftRewardMultiplier() : 1.0f;
            goldEarned = Mathf.Max(10, Mathf.RoundToInt(potion.sellValue * matchFactor * qualityFactor * customerBudget * cushionTipBonus * familiarTipBonus * decorTipBonus * affinityBonus * vipGoldMult * haggleMult * speedyMult * toyTipBonus * relicGoldBonus * shiftRewardMult));
            repEarned = Mathf.RoundToInt(((exactTypeMatch && qualityMet ? order.offeredRep + 4 : Mathf.Max(2, order.offeredRep / 2)) + (isSpeedy ? 3 : 0)) * shiftRewardMult);

            string vipBonusTag = "";
            if (potion.qualityScore >= 95 && State.equippedFamiliarToyId == "toy_archmage_tiara")
            {
                State.researchPoints += 1;
                vipBonusTag += " [✨ Archmage Tiara: +1🔬!]";
            }
            if (order.isBossTrialOrder && exactTypeMatch && qualityMet)
            {
                int bossGoldBonus = 180 + State.currentDay * 12;
                goldEarned += bossGoldBonus;
                repEarned = Mathf.RoundToInt(repEarned * 2.4f) + 35;
                State.royalSealsEarned++;
                State.gifts += 2;
                State.researchPoints += 2;
                vipBonusTag = $" [🎖️ ROYAL BOSS TRIAL PASSED: Seal #{State.royalSealsEarned} (+5% Permanent Value), +{bossGoldBonus}g, +2🔬, +2🎁!]";
            }
            else if (order.isVipOrder && exactTypeMatch && qualityMet)
            {
                repEarned = Mathf.RoundToInt(repEarned * 1.75f);
                State.gifts += 1;
                State.researchPoints += 1;
                vipBonusTag = " [👑 VIP ROYAL CHEST: +1🎁 Gift & +1🔬 Research!]";
            }

            // Loyal Patron Gift Back (Affinity Lv.2+) & Perfect Craftsmanship Souvenir (Quality 95+)
            if (affinityLv >= 2 && exactTypeMatch && qualityMet)
            {
                AddIngredient("crystal_dust", 1);
                vipBonusTag += " [♥ Loyal Patron Gift: +1 Amethyst Prism!]";
            }
            if (potion.qualityScore >= 95 && exactTypeMatch)
            {
                State.gifts += 1;
                vipBonusTag += " [💎 Perfect Souvenir: +1🎁 Treat!]";
            }

            IncrementCustomerAffinity(order.customerId, exactTypeMatch && qualityMet ? 2 : 1);

            int xpEarned = 15;
            if (exactTypeMatch) xpEarned += 10;
            if (potion.qualityScore >= 95) xpEarned += 30;
            else if (potion.qualityScore >= 85) xpEarned += 20;
            else if (potion.qualityScore >= 70) xpEarned += 10;

            AddCustomerFriendshipXp(order.customerId, xpEarned, out bool heartLeveled, out string heartMsg);
            if (heartLeveled && !string.IsNullOrEmpty(heartMsg))
            {
                vipBonusTag += $" [{heartMsg}]";
            }

            State.potionInventory.Remove(potion);
            State.gold += goldEarned;
            State.dayGoldEarned += goldEarned;
            State.reputation += repEarned;
            State.totalPotionsSold++;
            State.dayPotionsSold++;
            State.totalCustomersServed++;
            State.dayCustomersServed++;
            if (CurrentShift != null && CurrentShift.isActive)
            {
                CurrentShift.customersServed++;
                CurrentShift.shiftGoldEarned += goldEarned;
            }

            IncrementObjectives(ObjectiveType.ServeCustomer, 1);
            IncrementObjectives(ObjectiveType.SellCount, 1);
            IncrementObjectives(ObjectiveType.EarnGold, goldEarned);

            ActiveOrders.Remove(order);
            SpawnCustomerOrdersIfNeeded();
            UpdateChapterProgression();
            AdvanceTutorialStepIfMatched(2, out string tutBonus);

            string cname = customer != null ? customer.displayName : "Customer";
            string quote = customer != null && exactTypeMatch ? $" \"{customer.successLine}\"" : "";
            message = exactTypeMatch
                ? $"{cname} loved your {potion.displayName}! +{goldEarned}g, +{repEarned} Rep!{vipBonusTag}{quote}{tutBonus}"
                : $"{cname} accepted {potion.displayName} (+{goldEarned}g, +{repEarned} Rep).{tutBonus}";

            NotifyStateChanged(StateChangeFlags.Currencies | StateChangeFlags.PotionShelf | StateChangeFlags.CustomerOrders | StateChangeFlags.Objectives);
            return true;
        }

        public bool QuickSellPotion(CraftedPotion potion, out int goldEarned)
        {
            goldEarned = 0;
            if (potion == null || !State.potionInventory.Contains(potion)) return false;

            goldEarned = Mathf.Max(5, potion.sellValue);
            State.potionInventory.Remove(potion);
            State.gold += goldEarned;
            State.dayGoldEarned += goldEarned;
            State.totalPotionsSold++;
            State.dayPotionsSold++;

            IncrementObjectives(ObjectiveType.SellCount, 1);
            IncrementObjectives(ObjectiveType.EarnGold, goldEarned);
            EnsureNoSoftlock(out _);
            NotifyStateChanged();
            return true;
        }

        public bool TryDeliverToContract(string contractId, CraftedPotion potion, out string message)
        {
            var contractDef = GameContentDatabase.Contracts.FirstOrDefault(c => c.id == contractId);
            var runtime = State.contractStates.FirstOrDefault(c => c.contractId == contractId);
            if (contractDef == null || runtime == null)
            {
                message = "Contract not found.";
                return false;
            }
            if (runtime.isCompleted)
            {
                message = "This contract is already completed!";
                return false;
            }
            if (State.reputation < contractDef.requiredRepToUnlock)
            {
                message = $"Requires {contractDef.requiredRepToUnlock} Reputation.";
                return false;
            }
            if (potion == null || !State.potionInventory.Contains(potion))
            {
                message = "No matching potion in inventory.";
                return false;
            }
            if (potion.potionType != contractDef.requiredPotionType)
            {
                message = $"Contract requires a {contractDef.requiredPotionType} potion.";
                return false;
            }
            if (potion.qualityScore < contractDef.minQualityScore)
            {
                message = $"Potion quality ({potion.qualityScore}) must be at least {contractDef.minQualityScore}.";
                return false;
            }

            State.potionInventory.Remove(potion);
            runtime.deliveredCount++;
            runtime.totalQualityAccumulated += potion.qualityScore;
            State.totalPotionsSold++;
            State.dayPotionsSold++;
            IncrementObjectives(ObjectiveType.SellCount, 1);

            if (runtime.deliveredCount >= contractDef.requiredCount)
            {
                runtime.isCompleted = true;
                float knightBonus = HasCompanionRelic("relic_knight_brooch") ? 0.20f : 0f;
                float cycleMult = 1f + State.contractCycleCount * 0.35f + State.philosophersStoneCount * 0.25f + knightBonus;
                int scaledGold = Mathf.RoundToInt(contractDef.rewardGold * cycleMult);
                int scaledRep = Mathf.RoundToInt(contractDef.rewardRep * cycleMult);

                State.gold += scaledGold;
                State.dayGoldEarned += scaledGold;
                State.reputation += scaledRep;
                if (!string.IsNullOrEmpty(contractDef.bonusIngredientId) && contractDef.bonusIngredientCount > 0)
                {
                    AddIngredient(contractDef.bonusIngredientId, contractDef.bonusIngredientCount);
                }

                // If all contracts in the current cycle are completed, start a new Prestige Guild Commission Cycle!
                string cycleTag = "";
                if (State.contractStates.All(c => c.isCompleted))
                {
                    State.contractCycleCount++;
                    foreach (var cs in State.contractStates)
                    {
                        cs.deliveredCount = 0;
                        cs.isCompleted = false;
                    }
                    State.researchPoints += 3;
                    cycleTag = $" [🌟 GUILD PRESTIGE CYCLE #{State.contractCycleCount} UNLOCKED: All Contracts Refreshed at +35% Rewards & +3🔬!]";
                }

                IncrementObjectives(ObjectiveType.EarnGold, scaledGold);
                UpdateChapterProgression();
                message = $"CONTRACT COMPLETE: {contractDef.title}! +{scaledGold}g, +{scaledRep} Rep & {contractDef.bonusRewardText}!{cycleTag}";
            }
            else
            {
                message = $"Delivered to {contractDef.title} ({runtime.deliveredCount}/{contractDef.requiredCount}).";
            }

            NotifyStateChanged();
            return true;
        }

        public bool FeedFamiliar(out string message)
        {
            int goldCost = State.gifts > 0 ? 0 : 10;
            if (State.gifts <= 0 && State.gold < goldCost)
            {
                // Still allow free pet/cuddle so player is never blocked
                State.familiarFedCount++;
                State.reputation += 2;
                IncrementObjectives(ObjectiveType.FeedFamiliar, 1);
                UpdateChapterProgression();
                message = "Your white cat purrs happily from a cozy chin scratch! (+2 Rep)";
                NotifyStateChanged();
                return true;
            }

            if (State.gifts > 0)
            {
                State.gifts--;
            }
            else
            {
                State.gold -= goldCost;
            }

            State.familiarFedCount++;
            int cushionLv = GetUpgradeLevel(UpgradeType.FamiliarCushion);
            int repGain = 4 + cushionLv;
            State.reputation += repGain;
            IncrementObjectives(ObjectiveType.FeedFamiliar, 1);
            UpdateChapterProgression();

            message = $"Fed your Familiar a starlight fish treat! Purr~ (+{repGain} Rep)";
            NotifyStateChanged();
            return true;
        }

        public bool TryUpgradeEquipment(UpgradeType type, out string message)
        {
            int curLevel = GetUpgradeLevel(type);
            var def = GameContentDatabase.GetUpgrade(type);
            if (def == null)
            {
                message = "Upgrade not found.";
                return false;
            }
            if (curLevel >= def.maxLevel)
            {
                message = $"{def.displayName} is already at Max Level ({def.maxLevel})!";
                return false;
            }

            int cost = GameContentDatabase.GetUpgradeCost(type, curLevel);
            if (State.gold < cost)
            {
                message = $"Need {cost} Gold to upgrade {def.displayName}.";
                return false;
            }

            State.gold -= cost;
            SetUpgradeLevel(type, curLevel + 1);

            // If upgrading Ingredient Bowls, grant a bonus herb restock!
            if (type == UpgradeType.IngredientBowls)
            {
                AddIngredient("sun_rose", 1);
                AddIngredient("moonflower", 1);
                AddIngredient("blue_mint", 1);
            }

            IncrementObjectives(ObjectiveType.UpgradeEquipment, 1);
            UpdateChapterProgression();
            message = $"Upgraded {def.displayName} to Lv.{curLevel + 1}!";
            NotifyStateChanged();
            return true;
        }

        public bool TryClaimObjective(string objectiveId, out string rewardSummary)
        {
            var runtime = State.activeObjectives.FirstOrDefault(o => o.objectiveId == objectiveId);
            var def = GameContentDatabase.Objectives.FirstOrDefault(o => o.id == objectiveId);
            if (runtime == null || def == null || !runtime.isCompleted || runtime.isClaimed)
            {
                rewardSummary = "Objective not ready to claim.";
                return false;
            }

            runtime.isClaimed = true;
            if (!State.completedObjectiveHistory.Contains(objectiveId))
            {
                State.completedObjectiveHistory.Add(objectiveId);
            }

            float chapScale = 1f + Mathf.Max(0, State.currentChapter - 1) * 0.16f + State.philosophersStoneCount * 0.25f;
            int scaledObjGold = Mathf.RoundToInt(def.rewardGold * chapScale);
            int scaledObjRep = Mathf.RoundToInt(def.rewardRep * chapScale);

            State.gold += scaledObjGold;
            State.dayGoldEarned += scaledObjGold;
            State.reputation += scaledObjRep;
            State.gifts += def.rewardGifts;
            State.totalQuestsClaimed++;

            string ingText = "";
            if (!string.IsNullOrEmpty(def.rewardIngredientId) && def.rewardIngredientCount > 0)
            {
                AddIngredient(def.rewardIngredientId, def.rewardIngredientCount);
                var ingDef = GameContentDatabase.GetIngredient(def.rewardIngredientId);
                if (ingDef != null) ingText = $", +{def.rewardIngredientCount} {ingDef.displayName}";
            }

            string crownMilestoneBonus = "";
            if (State.totalQuestsClaimed > 0 && State.totalQuestsClaimed % 4 == 0)
            {
                State.gold += 100;
                State.dayGoldEarned += 100;
                State.reputation += 20;
                State.researchPoints += 1;
                crownMilestoneBonus = " [👑 CROWN MILESTONE CHEST: +100g, +20⭐, +1🔬 Research!]";
            }

            State.activeObjectives.Remove(runtime);
            RefillActiveObjectives();
            UpdateChapterProgression();
            AdvanceTutorialStepIfMatched(2, out string tutBonus);

            rewardSummary = $"Claimed '{def.title}': +{scaledObjGold}g, +{scaledObjRep} Rep{ingText}!{crownMilestoneBonus}{tutBonus}";
            NotifyStateChanged(StateChangeFlags.Currencies | StateChangeFlags.Ingredients | StateChangeFlags.Objectives);
            return true;
        }

        public void AdvanceToNextDay(out string summaryMessage)
        {
            AdvanceToNextDayWithReport(out _, out summaryMessage);
        }

        public DayEndSummaryReport AdvanceToNextDayWithReport(out DayEndSummaryReport report, out string summaryMessage)
        {
            int prevDay = State.currentDay;
            int earnedToday = State.dayGoldEarned;
            int brewedToday = State.dayPotionsBrewed;
            int soldToday = State.dayPotionsSold;
            int servedToday = State.dayCustomersServed;

            State.currentDay++;
            State.dayGoldEarned = 0;
            State.dayPotionsBrewed = 0;
            State.dayPotionsSold = 0;
            State.dayCustomersServed = 0;

            // Morning garden harvest bonus based on Ingredient Bowls level
            int bowlLv = GetUpgradeLevel(UpgradeType.IngredientBowls);
            AddIngredient("moonflower", 1);
            AddIngredient("sun_rose", 1);
            string harvestText = "+1 Moonflower, +1 Mystic Rose";
            if (bowlLv >= 2)
            {
                AddIngredient("blue_mint", 1);
                harvestText += ", +1 Blue Mint";
            }
            if (bowlLv >= 3)
            {
                AddIngredient("pink_pouch", 1);
                harvestText += ", +1 Pixie Dust Pouch";
            }

            if (State.equippedFamiliarToyId == "toy_star_mouse")
            {
                string[] rareHerbs = new string[] { "blue_mint", "star_quartz", "mandrake_root", "fire_mushroom", "sun_rose" };
                string giftHerb = rareHerbs[(State.currentDay * 2) % rareHerbs.Length];
                AddIngredient(giftHerb, 1);
                var gdef = GameContentDatabase.GetIngredient(giftHerb);
                harvestText += $", +1 {gdef?.displayName ?? giftHerb} (🐱 Star-Mouse Gift)";
            }

            // Determine today's weather
            var todayWeather = GameContentDatabase.GetRandomWeatherForDay(State.currentDay);
            State.currentWeatherId = todayWeather != null ? todayWeather.id : "weather_sunny_solstice";

            // Advance Window Herb Garden plots & Foraging Expeditions overnight
            EnsureGardenAndDecorInitialized();
            AdvanceExpeditionProgress(2);
            int readyPots = 0;
            foreach (var plot in State.gardenPlots)
            {
                if (!string.IsNullOrEmpty(plot.plantedIngredientId))
                {
                    int growthAdvance = (todayWeather != null && todayWeather.isGardenGrowthBoosted) ? 2 : 1;
                    plot.growthProgress = Mathf.Min(2, plot.growthProgress + growthAdvance);
                    plot.isWateredToday = false;
                    if (plot.growthProgress >= 2) readyPots++;
                }
            }
            if (readyPots > 0)
            {
                harvestText += $" | 🌱 {readyPots} Window Garden Pot(s) Ready to Harvest!";
            }

            // Advance Aging Cellar Barrels overnight
            int readyBarrels = 0;
            foreach (var slot in State.agingCellarSlots)
            {
                if (slot.potion != null && !slot.isReady)
                {
                    slot.daysAged++;
                    if (slot.daysAged >= slot.targetDays)
                    {
                        slot.isReady = true;
                        readyBarrels++;
                    }
                }
            }
            if (readyBarrels > 0)
            {
                harvestText += $" | 🏺 {readyBarrels} Oak Barrel(s) of Aged Vintage Potion Ready!";
            }

            // Daily Story Encounter check
            var encounterDef = GameContentDatabase.GetEligibleEncounter(State.currentChapter, State.resolvedEncounterIds, State.currentDay);
            if (encounterDef != null)
            {
                State.activeEncounter = new ActiveStoryEncounterState { encounterId = encounterDef.id, isResolved = false };
            }
            else
            {
                State.activeEncounter = null;
            }

            EnsureNoSoftlock(out _);
            ActiveOrders.Clear();
            SpawnCustomerOrdersIfNeeded();
            RefillActiveObjectives();
            UpdateChapterProgression();

            string weatherDesc = todayWeather != null ? $"{todayWeather.displayName}: {todayWeather.description}" : "";
            string encounterNotice = encounterDef != null ? $"{encounterDef.title} ({encounterDef.characterName}) has arrived at the studio door!" : "";

            report = new DayEndSummaryReport
            {
                completedDay = prevDay,
                nextDay = State.currentDay,
                potionsBrewed = brewedToday,
                potionsSold = soldToday,
                customersServed = servedToday,
                goldEarned = earnedToday,
                currentReputation = State.reputation,
                currentChapter = State.currentChapter,
                morningHarvestSummary = harvestText,
                morningWeatherForecast = weatherDesc,
                morningStoryEncounterNotice = encounterNotice
            };

            summaryMessage = $"Day {prevDay} Complete (+{earnedToday}g) • Day {State.currentDay}: {todayWeather?.displayName}";
            NotifyStateChanged(StateChangeFlags.All);
            return report;
        }

        public void RefillActiveObjectives()
        {
            // Keep 4 objectives in the 2x2 Crown Quest Board (matching Reference Image 2)
            while (State.activeObjectives.Count < 4)
            {
                var nextDef = GameContentDatabase.Objectives.FirstOrDefault(o =>
                    !State.completedObjectiveHistory.Contains(o.id) &&
                    !State.activeObjectives.Any(a => a.objectiveId == o.id));

                if (nextDef == null)
                {
                    // Recycle objectives if the player has completed all 15!
                    State.completedObjectiveHistory.Clear();
                    nextDef = GameContentDatabase.Objectives.FirstOrDefault(o =>
                        !State.activeObjectives.Any(a => a.objectiveId == o.id));
                }

                if (nextDef == null) break;

                var state = new ObjectiveRuntimeState
                {
                    objectiveId = nextDef.id,
                    currentValue = 0,
                    isCompleted = false,
                    isClaimed = false
                };

                // Sync if it's a state-based objective like DiscoverRecipe
                if (nextDef.objectiveType == ObjectiveType.DiscoverRecipe)
                {
                    state.currentValue = State.discoveredRecipeIds.Count;
                    if (state.currentValue >= nextDef.targetValue) state.isCompleted = true;
                }

                State.activeObjectives.Add(state);
            }
        }

        public void SpawnCustomerOrdersIfNeeded()
        {
            var eligibleCustomers = GameContentDatabase.Customers
                .Where(c => c.unlockChapter <= State.currentChapter)
                .ToList();
            if (eligibleCustomers.Count == 0)
            {
                eligibleCustomers.Add(GameContentDatabase.Customers[0]);
            }

            int cushionLv = GetUpgradeLevel(UpgradeType.FamiliarCushion);
            float patienceMult = (1f + (cushionLv - 1) * 0.15f) * GetShiftPatienceMultiplier();

            int maxConcurrent = 2;
            if (CurrentShift != null && CurrentShift.isActive)
            {
                int remainingUnspawned = CurrentShift.RemainingCustomers;
                maxConcurrent = Mathf.Min(2, remainingUnspawned);
            }

            while (ActiveOrders.Count < maxConcurrent)
            {
                var pick = eligibleCustomers[(State.currentDay + ActiveOrders.Count + State.totalCustomersServed) % eligibleCustomers.Count];
                // avoid duplicate customer in the 2 armchairs
                if (ActiveOrders.Any(o => o.customerId == pick.id) && eligibleCustomers.Count > 1)
                {
                    pick = eligibleCustomers.First(c => c.id != pick.id);
                }

                float maxP = pick.patienceSeconds * patienceMult;
                bool isBossTrial = IsBossTrialDay() && ActiveOrders.Count == 0 && !ActiveOrders.Any(o => o.isBossTrialOrder);
                bool isVip = isBossTrial || ((State.reputation >= 20 || State.currentDay >= 2) &&
                             ((State.totalCustomersServed + ActiveOrders.Count) % 3 == 1));

                int targetMinQ = isBossTrial
                    ? Mathf.Clamp(68 + (State.currentDay / 5) * 2, 70, 92)
                    : (isVip ? Mathf.Min(85, pick.minQualityScore + 10) : pick.minQualityScore);

                ActiveOrders.Add(new ActiveCustomerOrder
                {
                    orderId = Guid.NewGuid().ToString("N").Substring(0, 6),
                    customerId = pick.id,
                    requestedType = pick.preferredType,
                    specificRecipeId = "",
                    minQualityScore = targetMinQ,
                    offeredGold = Mathf.RoundToInt(75 * pick.budgetMultiplier * (isBossTrial ? 2.25f : (isVip ? 1.65f : 1.0f)) * GetShiftRewardMultiplier()),
                    offeredRep = (12 + State.currentChapter * 3) + (isBossTrial ? 25 : (isVip ? 10 : 0)),
                    remainingPatience = maxP,
                    maxPatience = maxP,
                    dialogueText = isBossTrial
                        ? $"[ROYAL INSPECTOR TRIAL — DAY {State.currentDay}] Prove your mastery with a Q{targetMinQ}+ {pick.preferredType}!"
                        : (isVip ? $"[ROYAL VIP] {pick.greetingLine}" : pick.greetingLine),
                    isVipOrder = isVip,
                    isBossTrialOrder = isBossTrial
                });
            }
        }

        public void UpdateChapterProgression()
        {
            foreach (var ch in GameContentDatabase.Chapters.OrderByDescending(c => c.chapterNumber))
            {
                if (State.reputation >= ch.requiredRep && State.currentDay >= ch.requiredDay)
                {
                    if (ch.chapterNumber > State.currentChapter)
                    {
                        State.currentChapter = ch.chapterNumber;
                    }
                    break;
                }
            }
        }

        private void IncrementObjectives(ObjectiveType type, int delta)
        {
            foreach (var obj in State.activeObjectives)
            {
                if (obj.isCompleted) continue;
                var def = GameContentDatabase.Objectives.FirstOrDefault(d => d.id == obj.objectiveId);
                if (def != null && def.objectiveType == type)
                {
                    obj.currentValue = Mathf.Min(def.targetValue, obj.currentValue + delta);
                    if (obj.currentValue >= def.targetValue)
                    {
                        obj.isCompleted = true;
                    }
                }
            }
        }

        private void IncrementQualityObjectives(int qualityScore)
        {
            foreach (var obj in State.activeObjectives)
            {
                if (obj.isCompleted) continue;
                var def = GameContentDatabase.Objectives.FirstOrDefault(d => d.id == obj.objectiveId);
                if (def != null && def.objectiveType == ObjectiveType.ReachQuality && qualityScore >= def.minQualityParam)
                {
                    obj.currentValue = Mathf.Min(def.targetValue, obj.currentValue + 1);
                    if (obj.currentValue >= def.targetValue)
                    {
                        obj.isCompleted = true;
                    }
                }
            }
        }

        private void UpdateRecipeDiscoveryObjectives()
        {
            foreach (var obj in State.activeObjectives)
            {
                if (obj.isCompleted) continue;
                var def = GameContentDatabase.Objectives.FirstOrDefault(d => d.id == obj.objectiveId);
                if (def != null && def.objectiveType == ObjectiveType.DiscoverRecipe)
                {
                    obj.currentValue = Mathf.Min(def.targetValue, State.discoveredRecipeIds.Count);
                    if (obj.currentValue >= def.targetValue)
                    {
                        obj.isCompleted = true;
                    }
                }
            }
        }

        private void NotifyStateChanged(StateChangeFlags flags = StateChangeFlags.All)
        {
            GameEventBus.Publish(flags);
            OnStateChanged?.Invoke();
        }
    }
}

