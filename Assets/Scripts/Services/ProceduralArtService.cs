using System.Collections.Generic;
using UnityEngine;
using UnityEngine.U2D;

namespace TinyAlchemist.Services
{
    /// <summary>
    /// High-craft Studio SpriteAtlas V2 & 9-Slice UI Sprite Engine with Custom Artist Override support.
    /// Loads hand-drawn Twilight Cozy Apothecary sprites from packed SpriteAtlas V2 assets (zero duplicate textures in WebGL).
    /// </summary>
    public static class ProceduralArtService
    {
        private static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();
        private static SpriteAtlas[] _loadedAtlases;
        public static readonly Color OutlinePlum = new Color(0.17f, 0.07f, 0.23f, 1f);

        private static readonly string[] AtlasResourcePaths = new[]
        {
            "Atlases/TinyAlchemist_UI",
            "Atlases/TinyAlchemist_Icons",
            "Atlases/TinyAlchemist_CharactersProps"
        };

        public static void ClearCache()
        {
            Cache.Clear();
            _loadedAtlases = null;
        }

        private static readonly string[] SearchFolders = new[]
        {
            "TinyAlchemistArt/Custom",
            "TinyAlchemistArt/Backgrounds"
        };

        private static void EnsureAtlasesLoaded()
        {
            if (_loadedAtlases != null) return;
            var list = new List<SpriteAtlas>(AtlasResourcePaths.Length);
            for (int i = 0; i < AtlasResourcePaths.Length; i++)
            {
                SpriteAtlas atlas = Resources.Load<SpriteAtlas>(AtlasResourcePaths[i]);
                if (atlas != null) list.Add(atlas);
            }
            _loadedAtlases = list.ToArray();
        }

        private static Sprite TryLoadExternalOrBakedSprite(string key)
        {
            // 1. Custom artist override & un-atlased full-bleed Backgrounds
            for (int i = 0; i < SearchFolders.Length; i++)
            {
                Sprite sp = Resources.Load<Sprite>($"{SearchFolders[i]}/{key}");
                if (sp != null) return sp;
            }

            // 2. Runtime packed SpriteAtlas V2 lookup (Zero duplicate uncompressed textures in WebGL!)
            EnsureAtlasesLoaded();
            if (_loadedAtlases != null)
            {
                for (int i = 0; i < _loadedAtlases.Length; i++)
                {
                    SpriteAtlas atlas = _loadedAtlases[i];
                    if (atlas == null) continue;
                    Sprite sp = atlas.GetSprite(key);
                    if (sp != null)
                    {
                        sp.name = key; // Normalize "(Clone)" suffix from SpriteAtlas.GetSprite
                        return sp;
                    }
                }
            }

#if UNITY_EDITOR
            // Editor preview fallback if atlases haven't been packed yet in current session
            string[] editorFolders = new[]
            {
                "Assets/Art/Sprites/UI",
                "Assets/Art/Sprites/UI/Frames",
                "Assets/Art/Sprites/Props",
                "Assets/Art/Sprites/Characters",
                "Assets/Art/Sprites/Icons/Ingredients",
                "Assets/Art/Sprites/Icons/Potions",
                "Assets/Art/Sprites/Icons/Weathers",
                "Assets/Art/Sprites/Icons/Relics",
                "Assets/Art/Sprites/Icons/Toys"
            };
            for (int i = 0; i < editorFolders.Length; i++)
            {
                Sprite edSp = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>($"{editorFolders[i]}/{key}.png");
                if (edSp != null) return edSp;
            }
#endif
            return null;
        }

        // =========================================================================
        // Studio Hand-Drawn Asset Accessors (Twilight Cozy Apothecary Art Bible)
        // =========================================================================

        public static Sprite GetStudioSprite(string key)
        {
            if (string.IsNullOrEmpty(key)) return null;
            if (Cache.TryGetValue(key, out Sprite cached) && cached != null) return cached;
            Sprite loaded = TryLoadExternalOrBakedSprite(key);
            if (loaded != null) Cache[key] = loaded;
            return loaded;
        }

        public static Sprite GetAtelierRoomBackdropSprite() => GetStudioSprite("bg_atelier_room");
        public static Sprite GetWorkbenchTableSprite() => GetStudioSprite("bg_workbench_table");
        public static Sprite GetScrollChestSprite() => GetStudioSprite("prop_scroll_chest");
        public static Sprite GetTimingFlaskSprite() => GetStudioSprite("timing_flask_v2");
        public static Sprite GetTimingPointerSprite() => GetStudioSprite("timing_pointer_v2");
        public static Sprite GetUiIconSprite(string iconKey) => GetStudioSprite(iconKey);
        public static Sprite GetUiFrameSprite(string frameKey) => GetStudioSprite(frameKey);

        public static Sprite GetIngredientBowlSprite(string category)
        {
            string key = category switch
            {
                "herb" or "herbs" => "bowl_herbs",
                "curio" or "curios" => "bowl_curios",
                "crystal" or "crystals" => "bowl_crystals",
                _ => "bowl_herbs"
            };
            return GetStudioSprite(key);
        }

        /// <summary>
        /// Creates or retrieves a true 9-slice UI panel sprite with crisp SDF anti-aliased borders and top gloss.
        /// Deduplicated by visual style parameters rather than instance name for minimal memory & draw calls.
        /// </summary>
        public static Sprite GetNineSlicePanelSprite(string styleHint, int radius, Color fill, Color border, int borderThickness = 3)
        {
            int clampedRadius = Mathf.Clamp(radius, 6, 28);
            string cacheKey = $"9slice_{clampedRadius}_{ColorUtility.ToHtmlStringRGBA(fill)}_{ColorUtility.ToHtmlStringRGBA(border)}_{borderThickness}";
            if (Cache.TryGetValue(cacheKey, out Sprite cached) && cached != null) return cached;

            int size = 84;
            Texture2D tex = CreateBlankTexture(size, size);
            Color[] pixels = new Color[size * size];

            for (int y = 0; y < size; y++)
            {
                float vNorm = (float)y / (size - 1);
                for (int x = 0; x < size; x++)
                {
                    float dist = SignedDistanceRoundedBox(x + 0.5f, y + 0.5f, size, size, clampedRadius);
                    if (dist > 0.65f)
                    {
                        pixels[y * size + x] = Color.clear;
                    }
                    else if (borderThickness > 0 && dist > -borderThickness)
                    {
                        float outerCoverage = Mathf.Clamp01(0.65f - dist);
                        float innerBlend = Mathf.Clamp01(dist + borderThickness);
                        Color bodyCol = ComputePanelBodyColor(fill, vNorm);
                        Color c = Color.Lerp(bodyCol, border, innerBlend);
                        c.a *= outerCoverage;
                        pixels[y * size + x] = c;
                    }
                    else
                    {
                        Color bodyCol = ComputePanelBodyColor(fill, vNorm);
                        float outerCoverage = Mathf.Clamp01(0.65f - dist);
                        bodyCol.a *= outerCoverage;
                        pixels[y * size + x] = bodyCol;
                    }
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();

            float slice = Mathf.Clamp(clampedRadius + borderThickness + 2, 10, size / 2 - 2);
            Vector4 nineSliceBorder = new Vector4(slice, slice, slice, slice);
            Sprite sp = CreateRuntimeSprite(tex, new Rect(0, 0, size, size), nineSliceBorder);
            Cache[cacheKey] = sp;
            return sp;
        }

        public static Sprite GetRoundedRectSprite(string key, int width, int height, int radius, Color fill, Color border, int borderThickness = 3)
        {
            return GetNineSlicePanelSprite(key, radius, fill, border, borderThickness);
        }

        public static Sprite GetCircleSprite(string key, int size, Color fill, Color border, int borderThickness = 3)
        {
            string cacheKey = $"circle_sdf_{key}_{size}_{ColorUtility.ToHtmlStringRGBA(fill)}_{ColorUtility.ToHtmlStringRGBA(border)}_{borderThickness}";
            if (Cache.TryGetValue(cacheKey, out Sprite cached) && cached != null) return cached;

            Texture2D tex = CreateBlankTexture(size, size);
            float cx = size * 0.5f, cy = size * 0.5f;
            float r = size * 0.5f - borderThickness - 2f;

            DrawSDFEllipse(tex, cx, cy, r, r, fill, border, borderThickness);
            // Subtle crescent top highlight
            DrawSDFEllipse(tex, cx - r * 0.18f, cy + r * 0.22f, r * 0.55f, r * 0.38f,
                new Color(1f, 1f, 1f, 0.22f * fill.a), Color.clear, 0);

            tex.Apply();
            Sprite sp = CreateRuntimeSprite(tex, new Rect(0, 0, size, size), Vector4.zero);
            Cache[cacheKey] = sp;
            return sp;
        }

        public static Sprite GetCauldronSprite()
        {
            const string key = "cauldron_main_v2";
            if (Cache.TryGetValue(key, out Sprite s) && s != null) return s;
            Sprite ext = TryLoadExternalOrBakedSprite(key);
            if (ext != null) { Cache[key] = ext; return ext; }

            int w = 240, h = 200;
            Texture2D tex = CreateBlankTexture(w, h);
            float cx = w * 0.5f;

            // Ground shadow
            DrawSDFEllipse(tex, cx, 22, 82, 16, new Color(0.10f, 0.04f, 0.16f, 0.45f), Color.clear, 0);

            // Side ring handles
            DrawSDFRing(tex, cx - 84, h * 0.54f, 22, 6.5f, new Color(0.32f, 0.16f, 0.46f), OutlinePlum, 3f);
            DrawSDFRing(tex, cx + 84, h * 0.54f, 22, 6.5f, new Color(0.32f, 0.16f, 0.46f), OutlinePlum, 3f);

            // Cauldron pot belly
            DrawSDFEllipse(tex, cx, h * 0.44f, 86, 68, new Color(0.27f, 0.13f, 0.40f), OutlinePlum, 4.5f);
            // Left cel-shaded specular highlight arc
            DrawSDFEllipse(tex, cx - 28, h * 0.42f, 44, 40, new Color(0.40f, 0.22f, 0.56f, 0.65f), Color.clear, 0);
            DrawSDFEllipse(tex, cx - 44, h * 0.46f, 14, 24, new Color(0.62f, 0.42f, 0.80f, 0.45f), Color.clear, 0);

            // Cauldron top lip / rim
            DrawSDFEllipse(tex, cx, h * 0.74f, 82, 26, new Color(0.48f, 0.26f, 0.72f), OutlinePlum, 4.5f);

            // Wooden stirring spoon handle (matching Reference Image 1!)
            DrawSDFCapsule(tex, new Vector2(cx + 14, h * 0.70f), new Vector2(cx + 44, h * 0.94f), 9f,
                new Color(0.82f, 0.47f, 0.25f), OutlinePlum, 3.5f);
            DrawSDFCapsule(tex, new Vector2(cx + 16, h * 0.72f), new Vector2(cx + 41, h * 0.92f), 3.5f,
                new Color(0.95f, 0.66f, 0.42f, 0.7f), Color.clear, 0f);

            // Bubbling pink/lavender potion meniscus inside the rim
            DrawSDFEllipse(tex, cx, h * 0.71f, 70, 18, new Color(0.96f, 0.52f, 0.82f), OutlinePlum, 2.5f);
            DrawSDFEllipse(tex, cx - 22, h * 0.73f, 10, 9, new Color(1f, 0.76f, 0.92f), OutlinePlum, 2f);
            DrawSDFEllipse(tex, cx + 14, h * 0.70f, 8, 7, new Color(1f, 0.76f, 0.92f), OutlinePlum, 2f);
            DrawSDFStar(tex, cx - 6, h * 0.76f, 7f, Color.white, Color.clear, 0f);

            tex.Apply();
            s = CreateRuntimeSprite(tex, new Rect(0, 0, w, h), Vector4.zero);
            Cache[key] = s;
            return s;
        }

        public static Sprite GetSleepingCatFamiliarSprite()
        {
            const string key = "cat_familiar_v2";
            if (Cache.TryGetValue(key, out Sprite s) && s != null) return s;
            Sprite ext = TryLoadExternalOrBakedSprite(key);
            if (ext != null) { Cache[key] = ext; return ext; }

            int w = 180, h = 125;
            Texture2D tex = CreateBlankTexture(w, h);
            float cx = w * 0.5f;

            // Plush pink cushion with gold tassels (Reference Image 1)
            DrawSDFEllipse(tex, cx, 34, 74, 24, new Color(0.95f, 0.46f, 0.64f), OutlinePlum, 3.5f);
            DrawSDFEllipse(tex, cx, 38, 62, 16, new Color(0.99f, 0.68f, 0.78f), Color.clear, 0f);
            DrawSDFEllipse(tex, cx - 72, 30, 8, 8, new Color(1f, 0.84f, 0.36f), OutlinePlum, 2.5f);
            DrawSDFEllipse(tex, cx + 72, 30, 8, 8, new Color(1f, 0.84f, 0.36f), OutlinePlum, 2.5f);

            // Curled white cat body
            Color creamWhite = new Color(0.99f, 0.97f, 0.98f);
            DrawSDFEllipse(tex, cx + 6, 58, 46, 26, creamWhite, OutlinePlum, 3.5f);
            // Cat head
            DrawSDFEllipse(tex, cx - 24, 66, 23, 21, creamWhite, OutlinePlum, 3.5f);
            // Ears
            DrawSDFTriangle(tex, new Vector2(cx - 44, 76), new Vector2(cx - 36, 102), new Vector2(cx - 22, 82), creamWhite, OutlinePlum, 3f);
            DrawSDFTriangle(tex, new Vector2(cx - 20, 82), new Vector2(cx - 5, 102), new Vector2(cx - 2, 74), creamWhite, OutlinePlum, 3f);
            // Pink inner ears & rosy cheeks
            DrawSDFEllipse(tex, cx - 35, 86, 4.5f, 5.5f, new Color(0.98f, 0.64f, 0.76f), Color.clear, 0f);
            DrawSDFEllipse(tex, cx - 10, 86, 4.5f, 5.5f, new Color(0.98f, 0.64f, 0.76f), Color.clear, 0f);
            DrawSDFEllipse(tex, cx - 36, 60, 5f, 3.5f, new Color(0.98f, 0.64f, 0.76f, 0.75f), Color.clear, 0f);
            DrawSDFEllipse(tex, cx - 11, 60, 5f, 3.5f, new Color(0.98f, 0.64f, 0.76f, 0.75f), Color.clear, 0f);
            // Sleeping curved eyelids
            DrawSDFCapsule(tex, new Vector2(cx - 35, 65), new Vector2(cx - 27, 64), 1.8f, OutlinePlum, Color.clear, 0f);
            DrawSDFCapsule(tex, new Vector2(cx - 20, 64), new Vector2(cx - 12, 65), 1.8f, OutlinePlum, Color.clear, 0f);
            // Draped tail
            DrawSDFCapsule(tex, new Vector2(cx + 36, 50), new Vector2(cx + 46, 28), 6.5f, creamWhite, OutlinePlum, 3f);
            // Golden collar charm
            DrawSDFDiamond(tex, cx - 23, 46, 5f, 7f, new Color(1f, 0.84f, 0.32f), OutlinePlum, 2f);

            tex.Apply();
            s = CreateRuntimeSprite(tex, new Rect(0, 0, w, h), Vector4.zero);
            Cache[key] = s;
            return s;
        }

        public static Sprite GetOpenGrimoireSprite()
        {
            const string key = "open_grimoire_v2";
            if (Cache.TryGetValue(key, out Sprite s) && s != null) return s;
            Sprite ext = TryLoadExternalOrBakedSprite(key);
            if (ext != null) { Cache[key] = ext; return ext; }

            int w = 240, h = 140;
            Texture2D tex = CreateBlankTexture(w, h);
            float cx = w * 0.5f;

            // Book leather cover
            DrawSDFRoundedBox(tex, cx, 66, 214, 106, 10f, new Color(0.27f, 0.16f, 0.44f), OutlinePlum, 4f);
            // Left & Right cream parchment pages
            DrawSDFRoundedBox(tex, cx - 48, 70, 92, 94, 6f, new Color(0.99f, 0.96f, 0.90f), OutlinePlum, 3f);
            DrawSDFRoundedBox(tex, cx + 48, 70, 92, 94, 6f, new Color(0.97f, 0.93f, 0.86f), OutlinePlum, 3f);
            // Center spine crease & red ribbon bookmark
            DrawSDFCapsule(tex, new Vector2(cx, 22), new Vector2(cx, 116), 2.5f, new Color(0.65f, 0.52f, 0.44f), Color.clear, 0f);
            DrawSDFCapsule(tex, new Vector2(cx, 26), new Vector2(cx + 6, 10), 4f, new Color(0.92f, 0.32f, 0.46f), OutlinePlum, 2f);
            // Gold corner bosses
            DrawSDFEllipse(tex, cx - 100, 112, 6, 6, new Color(1f, 0.84f, 0.36f), OutlinePlum, 2f);
            DrawSDFEllipse(tex, cx + 100, 112, 6, 6, new Color(1f, 0.84f, 0.36f), OutlinePlum, 2f);

            tex.Apply();
            s = CreateRuntimeSprite(tex, new Rect(0, 0, w, h), Vector4.zero);
            Cache[key] = s;
            return s;
        }

        public static Sprite GetTransmutationPadSprite()
        {
            const string key = "transmute_pad_v2";
            if (Cache.TryGetValue(key, out Sprite s) && s != null) return s;
            Sprite ext = TryLoadExternalOrBakedSprite(key);
            if (ext != null) { Cache[key] = ext; return ext; }

            int w = 200, h = 140;
            Texture2D tex = CreateBlankTexture(w, h);
            float cx = w * 0.5f;

            // Tiered rose-stone pedestal (Reference Image 1 right side)
            DrawSDFEllipse(tex, cx, 38, 72, 26, new Color(0.88f, 0.42f, 0.58f), OutlinePlum, 3.5f);
            DrawSDFEllipse(tex, cx, 50, 66, 24, new Color(0.96f, 0.56f, 0.70f), OutlinePlum, 3.5f);
            DrawSDFEllipse(tex, cx, 64, 60, 22, new Color(0.76f, 0.88f, 0.99f), OutlinePlum, 3.5f);

            // Sacred geometry arcane seal on top
            DrawSDFRing(tex, cx, 64, 44, 2.5f, Color.white, Color.clear, 0f);
            DrawSDFRing(tex, cx, 64, 26, 2.2f, Color.white, Color.clear, 0f);
            DrawSDFStar(tex, cx, 64, 18f, new Color(1f, 1f, 1f, 0.85f), Color.clear, 0f);

            // Left & Right melted wax candles with warm flames
            DrawSDFRoundedBox(tex, 26, 66, 20, 44, 6f, new Color(1f, 0.90f, 0.66f), OutlinePlum, 3f);
            DrawSDFDiamond(tex, 26, 98, 7f, 12f, new Color(1f, 0.78f, 0.24f), OutlinePlum, 2f);
            DrawSDFRoundedBox(tex, 174, 62, 18, 38, 6f, new Color(0.98f, 0.66f, 0.80f), OutlinePlum, 3f);
            DrawSDFDiamond(tex, 174, 90, 6f, 11f, new Color(1f, 0.78f, 0.24f), OutlinePlum, 2f);

            tex.Apply();
            s = CreateRuntimeSprite(tex, new Rect(0, 0, w, h), Vector4.zero);
            Cache[key] = s;
            return s;
        }

        public static Sprite GetCrownBadgeSprite()
        {
            const string key = "crown_badge_v2";
            if (Cache.TryGetValue(key, out Sprite s) && s != null) return s;
            Sprite ext = TryLoadExternalOrBakedSprite(key);
            if (ext != null) { Cache[key] = ext; return ext; }

            int w = 150, h = 100;
            Texture2D tex = CreateBlankTexture(w, h);
            float cx = w * 0.5f;

            // Golden crest shield (Reference Image 2 top center)
            DrawSDFRoundedBox(tex, cx, 50, 124, 78, 22f, new Color(0.95f, 0.76f, 0.44f), OutlinePlum, 4.5f);
            // Crown silhouette
            Color brightGold = new Color(1f, 0.91f, 0.54f);
            DrawSDFTriangle(tex, new Vector2(cx - 32, 34), new Vector2(cx - 26, 72), new Vector2(cx - 6, 36), brightGold, OutlinePlum, 3f);
            DrawSDFTriangle(tex, new Vector2(cx - 18, 34), new Vector2(cx, 78), new Vector2(cx + 18, 34), brightGold, OutlinePlum, 3f);
            DrawSDFTriangle(tex, new Vector2(cx + 6, 36), new Vector2(cx + 26, 72), new Vector2(cx + 32, 34), brightGold, OutlinePlum, 3f);
            DrawSDFRoundedBox(tex, cx, 34, 64, 16, 4f, brightGold, OutlinePlum, 3f);
            // Side diamond studs
            DrawSDFDiamond(tex, cx - 44, 48, 6f, 6f, Color.white, OutlinePlum, 2f);
            DrawSDFDiamond(tex, cx + 44, 48, 6f, 6f, Color.white, OutlinePlum, 2f);

            tex.Apply();
            s = CreateRuntimeSprite(tex, new Rect(0, 0, w, h), Vector4.zero);
            Cache[key] = s;
            return s;
        }

        public static Sprite GetAgingBarrelSprite()
        {
            const string key = "aging_barrel_v2";
            if (Cache.TryGetValue(key, out Sprite s) && s != null) return s;
            Sprite ext = TryLoadExternalOrBakedSprite(key);
            if (ext != null) { Cache[key] = ext; return ext; }

            int w = 120, h = 130;
            Texture2D tex = CreateBlankTexture(w, h);
            float cx = w * 0.5f, cy = h * 0.5f;

            Color woodOak = new Color(0.72f, 0.46f, 0.28f);
            Color hoopGold = new Color(0.92f, 0.74f, 0.36f);

            // Ground shadow
            DrawSDFEllipse(tex, cx, 16, 44, 10, new Color(0.12f, 0.05f, 0.18f, 0.40f), Color.clear, 0);

            // Barrel silhouette
            DrawSDFEllipse(tex, cx, cy, 40, 48, woodOak, OutlinePlum, 3.5f);

            // Wooden vertical staves highlight
            DrawSDFCapsule(tex, new Vector2(cx - 16, cy - 36), new Vector2(cx - 16, cy + 36), 3.5f, new Color(0.82f, 0.54f, 0.34f), Color.clear, 0);
            DrawSDFCapsule(tex, new Vector2(cx + 16, cy - 36), new Vector2(cx + 16, cy + 36), 3.5f, new Color(0.82f, 0.54f, 0.34f), Color.clear, 0);

            // Metal hoops
            DrawSDFRoundedBox(tex, cx, cy + 26, 72, 8, 3f, hoopGold, OutlinePlum, 2.5f);
            DrawSDFRoundedBox(tex, cx, cy - 26, 72, 8, 3f, hoopGold, OutlinePlum, 2.5f);

            // Spigot tap
            DrawSDFRoundedBox(tex, cx, cy - 2, 12, 10, 2f, new Color(0.84f, 0.62f, 0.28f), OutlinePlum, 2f);
            DrawSDFCapsule(tex, new Vector2(cx, cy - 4), new Vector2(cx, cy - 14), 2.5f, new Color(0.84f, 0.62f, 0.28f), OutlinePlum, 2f);

            // Sparkle charm on barrel
            DrawSDFStar(tex, cx, cy + 10, 7f, Color.white, OutlinePlum, 1.5f);

            tex.Apply();
            s = CreateRuntimeSprite(tex, new Rect(0, 0, w, h), Vector4.zero);
            Cache[key] = s;
            return s;
        }

        public static Sprite GetWeatherIconSprite(string weatherId)
        {
            string key = $"weather_v2_{weatherId}";
            if (Cache.TryGetValue(key, out Sprite s) && s != null) return s;
            Sprite ext = TryLoadExternalOrBakedSprite(key);
            if (ext != null) { Cache[key] = ext; return ext; }

            int sz = 80;
            Texture2D tex = CreateBlankTexture(sz, sz);
            float cx = sz * 0.5f, cy = sz * 0.5f;

            if (weatherId == "weather_moonlit_eclipse")
            {
                // Crescent moon embracing dark orb
                DrawSDFEllipse(tex, cx, cy, 28, 28, new Color(0.25f, 0.16f, 0.44f), OutlinePlum, 3f);
                DrawSDFEllipse(tex, cx - 6, cy + 4, 20, 20, new Color(0.96f, 0.90f, 1f), OutlinePlum, 2.5f);
                DrawSDFEllipse(tex, cx + 2, cy + 6, 18, 18, new Color(0.25f, 0.16f, 0.44f), Color.clear, 0);
                DrawSDFStar(tex, cx + 16, cy - 10, 5f, Color.white, Color.clear, 0);
            }
            else if (weatherId == "weather_starfall_shower")
            {
                // Shooting stars
                DrawSDFEllipse(tex, cx, cy, 30, 30, new Color(0.20f, 0.18f, 0.48f), OutlinePlum, 3f);
                DrawSDFCapsule(tex, new Vector2(cx - 16, cy - 16), new Vector2(cx + 12, cy + 12), 4f, new Color(1f, 0.88f, 0.45f), OutlinePlum, 2f);
                DrawSDFStar(tex, cx + 12, cy + 12, 9f, Color.white, OutlinePlum, 2f);
                DrawSDFStar(tex, cx - 8, cy + 16, 5f, new Color(1f, 0.95f, 0.65f), Color.clear, 0);
                DrawSDFStar(tex, cx + 16, cy - 14, 4f, new Color(1f, 0.95f, 0.65f), Color.clear, 0);
            }
            else if (weatherId == "weather_abyssal_fog")
            {
                // Mystic purple-gray mist
                DrawSDFEllipse(tex, cx, cy, 30, 30, new Color(0.35f, 0.28f, 0.46f), OutlinePlum, 3f);
                DrawSDFRoundedBox(tex, cx - 4, cy + 8, 36, 10, 5f, new Color(0.78f, 0.72f, 0.88f), OutlinePlum, 2f);
                DrawSDFRoundedBox(tex, cx + 4, cy - 4, 40, 10, 5f, new Color(0.68f, 0.60f, 0.82f), OutlinePlum, 2f);
                DrawSDFRoundedBox(tex, cx - 2, cy - 16, 28, 8, 4f, new Color(0.88f, 0.82f, 0.95f), OutlinePlum, 2f);
            }
            else if (weatherId == "weather_golden_dew")
            {
                // Golden leaf with glowing dewdrop
                DrawSDFEllipse(tex, cx, cy, 30, 30, new Color(0.48f, 0.38f, 0.18f), OutlinePlum, 3f);
                DrawSDFDiamond(tex, cx, cy - 2, 22f, 32f, new Color(0.96f, 0.80f, 0.34f), OutlinePlum, 2.5f);
                DrawSDFHeart(tex, cx, cy + 4, 10f, new Color(0.72f, 0.95f, 1f), OutlinePlum, 2f);
                DrawSDFEllipse(tex, cx - 2, cy + 8, 2.5f, 2.5f, Color.white, Color.clear, 0);
            }
            else
            {
                // Sunny Solstice: Radiant golden sun
                DrawSDFEllipse(tex, cx, cy, 30, 30, new Color(0.46f, 0.22f, 0.18f), OutlinePlum, 3f);
                for (int ray = 0; ray < 8; ray++)
                {
                    float angle = ray * Mathf.PI * 0.25f;
                    Vector2 p = new Vector2(cx + Mathf.Cos(angle) * 22f, cy + Mathf.Sin(angle) * 22f);
                    DrawSDFDiamond(tex, p.x, p.y, 4f, 7f, new Color(1f, 0.82f, 0.32f), Color.clear, 0);
                }
                DrawSDFEllipse(tex, cx, cy, 18, 18, new Color(1f, 0.90f, 0.40f), OutlinePlum, 2.5f);
                DrawSDFEllipse(tex, cx - 4, cy + 4, 4f, 4f, Color.white, Color.clear, 0);
            }

            tex.Apply();
            s = CreateRuntimeSprite(tex, new Rect(0, 0, sz, sz), Vector4.zero);
            Cache[key] = s;
            return s;
        }

        public static Sprite GetHeartIconSprite(bool isFull)
        {
            string key = $"heart_v1_{(isFull ? "full" : "empty")}";
            if (Cache.TryGetValue(key, out Sprite s) && s != null) return s;
            Sprite ext = TryLoadExternalOrBakedSprite(key);
            if (ext != null) { Cache[key] = ext; return ext; }

            int sz = 48;
            Texture2D tex = CreateBlankTexture(sz, sz);
            float cx = sz * 0.5f, cy = sz * 0.44f;

            if (isFull)
            {
                DrawSDFHeart(tex, cx, cy, 18f, new Color(0.96f, 0.28f, 0.48f), OutlinePlum, 2.5f);
                DrawSDFEllipse(tex, cx - 5, cy + 5, 3f, 3f, new Color(1f, 0.88f, 0.92f), Color.clear, 0);
            }
            else
            {
                DrawSDFHeart(tex, cx, cy, 18f, new Color(0.32f, 0.24f, 0.44f, 0.5f), new Color(0.68f, 0.58f, 0.82f), 2.5f);
            }

            tex.Apply();
            s = CreateRuntimeSprite(tex, new Rect(0, 0, sz, sz), Vector4.zero);
            Cache[key] = s;
            return s;
        }

        public static Sprite GetFamiliarToySprite(string toyId)
        {
            string key = $"toy_v1_{toyId}";
            if (Cache.TryGetValue(key, out Sprite s) && s != null) return s;
            Sprite ext = TryLoadExternalOrBakedSprite(key);
            if (ext != null) { Cache[key] = ext; return ext; }

            int sz = 80;
            Texture2D tex = CreateBlankTexture(sz, sz);
            float cx = sz * 0.5f, cy = sz * 0.5f;

            if (toyId == "toy_bell_collar")
            {
                DrawSDFCapsule(tex, new Vector2(cx - 24, cy + 14), new Vector2(cx + 24, cy + 14), 7f, new Color(0.95f, 0.44f, 0.65f), OutlinePlum, 2.5f);
                DrawSDFEllipse(tex, cx, cy - 6, 16f, 16f, new Color(1f, 0.85f, 0.28f), OutlinePlum, 2.5f);
                DrawSDFEllipse(tex, cx, cy - 14, 5f, 5f, new Color(0.85f, 0.65f, 0.18f), OutlinePlum, 2f);
                DrawSDFEllipse(tex, cx - 4, cy - 2, 3f, 3f, Color.white, Color.clear, 0);
            }
            else if (toyId == "toy_star_mouse")
            {
                DrawSDFEllipse(tex, cx - 2, cy - 4, 22f, 16f, new Color(0.38f, 0.78f, 0.85f), OutlinePlum, 2.5f);
                DrawSDFEllipse(tex, cx + 14, cy + 10, 8f, 8f, new Color(0.95f, 0.55f, 0.70f), OutlinePlum, 2f);
                DrawSDFStar(tex, cx - 18, cy + 12, 9f, new Color(1f, 0.90f, 0.40f), OutlinePlum, 2f);
                DrawSDFEllipse(tex, cx + 8, cy - 3, 2.5f, 2.5f, OutlinePlum, Color.clear, 0);
            }
            else if (toyId == "toy_velvet_cushion")
            {
                DrawSDFRoundedBox(tex, cx, cy - 2, 48, 28, 8f, new Color(0.55f, 0.22f, 0.62f), OutlinePlum, 2.5f);
                DrawSDFEllipse(tex, cx, cy - 2, 16f, 8f, new Color(0.72f, 0.35f, 0.80f), Color.clear, 0);
                DrawSDFStar(tex, cx, cy - 2, 6f, new Color(1f, 0.85f, 0.35f), Color.clear, 0);
                DrawSDFDiamond(tex, cx - 20, cy - 12, 4f, 4f, new Color(1f, 0.85f, 0.35f), Color.clear, 0);
                DrawSDFDiamond(tex, cx + 20, cy - 12, 4f, 4f, new Color(1f, 0.85f, 0.35f), Color.clear, 0);
            }
            else
            {
                DrawSDFCapsule(tex, new Vector2(cx - 22, cy - 10), new Vector2(cx + 22, cy - 10), 4f, new Color(1f, 0.82f, 0.28f), OutlinePlum, 2.5f);
                DrawSDFDiamond(tex, cx - 14, cy + 4, 7f, 16f, new Color(1f, 0.86f, 0.32f), OutlinePlum, 2.5f);
                DrawSDFDiamond(tex, cx + 14, cy + 4, 7f, 16f, new Color(1f, 0.86f, 0.32f), OutlinePlum, 2.5f);
                DrawSDFDiamond(tex, cx, cy + 12, 9f, 22f, new Color(1f, 0.92f, 0.45f), OutlinePlum, 2.5f);
                DrawSDFDiamond(tex, cx, cy + 2, 5f, 8f, new Color(0.40f, 0.90f, 1f), OutlinePlum, 2f);
            }

            tex.Apply();
            s = CreateRuntimeSprite(tex, new Rect(0, 0, sz, sz), Vector4.zero);
            Cache[key] = s;
            return s;
        }

        public static Sprite GetCompanionRelicSprite(string relicId)
        {
            string key = $"relic_v1_{relicId}";
            if (Cache.TryGetValue(key, out Sprite s) && s != null) return s;
            Sprite ext = TryLoadExternalOrBakedSprite(key);
            if (ext != null) { Cache[key] = ext; return ext; }

            int sz = 80;
            Texture2D tex = CreateBlankTexture(sz, sz);
            float cx = sz * 0.5f, cy = sz * 0.5f;

            if (relicId == "relic_golden_carrot")
            {
                DrawSDFDiamond(tex, cx, cy - 6, 14f, 26f, new Color(1f, 0.78f, 0.22f), OutlinePlum, 2.5f);
                DrawSDFEllipse(tex, cx - 8, cy + 16, 6f, 10f, new Color(0.38f, 0.82f, 0.45f), OutlinePlum, 2f);
                DrawSDFEllipse(tex, cx + 8, cy + 16, 6f, 10f, new Color(0.38f, 0.82f, 0.45f), OutlinePlum, 2f);
                DrawSDFStar(tex, cx + 10, cy - 2, 5f, Color.white, Color.clear, 0);
            }
            else if (relicId == "relic_knight_brooch")
            {
                DrawSDFDiamond(tex, cx, cy, 26f, 28f, new Color(0.85f, 0.88f, 0.94f), OutlinePlum, 2.5f);
                DrawSDFHeart(tex, cx, cy - 2, 12f, new Color(0.95f, 0.55f, 0.70f), OutlinePlum, 2f);
                DrawSDFStar(tex, cx, cy + 14, 6f, new Color(1f, 0.84f, 0.30f), OutlinePlum, 2f);
            }
            else if (relicId == "relic_dragon_scale")
            {
                DrawSDFDiamond(tex, cx, cy, 24f, 32f, new Color(0.96f, 0.35f, 0.28f), OutlinePlum, 2.5f);
                DrawSDFDiamond(tex, cx, cy, 14f, 20f, new Color(1f, 0.72f, 0.24f), Color.clear, 0);
                DrawSDFStar(tex, cx, cy, 7f, Color.white, Color.clear, 0);
            }
            else if (relicId == "relic_gilded_abacus")
            {
                DrawSDFRoundedBox(tex, cx, cy, 48, 36, 6f, new Color(0.88f, 0.72f, 0.28f), OutlinePlum, 2.5f);
                DrawSDFRoundedBox(tex, cx, cy, 38, 26, 3f, new Color(0.24f, 0.16f, 0.32f), Color.clear, 0);
                DrawSDFEllipse(tex, cx - 10, cy + 4, 3.5f, 3.5f, new Color(0.35f, 0.85f, 0.55f), Color.clear, 0);
                DrawSDFEllipse(tex, cx, cy - 4, 3.5f, 3.5f, new Color(0.95f, 0.35f, 0.45f), Color.clear, 0);
                DrawSDFEllipse(tex, cx + 10, cy + 4, 3.5f, 3.5f, new Color(0.40f, 0.80f, 1f), Color.clear, 0);
            }
            else
            {
                DrawSDFEllipse(tex, cx, cy, 26f, 26f, new Color(0.92f, 0.78f, 0.34f), OutlinePlum, 2.5f);
                DrawSDFEllipse(tex, cx, cy, 20f, 20f, new Color(0.20f, 0.14f, 0.36f), OutlinePlum, 2f);
                DrawSDFDiamond(tex, cx, cy, 18f, 6f, new Color(0.48f, 0.82f, 0.98f), Color.clear, 0);
                DrawSDFDiamond(tex, cx, cy, 6f, 18f, new Color(0.48f, 0.82f, 0.98f), Color.clear, 0);
                DrawSDFStar(tex, cx, cy, 5f, Color.white, Color.clear, 0);
            }

            tex.Apply();
            s = CreateRuntimeSprite(tex, new Rect(0, 0, sz, sz), Vector4.zero);
            Cache[key] = s;
            return s;
        }

        /// <summary>
        /// Renders clean, distinct, hand-crafted vector icons for all 12 ingredients.
        /// </summary>
        public static Sprite GetIngredientIconSprite(string iconStyle, Color primary, Color secondary)
        {
            string key = $"ing_v2_{iconStyle}";
            if (Cache.TryGetValue(key, out Sprite s) && s != null) return s;
            Sprite ext = TryLoadExternalOrBakedSprite(key);
            if (ext != null) { Cache[key] = ext; return ext; }

            int sz = 112;
            Texture2D tex = CreateBlankTexture(sz, sz);
            float cx = sz * 0.5f, cy = sz * 0.5f;

            switch (iconStyle)
            {
                case "rose":
                    // Curved botanical stem, two leaves, and layered spiral rose blossom
                    DrawSDFCapsule(tex, new Vector2(cx + 6, cy - 32), new Vector2(cx - 2, cy + 4), 4.5f, secondary, OutlinePlum, 3f);
                    DrawSDFEllipse(tex, cx + 16, cy - 16, 13, 7, secondary, OutlinePlum, 2.5f);
                    DrawSDFEllipse(tex, cx - 10, cy - 22, 11, 6, secondary, OutlinePlum, 2.5f);
                    DrawSDFEllipse(tex, cx - 2, cy + 12, 24, 21, primary, OutlinePlum, 3.5f);
                    DrawSDFEllipse(tex, cx - 10, cy + 16, 13, 12, Color.Lerp(primary, Color.white, 0.30f), OutlinePlum, 2.5f);
                    DrawSDFEllipse(tex, cx + 8, cy + 14, 12, 11, Color.Lerp(primary, Color.white, 0.22f), OutlinePlum, 2.5f);
                    DrawSDFEllipse(tex, cx - 1, cy + 20, 9, 7, Color.Lerp(primary, Color.white, 0.45f), OutlinePlum, 2f);
                    break;

                case "moonflower":
                    // Glowing crescent-petal blossom with golden star core
                    DrawSDFEllipse(tex, cx - 12, cy - 14, 14, 8, new Color(0.38f, 0.76f, 0.54f), OutlinePlum, 2.5f);
                    DrawSDFEllipse(tex, cx + 12, cy - 14, 14, 8, new Color(0.38f, 0.76f, 0.54f), OutlinePlum, 2.5f);
                    for (int i = 0; i < 5; i++)
                    {
                        float ang = (i * 72f + 18f) * Mathf.Deg2Rad;
                        DrawSDFEllipse(tex, cx + Mathf.Cos(ang) * 14f, cy + 8f + Mathf.Sin(ang) * 14f, 12f, 12f, primary, OutlinePlum, 3f);
                    }
                    DrawSDFStar(tex, cx, cy + 8f, 12f, secondary, OutlinePlum, 2.5f);
                    break;

                case "mint":
                    // Three crisp pointed mint leaves with central veins
                    DrawSDFDiamond(tex, cx - 14, cy - 2, 14, 22, secondary, OutlinePlum, 3f);
                    DrawSDFDiamond(tex, cx + 14, cy - 2, 14, 22, secondary, OutlinePlum, 3f);
                    DrawSDFDiamond(tex, cx, cy + 8, 17, 28, primary, OutlinePlum, 3.5f);
                    DrawSDFCapsule(tex, new Vector2(cx, cy - 10), new Vector2(cx, cy + 24), 2f, Color.Lerp(primary, Color.white, 0.5f), Color.clear, 0f);
                    DrawSDFStar(tex, cx + 16, cy + 22, 6f, Color.white, Color.clear, 0f);
                    break;

                case "mandrake":
                    // Cute chubby root creature with leafy sprout crown
                    DrawSDFDiamond(tex, cx - 10, cy + 28, 10, 16, secondary, OutlinePlum, 2.5f);
                    DrawSDFDiamond(tex, cx + 10, cy + 28, 10, 16, secondary, OutlinePlum, 2.5f);
                    DrawSDFEllipse(tex, cx, cy - 4, 22, 25, primary, OutlinePlum, 3.5f);
                    DrawSDFCapsule(tex, new Vector2(cx - 10, cy - 26), new Vector2(cx - 16, cy - 36), 4.5f, primary, OutlinePlum, 2.5f);
                    DrawSDFCapsule(tex, new Vector2(cx + 10, cy - 26), new Vector2(cx + 16, cy - 36), 4.5f, primary, OutlinePlum, 2.5f);
                    // Sleepy face
                    DrawSDFCapsule(tex, new Vector2(cx - 11, cy + 2), new Vector2(cx - 5, cy + 2), 1.8f, OutlinePlum, Color.clear, 0f);
                    DrawSDFCapsule(tex, new Vector2(cx + 5, cy + 2), new Vector2(cx + 11, cy + 2), 1.8f, OutlinePlum, Color.clear, 0f);
                    DrawSDFEllipse(tex, cx - 12, cy - 4, 4, 2.5f, new Color(0.98f, 0.55f, 0.65f), Color.clear, 0f);
                    DrawSDFEllipse(tex, cx + 12, cy - 4, 4, 2.5f, new Color(0.98f, 0.55f, 0.65f), Color.clear, 0f);
                    break;

                case "pouch":
                    // Velvet dust pouch with ruffled neck, gold cord & sparkles (Reference Image 1!)
                    DrawSDFEllipse(tex, cx, cy - 8, 27, 23, primary, OutlinePlum, 3.5f);
                    DrawSDFEllipse(tex, cx, cy + 18, 18, 10, primary, OutlinePlum, 3.5f);
                    DrawSDFRoundedBox(tex, cx, cy + 8, 32, 8, 4f, secondary, OutlinePlum, 2.5f);
                    DrawSDFStar(tex, cx - 8, cy - 8, 6f, Color.white, Color.clear, 0f);
                    DrawSDFStar(tex, cx + 10, cy - 12, 5f, secondary, Color.clear, 0f);
                    break;

                case "mushroom":
                    // Tapered cream stem + spotted crimson cap
                    DrawSDFRoundedBox(tex, cx, cy - 16, 22, 30, 8f, new Color(0.99f, 0.93f, 0.84f), OutlinePlum, 3.5f);
                    DrawSDFEllipse(tex, cx, cy + 10, 31, 21, primary, OutlinePlum, 3.5f);
                    DrawSDFEllipse(tex, cx - 12, cy + 12, 6, 5, secondary, OutlinePlum, 1.5f);
                    DrawSDFEllipse(tex, cx + 11, cy + 14, 5, 4.5f, secondary, OutlinePlum, 1.5f);
                    DrawSDFEllipse(tex, cx + 2, cy + 4, 4.5f, 4f, secondary, OutlinePlum, 1.5f);
                    break;

                case "skull":
                    // Cute carved bone skull charm (Reference Image 1 Bowl 2)
                    DrawSDFRoundedBox(tex, cx, cy - 16, 24, 18, 5f, primary, OutlinePlum, 3.5f);
                    DrawSDFEllipse(tex, cx, cy + 6, 24, 22, primary, OutlinePlum, 3.5f);
                    DrawSDFEllipse(tex, cx - 9, cy + 4, 6, 6.5f, OutlinePlum, Color.clear, 0f);
                    DrawSDFEllipse(tex, cx + 9, cy + 4, 6, 6.5f, OutlinePlum, Color.clear, 0f);
                    DrawSDFTriangle(tex, new Vector2(cx - 3, cy - 4), new Vector2(cx, cy + 1), new Vector2(cx + 3, cy - 4), OutlinePlum, Color.clear, 0f);
                    break;

                case "feather":
                    // Radiant curved Phoenix Plume with golden inner vane
                    DrawSDFCapsule(tex, new Vector2(cx - 16, cy - 26), new Vector2(cx + 16, cy + 26), 14f, primary, OutlinePlum, 3.5f);
                    DrawSDFCapsule(tex, new Vector2(cx - 10, cy - 16), new Vector2(cx + 12, cy + 20), 6.5f, secondary, Color.clear, 0f);
                    DrawSDFCapsule(tex, new Vector2(cx - 22, cy - 34), new Vector2(cx + 14, cy + 24), 2.2f, Color.white, Color.clear, 0f);
                    break;

                default:
                    // Faceted geometric crystal prism (quartz / ruby / emerald / opal — Reference Image 1 Bowl 3)
                    DrawSDFDiamond(tex, cx, cy, 24f, 36f, primary, OutlinePlum, 3.5f);
                    DrawSDFDiamond(tex, cx - 4f, cy + 4f, 11f, 24f, secondary, Color.clear, 0f);
                    DrawSDFStar(tex, cx + 10f, cy + 14f, 7f, Color.white, Color.clear, 0f);
                    break;
            }

            tex.Apply();
            s = CreateRuntimeSprite(tex, new Rect(0, 0, sz, sz), Vector4.zero);
            Cache[key] = s;
            return s;
        }

        /// <summary>
        /// Renders crisp, cel-outlined potion bottles with glass reflections and liquid meniscus.
        /// </summary>
        public static Sprite GetPotionBottleSprite(string style, Color liquid, Color accent)
        {
            string key = $"potion_v2_{style}_{ColorUtility.ToHtmlStringRGB(liquid)}";
            if (Cache.TryGetValue(key, out Sprite s) && s != null) return s;
            Sprite ext = TryLoadExternalOrBakedSprite(key);
            if (ext != null) { Cache[key] = ext; return ext; }
            Sprite baseExt = TryLoadExternalOrBakedSprite($"potion_base_{style}");
            if (baseExt != null) { Cache[key] = baseExt; return baseExt; }

            int sz = 120;
            Texture2D tex = CreateBlankTexture(sz, sz);
            float cx = sz * 0.5f, cy = sz * 0.5f;

            // Cork stopper & glass neck collar
            DrawSDFRoundedBox(tex, cx, cy + 40, 16, 14, 4f, new Color(0.80f, 0.52f, 0.30f), OutlinePlum, 3f);
            DrawSDFRoundedBox(tex, cx, cy + 28, 24, 16, 5f, new Color(0.90f, 0.94f, 1f), OutlinePlum, 3.5f);

            if (style == "striped" || style == "royal")
            {
                // Matches the striped ribbon bottle on the open book in Reference Image 1!
                DrawSDFEllipse(tex, cx, cy - 4, 31, 32, liquid, OutlinePlum, 4f);
                DrawSDFCapsule(tex, new Vector2(cx - 14, cy - 22), new Vector2(cx - 8, cy + 16), 4f, accent, Color.clear, 0f);
                DrawSDFCapsule(tex, new Vector2(cx + 8, cy - 22), new Vector2(cx + 14, cy + 16), 4f, accent, Color.clear, 0f);
                DrawSDFEllipse(tex, cx, cy + 22, 18, 6, accent, OutlinePlum, 2.5f);
                if (style == "royal")
                {
                    DrawSDFStar(tex, cx, cy - 2, 11f, Color.white, OutlinePlum, 2f);
                }
            }
            else if (style == "heart")
            {
                DrawSDFHeart(tex, cx, cy - 2, 30f, liquid, OutlinePlum, 4f);
                DrawSDFEllipse(tex, cx - 10, cy + 4, 6, 9, new Color(1f, 1f, 1f, 0.55f), Color.clear, 0f);
            }
            else if (style == "tall" || style == "crystal")
            {
                // Matches the tall experiment phial in Reference Image 2!
                if (style == "crystal")
                {
                    DrawSDFDiamond(tex, cx, cy - 6, 30f, 34f, liquid, OutlinePlum, 4f);
                }
                else
                {
                    DrawSDFRoundedBox(tex, cx, cy - 6, 34, 54, 10f, liquid, OutlinePlum, 4f);
                }
                DrawSDFCapsule(tex, new Vector2(cx - 8, cy - 20), new Vector2(cx - 8, cy + 8), 3.5f, new Color(1f, 1f, 1f, 0.50f), Color.clear, 0f);
            }
            else
            {
                // Bubbling round alchemy flask (Reference Image 1 left of timing bar)
                DrawSDFEllipse(tex, cx, cy - 6, 32, 32, new Color(0.92f, 0.95f, 1f), OutlinePlum, 4f);
                DrawSDFEllipse(tex, cx, cy - 8, 27, 26, liquid, Color.clear, 0f);
                DrawSDFEllipse(tex, cx - 9, cy - 14, 5.5f, 5.5f, accent, Color.clear, 0f);
                DrawSDFEllipse(tex, cx + 8, cy - 10, 4.5f, 4.5f, accent, Color.clear, 0f);
                DrawSDFEllipse(tex, cx - 12, cy + 4, 6f, 10f, new Color(1f, 1f, 1f, 0.60f), Color.clear, 0f);
            }

            tex.Apply();
            s = CreateRuntimeSprite(tex, new Rect(0, 0, sz, sz), Vector4.zero);
            Cache[key] = s;
            return s;
        }

        /// <summary>
        /// Renders expressive animal customer portraits with species-specific accessories.
        /// </summary>
        public static Sprite GetCustomerPortraitSprite(string speciesStyle, Color themeColor)
        {
            string key = $"cust_v2_{speciesStyle}";
            if (Cache.TryGetValue(key, out Sprite s) && s != null) return s;
            Sprite ext = TryLoadExternalOrBakedSprite(key);
            if (ext != null) { Cache[key] = ext; return ext; }

            int sz = 116;
            Texture2D tex = CreateBlankTexture(sz, sz);
            float cx = sz * 0.5f, cy = sz * 0.5f;

            // Portrait medallion backdrop
            DrawSDFEllipse(tex, cx, cy, 48, 48, Color.Lerp(themeColor, Color.white, 0.58f), OutlinePlum, 3.5f);

            // Ears / Horns / Wizard Hat by species
            if (speciesStyle == "rabbit")
            {
                DrawSDFEllipse(tex, cx - 14, cy + 28, 8.5f, 22f, new Color(0.99f, 0.96f, 0.95f), OutlinePlum, 3f);
                DrawSDFEllipse(tex, cx + 14, cy + 28, 8.5f, 22f, new Color(0.99f, 0.96f, 0.95f), OutlinePlum, 3f);
                DrawSDFEllipse(tex, cx - 14, cy + 28, 4f, 14f, new Color(0.98f, 0.66f, 0.76f), Color.clear, 0f);
                DrawSDFEllipse(tex, cx + 14, cy + 28, 4f, 14f, new Color(0.98f, 0.66f, 0.76f), Color.clear, 0f);
            }
            else if (speciesStyle == "baby_dragon")
            {
                // Curved golden dragon horns
                DrawSDFTriangle(tex, new Vector2(cx - 26, cy + 12), new Vector2(cx - 20, cy + 40), new Vector2(cx - 8, cy + 18),
                    new Color(1f, 0.84f, 0.36f), OutlinePlum, 3f);
                DrawSDFTriangle(tex, new Vector2(cx + 8, cy + 18), new Vector2(cx + 20, cy + 40), new Vector2(cx + 26, cy + 12),
                    new Color(1f, 0.84f, 0.36f), OutlinePlum, 3f);
            }
            else if (speciesStyle == "bear_chef")
            {
                DrawSDFEllipse(tex, cx - 22, cy + 18, 9f, 9f, themeColor, OutlinePlum, 3f);
                DrawSDFEllipse(tex, cx + 22, cy + 18, 9f, 9f, themeColor, OutlinePlum, 3f);
            }
            else
            {
                DrawSDFTriangle(tex, new Vector2(cx - 28, cy + 8), new Vector2(cx - 22, cy + 38), new Vector2(cx - 6, cy + 18),
                    themeColor, OutlinePlum, 3f);
                DrawSDFTriangle(tex, new Vector2(cx + 6, cy + 18), new Vector2(cx + 22, cy + 38), new Vector2(cx + 28, cy + 8),
                    themeColor, OutlinePlum, 3f);
            }

            // Head
            Color fur = (speciesStyle == "rabbit" || speciesStyle == "unicorn_envoy")
                ? new Color(0.99f, 0.96f, 0.96f)
                : Color.Lerp(themeColor, Color.white, 0.32f);
            DrawSDFEllipse(tex, cx, cy - 4, 26, 24, fur, OutlinePlum, 3.5f);

            // Owl Wizard hat, Paladin crest, Bear Chef toque, Raccoon bandit mask, or Unicorn horn
            if (speciesStyle == "owl_wizard")
            {
                DrawSDFTriangle(tex, new Vector2(cx - 26, cy + 14), new Vector2(cx, cy + 46), new Vector2(cx + 26, cy + 14),
                    new Color(0.32f, 0.20f, 0.56f), OutlinePlum, 3f);
                DrawSDFStar(tex, cx, cy + 28, 6f, new Color(1f, 0.88f, 0.36f), Color.clear, 0f);
            }
            else if (speciesStyle == "cat_knight")
            {
                DrawSDFDiamond(tex, cx, cy + 20, 7f, 10f, new Color(1f, 0.86f, 0.36f), OutlinePlum, 2f);
            }
            else if (speciesStyle == "bear_chef")
            {
                DrawSDFEllipse(tex, cx, cy + 26, 18f, 11f, Color.white, OutlinePlum, 2.5f);
            }
            else if (speciesStyle == "raccoon_thief")
            {
                DrawSDFRoundedBox(tex, cx, cy - 1, 22f, 6.5f, 3f, new Color(0.24f, 0.16f, 0.34f), OutlinePlum, 2f);
            }
            else if (speciesStyle == "unicorn_envoy")
            {
                DrawSDFTriangle(tex, new Vector2(cx - 6, cy + 16), new Vector2(cx, cy + 46), new Vector2(cx + 6, cy + 16),
                    new Color(1f, 0.88f, 0.38f), OutlinePlum, 2.5f);
                DrawSDFStar(tex, cx, cy + 46, 5f, new Color(1f, 0.95f, 0.55f), Color.clear, 0f);
            }

            // Eyes with white catchlights & rosy cheeks
            DrawSDFEllipse(tex, cx - 10, cy - 2, 4.5f, 5f, OutlinePlum, Color.clear, 0f);
            DrawSDFEllipse(tex, cx + 10, cy - 2, 4.5f, 5f, OutlinePlum, Color.clear, 0f);
            DrawSDFEllipse(tex, cx - 11.5f, cy, 1.8f, 1.8f, Color.white, Color.clear, 0f);
            DrawSDFEllipse(tex, cx + 8.5f, cy, 1.8f, 1.8f, Color.white, Color.clear, 0f);
            DrawSDFEllipse(tex, cx - 16, cy - 8, 5.5f, 3.5f, new Color(0.98f, 0.52f, 0.68f, 0.72f), Color.clear, 0f);
            DrawSDFEllipse(tex, cx + 16, cy - 8, 5.5f, 3.5f, new Color(0.98f, 0.52f, 0.68f, 0.72f), Color.clear, 0f);
            DrawSDFTriangle(tex, new Vector2(cx - 3.5f, cy - 6), new Vector2(cx + 3.5f, cy - 6), new Vector2(cx, cy - 10),
                new Color(0.95f, 0.42f, 0.58f), Color.clear, 0f);

            tex.Apply();
            s = CreateRuntimeSprite(tex, new Rect(0, 0, sz, sz), Vector4.zero);
            Cache[key] = s;
            return s;
        }

        // =====================================================================
        // SDF VECTOR PRIMITIVES (ANTI-ALIASED SUBPIXEL RENDERING)
        // =====================================================================
        private static Color ComputePanelBodyColor(Color baseFill, float vNorm)
        {
            // Subtle cozy vertical gradient + top inner rim highlight
            Color grad = Color.Lerp(baseFill * 0.93f, baseFill * 1.05f, vNorm);
            if (vNorm > 0.86f)
            {
                grad = Color.Lerp(grad, Color.white, 0.14f);
            }
            grad.a = baseFill.a;
            return grad;
        }

        private static Texture2D CreateBlankTexture(int width, int height)
        {
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.hideFlags = HideFlags.DontSaveInEditor;
            Color[] clear = new Color[width * height];
            tex.SetPixels(clear);
            return tex;
        }

        private static Sprite CreateRuntimeSprite(Texture2D tex, Rect rect, Vector4 border)
        {
            Sprite sp = Sprite.Create(tex, rect, new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
            sp.hideFlags = HideFlags.DontSaveInEditor;
            return sp;
        }

        private static float SignedDistanceRoundedBox(float px, float py, float w, float h, float r)
        {
            float cx = w * 0.5f, cy = h * 0.5f;
            float dx = Mathf.Abs(px - cx) - (cx - r);
            float dy = Mathf.Abs(py - cy) - (cy - r);
            float outside = Mathf.Sqrt(Mathf.Max(dx, 0f) * Mathf.Max(dx, 0f) + Mathf.Max(dy, 0f) * Mathf.Max(dy, 0f));
            float inside = Mathf.Min(Mathf.Max(dx, dy), 0f);
            return outside + inside - r;
        }

        private static void DrawSDFRoundedBox(Texture2D tex, float cx, float cy, float rw, float rh, float radius, Color fill, Color border, float borderW)
        {
            int w = tex.width, h = tex.height;
            float halfW = rw * 0.5f - radius;
            float halfH = rh * 0.5f - radius;
            int minX = Mathf.Max(0, Mathf.FloorToInt(cx - rw * 0.5f - borderW - 2));
            int maxX = Mathf.Min(w - 1, Mathf.CeilToInt(cx + rw * 0.5f + borderW + 2));
            int minY = Mathf.Max(0, Mathf.FloorToInt(cy - rh * 0.5f - borderW - 2));
            int maxY = Mathf.Min(h - 1, Mathf.CeilToInt(cy + rh * 0.5f + borderW + 2));

            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    float dx = Mathf.Abs(x + 0.5f - cx) - halfW;
                    float dy = Mathf.Abs(y + 0.5f - cy) - halfH;
                    float sd = Mathf.Sqrt(Mathf.Max(dx, 0f) * Mathf.Max(dx, 0f) + Mathf.Max(dy, 0f) * Mathf.Max(dy, 0f))
                               + Mathf.Min(Mathf.Max(dx, dy), 0f) - radius;
                    ApplySDFPixel(tex, x, y, sd, fill, border, borderW);
                }
            }
        }

        private static void DrawSDFEllipse(Texture2D tex, float cx, float cy, float rx, float ry, Color fill, Color border, float borderW)
        {
            int w = tex.width, h = tex.height;
            int minX = Mathf.Max(0, Mathf.FloorToInt(cx - rx - borderW - 2));
            int maxX = Mathf.Min(w - 1, Mathf.CeilToInt(cx + rx + borderW + 2));
            int minY = Mathf.Max(0, Mathf.FloorToInt(cy - ry - borderW - 2));
            int maxY = Mathf.Min(h - 1, Mathf.CeilToInt(cy + ry + borderW + 2));
            float avgR = (rx + ry) * 0.5f;

            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    float nx = (x + 0.5f - cx) / Mathf.Max(1f, rx);
                    float ny = (y + 0.5f - cy) / Mathf.Max(1f, ry);
                    float sd = (Mathf.Sqrt(nx * nx + ny * ny) - 1f) * avgR;
                    ApplySDFPixel(tex, x, y, sd, fill, border, borderW);
                }
            }
        }

        private static void DrawSDFRing(Texture2D tex, float cx, float cy, float radius, float halfThick, Color fill, Color border, float borderW)
        {
            int w = tex.width, h = tex.height;
            int minX = Mathf.Max(0, Mathf.FloorToInt(cx - radius - halfThick - borderW - 2));
            int maxX = Mathf.Min(w - 1, Mathf.CeilToInt(cx + radius + halfThick + borderW + 2));
            int minY = Mathf.Max(0, Mathf.FloorToInt(cy - radius - halfThick - borderW - 2));
            int maxY = Mathf.Min(h - 1, Mathf.CeilToInt(cy + radius + halfThick + borderW + 2));

            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
                    float sd = Mathf.Abs(dist - radius) - halfThick;
                    ApplySDFPixel(tex, x, y, sd, fill, border, borderW);
                }
            }
        }

        private static void DrawSDFCapsule(Texture2D tex, Vector2 a, Vector2 b, float radius, Color fill, Color border, float borderW)
        {
            int w = tex.width, h = tex.height;
            int minX = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.x, b.x) - radius - borderW - 2));
            int maxX = Mathf.Min(w - 1, Mathf.CeilToInt(Mathf.Max(a.x, b.x) + radius + borderW + 2));
            int minY = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.y, b.y) - radius - borderW - 2));
            int maxY = Mathf.Min(h - 1, Mathf.CeilToInt(Mathf.Max(a.y, b.y) + radius + borderW + 2));

            Vector2 ba = b - a;
            float baba = Mathf.Max(0.0001f, Vector2.Dot(ba, ba));

            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    Vector2 pa = new Vector2(x + 0.5f, y + 0.5f) - a;
                    float hProj = Mathf.Clamp01(Vector2.Dot(pa, ba) / baba);
                    float sd = (pa - ba * hProj).magnitude - radius;
                    ApplySDFPixel(tex, x, y, sd, fill, border, borderW);
                }
            }
        }

        private static void DrawSDFDiamond(Texture2D tex, float cx, float cy, float rx, float ry, Color fill, Color border, float borderW)
        {
            int w = tex.width, h = tex.height;
            int minX = Mathf.Max(0, Mathf.FloorToInt(cx - rx - borderW - 2));
            int maxX = Mathf.Min(w - 1, Mathf.CeilToInt(cx + rx + borderW + 2));
            int minY = Mathf.Max(0, Mathf.FloorToInt(cy - ry - borderW - 2));
            int maxY = Mathf.Min(h - 1, Mathf.CeilToInt(cy + ry + borderW + 2));
            float scale = (rx + ry) * 0.5f;

            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    float nx = Mathf.Abs(x + 0.5f - cx) / Mathf.Max(1f, rx);
                    float ny = Mathf.Abs(y + 0.5f - cy) / Mathf.Max(1f, ry);
                    float sd = (nx + ny - 1f) * scale * 0.7071f;
                    ApplySDFPixel(tex, x, y, sd, fill, border, borderW);
                }
            }
        }

        private static void DrawSDFStar(Texture2D tex, float cx, float cy, float radius, Color fill, Color border, float borderW)
        {
            int w = tex.width, h = tex.height;
            int minX = Mathf.Max(0, Mathf.FloorToInt(cx - radius - borderW - 2));
            int maxX = Mathf.Min(w - 1, Mathf.CeilToInt(cx + radius + borderW + 2));
            int minY = Mathf.Max(0, Mathf.FloorToInt(cy - radius - borderW - 2));
            int maxY = Mathf.Min(h - 1, Mathf.CeilToInt(cy + radius + borderW + 2));

            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    float dx = Mathf.Abs(x + 0.5f - cx) / Mathf.Max(1f, radius);
                    float dy = Mathf.Abs(y + 0.5f - cy) / Mathf.Max(1f, radius);
                    float sd = (Mathf.Pow(dx, 0.65f) + Mathf.Pow(dy, 0.65f) - 1f) * radius * 0.6f;
                    ApplySDFPixel(tex, x, y, sd, fill, border, borderW);
                }
            }
        }

        private static void DrawSDFHeart(Texture2D tex, float cx, float cy, float size, Color fill, Color border, float borderW)
        {
            DrawSDFEllipse(tex, cx - size * 0.32f, cy + size * 0.18f, size * 0.45f, size * 0.45f, fill, border, borderW);
            DrawSDFEllipse(tex, cx + size * 0.32f, cy + size * 0.18f, size * 0.45f, size * 0.45f, fill, border, borderW);
            DrawSDFTriangle(tex,
                new Vector2(cx - size * 0.72f, cy + size * 0.05f),
                new Vector2(cx + size * 0.72f, cy + size * 0.05f),
                new Vector2(cx, cy - size * 0.82f),
                fill, border, borderW);
        }

        private static void DrawSDFTriangle(Texture2D tex, Vector2 p0, Vector2 p1, Vector2 p2, Color fill, Color border, float borderW)
        {
            int minX = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(p0.x, Mathf.Min(p1.x, p2.x)) - borderW - 2));
            int maxX = Mathf.Min(tex.width - 1, Mathf.CeilToInt(Mathf.Max(p0.x, Mathf.Max(p1.x, p2.x)) + borderW + 2));
            int minY = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(p0.y, Mathf.Min(p1.y, p2.y)) - borderW - 2));
            int maxY = Mathf.Min(tex.height - 1, Mathf.CeilToInt(Mathf.Max(p0.y, Mathf.Max(p1.y, p2.y)) + borderW + 2));

            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                    float sd = SignedDistanceTriangle(p, p0, p1, p2);
                    ApplySDFPixel(tex, x, y, sd, fill, border, borderW);
                }
            }
        }

        private static float SignedDistanceTriangle(Vector2 p, Vector2 p0, Vector2 p1, Vector2 p2)
        {
            Vector2 e0 = p1 - p0, e1 = p2 - p1, e2 = p0 - p2;
            Vector2 v0 = p - p0, v1 = p - p1, v2 = p - p2;
            Vector2 pq0 = v0 - e0 * Mathf.Clamp01(Vector2.Dot(v0, e0) / Vector2.Dot(e0, e0));
            Vector2 pq1 = v1 - e1 * Mathf.Clamp01(Vector2.Dot(v1, e1) / Vector2.Dot(e1, e1));
            Vector2 pq2 = v2 - e2 * Mathf.Clamp01(Vector2.Dot(v2, e2) / Vector2.Dot(e2, e2));

            float s = Mathf.Sign(e0.x * e2.y - e0.y * e2.x);
            Vector2 d = Vector2.Min(Vector2.Min(
                new Vector2(Vector2.Dot(pq0, pq0), s * (v0.x * e0.y - v0.y * e0.x)),
                new Vector2(Vector2.Dot(pq1, pq1), s * (v1.x * e1.y - v1.y * e1.x))),
                new Vector2(Vector2.Dot(pq2, pq2), s * (v2.x * e2.y - v2.y * e2.x)));

            return -Mathf.Sqrt(d.x) * Mathf.Sign(d.y);
        }

        private static void ApplySDFPixel(Texture2D tex, int x, int y, float sd, Color fill, Color border, float borderW)
        {
            if (sd > borderW + 0.85f) return;

            if (borderW <= 0.01f)
            {
                float cov = Mathf.Clamp01(0.65f - sd);
                if (cov > 0.01f)
                {
                    Color c = fill;
                    c.a *= cov;
                    BlendPixel(tex, x, y, c);
                }
                return;
            }

            float outerCov = Mathf.Clamp01(0.65f - (sd - borderW));
            float innerBlend = Mathf.Clamp01(0.5f + sd);
            Color outCol = Color.Lerp(fill, border, innerBlend);
            outCol.a *= outerCov;
            BlendPixel(tex, x, y, outCol);
        }

        private static void BlendPixel(Texture2D tex, int x, int y, Color src)
        {
            if (src.a <= 0.002f) return;
            Color dst = tex.GetPixel(x, y);
            float outA = src.a + dst.a * (1f - src.a);
            if (outA <= 0.001f) return;
            Color rgb = (src * src.a + dst * dst.a * (1f - src.a)) / outA;
            rgb.a = outA;
            tex.SetPixel(x, y, rgb);
        }
    }
}
