using System;
using System.Collections.Generic;
using UnityEngine;

namespace TinyAlchemist.Models
{
    public enum IngredientCategory
    {
        Herb = 0,
        Curio = 1,
        Crystal = 2
    }

    public enum PotionType
    {
        Healing = 0,
        FireGuard = 1,
        NatureGrowth = 2,
        ArcaneMana = 3,
        CharmLuck = 4,
        RoyalElixir = 5,
        Experimental = 6
    }

    public enum QualityTier
    {
        Failed = 0,     // 0 - 29
        Poor = 1,       // 30 - 49
        Normal = 2,     // 50 - 69
        Good = 3,       // 70 - 84
        Excellent = 4,  // 85 - 94
        Perfect = 5     // 95 - 100
    }

    public enum ObjectiveType
    {
        BrewCount = 0,
        SellCount = 1,
        EarnGold = 2,
        ReachQuality = 3,
        ServeCustomer = 4,
        DiscoverRecipe = 5,
        UpgradeEquipment = 6,
        FeedFamiliar = 7,
        BrewExperiment = 8
    }

    public enum UpgradeType
    {
        Cauldron = 0,
        StirringSpoon = 1,
        IngredientBowls = 2,
        GrimoireStand = 3,
        FamiliarCushion = 4
    }

    public enum TimingSlotType
    {
        Mystery = 0,    // [?] Normal / Low heat (slots 0..4)
        Sparkle = 1,    // [Sparkle] Sweet spot (slots 5..7, center is 6)
        Overheat = 2    // [Overheat] Burn / Overheat (slot 8)
    }

    public enum ShiftDifficultyMode
    {
        Cozy = 0,
        Normal = 1,
        MasterRush = 2
    }

    public enum StudioFeatureId
    {
        Market = 0,
        Upgrades = 1,
        Grimoire = 2,
        CrownQuests = 3,
        Garden = 4,
        CatFamiliar = 5,
        GuildContracts = 6,
        Expeditions = 7,
        TransmutationPad = 8,
        AgingCellar = 9,
        FriendsAndRelics = 10,
        ChapterMap = 11
    }

    [Serializable]
    public class ActiveShiftState
    {
        public bool isActive;
        public int dayNumber = 1;
        public ShiftDifficultyMode difficultyMode = ShiftDifficultyMode.Normal;
        public int targetCustomers = 3;
        public int customersServed = 0;
        public int customersMissed = 0;
        public int shiftGoldEarned = 0;
        public int star1GoldTarget = 50;
        public int star2GoldTarget = 110;
        public int star3GoldTarget = 180;

        public int CustomersHandled => customersServed + customersMissed;
        public int RemainingCustomers => Mathf.Max(0, targetCustomers - CustomersHandled);
        public bool IsShiftQuotaComplete => isActive && CustomersHandled >= targetCustomers;
    }

    public enum DailyMarketEventType
    {
        FullMoonSurge = 0,
        MeteorShower = 1,
        SpringBloomFair = 2,
        EmberFestival = 3,
        RoyalGuildInspection = 4
    }

    [Serializable]
    public class DailyMarketModifierDef
    {
        public DailyMarketEventType eventType;
        public string title;
        public string description;
        public PotionType boostedPotionType;
        public int bonusQuality;
        public float sellPriceMultiplier;
        public float reputationMultiplier;
    }

    [Serializable]
    public class IngredientDef
    {
        public string id;
        public string displayName;
        public IngredientCategory category;
        public int healing;
        public int fire;
        public int nature;
        public int magic;
        public int stability;
        public int buyCost;
        public int unlockChapter;
        public Color primaryColor;
        public Color secondaryColor;
        public string iconStyle; // "rose", "moonflower", "mint", "mandrake", "pouch", "mushroom", "skull", "feather", "quartz", "ruby", "emerald", "opal"
        public string shortDesc;
    }

    [Serializable]
    public class RecipeDef
    {
        public string id;
        public string displayName;
        public PotionType potionType;
        public string ingredientA;
        public string ingredientB;
        public int basePrice;
        public int rarityStars; // 1 to 5
        public int unlockChapter;
        public string discoveryHint;
        public string effectDescription;
        public Color liquidColor;
        public Color accentColor;
        public string bottleStyle; // "striped", "round", "heart", "tall", "crystal", "royal"
    }

    [Serializable]
    public class CustomerDef
    {
        public string id;
        public string displayName;
        public string title;
        public string speciesStyle; // "rabbit", "cat_knight", "baby_dragon", "fox_merchant", "owl_wizard"
        public PotionType preferredType;
        public PotionType secondaryType;
        public int minQualityScore;
        public float budgetMultiplier;
        public float patienceSeconds;
        public int unlockChapter;
        public string greetingLine;
        public string successLine;
        public Color themeColor;
    }

    [Serializable]
    public class ObjectiveDef
    {
        public string id;
        public int dayIndex;
        public string title;
        public ObjectiveType objectiveType;
        public int targetValue;
        public int minQualityParam;
        public int rewardGold;
        public int rewardRep;
        public int rewardGifts;
        public string rewardIngredientId;
        public int rewardIngredientCount;
        public string iconStyle; // "potion", "gold", "customer", "familiar", "hex", "paladin", "upgrade", "book"
        public bool isOptionalChallenge;
    }

    [Serializable]
    public class ContractDef
    {
        public string id;
        public string title;
        public string patronName;
        public string description;
        public PotionType requiredPotionType;
        public int requiredCount;
        public int minQualityScore;
        public int requiredRepToUnlock;
        public int rewardGold;
        public int rewardRep;
        public string bonusRewardText;
        public string bonusIngredientId;
        public int bonusIngredientCount;
    }

    [Serializable]
    public class UpgradeDef
    {
        public UpgradeType upgradeType;
        public string id;
        public string displayName;
        public string description;
        public int maxLevel;
        public int baseCost;
        public float costScale;
        public string gameplayBenefitText;
    }

    [Serializable]
    public class ChapterDef
    {
        public int chapterNumber;
        public string title;
        public string subtitle;
        public int requiredRep;
        public int requiredDay;
        public string unlockedMechanicDesc;
        public Color badgeColor;
    }

    [Serializable]
    public class CraftedPotion
    {
        public string instanceId;
        public string recipeId;
        public string displayName;
        public PotionType potionType;
        public int qualityScore;
        public QualityTier qualityTier;
        public int starRating; // 1..5
        public int sellValue;
        public bool isNewDiscovery;
        public bool isPersonalRecord;
        public string ingredientA;
        public string ingredientB;
    }

    [Serializable]
    public class ActiveCustomerOrder
    {
        public string orderId;
        public string customerId;
        public PotionType requestedType;
        public string specificRecipeId; // optional
        public int minQualityScore;
        public int offeredGold;
        public int offeredRep;
        public float remainingPatience;
        public float maxPatience;
        public string dialogueText;
        public bool isVipOrder;
        public bool isBossTrialOrder;
        public bool isHaggled;
        public string specialTraitTag; // "", "CrystalInfused", "SpeedyService"
    }

    [Serializable]
    public class GardenPlotState
    {
        public int plotIndex;
        public string plantedIngredientId;
        public int growthProgress; // 0 = Seed, 1 = Sprouting, 2 = Ready to Harvest
        public bool isWateredToday;
        public int bonusYield;
    }

    [Serializable]
    public class ShopDecorThemeDef
    {
        public string id;
        public string displayName;
        public string description;
        public int costGold;
        public int requiredRep;
        public float bonusTipMultiplier;
        public Color wallColor;
        public Color archColor;
        public Color tableColor;
    }

    [Serializable]
    public class ExpeditionZoneDef
    {
        public string id;
        public string displayName;
        public string description;
        public int unlockChapter;
        public int costGold;
        public int requiredBrews;
        public string[] possibleIngredientIds;
        public int minYield;
        public int maxYield;
        public int bonusRep;
        public int bonusResearchPoints;
    }

    [Serializable]
    public class ActiveExpeditionState
    {
        public string zoneId;
        public int currentProgress;
        public int requiredProgress;
        public bool isActive;
        public bool isReadyToClaim;
    }

    [Serializable]
    public class AchievementDef
    {
        public string id;
        public string title;
        public string description;
        public string honorificTitle;
        public int rewardGold;
        public int rewardRep;
        public int rewardResearchPoints;
        public int rewardGifts;
    }

    [Serializable]
    public class LabResearchNodeDef
    {
        public string id;
        public string title;
        public string description;
        public int costResearchPoints;
        public int maxLevel;
    }

    [Serializable]
    public class DailyWeatherDef
    {
        public string id;
        public string icon;
        public string displayName;
        public string displayNameVi;
        public string description;
        public string descriptionVi;
        public int potionSellBonusPercent;
        public int qualityBonusPoints;
        public float customerPatienceMultiplier = 1f;
        public bool isGardenGrowthBoosted;
    }

    [Serializable]
    public class AgingCellarSlotState
    {
        public int slotIndex;
        public CraftedPotion potion;
        public int daysAged;
        public int targetDays = 1;
        public bool isReady;
    }

    [Serializable]
    public class StoryEncounterDef
    {
        public string id;
        public string characterName;
        public string characterSpecies;
        public string title;
        public string titleVi;
        public string storyText;
        public string storyTextVi;
        public string optionAText;
        public string optionATextVi;
        public string optionBText;
        public string optionBTextVi;
        public int unlockChapter = 1;
    }

    [Serializable]
    public class ActiveStoryEncounterState
    {
        public string encounterId;
        public bool isResolved;
    }

    [Serializable]
    public class CustomerFriendshipState
    {
        public string customerId;
        public int heartLevel = 0; // 0 to 5
        public int currentXp = 0;
        public int xpToNextLevel = 50; // 50, 100, 175, 275, 400
        public string unlockedRelicId = "";
        public bool isMaxLevel = false;
        public int totalOrdersFulfilled = 0;
        public int favoriteOrdersServed = 0;
    }

    [Serializable]
    public class FamiliarToyDef
    {
        public string id;
        public string displayName;
        public string displayNameVi;
        public string description;
        public string descriptionVi;
        public string icon;
        public int costGold;
        public int costGifts;
        public string perkDescription;
        public string perkDescriptionVi;
    }

    [Serializable]
    public class CompanionRelicDef
    {
        public string id;
        public string ownerCustomerId;
        public string displayName;
        public string displayNameVi;
        public string icon;
        public string description;
        public string descriptionVi;
        public string permanentPassiveVi;
    }

    [Serializable]
    public class CampaignSimulationReport
    {
        public int daysSimulated;
        public int finalChapter;
        public int finalGold;
        public int finalReputation;
        public int recipesDiscovered;
        public int recipesMastered;
        public int totalPotionsBrewed;
        public int totalPotionsSold;
        public int totalCustomersServed;
        public int totalQuestsClaimed;
        public int totalHerbsHarvested;
        public int totalExpeditionsCompleted;
        public int achievementsClaimed;
        public int royalSealsEarned;
        public int philosophersStoneCount;
        public int totalAgedPotionsHarvested;
        public int totalStoryEncountersResolved;
        public int maxCustomerHeartLevel;
        public int totalCompanionRelicsUnlocked;
        public string equippedFamiliarToy;
        public string finalHonorificTitle;
        public bool passedAllInvariants;
    }

    [Serializable]
    public class KeyValueInt
    {
        public string key;
        public int value;

        public KeyValueInt() { }
        public KeyValueInt(string k, int v)
        {
            key = k;
            value = v;
        }
    }

    [Serializable]
    public class ObjectiveRuntimeState
    {
        public string objectiveId;
        public int currentValue;
        public bool isCompleted;
        public bool isClaimed;
    }

    [Serializable]
    public class ContractRuntimeState
    {
        public string contractId;
        public int deliveredCount;
        public int totalQualityAccumulated;
        public bool isCompleted;
    }

    [Serializable]
    public class SaveDataV1
    {
        public int version = 1;
        public int currentDay = 1;
        public int currentChapter = 1;
        public int gold = 140;
        public int reputation = 10;
        public int gifts = 1;
        public int researchPoints = 0;
        public int familiarFedCount = 0;
        public int totalPotionsBrewed = 0;
        public int totalPotionsSold = 0;
        public int totalCustomersServed = 0;
        public int dayGoldEarned = 0;
        public int dayPotionsBrewed = 0;
        public int dayPotionsSold = 0;
        public int dayCustomersServed = 0;
        public int flowStreak = 0;
        public int bestFlowStreak = 0;
        public int totalQuestsClaimed = 0;
        public int tutorialStep = 0; // 0 = Step 1 (Pick 2 Ings), 1 = Step 2 (Brew), 2 = Step 3 (Serve/Claim), 3 = Completed
        public int totalTransmutations = 0;
        public int totalHerbsHarvested = 0;
        public string activeDecorThemeId = "twilight_plum";
        public List<string> unlockedDecorThemeIds = new List<string>();
        public List<GardenPlotState> gardenPlots = new List<GardenPlotState>();
        public ActiveExpeditionState activeExpedition = new ActiveExpeditionState();
        public int totalExpeditionsCompleted = 0;
        public int royalSealsEarned = 0;
        public int philosophersStoneCount = 0;
        public int contractCycleCount = 0;
        public string currentWeatherId = "weather_sunny_solstice";
        public List<AgingCellarSlotState> agingCellarSlots = new List<AgingCellarSlotState>();
        public ActiveStoryEncounterState activeEncounter = null;
        public int totalAgedPotionsHarvested = 0;
        public int totalStoryEncountersResolved = 0;
        public List<string> resolvedEncounterIds = new List<string>();
        public List<string> claimedAchievementIds = new List<string>();
        public List<KeyValueInt> labResearchLevels = new List<KeyValueInt>();
        public List<CustomerFriendshipState> customerFriendships = new List<CustomerFriendshipState>();
        public List<string> ownedFamiliarToyIds = new List<string>();
        public string equippedFamiliarToyId = "";
        public List<string> unlockedCompanionRelicIds = new List<string>();
        public int totalHeartLevelUps = 0;
        public ShiftDifficultyMode preferredDifficultyMode = ShiftDifficultyMode.Normal;
        public int totalShiftStars = 0;

        public List<KeyValueInt> ingredientInventory = new List<KeyValueInt>();
        public List<CraftedPotion> potionInventory = new List<CraftedPotion>();
        public List<string> discoveredRecipeIds = new List<string>();
        public List<KeyValueInt> bestRecipeQuality = new List<KeyValueInt>();
        public List<KeyValueInt> upgradeLevels = new List<KeyValueInt>();
        public List<KeyValueInt> customerAffinity = new List<KeyValueInt>();
        public List<ObjectiveRuntimeState> activeObjectives = new List<ObjectiveRuntimeState>();
        public List<string> completedObjectiveHistory = new List<string>();
        public List<ContractRuntimeState> contractStates = new List<ContractRuntimeState>();
    }

    [Serializable]
    public class DayEndSummaryReport
    {
        public int completedDay;
        public int nextDay;
        public int potionsBrewed;
        public int potionsSold;
        public int customersServed;
        public int goldEarned;
        public int currentReputation;
        public int currentChapter;
        public string morningHarvestSummary;
        public string morningWeatherForecast;
        public string morningStoryEncounterNotice;
        public int shiftStarsEarned;
        public int shiftTargetCustomers;
        public int shiftCustomersMissed;
        public int shiftStarBonusGold;
        public ShiftDifficultyMode shiftDifficulty;
        public string newlyUnlockedFeatureNotice;
    }

    /// <summary>
    /// Serializable data-driven content container for external JSON modding, live balance tuning,
    /// and future Chapter/DLC expansions (Assets/Resources/TinyAlchemistData/default_content_pack.json).
    /// </summary>
    [Serializable]
    public class ContentPackData
    {
        public string packVersion = "1.0.0";
        public List<IngredientDef> ingredients = new List<IngredientDef>();
        public List<RecipeDef> recipes = new List<RecipeDef>();
        public List<CustomerDef> customers = new List<CustomerDef>();
        public List<ObjectiveDef> objectives = new List<ObjectiveDef>();
        public List<ContractDef> contracts = new List<ContractDef>();
        public List<UpgradeDef> upgrades = new List<UpgradeDef>();
        public List<ChapterDef> chapters = new List<ChapterDef>();
        public List<DailyWeatherDef> weathers = new List<DailyWeatherDef>();
        public List<StoryEncounterDef> encounters = new List<StoryEncounterDef>();
    }
}

