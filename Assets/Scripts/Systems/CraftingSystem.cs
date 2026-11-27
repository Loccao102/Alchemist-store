using System;
using System.Collections.Generic;
using TinyAlchemist.Config;
using TinyAlchemist.Models;
using UnityEngine;

namespace TinyAlchemist.Systems
{
    public static class CraftingSystem
    {
        // Matches Reference Image 1's 9-slot bar: [?][?][?][?][?][✨][✨][✨][💥]
        public const int TotalTimingSlots = 9;
        public const int FirstSparkleSlot = 5;
        public const int CenterSparkleSlot = 6;
        public const int LastSparkleSlot = 7;
        public const int OverheatBurnSlot = 8;

        public static int GetSlotIndexFromNormalizedPosition(float normalizedPos)
        {
            float clamped = Mathf.Clamp01(normalizedPos);
            int slot = Mathf.FloorToInt(clamped * TotalTimingSlots);
            return Mathf.Clamp(slot, 0, TotalTimingSlots - 1);
        }

        public static TimingSlotType GetSlotType(int slotIndex)
        {
            if (slotIndex >= FirstSparkleSlot && slotIndex <= LastSparkleSlot)
                return TimingSlotType.Sparkle;
            if (slotIndex >= OverheatBurnSlot)
                return TimingSlotType.Overheat;
            return TimingSlotType.Mystery;
        }

        /// <summary>
        /// Evaluates a single needle strike (0.0 to 1.0) on the 9-slot Arcane Timing Bar.
        /// Slot 6 (approx 0.667..0.778, center ~0.722) is the bullseye ✨ slot (100% strike score).
        /// Slots 5 & 7 are adjacent ✨ sparkle slots (82%..94% strike score).
        /// Slots 0..4 are [?] underheated slots (35%..72% strike score).
        /// Slot 8 is [💥] burnt/overheated slot (15% strike score).
        /// </summary>
        public static float EvaluateStrikeAccuracy(float normalizedPos, int spoonUpgradeLevel = 1)
        {
            float clamped = Mathf.Clamp01(normalizedPos);
            int slot = GetSlotIndexFromNormalizedPosition(clamped);

            // Center of slot 6 is 6.5 / 9.0 = 0.7222f
            float idealCenter = (CenterSparkleSlot + 0.5f) / TotalTimingSlots;
            float distFromBullseye = Mathf.Abs(clamped - idealCenter);

            // Spoon upgrade grants slight forgiveness on timing distance
            float spoonGrace = Mathf.Max(0, spoonUpgradeLevel - 1) * 0.012f;
            float effectiveDist = Mathf.Max(0f, distFromBullseye - spoonGrace);

            if (slot == OverheatBurnSlot)
            {
                // Burnt slot [💥]
                return Mathf.Clamp(18f + (spoonUpgradeLevel - 1) * 3f, 15f, 32f);
            }

            if (slot == CenterSparkleSlot)
            {
                // Bullseye ✨ slot! 94..100
                float precision = 1f - Mathf.Clamp01(effectiveDist / (0.5f / TotalTimingSlots));
                return Mathf.Lerp(95f, 100f, precision);
            }

            if (slot == FirstSparkleSlot || slot == LastSparkleSlot)
            {
                // Outer ✨ slots! 82..94
                float maxSparkleDist = 1.5f / TotalTimingSlots;
                float t = 1f - Mathf.Clamp01(effectiveDist / maxSparkleDist);
                return Mathf.Lerp(82f, 94f, t);
            }

            // Slots 0..4 [?] Mystery / Underheated slots: scales from 35 (slot 0) to 74 (near slot 5)
            float progressToSparkle = Mathf.Clamp01(clamped / ((float)FirstSparkleSlot / TotalTimingSlots));
            return Mathf.Lerp(35f, 74f, progressToSparkle);
        }

        public static QualityTier GetQualityTier(int score)
        {
            if (score >= 95) return QualityTier.Perfect;
            if (score >= 85) return QualityTier.Excellent;
            if (score >= 70) return QualityTier.Good;
            if (score >= 50) return QualityTier.Normal;
            if (score >= 30) return QualityTier.Poor;
            return QualityTier.Failed;
        }

        public static float GetQualityPriceMultiplier(QualityTier tier)
        {
            switch (tier)
            {
                case QualityTier.Perfect: return 1.75f;
                case QualityTier.Excellent: return 1.40f;
                case QualityTier.Good: return 1.15f;
                case QualityTier.Normal: return 1.00f;
                case QualityTier.Poor: return 0.65f;
                default: return 0.35f;
            }
        }

        public static int GetStarRating(int qualityScore)
        {
            if (qualityScore >= 95) return 5;
            if (qualityScore >= 85) return 4;
            if (qualityScore >= 70) return 3;
            if (qualityScore >= 50) return 2;
            return 1;
        }

        /// <summary>
        /// Deterministic Quality Calculation combining player strike skill, ingredient stability,
        /// recipe synergy, and cauldron/spoon upgrades.
        /// </summary>
        public static int CalculatePotionQuality(
            IngredientDef ingA,
            IngredientDef ingB,
            IList<float> normalizedStrikes,
            int cauldronLevel,
            int spoonLevel)
        {
            if (ingA == null || ingB == null) return 0;

            float avgStrikeScore = 0f;
            int burnCount = 0;
            if (normalizedStrikes != null && normalizedStrikes.Count > 0)
            {
                for (int i = 0; i < normalizedStrikes.Count; i++)
                {
                    int slot = GetSlotIndexFromNormalizedPosition(normalizedStrikes[i]);
                    if (slot == OverheatBurnSlot) burnCount++;
                    avgStrikeScore += EvaluateStrikeAccuracy(normalizedStrikes[i], spoonLevel);
                }
                avgStrikeScore /= normalizedStrikes.Count;
            }
            else
            {
                avgStrikeScore = 50f;
            }

            // Ingredient stability bonus: average stability is 5..9 -> maps to -2 .. +5
            float avgStability = (ingA.stability + ingB.stability) * 0.5f;
            float stabilityBonus = (avgStability - 6.0f) * 1.4f;

            // Recipe match synergy bonus
            RecipeDef matchedRecipe = GameContentDatabase.FindMatchingRecipe(ingA.id, ingB.id);
            float recipeBonus = matchedRecipe != null ? 3.5f : 0f;

            // Equipment bonus (Cauldron Lv 1 = +0, Lv 5 = +12)
            float cauldronBonus = Mathf.Max(0, cauldronLevel - 1) * 3.0f;

            // Burn penalty if multiple strikes hit the [💥] slot
            float burnPenalty = burnCount >= 2 ? 12f : (burnCount == 1 ? 4f : 0f);

            float rawScore = avgStrikeScore + stabilityBonus + recipeBonus + cauldronBonus - burnPenalty;
            return Mathf.Clamp(Mathf.RoundToInt(rawScore), 0, 100);
        }

        public static CraftedPotion CreateCraftedPotion(
            string ingAId,
            string ingBId,
            IList<float> normalizedStrikes,
            int cauldronLevel,
            int spoonLevel,
            int grimoireLevel,
            int chapterNumber,
            ICollection<string> discoveredRecipes,
            IDictionary<string, int> bestQualityRecords)
        {
            IngredientDef ingA = GameContentDatabase.GetIngredient(ingAId);
            IngredientDef ingB = GameContentDatabase.GetIngredient(ingBId);
            if (ingA == null || ingB == null) return null;

            int qualityScore = CalculatePotionQuality(ingA, ingB, normalizedStrikes, cauldronLevel, spoonLevel);
            QualityTier tier = GetQualityTier(qualityScore);
            int stars = GetStarRating(qualityScore);

            RecipeDef matched = GameContentDatabase.FindMatchingRecipe(ingAId, ingBId);
            string recipeId;
            string potionName;
            PotionType potionType;
            int basePrice;

            if (matched != null)
            {
                recipeId = matched.id;
                potionName = matched.displayName;
                potionType = matched.potionType;
                basePrice = matched.basePrice;
            }
            else
            {
                // Matches Reference Image 2: "Dangerous Experiment" / Curious Concoction!
                recipeId = "experimental_concoction";
                potionName = "Dangerous Experiment";
                potionType = PotionType.Experimental;
                basePrice = Mathf.RoundToInt((ingA.buyCost + ingB.buyCost) * 1.45f);
            }

            bool isNewDiscovery = false;
            if (matched != null && discoveredRecipes != null && !discoveredRecipes.Contains(recipeId) && tier != QualityTier.Failed)
            {
                discoveredRecipes.Add(recipeId);
                isNewDiscovery = true;
            }

            bool isRecord = false;
            if (bestQualityRecords != null)
            {
                if (!bestQualityRecords.TryGetValue(recipeId, out int prevBest) || qualityScore > prevBest)
                {
                    bestQualityRecords[recipeId] = qualityScore;
                    isRecord = true;
                }
            }

            float grimoireBonus = 1f + Mathf.Max(0, grimoireLevel - 1) * 0.12f;
            float chapterPrestige = chapterNumber >= 5 ? 1.25f : 1.0f;
            int finalPrice = Mathf.Max(5, Mathf.RoundToInt(basePrice * GetQualityPriceMultiplier(tier) * grimoireBonus * chapterPrestige));

            return new CraftedPotion
            {
                instanceId = Guid.NewGuid().ToString("N").Substring(0, 8),
                recipeId = recipeId,
                displayName = potionName,
                potionType = potionType,
                qualityScore = qualityScore,
                qualityTier = tier,
                starRating = stars,
                sellValue = finalPrice,
                isNewDiscovery = isNewDiscovery,
                isPersonalRecord = isRecord,
                ingredientA = ingAId,
                ingredientB = ingBId
            };
        }
    }
}

