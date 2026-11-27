using System;
using System.Collections.Generic;
using System.Linq;
using TinyAlchemist.Config;
using TinyAlchemist.Models;
using TinyAlchemist.Services;
using TinyAlchemist.Systems;
using UnityEngine;
using UnityEngine.UI;

namespace TinyAlchemist.UI.Layouts
{
    /// <summary>
    /// V2.1 Open Illustrated Storybook Lobby (Portrait Mobile 720x1280 & Landscape Desktop 1280x720):
    /// Keeps the moonlit atelier room, candles, sleeping cat, open grimoire, bubbling cauldron, and starry
    /// tablecloth open and alive in full glory, synchronized 100% with the Twilight Cozy Apothecary Art Bible.
    /// </summary>
    public sealed class HomeLobbyLayout
    {
        public RectTransform Root { get; private set; }

        // Living animated showcase props inside Lobby
        private RectTransform _lobbyCatRect;
        private RectTransform _lobbyCauldronRect;
        private RectTransform _startBtnRect;

        // Compact Top HUD values
        private Text _chapterSubtitleText;
        private Text _dayValText;
        private Text _goldValText;
        private Text _repValText;
        private Text _starsValText;
        private Text _grimoireBadgeText;
        private Text _weatherText;
        private Image _weatherIcon;

        // Quick header controls
        private Text _langBtnText;
        private Text _audioBtnText;

        // Harmonized Pre-Shift Mode Selector & Hero Start CTA
        private readonly Dictionary<ShiftDifficultyMode, Image> _modeBtnBgs = new Dictionary<ShiftDifficultyMode, Image>();
        private readonly Dictionary<ShiftDifficultyMode, Text> _modeBtnLabels = new Dictionary<ShiftDifficultyMode, Text>();
        private Text _modeDescText;
        private Text _shiftForecastText;
        private Text _lowStockWarnText;
        private GameObject _lowStockWarnObj;
        private Text _startBtnLabel;

        // Bottom Cozy Apothecary Dock
        private sealed class DockItemRefs
        {
            public StudioFeatureId Feature;
            public Image ButtonBg;
            public Image IconImage;
            public Text TitleLabel;
            public Text BadgeLabel;
            public Color UnlockedColor;
            public string BaseTitleEn;
            public string BaseTitleVi;
        }

        private readonly List<DockItemRefs> _dockItems = new List<DockItemRefs>(8);
        private GameSessionManager _lastSession;

        public void Build(RectTransform parent,
            Action onStartShiftClicked,
            Action<ShiftDifficultyMode> onSelectDifficulty,
            Action<int> onOpenStudioTab,
            Action onOpenCrownQuests,
            Action onOpenGrimoire,
            Action onOpenSettings,
            Action onToggleLanguage,
            Action onToggleAudio,
            Action<StudioFeatureId> onLockedFeatureClicked)
        {
            _modeBtnBgs.Clear();
            _modeBtnLabels.Clear();
            _dockItems.Clear();

            bool p = ResponsiveLayout.IsPortrait;

            // 100% transparent root — let the hand-drawn moonlit room & starry tablecloth shine cleanly!
            Root = TinyUIFactory.CreatePanel(parent, "HomeLobbyScreen", Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero, Color.clear, Color.clear, 0);

            BuildCompactTopHud(Root, p, onToggleLanguage, onToggleAudio, onOpenSettings);
            BuildCenterArchCrest(Root, p);
            BuildLivingAtelierShowcase(Root, p, onOpenGrimoire, onOpenStudioTab);
            BuildCozyStartAltar(Root, p, onStartShiftClicked, onSelectDifficulty);
            BuildCozyBottomApothecaryBar(Root, p, onOpenStudioTab, onOpenCrownQuests, onOpenGrimoire, onLockedFeatureClicked);
        }

        public void SetVisible(bool visible)
        {
            if (Root != null) Root.gameObject.SetActive(visible);
        }

        public void TickIdleAnimations(float time)
        {
            if (Root == null || !Root.gameObject.activeInHierarchy) return;

            if (_lobbyCatRect != null)
            {
                float breath = 1f + Mathf.Sin(time * 1.8f) * 0.024f;
                _lobbyCatRect.localScale = new Vector3(1f, breath, 1f);
            }
            if (_lobbyCauldronRect != null)
            {
                float bubble = 1f + Mathf.Sin(time * 2.5f) * 0.016f;
                _lobbyCauldronRect.localScale = new Vector3(1f, bubble, 1f);
            }
            if (_startBtnRect != null)
            {
                float pulse = 1f + Mathf.Sin(time * 3.0f) * 0.014f;
                _startBtnRect.localScale = new Vector3(pulse, pulse, 1f);
            }
        }

        private void BuildCompactTopHud(RectTransform root, bool p,
            Action onToggleLanguage, Action onToggleAudio, Action onOpenSettings)
        {
            Color pillFill = new Color(TinyAlchemistPalette.ShadowTwilight.r, TinyAlchemistPalette.ShadowTwilight.g, TinyAlchemistPalette.ShadowTwilight.b, 0.90f);

            if (p)
            {
                // Portrait Row 1 (y = 0.960): Gold | Rep | Stars | Lang | SFX | Settings
                RectTransform goldPill = TinyUIFactory.CreatePanel(root, "StatGold", new Vector2(0.140f, 0.960f), new Vector2(0.140f, 0.960f),
                    Vector2.zero, new Vector2(162f, 48f), pillFill, TinyAlchemistPalette.GoldCoin, 3, 18);
                TinyUIFactory.CreateImage(goldPill, "Icon", new Vector2(0.20f, 0.50f), new Vector2(34f, 34f), ProceduralArtService.GetUiIconSprite("ui_coin"));
                _goldValText = TinyUIFactory.CreateLabel(goldPill, "Val", "150", 22, TinyAlchemistPalette.GoldCoin, TextAnchor.MiddleLeft,
                    new Vector2(0.38f, 0f), new Vector2(0.95f, 1f), Vector2.zero, Vector2.zero);

                RectTransform repPill = TinyUIFactory.CreatePanel(root, "StatRep", new Vector2(0.365f, 0.960f), new Vector2(0.365f, 0.960f),
                    Vector2.zero, new Vector2(142f, 48f), pillFill, TinyAlchemistPalette.PanelLavender, 3, 18);
                TinyUIFactory.CreateImage(repPill, "Icon", new Vector2(0.21f, 0.50f), new Vector2(32f, 32f), ProceduralArtService.GetUiIconSprite("ui_star_ribbon"));
                _repValText = TinyUIFactory.CreateLabel(repPill, "Val", "15", 21, TinyAlchemistPalette.TextCreamLight, TextAnchor.MiddleLeft,
                    new Vector2(0.40f, 0f), new Vector2(0.95f, 1f), Vector2.zero, Vector2.zero);

                RectTransform starPill = TinyUIFactory.CreatePanel(root, "StatStars", new Vector2(0.558f, 0.960f), new Vector2(0.558f, 0.960f),
                    Vector2.zero, new Vector2(114f, 48f), pillFill, TinyAlchemistPalette.WoodGoldLight, 2, 16);
                TinyUIFactory.CreateImage(starPill, "Icon", new Vector2(0.26f, 0.50f), new Vector2(30f, 30f), ProceduralArtService.GetUiIconSprite("ui_star_full"));
                _starsValText = TinyUIFactory.CreateLabel(starPill, "Val", "0", 20, TinyAlchemistPalette.GoldCoin, TextAnchor.MiddleLeft,
                    new Vector2(0.50f, 0f), new Vector2(0.95f, 1f), Vector2.zero, Vector2.zero);

                BuildHeaderUtilityButtons(root, true, 0.715f, 0.822f, 0.928f, 0.960f, onToggleLanguage, onToggleAudio, onOpenSettings);

                // Portrait Row 2 (y = 0.912): Balanced Left Weather | Right Day Pill
                RectTransform weatherPill = TinyUIFactory.CreatePanel(root, "LobbyWeatherPill", new Vector2(0.320f, 0.912f), new Vector2(0.320f, 0.912f),
                    Vector2.zero, new Vector2(416f, 42f), pillFill, TinyAlchemistPalette.WoodGoldLight, 2, 16);
                _weatherIcon = TinyUIFactory.CreateImage(weatherPill, "WIcon", new Vector2(0.08f, 0.50f), new Vector2(32f, 32f),
                    ProceduralArtService.GetWeatherIconSprite("weather_sunny_solstice"));
                _weatherText = TinyUIFactory.CreateLabel(weatherPill, "WTxt", "Sunny Solstice", 16, TinyAlchemistPalette.TextCreamLight, TextAnchor.MiddleLeft,
                    new Vector2(0.15f, 0f), new Vector2(0.96f, 1f), Vector2.zero, Vector2.zero);

                RectTransform dayPill = TinyUIFactory.CreatePanel(root, "StatDay", new Vector2(0.810f, 0.912f), new Vector2(0.810f, 0.912f),
                    Vector2.zero, new Vector2(236f, 42f), pillFill, TinyAlchemistPalette.GoldCoin, 3, 16);
                TinyUIFactory.CreateImage(dayPill, "Icon", new Vector2(0.14f, 0.50f), new Vector2(28f, 28f), ProceduralArtService.GetUiIconSprite("ui_moon_endday"));
                _dayValText = TinyUIFactory.CreateLabel(dayPill, "Val", "Day 1", 19, TinyAlchemistPalette.TextCreamLight, TextAnchor.MiddleCenter,
                    new Vector2(0.24f, 0f), new Vector2(0.95f, 1f), Vector2.zero, Vector2.zero);
            }
            else
            {
                // Landscape Left Cluster (leaves the top-center chandelier gleaming!)
                RectTransform goldPill = TinyUIFactory.CreatePanel(root, "StatGold", new Vector2(0.082f, 0.938f), new Vector2(0.082f, 0.938f),
                    Vector2.zero, new Vector2(154f, 42f), pillFill, TinyAlchemistPalette.GoldCoin, 3, 16);
                TinyUIFactory.CreateImage(goldPill, "Icon", new Vector2(0.19f, 0.50f), new Vector2(32f, 32f), ProceduralArtService.GetUiIconSprite("ui_coin"));
                _goldValText = TinyUIFactory.CreateLabel(goldPill, "Val", "150", 20, TinyAlchemistPalette.GoldCoin, TextAnchor.MiddleLeft,
                    new Vector2(0.36f, 0f), new Vector2(0.95f, 1f), Vector2.zero, Vector2.zero);

                RectTransform repPill = TinyUIFactory.CreatePanel(root, "StatRep", new Vector2(0.205f, 0.938f), new Vector2(0.205f, 0.938f),
                    Vector2.zero, new Vector2(138f, 42f), pillFill, TinyAlchemistPalette.PanelLavender, 3, 16);
                TinyUIFactory.CreateImage(repPill, "Icon", new Vector2(0.20f, 0.50f), new Vector2(30f, 30f), ProceduralArtService.GetUiIconSprite("ui_star_ribbon"));
                _repValText = TinyUIFactory.CreateLabel(repPill, "Val", "15", 19, TinyAlchemistPalette.TextCreamLight, TextAnchor.MiddleLeft,
                    new Vector2(0.38f, 0f), new Vector2(0.95f, 1f), Vector2.zero, Vector2.zero);

                RectTransform starPill = TinyUIFactory.CreatePanel(root, "StatStars", new Vector2(0.082f, 0.868f), new Vector2(0.082f, 0.868f),
                    Vector2.zero, new Vector2(154f, 38f), pillFill, TinyAlchemistPalette.WoodGoldLight, 2, 14);
                TinyUIFactory.CreateImage(starPill, "Icon", new Vector2(0.19f, 0.50f), new Vector2(26f, 26f), ProceduralArtService.GetUiIconSprite("ui_star_full"));
                _starsValText = TinyUIFactory.CreateLabel(starPill, "Val", "0 Stars", 15, TinyAlchemistPalette.GoldCoin, TextAnchor.MiddleLeft,
                    new Vector2(0.36f, 0f), new Vector2(0.95f, 1f), Vector2.zero, Vector2.zero);

                // Landscape Right Cluster (clean separation from center crest!)
                RectTransform weatherPill = TinyUIFactory.CreatePanel(root, "LobbyWeatherPill", new Vector2(0.772f, 0.938f), new Vector2(0.772f, 0.938f),
                    Vector2.zero, new Vector2(194f, 42f), pillFill, TinyAlchemistPalette.WoodGoldLight, 2, 16);
                _weatherIcon = TinyUIFactory.CreateImage(weatherPill, "WIcon", new Vector2(0.13f, 0.50f), new Vector2(30f, 30f),
                    ProceduralArtService.GetWeatherIconSprite("weather_sunny_solstice"));
                _weatherText = TinyUIFactory.CreateLabel(weatherPill, "WTxt", "Sunny Solstice", 14, TinyAlchemistPalette.TextCreamLight, TextAnchor.MiddleLeft,
                    new Vector2(0.25f, 0f), new Vector2(0.96f, 1f), Vector2.zero, Vector2.zero);

                RectTransform dayPill = TinyUIFactory.CreatePanel(root, "StatDay", new Vector2(0.912f, 0.938f), new Vector2(0.912f, 0.938f),
                    Vector2.zero, new Vector2(158f, 42f), pillFill, TinyAlchemistPalette.GoldCoin, 3, 16);
                TinyUIFactory.CreateImage(dayPill, "Icon", new Vector2(0.16f, 0.50f), new Vector2(28f, 28f), ProceduralArtService.GetUiIconSprite("ui_moon_endday"));
                _dayValText = TinyUIFactory.CreateLabel(dayPill, "Val", "Day 1", 19, TinyAlchemistPalette.TextCreamLight, TextAnchor.MiddleCenter,
                    new Vector2(0.26f, 0f), new Vector2(0.95f, 1f), Vector2.zero, Vector2.zero);

                BuildHeaderUtilityButtons(root, false, 0.818f, 0.885f, 0.950f, 0.865f, onToggleLanguage, onToggleAudio, onOpenSettings);
            }
        }

        private void BuildHeaderUtilityButtons(RectTransform root, bool p, float langX, float audioX, float setX, float y,
            Action onToggleLanguage, Action onToggleAudio, Action onOpenSettings)
        {
            RectTransform langBtn = TinyUIFactory.CreatePanel(root, "LobbyLangBtn", new Vector2(langX, y), new Vector2(langX, y),
                Vector2.zero, p ? new Vector2(68f, 44f) : new Vector2(72f, 38f),
                TinyAlchemistPalette.PanelVioletDim, TinyAlchemistPalette.InkPlum, 3, 14);
            TinyUIFactory.AddButtonWithJuice(langBtn.gameObject, () =>
            {
                ProceduralAudioService.Instance?.Play("click");
                onToggleLanguage?.Invoke();
            });
            _langBtnText = TinyUIFactory.CreateLabel(langBtn, "Txt",
                LocalizationService.CurrentLanguage == GameLanguage.Vietnamese ? "VI" : "EN",
                p ? 17 : 14, Color.white, TextAnchor.MiddleCenter);

            RectTransform audioBtn = TinyUIFactory.CreatePanel(root, "LobbyAudioBtn", new Vector2(audioX, y), new Vector2(audioX, y),
                Vector2.zero, p ? new Vector2(72f, 44f) : new Vector2(76f, 38f),
                TinyAlchemistPalette.PanelVioletDim, TinyAlchemistPalette.InkPlum, 3, 14);
            TinyUIFactory.AddButtonWithJuice(audioBtn.gameObject, () =>
            {
                ProceduralAudioService.Instance?.Play("click");
                onToggleAudio?.Invoke();
            });
            _audioBtnText = TinyUIFactory.CreateLabel(audioBtn, "Txt", "SFX", p ? 16 : 14, TinyAlchemistPalette.EmeraldSuccess, TextAnchor.MiddleCenter);

            Sprite gearSp = ProceduralArtService.GetUiIconSprite("ui_settings");
            RectTransform setBtn = gearSp != null
                ? TinyUIFactory.CreateSpritePanel(root, "HudSettingsBtn", new Vector2(setX, y), new Vector2(setX, y),
                    Vector2.zero, p ? new Vector2(52f, 52f) : new Vector2(46f, 46f), gearSp)
                : TinyUIFactory.CreatePanel(root, "HudSettingsBtn", new Vector2(setX, y), new Vector2(setX, y),
                    Vector2.zero, p ? new Vector2(50f, 50f) : new Vector2(44f, 44f),
                    TinyAlchemistPalette.PanelLavender, TinyAlchemistPalette.InkPlum, 3, 16);
            TinyUIFactory.AddButtonWithJuice(setBtn.gameObject, () =>
            {
                ProceduralAudioService.Instance?.Play("click");
                onOpenSettings?.Invoke();
            });
        }

        private void BuildCenterArchCrest(RectTransform root, bool p)
        {
            // Ornate storybook crest sitting right inside the moonlit window arch (using frame_formula_banner!)
            Vector2 bannerPos = p ? new Vector2(0.50f, 0.818f) : new Vector2(0.50f, 0.858f);
            Vector2 bannerSize = p ? new Vector2(648f, 96f) : new Vector2(436f, 80f);

            Sprite bannerSp = ProceduralArtService.GetUiFrameSprite("frame_formula_banner");
            RectTransform crest = bannerSp != null
                ? TinyUIFactory.CreateSpritePanel(root, "LobbyTitleCrest", bannerPos, bannerPos, Vector2.zero, bannerSize, bannerSp, sliced: false, raycastTarget: false)
                : TinyUIFactory.CreatePanel(root, "LobbyTitleCrest", bannerPos, bannerPos, Vector2.zero, bannerSize,
                    TinyAlchemistPalette.ParchmentCream, TinyAlchemistPalette.GoldCoin, 4, 24);

            // Golden Crown resting neatly on top of the ribbon crest
            TinyUIFactory.CreateImage(crest, "CrestCrown", new Vector2(0.50f, 1.04f),
                p ? new Vector2(68f, 54f) : new Vector2(56f, 44f),
                ProceduralArtService.GetCrownBadgeSprite());

            TinyUIFactory.CreateLabelAt(crest, "BrandTitle",
                LocalizationService.Get("lobby.title", "TINY ALCHEMIST"),
                p ? 28 : 24, TinyAlchemistPalette.TextDarkInk, TextAnchor.MiddleCenter,
                new Vector2(0.50f, 0.62f), new Vector2(bannerSize.x - 120f, 38f));

            _chapterSubtitleText = TinyUIFactory.CreateLabelAt(crest, "ChapterSubtitle",
                "Chapter 1 — The Little Shop • Novice Alchemist",
                p ? 15 : 13, TinyAlchemistPalette.TextSoftInk, TextAnchor.MiddleCenter,
                new Vector2(0.50f, 0.24f), new Vector2(bannerSize.x - 110f, 26f));
        }

        private void BuildLivingAtelierShowcase(RectTransform root, bool p,
            Action onOpenGrimoire, Action<int> onOpenStudioTab)
        {
            Color tagBg = new Color(TinyAlchemistPalette.ShadowTwilight.r, TinyAlchemistPalette.ShadowTwilight.g, TinyAlchemistPalette.ShadowTwilight.b, 0.88f);

            // 1. Sleeping White Cat resting on the cozy wooden counter
            GameObject catGo = new GameObject("LobbyShowcaseCat", typeof(RectTransform), typeof(Image));
            catGo.transform.SetParent(root, false);
            _lobbyCatRect = catGo.GetComponent<RectTransform>();
            _lobbyCatRect.anchorMin = _lobbyCatRect.anchorMax = p ? new Vector2(0.20f, 0.680f) : new Vector2(0.24f, 0.675f);
            _lobbyCatRect.sizeDelta = p ? new Vector2(186f, 130f) : new Vector2(188f, 132f);
            Image catImg = catGo.GetComponent<Image>();
            catImg.sprite = ProceduralArtService.GetSleepingCatFamiliarSprite();
            catImg.preserveAspect = true;
            catImg.raycastTarget = false;

            // 2. Open Illustrated Grimoire on the counter (clickable shortcut!)
            GameObject bookGo = new GameObject("LobbyShowcaseGrimoire", typeof(RectTransform), typeof(Image));
            bookGo.transform.SetParent(root, false);
            RectTransform bookRect = bookGo.GetComponent<RectTransform>();
            bookRect.anchorMin = bookRect.anchorMax = p ? new Vector2(0.80f, 0.680f) : new Vector2(0.50f, 0.685f);
            bookRect.sizeDelta = p ? new Vector2(174f, 114f) : new Vector2(196f, 122f);
            Image bookImg = bookGo.GetComponent<Image>();
            bookImg.sprite = ProceduralArtService.GetOpenGrimoireSprite();
            bookImg.preserveAspect = true;
            TinyUIFactory.AddButtonWithJuice(bookGo, () =>
            {
                ProceduralAudioService.Instance?.Play("click");
                onOpenGrimoire?.Invoke();
            });
            RectTransform bookBadge = TinyUIFactory.CreatePanel(bookRect, "GrimoireCountPill", new Vector2(0.50f, -0.06f), new Vector2(0.50f, -0.06f),
                Vector2.zero, p ? new Vector2(126f, 30f) : new Vector2(126f, 26f), tagBg, TinyAlchemistPalette.WoodGoldLight, 2, 12);
            _grimoireBadgeText = TinyUIFactory.CreateLabel(bookBadge, "Txt", "2/30", p ? 15 : 13, TinyAlchemistPalette.GoldCoin, TextAnchor.MiddleCenter);

            // 3. Landscape-only Enchanted Supply Chest balancing right counter
            if (!p)
            {
                Sprite chestSp = ProceduralArtService.GetScrollChestSprite();
                if (chestSp != null)
                {
                    RectTransform chestRect = TinyUIFactory.CreateSpritePanel(root, "LobbyShowcaseChest",
                        new Vector2(0.76f, 0.675f), new Vector2(0.76f, 0.675f), Vector2.zero, new Vector2(150f, 120f), chestSp);
                    chestRect.GetComponent<Image>().preserveAspect = true;
                    TinyUIFactory.AddButtonWithJuice(chestRect.gameObject, () =>
                    {
                        ProceduralAudioService.Instance?.Play("click");
                        onOpenStudioTab?.Invoke(0);
                    });
                }
            }

            // 4. Hero Bubbling Cast-Iron Cauldron glowing right on the starry purple tablecloth!
            GameObject cauldronGo = new GameObject("LobbyShowcaseCauldron", typeof(RectTransform), typeof(Image));
            cauldronGo.transform.SetParent(root, false);
            _lobbyCauldronRect = cauldronGo.GetComponent<RectTransform>();
            _lobbyCauldronRect.anchorMin = _lobbyCauldronRect.anchorMax = p ? new Vector2(0.50f, 0.635f) : new Vector2(0.24f, 0.390f);
            _lobbyCauldronRect.sizeDelta = p ? new Vector2(240f, 196f) : new Vector2(276f, 224f);
            Image cImg = cauldronGo.GetComponent<Image>();
            cImg.sprite = ProceduralArtService.GetCauldronSprite();
            cImg.preserveAspect = true;
            cImg.raycastTarget = false;
        }

        private void BuildCozyStartAltar(RectTransform root, bool p,
            Action onStartShiftClicked, Action<ShiftDifficultyMode> onSelectDifficulty)
        {
            // Compact, cohesive Twilight-Plum + Peach-Gold framed Start Altar floating gracefully over the tablecloth!
            Vector2 pos = p ? new Vector2(0.50f, 0.378f) : new Vector2(0.61f, 0.375f);
            Vector2 size = p ? new Vector2(676f, 294f) : new Vector2(560f, 250f);

            RectTransform altar = TinyUIFactory.CreatePanel(root, "LobbyStartPanel", pos, pos, Vector2.zero, size,
                new Color(0.18f, 0.09f, 0.32f, 0.90f), TinyAlchemistPalette.WoodGoldLight, 4, 24);

            TinyUIFactory.CreateLabelAt(altar, "ModeHeader",
                LocalizationService.Get("lobby.mode_header", "SELECT TODAY'S SHIFT MODE"),
                p ? 17 : 14, TinyAlchemistPalette.GoldCoin, TextAnchor.MiddleCenter,
                new Vector2(0.50f, 0.885f), new Vector2(size.x - 40f, 26f));

            // 3 Harmonized Tintable Difficulty Pills (PURE Art Bible hues — ZERO color-multiply muddiness!)
            var modes = new[]
            {
                (ShiftDifficultyMode.Cozy,       "ModeCozyBtn",   LocalizationService.Get("lobby.mode_cozy", "Cozy")),
                (ShiftDifficultyMode.Normal,     "ModeNormalBtn", LocalizationService.Get("lobby.mode_normal", "Normal")),
                (ShiftDifficultyMode.MasterRush, "ModeMasterBtn", LocalizationService.Get("lobby.mode_master", "Master +35%"))
            };

            float btnW = (size.x - 64f) / 3f;
            float btnH = p ? 52f : 44f;
            for (int i = 0; i < modes.Length; i++)
            {
                var (mode, goName, lbl) = modes[i];
                float nx = 0.182f + i * 0.318f;
                RectTransform mRect = TinyUIFactory.CreateTintablePanel(altar, goName,
                    new Vector2(nx, 0.710f), new Vector2(nx, 0.710f),
                    Vector2.zero, new Vector2(btnW, btnH),
                    TinyAlchemistPalette.WallMid, borderThickness: 3, cornerRadius: 16);
                _modeBtnBgs[mode] = mRect.GetComponent<Image>();
                _modeBtnLabels[mode] = TinyUIFactory.CreateLabel(mRect, "Txt", lbl, p ? 18 : 15, Color.white, TextAnchor.MiddleCenter);

                ShiftDifficultyMode captured = mode;
                TinyUIFactory.AddButtonWithJuice(mRect.gameObject, () =>
                {
                    ProceduralAudioService.Instance?.Play("click");
                    onSelectDifficulty?.Invoke(captured);
                });
            }

            _modeDescText = TinyUIFactory.CreateLabelAt(altar, "ModeDesc", "",
                p ? 15 : 13, TinyAlchemistPalette.TextCreamLight, TextAnchor.MiddleCenter,
                new Vector2(0.50f, 0.545f), new Vector2(size.x - 40f, 24f));

            // Crisp Shift Goal Bar with REAL ui_star_full sprite (zero missing Unicode star glyphs!)
            RectTransform goalBar = TinyUIFactory.CreatePanel(altar, "ForecastBox",
                new Vector2(0.50f, 0.422f), new Vector2(0.50f, 0.422f),
                Vector2.zero, new Vector2(size.x - 48f, p ? 38f : 34f),
                new Color(0.13f, 0.06f, 0.24f, 0.92f), TinyAlchemistPalette.PanelLavender, 2, 12);
            TinyUIFactory.CreateImage(goalBar, "GoalStarIcon", new Vector2(0.055f, 0.50f),
                p ? new Vector2(26f, 26f) : new Vector2(22f, 22f),
                ProceduralArtService.GetUiIconSprite("ui_star_full"));
            _shiftForecastText = TinyUIFactory.CreateLabel(goalBar, "Txt", "",
                p ? 15 : 13, TinyAlchemistPalette.GoldCoin, TextAnchor.MiddleLeft,
                new Vector2(0.105f, 0f), new Vector2(0.97f, 1f), Vector2.zero, Vector2.zero);

            // Vibrant Hero START SHIFT Button (Pure Emerald + thick cartoon InkPlum border!)
            _startBtnRect = TinyUIFactory.CreatePanel(altar, "StartShiftBtn",
                new Vector2(0.50f, 0.205f), new Vector2(0.50f, 0.205f),
                Vector2.zero, p ? new Vector2(size.x - 56f, 76f) : new Vector2(size.x - 64f, 64f),
                TinyAlchemistPalette.EmeraldSuccess, TinyAlchemistPalette.InkPlum, 4, 22);
            TinyUIFactory.AddButtonWithJuice(_startBtnRect.gameObject, () =>
            {
                ProceduralAudioService.Instance?.Play("fanfare");
                onStartShiftClicked?.Invoke();
            });
            TinyUIFactory.CreateImage(_startBtnRect, "StartIcon", new Vector2(0.10f, 0.50f),
                p ? new Vector2(54f, 54f) : new Vector2(46f, 46f),
                ProceduralArtService.GetCauldronSprite());
            _startBtnLabel = TinyUIFactory.CreateLabel(_startBtnRect, "StartTxt",
                string.Format(LocalizationService.Get("lobby.start_shift", "OPEN SHOP — START DAY {0}"), 1),
                p ? 23 : 20, Color.white, TextAnchor.MiddleCenter,
                new Vector2(0.16f, 0f), new Vector2(0.95f, 1f), Vector2.zero, Vector2.zero);

            // Optional Low-Stock Alert pill underneath Start button
            RectTransform warnRect = TinyUIFactory.CreatePanel(altar, "LowStockWarn",
                new Vector2(0.50f, 0.048f), new Vector2(0.50f, 0.048f),
                Vector2.zero, new Vector2(size.x - 64f, 26f),
                TinyAlchemistPalette.CrimsonGem, TinyAlchemistPalette.InkPlum, 2, 10);
            _lowStockWarnObj = warnRect.gameObject;
            _lowStockWarnText = TinyUIFactory.CreateLabel(warnRect, "Txt", "", p ? 13 : 12, Color.white, TextAnchor.MiddleCenter);
            _lowStockWarnObj.SetActive(false);
        }

        private void BuildCozyBottomApothecaryBar(RectTransform root, bool p,
            Action<int> onOpenStudioTab,
            Action onOpenCrownQuests,
            Action onOpenGrimoire,
            Action<StudioFeatureId> onLockedFeatureClicked)
        {
            // Sleek, harmonious bottom apothecary dock (identical visual DNA to V1's beloved bottom bar!)
            Vector2 dockPos = p ? new Vector2(0.50f, 0.100f) : new Vector2(0.50f, 0.068f);
            Vector2 dockSize = p ? new Vector2(684f, 174f) : new Vector2(1216f, 76f);

            RectTransform dock = TinyUIFactory.CreatePanel(root, "LobbyPrepPanel", dockPos, dockPos, Vector2.zero, dockSize,
                new Color(TinyAlchemistPalette.ShadowTwilight.r, TinyAlchemistPalette.ShadowTwilight.g, TinyAlchemistPalette.ShadowTwilight.b, 0.92f),
                TinyAlchemistPalette.WoodGoldLight, 3, 22);

            var specs = new[]
            {
                (StudioFeatureId.Market,         "MarketBtn",        "ui_nav_market",    "Market",      "Chợ",        2, new Color(0.28f, 0.68f, 0.56f)),
                (StudioFeatureId.Upgrades,       "UpgradesBtn",      "ui_nav_upgrades",  "Upgrades",    "Nâng Cấp",   0, TinyAlchemistPalette.PanelLavender),
                (StudioFeatureId.Grimoire,       "LobbyGrimoireBtn", "ui_backpack",      "Grimoire",    "Sổ Thuốc",  -2, TinyAlchemistPalette.PotionMagenta),
                (StudioFeatureId.CrownQuests,    "QuestsBtn",        "crown_badge_v2",   "Quests",      "Nhiệm Vụ",  -1, TinyAlchemistPalette.WoodPeachMid),
                (StudioFeatureId.Garden,         "GardenBtn",        "ui_nav_garden",    "Garden",      "Vườn",       4, TinyAlchemistPalette.EmeraldSuccess),
                (StudioFeatureId.GuildContracts, "ContractsBtn",     "ui_nav_contracts", "Guild",       "Hội Thuốc",  1, TinyAlchemistPalette.WoodChestnut),
                (StudioFeatureId.Expeditions,    "ExpeditionsBtn",   "ui_day_map",       "Explore",     "Thám Hiểm",  5, TinyAlchemistPalette.GoldDeep),
                (StudioFeatureId.AgingCellar,    "CellarBtn",        "aging_barrel_v2",  "Cellar",      "Hầm Ủ",      6, new Color(0.46f, 0.56f, 0.88f)),
            };

            int cols = p ? 4 : 8;
            float btnW = p ? 158f : 142f;
            float btnH = p ? 72f : 56f;

            for (int i = 0; i < specs.Length; i++)
            {
                var (feature, goName, iconKey, titleEn, titleVi, tabIndex, unlockedColor) = specs[i];
                int c = i % cols;
                int r = i / cols;
                float nx = (c + 0.5f) / cols;
                float ny = p ? (r == 0 ? 0.725f : 0.275f) : 0.50f;

                RectTransform btnRect = TinyUIFactory.CreateTintablePanel(dock, goName,
                    new Vector2(nx, ny), new Vector2(nx, ny), Vector2.zero, new Vector2(btnW, btnH),
                    unlockedColor, borderThickness: 3, cornerRadius: 16);

                Image iconImg = TinyUIFactory.CreateImage(btnRect, "Icon",
                    p ? new Vector2(0.22f, 0.52f) : new Vector2(0.21f, 0.50f),
                    p ? new Vector2(44f, 44f) : new Vector2(36f, 36f),
                    ProceduralArtService.GetStudioSprite(iconKey));

                Text titleLbl = TinyUIFactory.CreateLabelAt(btnRect, "Title",
                    LocalizationService.CurrentLanguage == GameLanguage.Vietnamese ? titleVi : titleEn,
                    p ? 16 : 14, Color.white, TextAnchor.MiddleLeft,
                    new Vector2(0.65f, 0.64f), new Vector2(btnW * 0.62f, 24f));

                Text badgeLbl = TinyUIFactory.CreateLabelAt(btnRect, "Badge", "",
                    p ? 12 : 11, TinyAlchemistPalette.TextCreamLight, TextAnchor.MiddleLeft,
                    new Vector2(0.65f, 0.27f), new Vector2(btnW * 0.62f, 18f));

                _dockItems.Add(new DockItemRefs
                {
                    Feature = feature,
                    ButtonBg = btnRect.GetComponent<Image>(),
                    IconImage = iconImg,
                    TitleLabel = titleLbl,
                    BadgeLabel = badgeLbl,
                    UnlockedColor = unlockedColor,
                    BaseTitleEn = titleEn,
                    BaseTitleVi = titleVi
                });

                StudioFeatureId capFeature = feature;
                int capTab = tabIndex;
                TinyUIFactory.AddButtonWithJuice(btnRect.gameObject, () =>
                {
                    if (_lastSession != null && !_lastSession.IsFeatureUnlocked(capFeature))
                    {
                        ProceduralAudioService.Instance?.Play("click");
                        onLockedFeatureClicked?.Invoke(capFeature);
                        return;
                    }
                    ProceduralAudioService.Instance?.Play("click");
                    if (capTab == -2) onOpenGrimoire?.Invoke();
                    else if (capTab == -1) onOpenCrownQuests?.Invoke();
                    else onOpenStudioTab?.Invoke(capTab);
                });
            }
        }

        public void Refresh(GameSessionManager session)
        {
            if (session?.State == null) return;
            _lastSession = session;
            bool vi = LocalizationService.CurrentLanguage == GameLanguage.Vietnamese;
            bool p = ResponsiveLayout.IsPortrait;

            // Header utility toggles
            if (_langBtnText != null) _langBtnText.text = vi ? "VI" : "EN";
            if (_audioBtnText != null)
            {
                bool muted = PlatformService.Instance != null ? PlatformService.Instance.IsAudioMuted : AudioListener.volume <= 0.001f;
                _audioBtnText.text = muted ? (vi ? "TẮT" : "MUTE") : "SFX";
                _audioBtnText.color = muted ? TinyAlchemistPalette.PotionGlowPink : TinyAlchemistPalette.EmeraldSuccess;
            }

            // Compact Top HUD & Crest stats
            var chap = GameContentDatabase.Chapters.FirstOrDefault(c => c.chapterNumber == session.State.currentChapter)
                       ?? GameContentDatabase.Chapters[0];
            string honorific = (session.GetCurrentAlchemistHonorificTitle() ?? "").Replace("\U0001F451", "").Trim();
            if (_chapterSubtitleText != null) _chapterSubtitleText.text = $"{chap.title}  •  {honorific}";

            if (_dayValText != null) _dayValText.text = vi ? $"Ngày {session.State.currentDay}" : $"Day {session.State.currentDay}";
            if (_goldValText != null) _goldValText.text = $"{session.State.gold}";
            if (_repValText != null) _repValText.text = $"{session.State.reputation}";
            if (_starsValText != null)
            {
                _starsValText.text = p ? $"{session.State.totalShiftStars}" : (vi ? $"{session.State.totalShiftStars} Sao" : $"{session.State.totalShiftStars} Stars");
            }
            if (_grimoireBadgeText != null)
            {
                _grimoireBadgeText.text = $"{session.State.discoveredRecipeIds.Count}/{GameContentDatabase.Recipes.Count}";
            }

            var weather = session.GetCurrentWeather();
            if (_weatherIcon != null && weather != null)
            {
                _weatherIcon.sprite = ProceduralArtService.GetWeatherIconSprite(weather.id);
            }
            if (_weatherText != null && weather != null)
            {
                string wName = vi && !string.IsNullOrEmpty(weather.displayNameVi) ? weather.displayNameVi : weather.displayName;
                string bonus = weather.potionSellBonusPercent != 0 ? $" ({(weather.potionSellBonusPercent > 0 ? "+" : "")}{weather.potionSellBonusPercent}%)" : "";
                _weatherText.text = $"{wName}{bonus}";
            }

            // Harmonized Difficulty Mode Buttons (Pure vibrant tints!)
            ShiftDifficultyMode activeMode = session.State.preferredDifficultyMode;
            foreach (var kv in _modeBtnBgs)
            {
                if (kv.Value == null) continue;
                bool selected = kv.Key == activeMode;
                if (selected)
                {
                    kv.Value.color = kv.Key switch
                    {
                        ShiftDifficultyMode.Cozy => TinyAlchemistPalette.EmeraldSuccess,
                        ShiftDifficultyMode.MasterRush => TinyAlchemistPalette.GoldCoin,
                        _ => TinyAlchemistPalette.PotionMagenta
                    };
                }
                else
                {
                    kv.Value.color = TinyAlchemistPalette.WallMid;
                }

                if (_modeBtnLabels.TryGetValue(kv.Key, out Text lbl) && lbl != null)
                {
                    lbl.color = (selected && kv.Key == ShiftDifficultyMode.MasterRush)
                        ? TinyAlchemistPalette.TextDarkInk
                        : Color.white;
                }
            }

            if (_modeDescText != null)
            {
                _modeDescText.text = activeMode switch
                {
                    ShiftDifficultyMode.Cozy => vi
                        ? "Thư giãn: Kim chậm -15%  •  Khách chờ x1.5  •  Thưởng 1.0x"
                        : "Cozy: Slower needle -15%  •  1.5x patience  •  Standard rewards",
                    ShiftDifficultyMode.MasterRush => vi
                        ? "Cao thủ: Kim nhanh +20%  •  Khách vội hơn  •  Thưởng +35% Vàng & Uy tín!"
                        : "Master Rush: Faster needle +20%  •  Shorter patience  •  +35% Gold & Rep!",
                    _ => vi
                        ? "Tiêu chuẩn: Nhịp cân bằng  •  Khách chuẩn  •  Thưởng 1.0x"
                        : "Normal: Balanced needle & patience  •  Standard 1.0x rewards"
                };
            }

            int quota = session.GetShiftCustomerQuota(session.State.currentDay, session.State.currentChapter);
            var (s1, s2, s3) = session.GetShiftStarGoldTargets(session.State.currentDay, session.State.currentChapter, activeMode);
            if (_shiftForecastText != null)
            {
                _shiftForecastText.text = vi
                    ? $"Ngày {session.State.currentDay}: {quota} Khách  |  Mốc 1/2/3 Sao: {s1}g / {s2}g / {s3}g"
                    : $"Day {session.State.currentDay}: {quota} Visitors  |  1/2/3-Star Goals: {s1}g / {s2}g / {s3}g";
            }

            if (_startBtnLabel != null)
            {
                bool hasLiveShift = session.CurrentShift != null && session.CurrentShift.isActive;
                string fmt = hasLiveShift
                    ? LocalizationService.Get("lobby.resume_shift", "RESUME SHIFT — DAY {0}")
                    : LocalizationService.Get("lobby.start_shift", "OPEN SHOP — START DAY {0}");
                _startBtnLabel.text = string.Format(fmt, session.State.currentDay);
            }

            // Low-stock warning
            int totalIngs = session.GetTotalIngredientCount();
            bool lowStock = totalIngs < 4;
            if (_lowStockWarnObj != null) _lowStockWarnObj.SetActive(lowStock);
            if (lowStock && _lowStockWarnText != null)
            {
                _lowStockWarnText.text = string.Format(
                    LocalizationService.Get("lobby.low_stock_warn", "Low stock ({0} items) — Visit Market before opening!"),
                    totalIngs);
            }

            // Harmonized Bottom Apothecary Dock
            int readyPlots = session.GetReadyGardenPlotCount();
            int readyAged = session.GetReadyAgedPotionCount();
            bool expReady = session.State.activeExpedition != null &&
                            session.State.activeExpedition.isActive &&
                            (session.State.activeExpedition.isReadyToClaim ||
                             session.State.activeExpedition.currentProgress >= session.State.activeExpedition.requiredProgress);
            int claimableQuests = session.State.activeObjectives.Count(o => o.isCompleted && !o.isClaimed);

            Color lockedBg = new Color(0.28f, 0.18f, 0.44f, 0.94f);
            Color lockedText = new Color(0.76f, 0.68f, 0.88f);

            foreach (var item in _dockItems)
            {
                bool unlocked = session.IsFeatureUnlocked(item.Feature);
                if (item.ButtonBg != null) item.ButtonBg.color = unlocked ? item.UnlockedColor : lockedBg;
                if (item.IconImage != null) item.IconImage.color = unlocked ? Color.white : new Color(0.62f, 0.56f, 0.72f, 0.72f);
                if (item.TitleLabel != null)
                {
                    item.TitleLabel.text = vi ? item.BaseTitleVi : item.BaseTitleEn;
                    item.TitleLabel.color = unlocked ? Color.white : lockedText;
                }
                if (item.BadgeLabel != null)
                {
                    if (!unlocked)
                    {
                        item.BadgeLabel.text = GameSessionManager.GetFeatureUnlockRequirementText(item.Feature, vi);
                        item.BadgeLabel.color = TinyAlchemistPalette.WoodGoldLight;
                    }
                    else if (item.Feature == StudioFeatureId.Garden && readyPlots > 0)
                    {
                        item.BadgeLabel.text = $"Ready ({readyPlots}!)";
                        item.BadgeLabel.color = TinyAlchemistPalette.GoldCoin;
                    }
                    else if (item.Feature == StudioFeatureId.CrownQuests && claimableQuests > 0)
                    {
                        item.BadgeLabel.text = $"Claim ({claimableQuests}!)";
                        item.BadgeLabel.color = TinyAlchemistPalette.GoldCoin;
                    }
                    else if (item.Feature == StudioFeatureId.Expeditions && expReady)
                    {
                        item.BadgeLabel.text = "Loot!";
                        item.BadgeLabel.color = TinyAlchemistPalette.GoldCoin;
                    }
                    else if (item.Feature == StudioFeatureId.AgingCellar && readyAged > 0)
                    {
                        item.BadgeLabel.text = $"Ready ({readyAged}!)";
                        item.BadgeLabel.color = TinyAlchemistPalette.GoldCoin;
                    }
                    else if (item.Feature == StudioFeatureId.Grimoire)
                    {
                        item.BadgeLabel.text = $"{session.State.discoveredRecipeIds.Count}/{GameContentDatabase.Recipes.Count}";
                        item.BadgeLabel.color = TinyAlchemistPalette.TextCreamLight;
                    }
                    else
                    {
                        item.BadgeLabel.text = vi ? "Sẵn sàng" : "Open";
                        item.BadgeLabel.color = new Color(1f, 0.96f, 0.88f, 0.86f);
                    }
                }
            }
        }
    }
}
