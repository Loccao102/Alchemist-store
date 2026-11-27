using System.Collections.Generic;
using System.Linq;
using TinyAlchemist.Models;
using UnityEngine;

namespace TinyAlchemist.Config
{
    public static class GameContentDatabase
    {
        public static readonly List<IngredientDef> Ingredients = new List<IngredientDef>
        {
            // BOWL 1: HERBS & FLOWERS (4)
            new IngredientDef
            {
                id = "sun_rose",
                displayName = "Mystic Rose",
                category = IngredientCategory.Herb,
                healing = 7, fire = 1, nature = 6, magic = 5, stability = 8,
                buyCost = 18, unlockChapter = 1,
                primaryColor = new Color(0.96f, 0.44f, 0.65f),
                secondaryColor = new Color(0.35f, 0.72f, 0.48f),
                iconStyle = "rose",
                shortDesc = "Fragrant pastel rose with warm restorative aura."
            },
            new IngredientDef
            {
                id = "moonflower",
                displayName = "Moonflower",
                category = IngredientCategory.Herb,
                healing = 8, fire = 0, nature = 6, magic = 4, stability = 8,
                buyCost = 15, unlockChapter = 1,
                primaryColor = new Color(0.75f, 0.68f, 0.98f),
                secondaryColor = new Color(0.98f, 0.92f, 0.60f),
                iconStyle = "moonflower",
                shortDesc = "Blooms under moonlight; rich in soothing vitality."
            },
            new IngredientDef
            {
                id = "blue_mint",
                displayName = "Blue Mint",
                category = IngredientCategory.Herb,
                healing = 4, fire = 0, nature = 8, magic = 3, stability = 9,
                buyCost = 14, unlockChapter = 1,
                primaryColor = new Color(0.42f, 0.85f, 0.78f),
                secondaryColor = new Color(0.24f, 0.62f, 0.56f),
                iconStyle = "mint",
                shortDesc = "Cooling mint leaf that stabilizes volatile brews."
            },
            new IngredientDef
            {
                id = "mandrake_root",
                displayName = "Mandrake Root",
                category = IngredientCategory.Herb,
                healing = 9, fire = 2, nature = 9, magic = 6, stability = 6,
                buyCost = 34, unlockChapter = 2,
                primaryColor = new Color(0.76f, 0.54f, 0.36f),
                secondaryColor = new Color(0.45f, 0.80f, 0.42f),
                iconStyle = "mandrake",
                shortDesc = "Sleepy root creature bursting with ancient earth life."
            },

            // BOWL 2: MONSTER CURIOS (4)
            new IngredientDef
            {
                id = "pink_pouch",
                displayName = "Pixie Dust Pouch",
                category = IngredientCategory.Curio,
                healing = 5, fire = 2, nature = 4, magic = 8, stability = 8,
                buyCost = 20, unlockChapter = 1,
                primaryColor = new Color(0.96f, 0.66f, 0.80f),
                secondaryColor = new Color(0.98f, 0.85f, 0.50f),
                iconStyle = "pouch",
                shortDesc = "Velvet pouch tied with gold cord, sparkling with fairy charm."
            },
            new IngredientDef
            {
                id = "fire_mushroom",
                displayName = "Fire Mushroom",
                category = IngredientCategory.Curio,
                healing = 0, fire = 9, nature = 3, magic = 2, stability = 5,
                buyCost = 22, unlockChapter = 1,
                primaryColor = new Color(0.95f, 0.38f, 0.32f),
                secondaryColor = new Color(1.0f, 0.86f, 0.45f),
                iconStyle = "mushroom",
                shortDesc = "Warm spotted cap harvested from volcanic caverns."
            },
            new IngredientDef
            {
                id = "skull_charm",
                displayName = "Imp Skull Charm",
                category = IngredientCategory.Curio,
                healing = 1, fire = 6, nature = 1, magic = 8, stability = 5,
                buyCost = 26, unlockChapter = 1,
                primaryColor = new Color(0.92f, 0.90f, 0.94f),
                secondaryColor = new Color(0.58f, 0.42f, 0.72f),
                iconStyle = "skull",
                shortDesc = "Tiny carved bone relic used for mischievous hexes."
            },
            new IngredientDef
            {
                id = "amber_feather",
                displayName = "Phoenix Plume",
                category = IngredientCategory.Curio,
                healing = 6, fire = 8, nature = 2, magic = 7, stability = 7,
                buyCost = 36, unlockChapter = 3,
                primaryColor = new Color(0.98f, 0.60f, 0.25f),
                secondaryColor = new Color(1.0f, 0.88f, 0.42f),
                iconStyle = "feather",
                shortDesc = "Radiant tail feather that never loses its inner warmth."
            },

            // BOWL 3: MYSTIC CRYSTALS (4)
            new IngredientDef
            {
                id = "crystal_dust",
                displayName = "Amethyst Prism",
                category = IngredientCategory.Crystal,
                healing = 2, fire = 2, nature = 3, magic = 10, stability = 7,
                buyCost = 24, unlockChapter = 1,
                primaryColor = new Color(0.68f, 0.50f, 0.98f),
                secondaryColor = new Color(0.88f, 0.76f, 1.0f),
                iconStyle = "quartz",
                shortDesc = "Pure arcane crystal shard that amplifies mana potency."
            },
            new IngredientDef
            {
                id = "ruby_gem",
                displayName = "Ember Ruby",
                category = IngredientCategory.Crystal,
                healing = 2, fire = 10, nature = 1, magic = 6, stability = 6,
                buyCost = 28, unlockChapter = 2,
                primaryColor = new Color(0.95f, 0.25f, 0.45f),
                secondaryColor = new Color(1.0f, 0.68f, 0.76f),
                iconStyle = "ruby",
                shortDesc = "Faceted crimson gem pulsing with dragonfire."
            },
            new IngredientDef
            {
                id = "emerald_dew",
                displayName = "Veridiana Gem",
                category = IngredientCategory.Crystal,
                healing = 6, fire = 0, nature = 10, magic = 5, stability = 8,
                buyCost = 30, unlockChapter = 2,
                primaryColor = new Color(0.28f, 0.86f, 0.54f),
                secondaryColor = new Color(0.75f, 0.98f, 0.84f),
                iconStyle = "emerald",
                shortDesc = "Crystallized forest dew prized by master gardeners."
            },
            new IngredientDef
            {
                id = "star_opal",
                displayName = "Celestial Opal",
                category = IngredientCategory.Crystal,
                healing = 8, fire = 6, nature = 7, magic = 10, stability = 8,
                buyCost = 48, unlockChapter = 4,
                primaryColor = new Color(0.62f, 0.88f, 1.0f),
                secondaryColor = new Color(0.98f, 0.72f, 0.96f),
                iconStyle = "opal",
                shortDesc = "Legendary iridescent gemstone fallen from the night sky."
            }
        };

        // 10 DISCOVERABLE RECIPES ACROSS 6 POTION TYPES
        public static readonly List<RecipeDef> Recipes = new List<RecipeDef>
        {
            new RecipeDef
            {
                id = "rose_charm_elixir",
                displayName = "Rose Ribbon Elixir",
                potionType = PotionType.CharmLuck,
                ingredientA = "sun_rose",
                ingredientB = "pink_pouch",
                basePrice = 68,
                rarityStars = 2,
                unlockChapter = 1,
                discoveryHint = "Combine a fragrant Mystic Rose with a velvet Pixie Dust Pouch.",
                effectDescription = "Wraps the drinker in a cozy ribbon of luck and charisma.",
                liquidColor = new Color(0.98f, 0.48f, 0.74f),
                accentColor = new Color(0.98f, 0.84f, 0.46f),
                bottleStyle = "striped"
            },
            new RecipeDef
            {
                id = "moon_healing_draught",
                displayName = "Moonflower Healing Potion",
                potionType = PotionType.Healing,
                ingredientA = "moonflower",
                ingredientB = "blue_mint",
                basePrice = 60,
                rarityStars = 1,
                unlockChapter = 1,
                discoveryHint = "Blend soothing Moonflower with refreshing Blue Mint.",
                effectDescription = "Gently mends bruises and restores weary adventurers.",
                liquidColor = new Color(0.96f, 0.36f, 0.58f),
                accentColor = new Color(0.65f, 0.95f, 0.85f),
                bottleStyle = "round"
            },
            new RecipeDef
            {
                id = "mana_starlight_brew",
                displayName = "Starlight Mana Draught",
                potionType = PotionType.ArcaneMana,
                ingredientA = "moonflower",
                ingredientB = "crystal_dust",
                basePrice = 76,
                rarityStars = 2,
                unlockChapter = 1,
                discoveryHint = "Infuse Moonflower petals with an Amethyst Prism.",
                effectDescription = "Restores spellcasting focus with liquid starlight.",
                liquidColor = new Color(0.58f, 0.46f, 0.98f),
                accentColor = new Color(0.88f, 0.80f, 1.0f),
                bottleStyle = "tall"
            },
            new RecipeDef
            {
                id = "thief_hex_tonic",
                displayName = "Shadow Hex Phial",
                potionType = PotionType.CharmLuck,
                ingredientA = "skull_charm",
                ingredientB = "fire_mushroom",
                basePrice = 84,
                rarityStars = 2,
                unlockChapter = 1,
                discoveryHint = "Simmer an Imp Skull Charm with a volatile Fire Mushroom.",
                effectDescription = "Playfully hexes sticky-fingered thieves with purple sparks.",
                liquidColor = new Color(0.38f, 0.28f, 0.52f),
                accentColor = new Color(0.92f, 0.42f, 0.68f),
                bottleStyle = "tall"
            },
            new RecipeDef
            {
                id = "sprout_garden_tonic",
                displayName = "Verdant Bloom Tonic",
                potionType = PotionType.NatureGrowth,
                ingredientA = "blue_mint",
                ingredientB = "emerald_dew",
                basePrice = 88,
                rarityStars = 3,
                unlockChapter = 2,
                discoveryHint = "Unite cooling Blue Mint with a forest Veridiana Gem.",
                effectDescription = "Causes seedlings and rare pumpkins to blossom overnight.",
                liquidColor = new Color(0.30f, 0.86f, 0.56f),
                accentColor = new Color(0.88f, 0.98f, 0.62f),
                bottleStyle = "round"
            },
            new RecipeDef
            {
                id = "dragon_fire_guard",
                displayName = "Ember Shield Elixir",
                potionType = PotionType.FireGuard,
                ingredientA = "fire_mushroom",
                ingredientB = "ruby_gem",
                basePrice = 96,
                rarityStars = 3,
                unlockChapter = 2,
                discoveryHint = "Fuse a Fire Mushroom with a glowing Ember Ruby.",
                effectDescription = "Grants cozy fireproof scales against dragon sneezes.",
                liquidColor = new Color(0.98f, 0.44f, 0.24f),
                accentColor = new Color(1.0f, 0.86f, 0.36f),
                bottleStyle = "heart"
            },
            new RecipeDef
            {
                id = "forest_root_panacea",
                displayName = "Mandrake Panacea",
                potionType = PotionType.Healing,
                ingredientA = "mandrake_root",
                ingredientB = "pink_pouch",
                basePrice = 104,
                rarityStars = 3,
                unlockChapter = 2,
                discoveryHint = "Soothe an earthy Mandrake Root inside a Pixie Dust Pouch.",
                effectDescription = "High-potency restorative brew for knights and paladins.",
                liquidColor = new Color(0.94f, 0.38f, 0.52f),
                accentColor = new Color(0.98f, 0.88f, 0.56f),
                bottleStyle = "heart"
            },
            new RecipeDef
            {
                id = "knight_valor_elixir",
                displayName = "Solar Valor Potion",
                potionType = PotionType.FireGuard,
                ingredientA = "sun_rose",
                ingredientB = "amber_feather",
                basePrice = 112,
                rarityStars = 4,
                unlockChapter = 3,
                discoveryHint = "Pair a Mystic Rose with a radiant Phoenix Plume.",
                effectDescription = "Fills the heart with warm courage and unbreakable resolve.",
                liquidColor = new Color(1.0f, 0.62f, 0.28f),
                accentColor = new Color(1.0f, 0.92f, 0.54f),
                bottleStyle = "striped"
            },
            new RecipeDef
            {
                id = "owl_astral_sight",
                displayName = "Astral Sight Elixir",
                potionType = PotionType.ArcaneMana,
                ingredientA = "crystal_dust",
                ingredientB = "amber_feather",
                basePrice = 124,
                rarityStars = 4,
                unlockChapter = 3,
                discoveryHint = "Harmonic resonance between Amethyst Prism and Phoenix Plume.",
                effectDescription = "Lets scholars read invisible constellations and ancient runes.",
                liquidColor = new Color(0.46f, 0.72f, 0.98f),
                accentColor = new Color(0.96f, 0.82f, 1.0f),
                bottleStyle = "crystal"
            },
            new RecipeDef
            {
                id = "royal_philosopher_elixir",
                displayName = "Royal Starlight Panacea",
                potionType = PotionType.RoyalElixir,
                ingredientA = "mandrake_root",
                ingredientB = "star_opal",
                basePrice = 165,
                rarityStars = 5,
                unlockChapter = 4,
                discoveryHint = "Crown an ancient Mandrake Root with a Celestial Opal.",
                effectDescription = "The crowning masterpiece of the Royal Alchemy Guild.",
                liquidColor = new Color(0.84f, 0.52f, 0.98f),
                accentColor = new Color(1.0f, 0.90f, 0.45f),
                bottleStyle = "royal"
            },
            // --- 14 EXPANDED DISCOVERABLE RECIPES (#11 .. #24) ---
            new RecipeDef
            {
                id = "mint_soothing_balm",
                displayName = "Frostmint Rose Balm",
                potionType = PotionType.Healing,
                ingredientA = "sun_rose",
                ingredientB = "blue_mint",
                basePrice = 64,
                rarityStars = 1,
                unlockChapter = 1,
                discoveryHint = "Pair a fragrant Mystic Rose with cooling Blue Mint leaves.",
                effectDescription = "Calms fevers and leaves a refreshing rose-mint aroma.",
                liquidColor = new Color(0.95f, 0.54f, 0.72f),
                accentColor = new Color(0.55f, 0.95f, 0.85f),
                bottleStyle = "round"
            },
            new RecipeDef
            {
                id = "pixie_mana_spark",
                displayName = "Pixie Sparkle Tonic",
                potionType = PotionType.ArcaneMana,
                ingredientA = "pink_pouch",
                ingredientB = "crystal_dust",
                basePrice = 78,
                rarityStars = 2,
                unlockChapter = 1,
                discoveryHint = "Sprinkle a Pixie Dust Pouch over an Amethyst Prism.",
                effectDescription = "Makes apprentice wands fizz with glittering fairy mana.",
                liquidColor = new Color(0.78f, 0.52f, 0.98f),
                accentColor = new Color(1.0f, 0.88f, 0.55f),
                bottleStyle = "striped"
            },
            new RecipeDef
            {
                id = "ember_rose_tea",
                displayName = "Blazing Rose Infusion",
                potionType = PotionType.FireGuard,
                ingredientA = "sun_rose",
                ingredientB = "fire_mushroom",
                basePrice = 74,
                rarityStars = 2,
                unlockChapter = 1,
                discoveryHint = "Steep a Mystic Rose alongside a warm Fire Mushroom.",
                effectDescription = "Warms chilly paws during snowy mountain patrols.",
                liquidColor = new Color(0.98f, 0.46f, 0.42f),
                accentColor = new Color(1.0f, 0.86f, 0.50f),
                bottleStyle = "heart"
            },
            new RecipeDef
            {
                id = "moon_lullaby_tonic",
                displayName = "Dreamweaver Lullaby",
                potionType = PotionType.CharmLuck,
                ingredientA = "moonflower",
                ingredientB = "pink_pouch",
                basePrice = 72,
                rarityStars = 2,
                unlockChapter = 1,
                discoveryHint = "Dust a Moonflower petal with a velvet Pixie Dust Pouch.",
                effectDescription = "Brings sweet prophetic dreams and lucky morning stars.",
                liquidColor = new Color(0.82f, 0.64f, 0.98f),
                accentColor = new Color(0.98f, 0.85f, 0.75f),
                bottleStyle = "round"
            },
            new RecipeDef
            {
                id = "shadow_prism_draught",
                displayName = "Phantom Veil Draught",
                potionType = PotionType.ArcaneMana,
                ingredientA = "skull_charm",
                ingredientB = "crystal_dust",
                basePrice = 86,
                rarityStars = 2,
                unlockChapter = 1,
                discoveryHint = "Channel an Amethyst Prism through an Imp Skull Charm.",
                effectDescription = "Turns the drinker's cloak into shimmering twilight mist.",
                liquidColor = new Color(0.48f, 0.36f, 0.78f),
                accentColor = new Color(0.85f, 0.75f, 1.0f),
                bottleStyle = "tall"
            },
            new RecipeDef
            {
                id = "mint_mushroom_catalyst",
                displayName = "Truffle Sprout Catalyst",
                potionType = PotionType.NatureGrowth,
                ingredientA = "blue_mint",
                ingredientB = "fire_mushroom",
                basePrice = 80,
                rarityStars = 2,
                unlockChapter = 1,
                discoveryHint = "Balance hot Fire Mushroom spores with cool Blue Mint.",
                effectDescription = "Helps gourmet forest mushrooms double in size overnight.",
                liquidColor = new Color(0.44f, 0.82f, 0.64f),
                accentColor = new Color(0.98f, 0.64f, 0.44f),
                bottleStyle = "round"
            },
            new RecipeDef
            {
                id = "emerald_rose_nectar",
                displayName = "Queen's Garden Nectar",
                potionType = PotionType.NatureGrowth,
                ingredientA = "sun_rose",
                ingredientB = "emerald_dew",
                basePrice = 94,
                rarityStars = 3,
                unlockChapter = 2,
                discoveryHint = "Feed a Mystic Rose with a drop of Veridiana Gem dew.",
                effectDescription = "Causes singing rosebushes to bloom in royal courtyards.",
                liquidColor = new Color(0.36f, 0.88f, 0.62f),
                accentColor = new Color(0.98f, 0.56f, 0.76f),
                bottleStyle = "heart"
            },
            new RecipeDef
            {
                id = "ruby_skull_hex",
                displayName = "Crimson Jester Hex",
                potionType = PotionType.CharmLuck,
                ingredientA = "skull_charm",
                ingredientB = "ruby_gem",
                basePrice = 98,
                rarityStars = 3,
                unlockChapter = 2,
                discoveryHint = "Set a glowing Ember Ruby into an Imp Skull Charm.",
                effectDescription = "Makes sneaky bandits dance a silly jig until they return stolen loot.",
                liquidColor = new Color(0.88f, 0.24f, 0.48f),
                accentColor = new Color(1.0f, 0.82f, 0.42f),
                bottleStyle = "striped"
            },
            new RecipeDef
            {
                id = "mandrake_crystal_tonic",
                displayName = "Ancient Earth Mana",
                potionType = PotionType.ArcaneMana,
                ingredientA = "mandrake_root",
                ingredientB = "crystal_dust",
                basePrice = 102,
                rarityStars = 3,
                unlockChapter = 2,
                discoveryHint = "Ground an Amethyst Prism within a sleepy Mandrake Root.",
                effectDescription = "Grants druids deep communion with ancient ley lines.",
                liquidColor = new Color(0.56f, 0.48f, 0.92f),
                accentColor = new Color(0.62f, 0.88f, 0.52f),
                bottleStyle = "crystal"
            },
            new RecipeDef
            {
                id = "emerald_mandrake_elixir",
                displayName = "Elder Grove Vitalizer",
                potionType = PotionType.NatureGrowth,
                ingredientA = "mandrake_root",
                ingredientB = "emerald_dew",
                basePrice = 108,
                rarityStars = 3,
                unlockChapter = 2,
                discoveryHint = "Awaken a Mandrake Root with a forest Veridiana Gem.",
                effectDescription = "Revives ancient orchards and golden honey-berry trees.",
                liquidColor = new Color(0.26f, 0.84f, 0.48f),
                accentColor = new Color(0.92f, 0.98f, 0.58f),
                bottleStyle = "crystal"
            },
            new RecipeDef
            {
                id = "phoenix_healing_tears",
                displayName = "Phoenix Rebirth Tears",
                potionType = PotionType.Healing,
                ingredientA = "moonflower",
                ingredientB = "amber_feather",
                basePrice = 128,
                rarityStars = 4,
                unlockChapter = 3,
                discoveryHint = "Cradle a radiant Phoenix Plume in Moonflower petals.",
                effectDescription = "Legendary restorative draught that mends any battle wound.",
                liquidColor = new Color(0.98f, 0.46f, 0.62f),
                accentColor = new Color(1.0f, 0.90f, 0.46f),
                bottleStyle = "heart"
            },
            new RecipeDef
            {
                id = "phoenix_ruby_inferno",
                displayName = "Dragonheart Inferno Brew",
                potionType = PotionType.FireGuard,
                ingredientA = "amber_feather",
                ingredientB = "ruby_gem",
                basePrice = 136,
                rarityStars = 4,
                unlockChapter = 3,
                discoveryHint = "Unite a Phoenix Plume with a dragonfire Ember Ruby.",
                effectDescription = "Lets knights walk unharmed through volcanic dragon lairs.",
                liquidColor = new Color(0.98f, 0.34f, 0.24f),
                accentColor = new Color(1.0f, 0.88f, 0.38f),
                bottleStyle = "royal"
            },
            new RecipeDef
            {
                id = "opal_pixie_miracle",
                displayName = "Starlight Wish Perfume",
                potionType = PotionType.CharmLuck,
                ingredientA = "pink_pouch",
                ingredientB = "star_opal",
                basePrice = 154,
                rarityStars = 5,
                unlockChapter = 4,
                discoveryHint = "Infuse a Celestial Opal inside a velvet Pixie Dust Pouch.",
                effectDescription = "Dazzling royal perfume that bends fortune in your favor.",
                liquidColor = new Color(0.94f, 0.58f, 0.96f),
                accentColor = new Color(0.68f, 0.94f, 1.0f),
                bottleStyle = "royal"
            },
            new RecipeDef
            {
                id = "celestial_phoenix_crown",
                displayName = "Sun & Stars Sovereign Elixir",
                potionType = PotionType.RoyalElixir,
                ingredientA = "amber_feather",
                ingredientB = "star_opal",
                basePrice = 185,
                rarityStars = 5,
                unlockChapter = 4,
                discoveryHint = "Fuse a radiant Phoenix Plume with a fallen Celestial Opal.",
                effectDescription = "Immortal radiance brewed only for the Sovereign Crown.",
                liquidColor = new Color(0.98f, 0.74f, 0.32f),
                accentColor = new Color(0.72f, 0.92f, 1.0f),
                bottleStyle = "royal"
            },
            // --- 6 ENDGAME MYTHIC & PHILOSOPHER RECIPES (#25 .. #30 for Days 20-60) ---
            new RecipeDef
            {
                id = "celestial_rose_ambrosia",
                displayName = "Celestial Rose Ambrosia",
                potionType = PotionType.RoyalElixir,
                ingredientA = "sun_rose",
                ingredientB = "star_opal",
                basePrice = 210,
                rarityStars = 5,
                unlockChapter = 5,
                discoveryHint = "Crown a fragrant Mystic Rose with a fallen Celestial Opal.",
                effectDescription = "Royal ambrosia served at the Sovereign's Golden Jubilee.",
                liquidColor = new Color(0.98f, 0.56f, 0.84f),
                accentColor = new Color(0.72f, 0.96f, 1.0f),
                bottleStyle = "royal"
            },
            new RecipeDef
            {
                id = "lunar_eclipse_panacea",
                displayName = "Lunar Eclipse Panacea",
                potionType = PotionType.Healing,
                ingredientA = "moonflower",
                ingredientB = "star_opal",
                basePrice = 205,
                rarityStars = 5,
                unlockChapter = 5,
                discoveryHint = "Bathe a Moonflower blossom in Celestial Opal starlight.",
                effectDescription = "Miraculous panacea that restores vitality and youthful glow.",
                liquidColor = new Color(0.76f, 0.62f, 0.98f),
                accentColor = new Color(0.98f, 0.94f, 0.64f),
                bottleStyle = "heart"
            },
            new RecipeDef
            {
                id = "astral_singularity_tonic",
                displayName = "Astral Singularity Tonic",
                potionType = PotionType.ArcaneMana,
                ingredientA = "crystal_dust",
                ingredientB = "star_opal",
                basePrice = 225,
                rarityStars = 5,
                unlockChapter = 6,
                discoveryHint = "Resonate an Amethyst Prism with a Celestial Opal.",
                effectDescription = "Condenses a miniature galaxy of pure mana inside a crystal phial.",
                liquidColor = new Color(0.42f, 0.58f, 0.98f),
                accentColor = new Color(0.82f, 0.96f, 1.0f),
                bottleStyle = "crystal"
            },
            new RecipeDef
            {
                id = "supernova_dragon_sovereign",
                displayName = "Supernova Dragon Sovereign",
                potionType = PotionType.FireGuard,
                ingredientA = "ruby_gem",
                ingredientB = "star_opal",
                basePrice = 235,
                rarityStars = 5,
                unlockChapter = 6,
                discoveryHint = "Ignite a Celestial Opal with a crimson Ember Ruby.",
                effectDescription = "Grants the drinker the solar immunity of an Elder Star-Dragon.",
                liquidColor = new Color(0.98f, 0.36f, 0.44f),
                accentColor = new Color(1.0f, 0.90f, 0.48f),
                bottleStyle = "royal"
            },
            new RecipeDef
            {
                id = "world_tree_genesis_nectar",
                displayName = "World-Tree Genesis Nectar",
                potionType = PotionType.NatureGrowth,
                ingredientA = "emerald_dew",
                ingredientB = "star_opal",
                basePrice = 245,
                rarityStars = 5,
                unlockChapter = 7,
                discoveryHint = "Harmonize a forest Veridiana Gem with a Celestial Opal.",
                effectDescription = "One drop can awaken an entire enchanted forest in winter.",
                liquidColor = new Color(0.28f, 0.92f, 0.64f),
                accentColor = new Color(0.84f, 0.98f, 0.72f),
                bottleStyle = "crystal"
            },
            new RecipeDef
            {
                id = "philosophers_fate_phial",
                displayName = "Philosopher's Fate Phial",
                potionType = PotionType.CharmLuck,
                ingredientA = "skull_charm",
                ingredientB = "star_opal",
                basePrice = 260,
                rarityStars = 5,
                unlockChapter = 8,
                discoveryHint = "Transmute an Imp Skull Charm with the light of a Celestial Opal.",
                effectDescription = "Turns any misfortune into golden serendipity.",
                liquidColor = new Color(0.88f, 0.48f, 0.98f),
                accentColor = new Color(1.0f, 0.88f, 0.42f),
                bottleStyle = "royal"
            }
        };

        // 5 CUTE ANIMAL CUSTOMER TYPES
        public static readonly List<CustomerDef> Customers = new List<CustomerDef>
        {
            new CustomerDef
            {
                id = "pip_rabbit",
                displayName = "Pip Clover",
                title = "Rabbit Gardener",
                speciesStyle = "rabbit",
                preferredType = PotionType.NatureGrowth,
                secondaryType = PotionType.Healing,
                minQualityScore = 50,
                budgetMultiplier = 1.15f,
                patienceSeconds = 95f,
                unlockChapter = 1,
                greetingLine = "Hop-hop! My moon-carrots need a gentle boost today!",
                successLine = "Oh my whiskers, it sparkles! My garden will thrive!",
                themeColor = new Color(0.46f, 0.84f, 0.62f)
            },
            new CustomerDef
            {
                id = "whiskers_knight",
                displayName = "Sir Whiskers",
                title = "Cat Paladin",
                speciesStyle = "cat_knight",
                preferredType = PotionType.Healing,
                secondaryType = PotionType.Experimental,
                minQualityScore = 55,
                budgetMultiplier = 1.25f,
                patienceSeconds = 90f,
                unlockChapter = 1,
                greetingLine = "Purr-ings, Alchemist! Have you a healing draught or bold experiment?",
                successLine = "By the Silver Paw, this brew is worthy of the Royal Guard!",
                themeColor = new Color(0.95f, 0.56f, 0.72f)
            },
            new CustomerDef
            {
                id = "ignis_dragon",
                displayName = "Ignis",
                title = "Baby Dragon",
                speciesStyle = "baby_dragon",
                preferredType = PotionType.FireGuard,
                secondaryType = PotionType.CharmLuck,
                minQualityScore = 60,
                budgetMultiplier = 1.30f,
                patienceSeconds = 85f,
                unlockChapter = 1,
                greetingLine = "*Achoo!* Oops, singed my scarf again! Got something warm or fireproof?",
                successLine = "Yum! Tastes like toasted marshmallows and rubies!",
                themeColor = new Color(0.98f, 0.54f, 0.34f)
            },
            new CustomerDef
            {
                id = "vixen_merchant",
                displayName = "Lady Vixen",
                title = "Fox Collector",
                speciesStyle = "fox_merchant",
                preferredType = PotionType.CharmLuck,
                secondaryType = PotionType.ArcaneMana,
                minQualityScore = 68,
                budgetMultiplier = 1.45f,
                patienceSeconds = 80f,
                unlockChapter = 1,
                greetingLine = "Only dazzling bottles for my boutique, darling! Show me your finest.",
                successLine = "Exquisite craftsmanship! Take a generous tip, little alchemist.",
                themeColor = new Color(0.88f, 0.48f, 0.92f)
            },
            new CustomerDef
            {
                id = "archimedes_owl",
                displayName = "Archimedes",
                title = "Owl Archmage",
                speciesStyle = "owl_wizard",
                preferredType = PotionType.ArcaneMana,
                secondaryType = PotionType.RoyalElixir,
                minQualityScore = 72,
                budgetMultiplier = 1.55f,
                patienceSeconds = 85f,
                unlockChapter = 2,
                greetingLine = "Hoo-hoo! The astral charts call for a high-purity mana or royal elixir.",
                successLine = "Remarkable resonance! The Grand Observatory commends your skill.",
                themeColor = new Color(0.52f, 0.68f, 0.98f)
            },
            new CustomerDef
            {
                id = "barnaby_bear",
                displayName = "Chef Barnaby",
                title = "Bear Pastry Chef",
                speciesStyle = "bear_chef",
                preferredType = PotionType.NatureGrowth,
                secondaryType = PotionType.CharmLuck,
                minQualityScore = 58,
                budgetMultiplier = 1.35f,
                patienceSeconds = 95f,
                unlockChapter = 1,
                greetingLine = "Good morning! My honey-berry tarts need a sweet botanical glaze!",
                successLine = "Magnifique! The Royal Bakery will smell like starlight and roses!",
                themeColor = new Color(0.86f, 0.62f, 0.36f)
            },
            new CustomerDef
            {
                id = "sly_raccoon",
                displayName = "Sly Shadowpaw",
                title = "Masked Raccoon Rogue",
                speciesStyle = "raccoon_thief",
                preferredType = PotionType.CharmLuck,
                secondaryType = PotionType.Experimental,
                minQualityScore = 62,
                budgetMultiplier = 1.40f,
                patienceSeconds = 78f,
                unlockChapter = 2,
                greetingLine = "Psst! Got a mischievous hex phial or wild experiment for tonight's heist?",
                successLine = "Hehehe! Pure alchemy magic—keep the change, partner!",
                themeColor = new Color(0.58f, 0.48f, 0.76f)
            },
            new CustomerDef
            {
                id = "celestia_unicorn",
                displayName = "Lady Celestia",
                title = "Unicorn Royal Envoy",
                speciesStyle = "unicorn_envoy",
                preferredType = PotionType.RoyalElixir,
                secondaryType = PotionType.Healing,
                minQualityScore = 78,
                budgetMultiplier = 1.65f,
                patienceSeconds = 88f,
                unlockChapter = 3,
                greetingLine = "Greetings from the Crystal Spire. May I sample your purest royal elixir?",
                successLine = "Sublime radiance! Her Majesty's court shall sing of your shop!",
                themeColor = new Color(0.96f, 0.72f, 0.98f)
            }
        };

        // 15 DAILY OBJECTIVES (Displayed 4 at a time in the 2x2 Crown Quest Board)
        public static readonly List<ObjectiveDef> Objectives = new List<ObjectiveDef>
        {
            new ObjectiveDef
            {
                id = "obj_01_brew_2",
                dayIndex = 1,
                title = "Brew 2 Potions in the Cauldron",
                objectiveType = ObjectiveType.BrewCount,
                targetValue = 2, minQualityParam = 0,
                rewardGold = 60, rewardRep = 12, rewardGifts = 0,
                rewardIngredientId = "moonflower", rewardIngredientCount = 2,
                iconStyle = "potion", isOptionalChallenge = false
            },
            new ObjectiveDef
            {
                id = "obj_02_feed_familiar",
                dayIndex = 1,
                title = "Pamper & Feed your Cat Familiar 3 times",
                objectiveType = ObjectiveType.FeedFamiliar,
                targetValue = 3, minQualityParam = 0,
                rewardGold = 40, rewardRep = 15, rewardGifts = 1,
                rewardIngredientId = "", rewardIngredientCount = 0,
                iconStyle = "familiar", isOptionalChallenge = false
            },
            new ObjectiveDef
            {
                id = "obj_03_serve_customer",
                dayIndex = 1,
                title = "Hand over a Potion to a Customer",
                objectiveType = ObjectiveType.ServeCustomer,
                targetValue = 2, minQualityParam = 0,
                rewardGold = 80, rewardRep = 15, rewardGifts = 0,
                rewardIngredientId = "sun_rose", rewardIngredientCount = 2,
                iconStyle = "paladin", isOptionalChallenge = false
            },
            new ObjectiveDef
            {
                id = "obj_04_good_quality",
                dayIndex = 1,
                title = "Achieve a Good+ Potion (Score 70+)",
                objectiveType = ObjectiveType.ReachQuality,
                targetValue = 1, minQualityParam = 70,
                rewardGold = 75, rewardRep = 18, rewardGifts = 1,
                rewardIngredientId = "crystal_dust", rewardIngredientCount = 1,
                iconStyle = "hex", isOptionalChallenge = true
            },
            new ObjectiveDef
            {
                id = "obj_05_earn_gold_180",
                dayIndex = 2,
                title = "Earn 180 Gold from Sales & Orders",
                objectiveType = ObjectiveType.EarnGold,
                targetValue = 180, minQualityParam = 0,
                rewardGold = 70, rewardRep = 20, rewardGifts = 0,
                rewardIngredientId = "fire_mushroom", rewardIngredientCount = 2,
                iconStyle = "gold", isOptionalChallenge = false
            },
            new ObjectiveDef
            {
                id = "obj_06_discover_3",
                dayIndex = 2,
                title = "Discover 3 Potion Recipes in Grimoire",
                objectiveType = ObjectiveType.DiscoverRecipe,
                targetValue = 3, minQualityParam = 0,
                rewardGold = 90, rewardRep = 22, rewardGifts = 1,
                rewardIngredientId = "pink_pouch", rewardIngredientCount = 2,
                iconStyle = "book", isOptionalChallenge = false
            },
            new ObjectiveDef
            {
                id = "obj_07_brew_experiment",
                dayIndex = 2,
                title = "Brew 2 Curious or Hex Concoctions",
                objectiveType = ObjectiveType.BrewExperiment,
                targetValue = 2, minQualityParam = 0,
                rewardGold = 100, rewardRep = 20, rewardGifts = 0,
                rewardIngredientId = "skull_charm", rewardIngredientCount = 2,
                iconStyle = "potion", isOptionalChallenge = true
            },
            new ObjectiveDef
            {
                id = "obj_08_upgrade_1",
                dayIndex = 3,
                title = "Upgrade any Studio Equipment once",
                objectiveType = ObjectiveType.UpgradeEquipment,
                targetValue = 1, minQualityParam = 0,
                rewardGold = 110, rewardRep = 25, rewardGifts = 1,
                rewardIngredientId = "mandrake_root", rewardIngredientCount = 2,
                iconStyle = "upgrade", isOptionalChallenge = false
            },
            new ObjectiveDef
            {
                id = "obj_09_excellent_brew",
                dayIndex = 3,
                title = "Craft an Excellent Potion (Score 85+)",
                objectiveType = ObjectiveType.ReachQuality,
                targetValue = 1, minQualityParam = 85,
                rewardGold = 125, rewardRep = 28, rewardGifts = 1,
                rewardIngredientId = "ruby_gem", rewardIngredientCount = 2,
                iconStyle = "hex", isOptionalChallenge = true
            },
            new ObjectiveDef
            {
                id = "obj_10_serve_5",
                dayIndex = 4,
                title = "Serve 5 Happy Shop Customers",
                objectiveType = ObjectiveType.ServeCustomer,
                targetValue = 5, minQualityParam = 0,
                rewardGold = 140, rewardRep = 30, rewardGifts = 1,
                rewardIngredientId = "emerald_dew", rewardIngredientCount = 2,
                iconStyle = "paladin", isOptionalChallenge = false
            },
            new ObjectiveDef
            {
                id = "obj_11_discover_5",
                dayIndex = 4,
                title = "Unlock 5 Recipes in your Grimoire",
                objectiveType = ObjectiveType.DiscoverRecipe,
                targetValue = 5, minQualityParam = 0,
                rewardGold = 150, rewardRep = 35, rewardGifts = 1,
                rewardIngredientId = "amber_feather", rewardIngredientCount = 2,
                iconStyle = "book", isOptionalChallenge = false
            },
            new ObjectiveDef
            {
                id = "obj_12_feed_familiar_8",
                dayIndex = 5,
                title = "Feed your Familiar 8 Cozy Treats",
                objectiveType = ObjectiveType.FeedFamiliar,
                targetValue = 8, minQualityParam = 0,
                rewardGold = 130, rewardRep = 30, rewardGifts = 2,
                rewardIngredientId = "", rewardIngredientCount = 0,
                iconStyle = "familiar", isOptionalChallenge = false
            },
            new ObjectiveDef
            {
                id = "obj_13_sell_8",
                dayIndex = 5,
                title = "Sell or Deliver 8 Potions Total",
                objectiveType = ObjectiveType.SellCount,
                targetValue = 8, minQualityParam = 0,
                rewardGold = 175, rewardRep = 35, rewardGifts = 1,
                rewardIngredientId = "star_opal", rewardIngredientCount = 1,
                iconStyle = "gold", isOptionalChallenge = false
            },
            new ObjectiveDef
            {
                id = "obj_14_perfect_brew",
                dayIndex = 6,
                title = "Masterpiece: Brew a Perfect Potion (95+)",
                objectiveType = ObjectiveType.ReachQuality,
                targetValue = 1, minQualityParam = 95,
                rewardGold = 240, rewardRep = 50, rewardGifts = 2,
                rewardIngredientId = "star_opal", rewardIngredientCount = 2,
                iconStyle = "hex", isOptionalChallenge = true
            },
            new ObjectiveDef
            {
                id = "obj_15_earn_1000",
                dayIndex = 7,
                title = "Milestone: Accumulate 1,000 Gold Revenue",
                objectiveType = ObjectiveType.EarnGold,
                targetValue = 1000, minQualityParam = 0,
                rewardGold = 300, rewardRep = 65, rewardGifts = 3,
                rewardIngredientId = "star_opal", rewardIngredientCount = 2,
                iconStyle = "gold", isOptionalChallenge = false
            },
            new ObjectiveDef
            {
                id = "obj_16_discover_10",
                dayIndex = 5,
                title = "Scholar: Unlock 10 Recipes in Grimoire",
                objectiveType = ObjectiveType.DiscoverRecipe,
                targetValue = 10, minQualityParam = 0,
                rewardGold = 210, rewardRep = 45, rewardGifts = 2,
                rewardIngredientId = "emerald_dew", rewardIngredientCount = 2,
                iconStyle = "book", isOptionalChallenge = false
            },
            new ObjectiveDef
            {
                id = "obj_17_hex_brew_4",
                dayIndex = 6,
                title = "Hex a Thief: Brew 4 Hex or Experiment Potions",
                objectiveType = ObjectiveType.BrewExperiment,
                targetValue = 4, minQualityParam = 0,
                rewardGold = 190, rewardRep = 40, rewardGifts = 1,
                rewardIngredientId = "skull_charm", rewardIngredientCount = 3,
                iconStyle = "hex", isOptionalChallenge = true
            },
            new ObjectiveDef
            {
                id = "obj_18_serve_12",
                dayIndex = 6,
                title = "Hospitality: Serve 12 Visitors in your Shop",
                objectiveType = ObjectiveType.ServeCustomer,
                targetValue = 12, minQualityParam = 0,
                rewardGold = 250, rewardRep = 55, rewardGifts = 2,
                rewardIngredientId = "amber_feather", rewardIngredientCount = 2,
                iconStyle = "paladin", isOptionalChallenge = false
            },
            new ObjectiveDef
            {
                id = "obj_19_discover_16",
                dayIndex = 7,
                title = "Archmage Encyclopedia: Discover 16 Recipes",
                objectiveType = ObjectiveType.DiscoverRecipe,
                targetValue = 16, minQualityParam = 0,
                rewardGold = 320, rewardRep = 70, rewardGifts = 2,
                rewardIngredientId = "star_opal", rewardIngredientCount = 2,
                iconStyle = "book", isOptionalChallenge = false
            },
            new ObjectiveDef
            {
                id = "obj_20_perfect_3",
                dayIndex = 8,
                title = "Grandmaster: Craft 3 Perfect Potions (95+)",
                objectiveType = ObjectiveType.ReachQuality,
                targetValue = 3, minQualityParam = 95,
                rewardGold = 400, rewardRep = 90, rewardGifts = 3,
                rewardIngredientId = "star_opal", rewardIngredientCount = 3,
                iconStyle = "hex", isOptionalChallenge = true
            }
        };

        // 5 SPECIAL GUILD CONTRACTS
        public static readonly List<ContractDef> Contracts = new List<ContractDef>
        {
            new ContractDef
            {
                id = "contract_knight_supply",
                title = "Knight's Supply",
                patronName = "Sir Whiskers — Silver Guard",
                description = "Deliver 3 Healing Potions with Quality 70+ for the border patrol.",
                requiredPotionType = PotionType.Healing,
                requiredCount = 3,
                minQualityScore = 70,
                requiredRepToUnlock = 0,
                rewardGold = 240,
                rewardRep = 35,
                bonusRewardText = "+2 Mandrake Roots",
                bonusIngredientId = "mandrake_root",
                bonusIngredientCount = 2
            },
            new ContractDef
            {
                id = "contract_garden_festival",
                title = "Moonlit Garden Bloom",
                patronName = "Pip Clover — Village Greenhouse",
                description = "Deliver 2 Nature Growth Tonics with Quality 70+ for the harvest fair.",
                requiredPotionType = PotionType.NatureGrowth,
                requiredCount = 2,
                minQualityScore = 70,
                requiredRepToUnlock = 25,
                rewardGold = 230,
                rewardRep = 40,
                bonusRewardText = "+2 Veridiana Gems",
                bonusIngredientId = "emerald_dew",
                bonusIngredientCount = 2
            },
            new ContractDef
            {
                id = "contract_dragon_request",
                title = "Dragon's Request",
                patronName = "Ignis — Ember Hatchery",
                description = "Create 3 Fire-Guard Potions (at least Good/Excellent quality 75+).",
                requiredPotionType = PotionType.FireGuard,
                requiredCount = 3,
                minQualityScore = 75,
                requiredRepToUnlock = 50,
                rewardGold = 320,
                rewardRep = 50,
                bonusRewardText = "+3 Fire Mushrooms & +2 Phoenix Plumes",
                bonusIngredientId = "amber_feather",
                bonusIngredientCount = 2
            },
            new ContractDef
            {
                id = "contract_boutique_gala",
                title = "Midnight Velvet Gala",
                patronName = "Lady Vixen — Starlight Boutique",
                description = "Deliver 3 Charm/Hex Potions with Excellent Quality (85+).",
                requiredPotionType = PotionType.CharmLuck,
                requiredCount = 3,
                minQualityScore = 85,
                requiredRepToUnlock = 80,
                rewardGold = 420,
                rewardRep = 65,
                bonusRewardText = "+2 Celestial Opals",
                bonusIngredientId = "star_opal",
                bonusIngredientCount = 2
            },
            new ContractDef
            {
                id = "contract_royal_alchemist",
                title = "The Royal Alchemist",
                patronName = "Archmage Archimedes — Royal Court",
                description = "Deliver 1 Perfect (95+) Royal Elixir to claim the Royal Seal.",
                requiredPotionType = PotionType.RoyalElixir,
                requiredCount = 1,
                minQualityScore = 95,
                requiredRepToUnlock = 120,
                rewardGold = 650,
                rewardRep = 100,
                bonusRewardText = "Royal Alchemist Crown & +3 Celestial Opals",
                bonusIngredientId = "star_opal",
                bonusIngredientCount = 3
            },
            new ContractDef
            {
                id = "contract_honey_banquet",
                title = "Royal Bakery Banquet",
                patronName = "Chef Barnaby — Honey-Berry Kitchen",
                description = "Deliver 3 Nature Growth Tonics (Quality 75+) for the King's feast.",
                requiredPotionType = PotionType.NatureGrowth,
                requiredCount = 3,
                minQualityScore = 75,
                requiredRepToUnlock = 40,
                rewardGold = 310,
                rewardRep = 48,
                bonusRewardText = "+3 Mandrake Roots & +2 Veridiana Gems",
                bonusIngredientId = "mandrake_root",
                bonusIngredientCount = 3
            },
            new ContractDef
            {
                id = "contract_masquerade_hex",
                title = "Phantom Masquerade",
                patronName = "Sly Shadowpaw — Twilight Guild",
                description = "Deliver 3 Arcane Mana Draughts (Quality 80+) for the moonlit ball.",
                requiredPotionType = PotionType.ArcaneMana,
                requiredCount = 3,
                minQualityScore = 80,
                requiredRepToUnlock = 65,
                rewardGold = 380,
                rewardRep = 58,
                bonusRewardText = "+3 Ember Rubies",
                bonusIngredientId = "ruby_gem",
                bonusIngredientCount = 3
            },
            new ContractDef
            {
                id = "contract_unicorn_coronation",
                title = "Starlight Spire Coronation",
                patronName = "Lady Celestia — Crystal Spire",
                description = "Deliver 2 Excellent+ (88+) Royal Elixirs for the Spire Coronation.",
                requiredPotionType = PotionType.RoyalElixir,
                requiredCount = 2,
                minQualityScore = 88,
                requiredRepToUnlock = 150,
                rewardGold = 820,
                rewardRep = 130,
                bonusRewardText = "+4 Celestial Opals & +3 Phoenix Plumes",
                bonusIngredientId = "star_opal",
                bonusIngredientCount = 4
            },
            new ContractDef
            {
                id = "contract_elder_grove_revival",
                title = "World-Tree Solstice Rite",
                patronName = "Pip Clover — Grand Botanical Council",
                description = "Deliver 4 Excellent+ (85+) Nature Growth Tonics for the World-Tree.",
                requiredPotionType = PotionType.NatureGrowth,
                requiredCount = 4,
                minQualityScore = 85,
                requiredRepToUnlock = 240,
                rewardGold = 950,
                rewardRep = 160,
                bonusRewardText = "+5 Veridiana Gems & +3 Celestial Opals",
                bonusIngredientId = "emerald_dew",
                bonusIngredientCount = 5
            },
            new ContractDef
            {
                id = "contract_drake_volcano_expedition",
                title = "Volcanic Citadel Garrison",
                patronName = "Sir Whiskers & Ignis — Dragon Guard",
                description = "Deliver 4 Excellent+ (88+) Fire-Guard Elixirs for the Citadel.",
                requiredPotionType = PotionType.FireGuard,
                requiredCount = 4,
                minQualityScore = 88,
                requiredRepToUnlock = 380,
                rewardGold = 1250,
                rewardRep = 210,
                bonusRewardText = "+5 Phoenix Plumes & +4 Ember Rubies",
                bonusIngredientId = "amber_feather",
                bonusIngredientCount = 5
            },
            new ContractDef
            {
                id = "contract_astral_conclave",
                title = "Conclave of the Seven Stars",
                patronName = "Archmage Archimedes — Astral Conclave",
                description = "Deliver 4 Perfect/Excellent (90+) Arcane Mana Elixirs.",
                requiredPotionType = PotionType.ArcaneMana,
                requiredCount = 4,
                minQualityScore = 90,
                requiredRepToUnlock = 600,
                rewardGold = 1650,
                rewardRep = 280,
                bonusRewardText = "+5 Celestial Opals",
                bonusIngredientId = "star_opal",
                bonusIngredientCount = 5
            },
            new ContractDef
            {
                id = "contract_sovereign_philosopher",
                title = "The Sovereign's Philosopher Decree",
                patronName = "Her Majesty's Golden Court",
                description = "Deliver 3 Perfect (95+) Royal Elixirs for the Eternal Crown.",
                requiredPotionType = PotionType.RoyalElixir,
                requiredCount = 3,
                minQualityScore = 95,
                requiredRepToUnlock = 950,
                rewardGold = 2400,
                rewardRep = 400,
                bonusRewardText = "Sovereign Seal & +6 Celestial Opals",
                bonusIngredientId = "star_opal",
                bonusIngredientCount = 6
            }
        };

        // 5 DAILY MOON & MARKET FORECAST MODIFIERS
        public static readonly List<DailyMarketModifierDef> DailyModifiers = new List<DailyMarketModifierDef>
        {
            new DailyMarketModifierDef
            {
                eventType = DailyMarketEventType.FullMoonSurge,
                title = "🌕 Full Moon Resonance",
                description = "Healing Potions gain +6 Quality & +20% Sell Value today!",
                boostedPotionType = PotionType.Healing,
                bonusQuality = 6,
                sellPriceMultiplier = 1.20f,
                reputationMultiplier = 1.0f
            },
            new DailyMarketModifierDef
            {
                eventType = DailyMarketEventType.SpringBloomFair,
                title = "🌸 Village Bloom Festival",
                description = "Nature Growth Tonics gain +6 Quality & +25% Sell Value!",
                boostedPotionType = PotionType.NatureGrowth,
                bonusQuality = 6,
                sellPriceMultiplier = 1.25f,
                reputationMultiplier = 1.10f
            },
            new DailyMarketModifierDef
            {
                eventType = DailyMarketEventType.EmberFestival,
                title = "🔥 Dragonfire Lantern Night",
                description = "Fire-Guard Elixirs gain +7 Quality & +25% Sell Value!",
                boostedPotionType = PotionType.FireGuard,
                bonusQuality = 7,
                sellPriceMultiplier = 1.25f,
                reputationMultiplier = 1.10f
            },
            new DailyMarketModifierDef
            {
                eventType = DailyMarketEventType.MeteorShower,
                title = "☄️ Starfall Meteor Shower",
                description = "Arcane Mana & Charm Potions gain +8 Quality & +25% Value!",
                boostedPotionType = PotionType.ArcaneMana,
                bonusQuality = 8,
                sellPriceMultiplier = 1.25f,
                reputationMultiplier = 1.15f
            },
            new DailyMarketModifierDef
            {
                eventType = DailyMarketEventType.RoyalGuildInspection,
                title = "👑 Royal Guild Inspection",
                description = "All Customer Orders & Royal Elixirs grant +35% Reputation & +20% Gold!",
                boostedPotionType = PotionType.RoyalElixir,
                bonusQuality = 8,
                sellPriceMultiplier = 1.20f,
                reputationMultiplier = 1.35f
            }
        };

        public static DailyMarketModifierDef GetDailyModifier(int dayIndex)
        {
            if (DailyModifiers.Count == 0) return null;
            int idx = Mathf.Abs(dayIndex - 1) % DailyModifiers.Count;
            return DailyModifiers[idx];
        }

        // 5 EQUIPMENT UPGRADES (10 Levels each for 60-Day Campaign Progression)
        public static readonly List<UpgradeDef> Upgrades = new List<UpgradeDef>
        {
            new UpgradeDef
            {
                upgradeType = UpgradeType.Cauldron,
                id = "upg_cauldron",
                displayName = "Star-Forged Cauldron",
                description = "Reinforces thermal stability and widens the ✨ Sparkle zone bonus.",
                maxLevel = 10,
                baseCost = 90,
                costScale = 1.50f,
                gameplayBenefitText = "+4 Base Quality & higher stability tolerance per level"
            },
            new UpgradeDef
            {
                upgradeType = UpgradeType.StirringSpoon,
                id = "upg_spoon",
                displayName = "Enchanted Wooden Ladle",
                description = "Calms the timing needle speed for easier ✨ Perfect strikes.",
                maxLevel = 10,
                baseCost = 85,
                costScale = 1.48f,
                gameplayBenefitText = "Slows Timing Bar needle & +3 timing grace per level"
            },
            new UpgradeDef
            {
                upgradeType = UpgradeType.IngredientBowls,
                id = "upg_bowls",
                displayName = "Crystal Preservation Bowls",
                description = "Keeps herbs and curios fresher and lowers market restock cost.",
                maxLevel = 10,
                baseCost = 80,
                costScale = 1.45f,
                gameplayBenefitText = "-8% Ingredient Buy Cost & +1 Morning Harvest per 2 levels"
            },
            new UpgradeDef
            {
                upgradeType = UpgradeType.GrimoireStand,
                id = "upg_grimoire",
                displayName = "Moonlit Grimoire Stand",
                description = "Illuminates hidden alchemy notes and boosts potion selling value.",
                maxLevel = 10,
                baseCost = 100,
                costScale = 1.50f,
                gameplayBenefitText = "+12% Potion Sell Value & clearer Recipe Hints per level"
            },
            new UpgradeDef
            {
                upgradeType = UpgradeType.FamiliarCushion,
                id = "upg_cushion",
                displayName = "Velvet Cat Familiar Cushion",
                description = "Your white cat purrs louder, charming customers for bigger tips.",
                maxLevel = 10,
                baseCost = 75,
                costScale = 1.45f,
                gameplayBenefitText = "+15% Customer Patience & +10% Reputation/Tip bonus per level"
            }
        };

        // 10 PROGRESSION CHAPTERS (Spanning Day 1 to Day 60 Endgame)
        public static readonly List<ChapterDef> Chapters = new List<ChapterDef>
        {
            new ChapterDef
            {
                chapterNumber = 1,
                title = "Chapter 1 — The Little Shop",
                subtitle = "Cozy Beginnings under the Moonlit Window",
                requiredRep = 0,
                requiredDay = 1,
                unlockedMechanicDesc = "Basic Herbs, Curios, Crystal Prism, and Arcane Timing Bar.",
                badgeColor = new Color(0.75f, 0.56f, 0.96f)
            },
            new ChapterDef
            {
                chapterNumber = 2,
                title = "Chapter 2 — The Enchanted Garden",
                subtitle = "Rare Roots, Veridiana Gems & Archmage Visitors",
                requiredRep = 45,
                requiredDay = 2,
                unlockedMechanicDesc = "Unlocks Mandrake Root, Ember Ruby, Veridiana Gem & Owl Wizard.",
                badgeColor = new Color(0.36f, 0.84f, 0.58f)
            },
            new ChapterDef
            {
                chapterNumber = 3,
                title = "Chapter 3 — The Mushroom Forest",
                subtitle = "Radiant Plumes & High-Heat Infusions",
                requiredRep = 110,
                requiredDay = 4,
                unlockedMechanicDesc = "Unlocks Phoenix Plume, Solar Valor & Starlight Astral Peak.",
                badgeColor = new Color(0.98f, 0.58f, 0.34f)
            },
            new ChapterDef
            {
                chapterNumber = 4,
                title = "Chapter 4 — The Crystal Cave",
                subtitle = "Celestial Opals & Masterwork Synthesis",
                requiredRep = 210,
                requiredDay = 7,
                unlockedMechanicDesc = "Unlocks Celestial Opal & 5-Star Royal Starlight Panacea.",
                badgeColor = new Color(0.46f, 0.78f, 0.98f)
            },
            new ChapterDef
            {
                chapterNumber = 5,
                title = "Chapter 5 — The Royal Alchemy Guild",
                subtitle = "Purveyor to the Crown & Weekly Inspector Trials",
                requiredRep = 350,
                requiredDay = 10,
                unlockedMechanicDesc = "Unlocks Celestial Ambrosia, Lunar Panacea & Royal Seals.",
                badgeColor = new Color(0.98f, 0.82f, 0.34f)
            },
            new ChapterDef
            {
                chapterNumber = 6,
                title = "Chapter 6 — Astral Conclave",
                subtitle = "Singularity Mana & Supernova Dragon Brews",
                requiredRep = 580,
                requiredDay = 15,
                unlockedMechanicDesc = "Unlocks Astral Singularity & Supernova Sovereign recipes.",
                badgeColor = new Color(0.56f, 0.48f, 0.98f)
            },
            new ChapterDef
            {
                chapterNumber = 7,
                title = "Chapter 7 — World-Tree Conservatory",
                subtitle = "Genesis Nectar & Ancient Botanical Mastery",
                requiredRep = 900,
                requiredDay = 22,
                unlockedMechanicDesc = "Unlocks World-Tree Genesis Nectar & Philosopher's Ascension.",
                badgeColor = new Color(0.28f, 0.88f, 0.62f)
            },
            new ChapterDef
            {
                chapterNumber = 8,
                title = "Chapter 8 — Sovereign's Sanctum",
                subtitle = "Fate Phials & High-Court Commissions",
                requiredRep = 1350,
                requiredDay = 30,
                unlockedMechanicDesc = "Unlocks Philosopher's Fate Phial & Tier III Guild Contracts.",
                badgeColor = new Color(0.96f, 0.44f, 0.68f)
            },
            new ChapterDef
            {
                chapterNumber = 9,
                title = "Chapter 9 — Archmage's Citadel",
                subtitle = "Master of All 30 Arcane Formulas",
                requiredRep = 1950,
                requiredDay = 42,
                unlockedMechanicDesc = "All 30 Recipes Boosted +15% Value & Double VIP Patron Rate.",
                badgeColor = new Color(0.38f, 0.84f, 0.98f)
            },
            new ChapterDef
            {
                chapterNumber = 10,
                title = "Chapter 10 — Eternal Philosopher's Legend",
                subtitle = "Supreme Grandmaster of the Fantasy Kingdom (Day 55-60+)",
                requiredRep = 2800,
                requiredDay = 55,
                unlockedMechanicDesc = "Crowning Endgame Mastery & Unlimited Philosopher's Stone Prestige.",
                badgeColor = new Color(1.0f, 0.86f, 0.28f)
            }
        };

        private static readonly Dictionary<string, IngredientDef> _ingredientCache = new Dictionary<string, IngredientDef>();
        private static readonly Dictionary<string, RecipeDef> _recipeCache = new Dictionary<string, RecipeDef>();
        private static readonly Dictionary<string, CustomerDef> _customerCache = new Dictionary<string, CustomerDef>();
        private static readonly Dictionary<string, ObjectiveDef> _objectiveCache = new Dictionary<string, ObjectiveDef>();
        private static bool _cachesBuilt;

        public const string DefaultResourcesJsonPath = "TinyAlchemistData/default_content_pack";

        public static void EnsureInitialized()
        {
            if (_cachesBuilt) return;
            TryLoadFromResourcesJson(DefaultResourcesJsonPath);
            RebuildLookupCaches();
        }

        public static void RebuildLookupCaches()
        {
            _ingredientCache.Clear();
            foreach (var i in Ingredients)
            {
                if (i != null && !string.IsNullOrEmpty(i.id)) _ingredientCache[i.id] = i;
            }

            _recipeCache.Clear();
            foreach (var r in Recipes)
            {
                if (r != null && !string.IsNullOrEmpty(r.id)) _recipeCache[r.id] = r;
            }

            _customerCache.Clear();
            foreach (var c in Customers)
            {
                if (c != null && !string.IsNullOrEmpty(c.id)) _customerCache[c.id] = c;
            }

            _objectiveCache.Clear();
            foreach (var o in Objectives)
            {
                if (o != null && !string.IsNullOrEmpty(o.id)) _objectiveCache[o.id] = o;
            }

            _cachesBuilt = true;
        }

        public static string ExportToJson(bool prettyPrint = true)
        {
            var pack = new ContentPackData
            {
                packVersion = "2.0.0",
                ingredients = new List<IngredientDef>(Ingredients),
                recipes = new List<RecipeDef>(Recipes),
                customers = new List<CustomerDef>(Customers),
                objectives = new List<ObjectiveDef>(Objectives),
                contracts = new List<ContractDef>(Contracts),
                upgrades = new List<UpgradeDef>(Upgrades),
                chapters = new List<ChapterDef>(Chapters),
                weathers = new List<DailyWeatherDef>(Weathers),
                encounters = new List<StoryEncounterDef>(Encounters)
            };
            return JsonUtility.ToJson(pack, prettyPrint);
        }

        public static bool ApplyContentPackJson(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return false;
            try
            {
                var pack = JsonUtility.FromJson<ContentPackData>(json);
                if (pack == null) return false;

                if (pack.ingredients != null && pack.ingredients.Count >= Ingredients.Count)
                {
                    Ingredients.Clear();
                    Ingredients.AddRange(pack.ingredients);
                }
                if (pack.recipes != null && pack.recipes.Count >= Recipes.Count)
                {
                    Recipes.Clear();
                    Recipes.AddRange(pack.recipes);
                }
                if (pack.customers != null && pack.customers.Count >= Customers.Count)
                {
                    Customers.Clear();
                    Customers.AddRange(pack.customers);
                }
                if (pack.objectives != null && pack.objectives.Count >= Objectives.Count)
                {
                    Objectives.Clear();
                    Objectives.AddRange(pack.objectives);
                }
                if (pack.contracts != null && pack.contracts.Count >= Contracts.Count)
                {
                    Contracts.Clear();
                    Contracts.AddRange(pack.contracts);
                }
                if (pack.upgrades != null && pack.upgrades.Count >= Upgrades.Count)
                {
                    Upgrades.Clear();
                    Upgrades.AddRange(pack.upgrades);
                }
                if (pack.chapters != null && pack.chapters.Count >= Chapters.Count)
                {
                    Chapters.Clear();
                    Chapters.AddRange(pack.chapters);
                }
                if (pack.weathers != null && pack.weathers.Count > 0)
                {
                    Weathers.Clear();
                    Weathers.AddRange(pack.weathers);
                }
                if (pack.encounters != null && pack.encounters.Count > 0)
                {
                    Encounters.Clear();
                    Encounters.AddRange(pack.encounters);
                }

                RebuildLookupCaches();
                return true;
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning($"[GameContentDatabase] Failed to parse ContentPackData JSON: {ex.Message}");
                return false;
            }
        }

        public static bool TryLoadFromResourcesJson(string resourcePath = DefaultResourcesJsonPath)
        {
            TextAsset asset = Resources.Load<TextAsset>(resourcePath);
            if (asset != null && !string.IsNullOrWhiteSpace(asset.text))
            {
                return ApplyContentPackJson(asset.text);
            }
            return false;
        }

        public static IngredientDef GetIngredient(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            if (!_cachesBuilt) RebuildLookupCaches();
            return _ingredientCache.TryGetValue(id, out var def) ? def : Ingredients.FirstOrDefault(i => i.id == id);
        }

        public static RecipeDef GetRecipe(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            if (!_cachesBuilt) RebuildLookupCaches();
            return _recipeCache.TryGetValue(id, out var def) ? def : Recipes.FirstOrDefault(r => r.id == id);
        }

        public static ObjectiveDef GetObjective(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            if (!_cachesBuilt) RebuildLookupCaches();
            return _objectiveCache.TryGetValue(id, out var def) ? def : Objectives.FirstOrDefault(o => o.id == id);
        }

        public static RecipeDef FindMatchingRecipe(string ingA, string ingB)
        {
            if (string.IsNullOrEmpty(ingA) || string.IsNullOrEmpty(ingB)) return null;
            for (int i = 0; i < Recipes.Count; i++)
            {
                var r = Recipes[i];
                if ((r.ingredientA == ingA && r.ingredientB == ingB) ||
                    (r.ingredientA == ingB && r.ingredientB == ingA))
                {
                    return r;
                }
            }
            return null;
        }

        public static CustomerDef GetCustomer(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            if (!_cachesBuilt) RebuildLookupCaches();
            return _customerCache.TryGetValue(id, out var def) ? def : Customers.FirstOrDefault(c => c.id == id);
        }

        public static UpgradeDef GetUpgrade(UpgradeType type)
        {
            for (int i = 0; i < Upgrades.Count; i++)
            {
                if (Upgrades[i].upgradeType == type) return Upgrades[i];
            }
            return null;
        }

        // 4 COZY SHOP DECOR THEMES (Unlockable Studio Aesthetics + Passive Tip Multipliers)
        public static readonly List<ShopDecorThemeDef> ShopDecorThemes = new List<ShopDecorThemeDef>
        {
            new ShopDecorThemeDef
            {
                id = "twilight_plum",
                displayName = "Twilight Plum Atelier",
                description = "Cozy amethyst walls, warm oak shelves & lilac starlight tablecloth.",
                costGold = 0,
                requiredRep = 0,
                bonusTipMultiplier = 0.00f,
                wallColor = new Color(0.24f, 0.16f, 0.36f),
                archColor = new Color(0.38f, 0.28f, 0.56f),
                tableColor = new Color(0.55f, 0.43f, 0.80f)
            },
            new ShopDecorThemeDef
            {
                id = "emerald_conservatory",
                displayName = "Emerald Herb Conservatory",
                description = "Lush botanical greenhouse walls & sage cloth (+6% Customer Gold Tips).",
                costGold = 180,
                requiredRep = 25,
                bonusTipMultiplier = 0.06f,
                wallColor = new Color(0.14f, 0.28f, 0.24f),
                archColor = new Color(0.24f, 0.46f, 0.38f),
                tableColor = new Color(0.32f, 0.58f, 0.48f)
            },
            new ShopDecorThemeDef
            {
                id = "royal_sunburst",
                displayName = "Royal Velvet & Gold",
                description = "Regal burgundy-plum walls & gilded velvet cloth (+12% Customer Gold Tips).",
                costGold = 380,
                requiredRep = 70,
                bonusTipMultiplier = 0.12f,
                wallColor = new Color(0.34f, 0.14f, 0.24f),
                archColor = new Color(0.56f, 0.26f, 0.36f),
                tableColor = new Color(0.68f, 0.36f, 0.48f)
            },
            new ShopDecorThemeDef
            {
                id = "starlight_astral",
                displayName = "Astral Observatory",
                description = "Deep midnight cosmos & celestial indigo cloth (+18% Customer Gold Tips).",
                costGold = 650,
                requiredRep = 140,
                bonusTipMultiplier = 0.18f,
                wallColor = new Color(0.11f, 0.15f, 0.34f),
                archColor = new Color(0.22f, 0.32f, 0.62f),
                tableColor = new Color(0.36f, 0.46f, 0.82f)
            }
        };

        public static ShopDecorThemeDef GetShopDecorTheme(string id)
        {
            if (string.IsNullOrEmpty(id)) return ShopDecorThemes[0];
            for (int i = 0; i < ShopDecorThemes.Count; i++)
            {
                if (ShopDecorThemes[i].id == id) return ShopDecorThemes[i];
            }
            return ShopDecorThemes[0];
        }

        // 3 FORAGING EXPEDITION ZONES (Scouted by Bramble the Hedgehog Apprentice)
        public static readonly List<ExpeditionZoneDef> ExpeditionZones = new List<ExpeditionZoneDef>
        {
            new ExpeditionZoneDef
            {
                id = "exp_whispering_meadow",
                displayName = "Whispering Meadow",
                description = "Gathers 3-5 fresh Herbs & Pixie Pouches (Completes after 1 Brew or Next Day).",
                unlockChapter = 1,
                costGold = 30,
                requiredBrews = 1,
                possibleIngredientIds = new[] { "sun_rose", "moonflower", "blue_mint", "pink_pouch" },
                minYield = 3,
                maxYield = 5,
                bonusRep = 5,
                bonusResearchPoints = 0
            },
            new ExpeditionZoneDef
            {
                id = "exp_cinder_cavern",
                displayName = "Cinder Crystal Cavern",
                description = "Gathers 3-4 Rare Curios & Gems + 8⭐ (Completes after 2 Brews or Next Day).",
                unlockChapter = 2,
                costGold = 65,
                requiredBrews = 2,
                possibleIngredientIds = new[] { "fire_mushroom", "mandrake_root", "crystal_dust", "ruby_ember", "emerald_dew" },
                minYield = 3,
                maxYield = 4,
                bonusRep = 8,
                bonusResearchPoints = 0
            },
            new ExpeditionZoneDef
            {
                id = "exp_astral_peak",
                displayName = "Starlight Astral Peak",
                description = "Gathers 3 Mythic Relics (Phoenix Feather, Starlight Opal) + 1🔬 & +15⭐!",
                unlockChapter = 3,
                costGold = 120,
                requiredBrews = 2,
                possibleIngredientIds = new[] { "phoenix_feather", "opal_star", "skull_charm", "ruby_ember", "emerald_dew" },
                minYield = 3,
                maxYield = 4,
                bonusRep = 15,
                bonusResearchPoints = 1
            }
        };

        public static ExpeditionZoneDef GetExpeditionZone(string id)
        {
            if (string.IsNullOrEmpty(id)) return ExpeditionZones[0];
            for (int i = 0; i < ExpeditionZones.Count; i++)
            {
                if (ExpeditionZones[i].id == id) return ExpeditionZones[i];
            }
            return ExpeditionZones[0];
        }

        // 8 PERMANENT ALCHEMIST ACHIEVEMENTS & HONORIFIC TITLES
        public static readonly List<AchievementDef> Achievements = new List<AchievementDef>
        {
            new AchievementDef
            {
                id = "ach_first_sparkle",
                title = "Apprentice of the Cauldron",
                description = "Brew 3 Potions in your Alchemy Cauldron.",
                honorificTitle = "Apprentice Brewer",
                rewardGold = 75, rewardRep = 10, rewardResearchPoints = 0, rewardGifts = 1
            },
            new AchievementDef
            {
                id = "ach_recipe_scholar",
                title = "Grimoire Scholar",
                description = "Discover 6 Potion Formulas in the Grimoire.",
                honorificTitle = "Formula Scholar",
                rewardGold = 120, rewardRep = 15, rewardResearchPoints = 1, rewardGifts = 0
            },
            new AchievementDef
            {
                id = "ach_greenhouse_botanist",
                title = "Moon-Dew Botanist",
                description = "Harvest 6 Fresh Herbs from your Window Garden Pots.",
                honorificTitle = "Master Botanist",
                rewardGold = 130, rewardRep = 18, rewardResearchPoints = 1, rewardGifts = 1
            },
            new AchievementDef
            {
                id = "ach_cat_whisperer",
                title = "Familiar's Soulmate",
                description = "Pamper or Feed your White Cat Familiar 5 times.",
                honorificTitle = "Cat Whisperer",
                rewardGold = 110, rewardRep = 16, rewardResearchPoints = 0, rewardGifts = 2
            },
            new AchievementDef
            {
                id = "ach_flow_virtuoso",
                title = "Arcane Rhythm Virtuoso",
                description = "Reach a 3x Alchemist Flow Streak (Good+ Brews in a row).",
                honorificTitle = "Rhythm Virtuoso",
                rewardGold = 150, rewardRep = 20, rewardResearchPoints = 1, rewardGifts = 0
            },
            new AchievementDef
            {
                id = "ach_transmute_savant",
                title = "Transmutation Savant",
                description = "Enchant or Fuse Potions 2 times on the Arcane Pad.",
                honorificTitle = "Arcane Savant",
                rewardGold = 160, rewardRep = 22, rewardResearchPoints = 1, rewardGifts = 1
            },
            new AchievementDef
            {
                id = "ach_royal_merchant",
                title = "Purveyor to the Kingdom",
                description = "Serve 8 Animal Visitors in your shop.",
                honorificTitle = "Royal Purveyor",
                rewardGold = 220, rewardRep = 30, rewardResearchPoints = 2, rewardGifts = 1
            },
            new AchievementDef
            {
                id = "ach_grandmaster_alchemist",
                title = "Grandmaster of Tiny Alchemist",
                description = "Discover 14+ Recipes & Master 5+ Formulas (85+ Quality).",
                honorificTitle = "👑 Grandmaster Alchemist",
                rewardGold = 450, rewardRep = 60, rewardResearchPoints = 3, rewardGifts = 3
            }
        };

        // 4 ARCANE RESEARCH LAB TECH TREE NODES (Permanent Laboratory Breakthroughs)
        public static readonly List<LabResearchNodeDef> LabResearchNodes = new List<LabResearchNodeDef>
        {
            new LabResearchNodeDef
            {
                id = "res_thermal_stabilizer",
                title = "Thermal Stabilizer Rune",
                description = "+4 Base Brew Quality per level & stabilizes volatile cauldrons.",
                costResearchPoints = 1,
                maxLevel = 3
            },
            new LabResearchNodeDef
            {
                id = "res_botanical_cloning",
                title = "Botanical Spore Cloning",
                description = "Every 3rd brew refunds +1 fresh Herb per level into your bowls.",
                costResearchPoints = 1,
                maxLevel = 3
            },
            new LabResearchNodeDef
            {
                id = "res_royal_appraisal",
                title = "Royal Guild Appraisal Seal",
                description = "+12% Gold Value on all brewed potions & customer sales per level.",
                costResearchPoints = 2,
                maxLevel = 3
            },
            new LabResearchNodeDef
            {
                id = "res_astral_distillation",
                title = "Astral Double-Distillation",
                description = "Brewing an Excellent/Perfect (85+) potion grants +20g bonus gold per level!",
                costResearchPoints = 2,
                maxLevel = 2
            }
        };

        public static readonly List<DailyWeatherDef> Weathers = new List<DailyWeatherDef>
        {
            new DailyWeatherDef
            {
                id = "weather_sunny_solstice",
                icon = "☀️",
                displayName = "Sunny Solstice",
                displayNameVi = "Hạ Chí Rực Rỡ",
                description = "Garden herbs grow twice as fast! Customers arrive in high spirits (+20% Patience).",
                descriptionVi = "Thảo dược trong vườn lớn nhanh gấp đôi! Khách ghé thăm vui tươi và kiên nhẫn hơn (+20%).",
                potionSellBonusPercent = 0,
                qualityBonusPoints = 0,
                customerPatienceMultiplier = 1.20f,
                isGardenGrowthBoosted = true
            },
            new DailyWeatherDef
            {
                id = "weather_moonlit_eclipse",
                icon = "🌘",
                displayName = "Moonlit Eclipse",
                displayNameVi = "Nguyệt Thực Huyền Ảo",
                description = "Arcane alignment grants +6 bonus Quality Points to all brews, with +5% sell value!",
                descriptionVi = "Các vì sao hội tụ ban tặng +6 điểm phẩm chất cho mọi bình thuốc luyện trong ngày (+5% giá bán)!",
                potionSellBonusPercent = 5,
                qualityBonusPoints = 6,
                customerPatienceMultiplier = 1.0f,
                isGardenGrowthBoosted = false
            },
            new DailyWeatherDef
            {
                id = "weather_starfall_shower",
                icon = "✨",
                displayName = "Starfall Shower",
                displayNameVi = "Mưa Tinh Tú",
                description = "Shooting stars shower the realm! Potion sell value +20% and expeditions return richer rewards.",
                descriptionVi = "Sao băng rơi khắp vương quốc! Giá bán dược phẩm tăng +20% và thám hiểm nhận thêm thưởng quý.",
                potionSellBonusPercent = 20,
                qualityBonusPoints = 3,
                customerPatienceMultiplier = 1.10f,
                isGardenGrowthBoosted = false
            },
            new DailyWeatherDef
            {
                id = "weather_abyssal_fog",
                icon = "🌫️",
                displayName = "Abyssal Fog",
                displayNameVi = "Sương Mù Vực Thẳm",
                description = "Mysterious fog blankets the valley. Desperate patrons pay +30% Gold for potent remedies!",
                descriptionVi = "Sương mù huyền bí bao phủ thung lũng. Khách hàng chi trả thêm +30% Vàng cho dược phẩm!",
                potionSellBonusPercent = 30,
                qualityBonusPoints = 0,
                customerPatienceMultiplier = 0.90f,
                isGardenGrowthBoosted = false
            },
            new DailyWeatherDef
            {
                id = "weather_golden_dew",
                icon = "🌾",
                displayName = "Golden Harvest Dew",
                displayNameVi = "Sương Thu Vàng Óng",
                description = "Blessed morning dew coats the land. Potions sell for +15% Gold and garden yields +1 extra herb!",
                descriptionVi = "Sương mai phước lành trải rộng. Mọi dược phẩm tăng +15% giá và thu hoạch vườn nhận thêm +1 thảo dược!",
                potionSellBonusPercent = 15,
                qualityBonusPoints = 2,
                customerPatienceMultiplier = 1.15f,
                isGardenGrowthBoosted = true
            }
        };

        public static readonly List<StoryEncounterDef> Encounters = new List<StoryEncounterDef>
        {
            new StoryEncounterDef
            {
                id = "enc_wandering_merchant",
                characterName = "Jasper",
                characterSpecies = "fox_merchant",
                title = "The Wandering Herbalist",
                titleVi = "Thương Nhân Du Mục Jasper",
                storyText = "Jasper unrolls a velvet satchel packed with fragrant seeds from distant kingdoms. 'Care for my rarest botanical stock at a traveler's discount?'",
                storyTextVi = "Jasper mở túi gấm chứa đầy hạt giống ngát hương từ viễn xứ. 'Bạn có muốn nhận lô hạt giống hiếm với giá ưu đãi cho người hành hương không?'",
                optionAText = "Buy 3 Rare Seeds (50g)",
                optionATextVi = "Mua 3 Hạt Giống Hiếm (50g)",
                optionBText = "Politely Decline",
                optionBTextVi = "Lịch Sự Từ Chối",
                unlockChapter = 1
            },
            new StoryEncounterDef
            {
                id = "enc_royal_envoy",
                characterName = "Lord Corvus",
                characterSpecies = "owl_wizard",
                title = "Imperial Decree",
                titleVi = "Chiếu Chỉ Triều Đình",
                storyText = "An imperial owl herald lands on your window with an urgent wax-sealed dispatch from the Capital: 'The Grand Chancellor urgently demands an elixir of Q70+!'",
                storyTextVi = "Một sứ giả cú hoàng gia đáp xuống bậu cửa với mật chỉ niêm phong sáp đỏ: 'Đại Thừa Tướng yêu cầu gấp một bình dược phẩm thượng hạng Q70+!'",
                optionAText = "Fulfill Decree (+350g, +60⭐, +1 Seal)",
                optionATextVi = "Dâng Lễ Triều Đình (+350g, +60⭐, +1 Ấn)",
                optionBText = "Request Extension",
                optionBTextVi = "Xin Khất Lần Sau",
                unlockChapter = 2
            },
            new StoryEncounterDef
            {
                id = "enc_injured_sprite",
                characterName = "Sylvie",
                characterSpecies = "rabbit",
                title = "Injured Woodland Sprite",
                titleVi = "Tiên Thỏ Rừng Sylvie",
                storyText = "A woodland fairy knocks on your glass pane with a sprained crystalline wing. 'Please, noble alchemist... my glow is fading...'",
                storyTextVi = "Một tiên thỏ rừng run rẩy gõ vào ô kính với đôi cánh pha lê bị thương. 'Xin ngài giả kim thuật sư nhân từ... ánh sáng của em đang lụi tàn...'",
                optionAText = "Donate Healing Potion (+60⭐, +Gift, +2 Seeds)",
                optionATextVi = "Tặng Thuốc Hồi Phục (+60⭐, +Quà, +2 Hạt)",
                optionBText = "Offer Warm Milk & Bandage (-10g, +20⭐)",
                optionBTextVi = "Mời Sữa Ấm & Băng Bó (-10g, +20⭐)",
                unlockChapter = 1
            },
            new StoryEncounterDef
            {
                id = "enc_potion_critic",
                characterName = "Madame Whisker",
                characterSpecies = "cat_knight",
                title = "Guildmaster Evaluation",
                titleVi = "Thanh Tra Hội Giả Kim",
                storyText = "A distinguished inspector from the High Conclave surveys your alembics through golden spectacles. 'Let us see if your brewing lives up to village gossip.'",
                storyTextVi = "Một vị thanh tra đạo mạo từ Hội Trưởng Lão soi kính lúp qua bình chưng cất: 'Để ta xem tài nghệ của quán nhỏ có đúng như lời đồn không nào.'",
                optionAText = "Offer Masterwork Sample (+80⭐, +2🔬 RP)",
                optionATextVi = "Mời Nếm Thử Mẫu Thuốc (+80⭐, +2🔬 RP)",
                optionBText = "Politely Decline Review",
                optionBTextVi = "Hẹn Dịp Khác",
                unlockChapter = 3
            }
        };

        public static DailyWeatherDef GetWeather(string id)
        {
            return Weathers.FirstOrDefault(w => w.id == id) ?? Weathers[0];
        }

        public static DailyWeatherDef GetRandomWeatherForDay(int day)
        {
            if (Weathers.Count == 0) return null;
            return Weathers[(day * 3 + 1) % Weathers.Count];
        }

        public static StoryEncounterDef GetEncounter(string id)
        {
            return Encounters.FirstOrDefault(e => e.id == id);
        }

        public static StoryEncounterDef GetEligibleEncounter(int chapter, List<string> resolvedIds, int day)
        {
            // Trigger an encounter roughly every 3 days if eligible
            if (day % 3 != 1) return null;
            var available = Encounters
                .Where(e => e.unlockChapter <= chapter && (resolvedIds == null || !resolvedIds.Contains(e.id)))
                .ToList();
            if (available.Count == 0)
            {
                // If all resolved, allow re-encountering with Jasper or Sylvie
                available = Encounters.Where(e => e.unlockChapter <= chapter).ToList();
            }
            if (available.Count == 0) return null;
            return available[(day / 3) % available.Count];
        }

        public static int GetUpgradeCost(UpgradeType type, int currentLevel)
        {
            var def = GetUpgrade(type);
            if (def == null) return 999;
            return Mathf.RoundToInt(def.baseCost * Mathf.Pow(def.costScale, Mathf.Max(0, currentLevel - 1)));
        }

        // 4 COZY FAMILIAR TOYS & ACCESSORIES
        public static readonly List<FamiliarToyDef> FamiliarToys = new List<FamiliarToyDef>
        {
            new FamiliarToyDef
            {
                id = "toy_bell_collar",
                displayName = "Silk Bell Collar",
                displayNameVi = "Chuông Nơ Lụa",
                description = "Pleasant chime alerts player when VIP patrons enter; customers wait +15% longer.",
                descriptionVi = "Tiếng chuông êm dịu báo hiệu khách VIP; khách hàng kiên nhẫn hơn +15%.",
                icon = "🔔",
                costGold = 120,
                costGifts = 2,
                perkDescription = "+15% Customer Patience & alerts on VIP arrivals!",
                perkDescriptionVi = "+15% Thời Gian Kiên Nhẫn Của Khách Hàng & Chuông Reo Khi Khách Quý Đến!"
            },
            new FamiliarToyDef
            {
                id = "toy_star_mouse",
                displayName = "Catnip Star-Mouse",
                displayNameVi = "Chuột Cỏ Mèo Tinh Tú",
                description = "Playful toy that keeps your cat active. Occasionally unearths a bonus herb overnight!",
                descriptionVi = "Đồ chơi vui nhộn giúp mèo yêu vận động. Thỉnh thoảng cào được thảo dược quý mỗi sáng!",
                icon = "🐭",
                costGold = 180,
                costGifts = 3,
                perkDescription = "Cat occasionally digs up a rare bonus herb each morning!",
                perkDescriptionVi = "Mèo Familiar Đào Được Thảo Dược Hiếm Mỗi Sáng (20% Tỉ Lệ)!"
            },
            new FamiliarToyDef
            {
                id = "toy_velvet_cushion",
                displayName = "Royal Velvet Bed",
                displayNameVi = "Đệm Nhung Hoàng Gia",
                description = "Ultra plush cushion. Cat purrs in sheer bliss, boosting tips across all fulfilled orders by +12%.",
                descriptionVi = "Đệm lông vũ êm ái. Mèo ngáy vang hạnh phúc, tăng +12% tiền thưởng Tip cho mọi đơn thuốc.",
                icon = "👑",
                costGold = 260,
                costGifts = 4,
                perkDescription = "Continuous bliss purr increases tip multiplier by +12%!",
                perkDescriptionVi = "Tiếng Ngáy Êm Ái Tăng +12% Tiền Thưởng Tip Cho Mọi Đơn Thuốc!"
            },
            new FamiliarToyDef
            {
                id = "toy_archmage_tiara",
                displayName = "Archmage Tiara",
                displayNameVi = "Vương Miện Pháp Sư",
                description = "Miniature enchanted diadem. Radiates cosmic aura, granting +1 Research Point on 5-Star brews.",
                descriptionVi = "Vương miện tí hon tỏa ánh hào quang, tặng +1 Điểm Nghiên Cứu với mỗi bình thuốc 5 Sao.",
                icon = "✨",
                costGold = 380,
                costGifts = 5,
                perkDescription = "Arcane aura grants +1 Research Point on every 5-Star Brew!",
                perkDescriptionVi = "Vầng Hào Quang Thần Bí Thưởng +1 Điểm Nghiên Cứu Với Mỗi Bình Thuốc 5 Sao!"
            }
        };

        // 5 COMPANION RELICS (Awarded at Heart Level 5)
        public static readonly List<CompanionRelicDef> CompanionRelics = new List<CompanionRelicDef>
        {
            new CompanionRelicDef
            {
                id = "relic_golden_carrot",
                ownerCustomerId = "pip_rabbit",
                displayName = "Golden Carrot Amulet",
                displayNameVi = "Bùa Cà Rốt Hoàng Kim",
                icon = "🥕",
                description = "Gifted by Pip at Heart 5. Symbolizes everlasting botanical friendship.",
                descriptionVi = "Món quà Pip trao tặng khi đạt Cấp Thân Thiết 5. Biểu tượng của tình bạn thảo mộc vĩnh cửu.",
                permanentPassiveVi = "Vườn thảo dược cho thêm +1 sản lượng mỗi mùa thu hoạch!"
            },
            new CompanionRelicDef
            {
                id = "relic_knight_brooch",
                ownerCustomerId = "whiskers_knight",
                displayName = "Knight's Honor Brooch",
                displayNameVi = "Huy Hiệu Hiệp Sĩ Mèo",
                icon = "🛡️",
                description = "Gifted by Sir Whiskers at Heart 5. Bearing the Royal Paladin seal.",
                descriptionVi = "Món quà Hiệp Sĩ Mèo trao tặng khi đạt Cấp Thân Thiết 5. Mang dấu ấn Đội Cận Vệ Hoàng Gia.",
                permanentPassiveVi = "+20% Thưởng Vàng và Danh Tiếng từ mọi Hợp Đồng Bang Hội!"
            },
            new CompanionRelicDef
            {
                id = "relic_dragon_scale",
                ownerCustomerId = "ignis_dragon",
                displayName = "Dragon Heart Scale",
                displayNameVi = "Vảy Rồng Lửa Bất Diệt",
                icon = "🐉",
                description = "Gifted by Ignis at Heart 5. Warm to the touch, humming with draconic flame.",
                descriptionVi = "Món quà Bé Rồng Ignis trao tặng khi đạt Cấp Thân Thiết 5. Tỏa nhiệt ấm áp vĩnh cửu.",
                permanentPassiveVi = "Vùng ✨ Sparkle của Thanh Thời Gian Nấu Thuốc rộng thêm +12%!"
            },
            new CompanionRelicDef
            {
                id = "relic_gilded_abacus",
                ownerCustomerId = "vixen_merchant",
                displayName = "Gilded Abacus",
                displayNameVi = "Bàn Tính Hoàng Kim",
                icon = "🧮",
                description = "Gifted by Vixen at Heart 5. Carved from enchanted sandalwood and brass.",
                descriptionVi = "Món quà Nàng Cáo Vixen trao tặng khi đạt Cấp Thân Thiết 5. Bàn tính thương nhân huyền thoại.",
                permanentPassiveVi = "Giảm vĩnh viễn 12% giá mua nguyên liệu tại Cửa Hàng & Nhận thêm +10% khi Mặc Cả!"
            },
            new CompanionRelicDef
            {
                id = "relic_celestial_astrolabe",
                ownerCustomerId = "archimedes_owl",
                displayName = "Celestial Astrolabe",
                displayNameVi = "Thước Đo Thiên Thể Cổ Đại",
                icon = "🔭",
                description = "Gifted by Archimedes at Heart 5. Maps the celestial movements of the cosmos.",
                descriptionVi = "Món quà Đại Sư Archimedes trao tặng khi đạt Cấp Thân Thiết 5. Khắc họa chuyển động vũ trụ.",
                permanentPassiveVi = "+25% Điểm Nghiên Cứu và mọi bình thuốc Vintage/Ancient tăng thêm +15% giá trị!"
            }
        };

        public static FamiliarToyDef GetFamiliarToy(string id)
        {
            return FamiliarToys.FirstOrDefault(t => t.id == id);
        }

        public static CompanionRelicDef GetCompanionRelic(string id)
        {
            return CompanionRelics.FirstOrDefault(r => r.id == id);
        }

        public static CompanionRelicDef GetCompanionRelicForCustomer(string customerId)
        {
            return CompanionRelics.FirstOrDefault(r => r.ownerCustomerId == customerId);
        }
    }
}

