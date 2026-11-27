using System;

namespace TinyAlchemist.Core
{
    [Flags]
    public enum StateChangeFlags
    {
        None = 0,
        Currencies = 1 << 0,       // Gold, Reputation, Gifts, Day, Chapter
        Ingredients = 1 << 1,      // 3 Ingredient Bowls counts
        FormulaPreview = 1 << 2,   // Selected Ingredient A/B & Open Grimoire sketch
        PotionShelf = 1 << 3,      // Crafted potions on the shelf
        CustomerOrders = 1 << 4,   // Active customer requests
        Objectives = 1 << 5,       // 2x2 Crown Quest Board progress
        ContractsAndUpgrades = 1 << 6, // Guild contracts & Studio upgrades
        All = ~0
    }

    /// <summary>
    /// Decoupled, zero-allocation event bus allowing gameplay systems to notify UI views
    /// of exact state changes without rebuilding unaffected UI hierarchies.
    /// </summary>
    public static class GameEventBus
    {
        public static event Action<StateChangeFlags> OnStateDirty;

        public static void Publish(StateChangeFlags flags)
        {
            OnStateDirty?.Invoke(flags);
        }
    }
}

