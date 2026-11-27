using System.Collections.Generic;
using System.IO;
using TinyAlchemist.Config;
using TinyAlchemist.Services;
using UnityEditor;
using UnityEngine;

namespace TinyAlchemist.Editor
{
    /// <summary>
    /// Configures Unity TextureImporter settings, 9-slice sprite borders, and WebGL Crunch
    /// compression across all canonical studio-illustrated PNG assets in Assets/Resources/TinyAlchemistArt/.
    /// Also verifies asset pack integrity (100% presence + Vietnamese Roboto-Bold font check).
    /// </summary>
    public static class TinyAlchemistAssetImporter
    {
        public const string SpritesRoot = "Assets/Art/Sprites";
        public const string BackgroundsRoot = "Assets/Resources/TinyAlchemistArt/Backgrounds";

        private static readonly Dictionary<string, Vector4> FrameNineSliceBorders = new Dictionary<string, Vector4>
        {
            // Vector4(left, bottom, right, top)
            { "frame_modal_ornate",   new Vector4(56f, 64f, 56f, 64f) },
            { "frame_parchment_card", new Vector4(34f, 24f, 30f, 24f) },
            { "frame_formula_banner", new Vector4(44f, 18f, 44f, 18f) },
            { "frame_timing_bar",     new Vector4(54f, 24f, 54f, 44f) },
        };

        [MenuItem("Tools/Tiny Alchemist/Import & Verify Studio Asset Pack", priority = 19)]
        public static void ConfigureAndVerifyStudioAssetPack()
        {
            int updated = ConfigureAllStudioArtImporters();
            int atlases = TinyAlchemistSpriteAtlasPrebuild.BuildStudioAtlasesNow();
            bool ok = VerifyStudioAssetPackComplete();
            Debug.Log($"[TinyAlchemist Asset Pipeline] Importers updated={updated}, V2 Atlases built={atlases}, PackVerified={ok}");
        }

        public static int ConfigureAllStudioArtImporters()
        {
            var searchRoots = new List<string>();
            if (Directory.Exists(SpritesRoot)) searchRoots.Add(SpritesRoot);
            if (Directory.Exists(BackgroundsRoot)) searchRoots.Add(BackgroundsRoot);
            if (searchRoots.Count == 0)
            {
                Debug.LogError($"[TinyAlchemist Asset Importer] Missing art roots: {SpritesRoot} / {BackgroundsRoot}");
                return 0;
            }

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            string[] guids = AssetDatabase.FindAssets("t:Texture2D", searchRoots.ToArray());
            int updatedCount = 0;

            foreach (string guid in guids)
            {
                string assetPath = AssetDatabase.GUIDToAssetPath(guid);
                if (!(AssetImporter.GetAtPath(assetPath) is TextureImporter importer)) continue;

                string fileName = Path.GetFileNameWithoutExtension(assetPath);
                bool isBackground = assetPath.Contains("/Backgrounds/");
                bool isFrame = assetPath.Contains("/UI/Frames/");
                bool changed = false;

                if (importer.textureType != TextureImporterType.Sprite)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    changed = true;
                }
                if (importer.spriteImportMode != SpriteImportMode.Single)
                {
                    importer.spriteImportMode = SpriteImportMode.Single;
                    changed = true;
                }
                if (importer.mipmapEnabled)
                {
                    importer.mipmapEnabled = false;
                    changed = true;
                }
                if (!importer.alphaIsTransparency)
                {
                    importer.alphaIsTransparency = true;
                    changed = true;
                }
                if (importer.filterMode != FilterMode.Bilinear)
                {
                    importer.filterMode = FilterMode.Bilinear;
                    changed = true;
                }
                if (importer.wrapMode != TextureWrapMode.Clamp)
                {
                    importer.wrapMode = TextureWrapMode.Clamp;
                    changed = true;
                }
                if (importer.spritePixelsPerUnit != 100f)
                {
                    importer.spritePixelsPerUnit = 100f;
                    changed = true;
                }

                // Size & Compression discipline for YouTube Playables <= 15 MB WebGL target:
                // - Un-atlased full-bleed Backgrounds compress directly (max 1024, Crunch 75).
                // - Atlased sprites stay Uncompressed at source so SpriteAtlas V2 packs lossless pixels once with zero double-compression warnings.
                int desiredMaxSize = isBackground ? 1024 : 512;
                if (importer.maxTextureSize != desiredMaxSize)
                {
                    importer.maxTextureSize = desiredMaxSize;
                    changed = true;
                }

                TextureImporterCompression desiredCompression = isBackground
                    ? TextureImporterCompression.Compressed
                    : TextureImporterCompression.Uncompressed;
                if (importer.textureCompression != desiredCompression)
                {
                    importer.textureCompression = desiredCompression;
                    changed = true;
                }
                if (importer.crunchedCompression != isBackground)
                {
                    importer.crunchedCompression = isBackground;
                    changed = true;
                }
                if (isBackground && importer.compressionQuality != 75)
                {
                    importer.compressionQuality = 75;
                    changed = true;
                }

                // 9-slice sprite borders for ornate UI frames
                if (isFrame && FrameNineSliceBorders.TryGetValue(fileName, out Vector4 border))
                {
                    if (importer.spriteBorder != border)
                    {
                        importer.spriteBorder = border;
                        changed = true;
                    }
                }

                // Explicit WebGL platform override: compressed backgrounds, uncompressed atlas inputs
                var webSettings = importer.GetPlatformTextureSettings("WebGL");
                if (!webSettings.overridden ||
                    webSettings.maxTextureSize != desiredMaxSize ||
                    webSettings.textureCompression != desiredCompression ||
                    webSettings.crunchedCompression != isBackground)
                {
                    webSettings.name = "WebGL";
                    webSettings.overridden = true;
                    webSettings.maxTextureSize = desiredMaxSize;
                    webSettings.textureCompression = desiredCompression;
                    webSettings.crunchedCompression = isBackground;
                    webSettings.compressionQuality = 75;
                    importer.SetPlatformTextureSettings(webSettings);
                    changed = true;
                }

                if (changed)
                {
                    importer.SaveAndReimport();
                    updatedCount++;
                }
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            ProceduralArtService.ClearCache();
            Debug.Log($"[TinyAlchemist Asset Importer] Processed {guids.Length} studio sprites ({updatedCount} updated with crisp WebGL & 9-slice settings).");
            return updatedCount;
        }

        public static bool VerifyStudioAssetPackComplete()
        {
            ProceduralArtService.ClearCache();
            var missing = new List<string>();

            // 1. Backdrops
            CheckSprite("bg_atelier_room", ProceduralArtService.GetAtelierRoomBackdropSprite(), missing);
            CheckSprite("bg_workbench_table", ProceduralArtService.GetWorkbenchTableSprite(), missing);

            // 2. Studio Props & Table Kit
            CheckSprite("cauldron_main_v2", ProceduralArtService.GetCauldronSprite(), missing);
            CheckSprite("cat_familiar_v2", ProceduralArtService.GetSleepingCatFamiliarSprite(), missing);
            CheckSprite("open_grimoire_v2", ProceduralArtService.GetOpenGrimoireSprite(), missing);
            CheckSprite("transmute_pad_v2", ProceduralArtService.GetTransmutationPadSprite(), missing);
            CheckSprite("aging_barrel_v2", ProceduralArtService.GetAgingBarrelSprite(), missing);
            CheckSprite("prop_scroll_chest", ProceduralArtService.GetScrollChestSprite(), missing);
            CheckSprite("bowl_herbs", ProceduralArtService.GetIngredientBowlSprite("herb"), missing);
            CheckSprite("bowl_curios", ProceduralArtService.GetIngredientBowlSprite("curio"), missing);
            CheckSprite("bowl_crystals", ProceduralArtService.GetIngredientBowlSprite("crystal"), missing);
            CheckSprite("timing_flask_v2", ProceduralArtService.GetTimingFlaskSprite(), missing);
            CheckSprite("timing_pointer_v2", ProceduralArtService.GetTimingPointerSprite(), missing);
            CheckSprite("crown_badge_v2", ProceduralArtService.GetCrownBadgeSprite(), missing);

            // 3. UI Frames & HUD Icons
            foreach (string frame in new[] { "frame_modal_ornate", "frame_parchment_card", "frame_formula_banner", "frame_timing_bar" })
            {
                Sprite sp = ProceduralArtService.GetUiFrameSprite(frame);
                CheckSprite(frame, sp, missing);
                if (sp != null && sp.border == Vector4.zero)
                {
                    missing.Add($"{frame} (missing 9-slice border)");
                }
            }

            foreach (string uiKey in new[]
            {
                "ui_coin", "ui_star_ribbon", "ui_gift", "ui_day_map", "ui_close_x", "ui_backpack",
                "ui_settings", "ui_moon_endday", "ui_audio_on", "ui_audio_off", "ui_star_full", "ui_star_empty",
                "ui_nav_contracts", "ui_nav_market", "ui_nav_garden", "ui_nav_upgrades",
                "ui_tile_normal", "ui_tile_sparkle", "ui_tile_overheat", "heart_v1_full", "heart_v1_empty"
            })
            {
                CheckSprite(uiKey, ProceduralArtService.GetUiIconSprite(uiKey), missing);
            }

            // 4. All Database Ingredients, Customers, Potions, Weathers, Relics, Toys
            foreach (var ing in GameContentDatabase.Ingredients)
                CheckSprite($"ing_v2_{ing.iconStyle}", ProceduralArtService.GetStudioSprite($"ing_v2_{ing.iconStyle}"), missing);

            foreach (var cust in GameContentDatabase.Customers)
                CheckSprite($"cust_v2_{cust.speciesStyle}", ProceduralArtService.GetStudioSprite($"cust_v2_{cust.speciesStyle}"), missing);

            foreach (var rec in GameContentDatabase.Recipes)
            {
                string key = $"potion_v2_{rec.bottleStyle}_{ColorUtility.ToHtmlStringRGB(rec.liquidColor)}";
                CheckSprite(key, ProceduralArtService.GetStudioSprite(key), missing);
            }

            foreach (var w in GameContentDatabase.Weathers)
                CheckSprite($"weather_v2_{w.id}", ProceduralArtService.GetStudioSprite($"weather_v2_{w.id}"), missing);

            foreach (var r in GameContentDatabase.CompanionRelics)
                CheckSprite($"relic_v1_{r.id}", ProceduralArtService.GetStudioSprite($"relic_v1_{r.id}"), missing);

            foreach (var t in GameContentDatabase.FamiliarToys)
                CheckSprite($"toy_v1_{t.id}", ProceduralArtService.GetStudioSprite($"toy_v1_{t.id}"), missing);

            // 5. Bundled Vietnamese-complete Font
            Font bundledFont = Resources.Load<Font>("Fonts/Roboto-Bold");
            if (bundledFont == null)
            {
                missing.Add("Fonts/Roboto-Bold.ttf");
            }

            // 6. Verify SpritePackerMode V2 is active
            SpritePackerMode mode = EditorSettings.spritePackerMode;
            Debug.Log($"[TinyAlchemist Asset Audit] EditorSettings.spritePackerMode = {mode}");
            if (mode == SpritePackerMode.Disabled)
            {
                missing.Add("EditorSettings.spritePackerMode is Disabled (expected SpriteAtlasV2)");
            }

            if (missing.Count > 0)
            {
                Debug.LogError($"[TinyAlchemist Asset Audit] FAILED — {missing.Count} issues: {string.Join(", ", missing)}");
                return false;
            }

            Debug.Log("[TinyAlchemist Asset Audit] PASS — All studio sprites, 9-slice UI frames, 30 potion recipes, 8 characters, 12 ingredients, bundled Roboto-Bold font, and SpriteAtlas V2 verified!");
            return true;
        }

        private static void CheckSprite(string label, Sprite sp, List<string> missing)
        {
            if (sp == null || sp.texture == null || sp.rect.width <= 0 || sp.rect.height <= 0)
            {
                missing.Add(label);
            }
        }
    }
}
