TINY ALCHEMIST — DATA-DRIVEN CONTENT & EXPANSION GUIDE
======================================================

1. EDITING OR EXPANDING GAME CONTENT (JSON / C#):
   - Menu: Tools -> Tiny Alchemist -> Export Data-Driven JSON Content Pack
   - Generates: Assets/Resources/TinyAlchemistData/default_content_pack.json
   - At runtime, GameContentDatabase.EnsureInitialized() automatically loads
     default_content_pack.json if present, or falls back to the built-in C# database
     in Assets/Scripts/Config/GameContentDatabase.cs.
   - All lookups (Ingredients, Recipes, Customers, Objectives) use O(1) Dictionary
     caches rebuilt automatically when content loads.

2. REPLACING OR ADDING ARTWORK (ZERO CODE CHANGES):
   - Drop hand-crafted PNG sprites into:
     Assets/Resources/TinyAlchemistArt/Custom/
   - Naming convention:
     * Ingredient icons: ing_v2_<iconStyle>.png  (e.g. ing_v2_rose.png)
     * Customer portraits: cust_v2_<speciesStyle>.png (e.g. cust_v2_cat_knight.png)
     * Studio props: cauldron_main_v2.png, cat_familiar_v2.png, open_grimoire_v2.png,
                     transmute_pad_v2.png, crown_badge_v2.png
   - ProceduralArtService checks Custom/ first, then Baked/, and finally falls back
     to analytical SDF vector rendering.

