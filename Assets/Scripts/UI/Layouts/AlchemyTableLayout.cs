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
    /// V3 Polished Shared Atelier Backdrop & Screen 2 (Brewing Lab):
    /// - Zero overlap between Cauldron + "TAP TO BREW" button and the 3-Bowl Ingredient Tray!
    /// - Crisp clickable Pinned Order card (tap to auto-load known matching recipe or cycle orders!)
    /// - Clean Open Grimoire showcase WITHOUT duplicate overlaid icons cluttering the book art!
    /// - High-contrast Bowl Tabs + Live Selected-Slot ("IN POT") & Order-Hint ingredient highlighting!
    /// </summary>
    public sealed class AlchemyTableLayout
    {
        public RectTransform Root { get; private set; }
        public RectTransform CauldronRect { get; private set; }

        private GameObject _brewingGroup;
        private Image _wallBgImage;
        private Image _tableClothImage;
        private Image _cauldronLiquidTint;
        private Text _brewButtonLabel;
        private GameObject _transmutePadObj;

        // Pinned Customer Order Card (Clean 2-line hierarchy + 1-tap auto-load match!)
        private Image _pinnedCustomerPortrait;
        private Text _pinnedOrderTitleText;
        private Text _pinnedOrderNeedText;
        private Text _pinnedOrderHintPillText;
        private Image _pinnedOrderHintPillBg;

        // Clean Open Grimoire Live Preview (zero messy icons pasted over book pages!)
        private readonly Image[] _grimoireStarIcons = new Image[5];
        private Text _grimoireScoreText;
        private Text _grimoireTitleText;
        private Image _grimoireRightBottle;

        // 3-Bowl Category-Tabbed Ingredient Tray (High-Contrast Tabs + Live Selection Highlight!)
        private IngredientCategory _activeBowlCategory = IngredientCategory.Herb;
        private readonly Dictionary<IngredientCategory, GameObject> _bowlPanels = new Dictionary<IngredientCategory, GameObject>();
        private readonly Dictionary<IngredientCategory, Image> _bowlTabBackgrounds = new Dictionary<IngredientCategory, Image>();
        private readonly Dictionary<IngredientCategory, Text> _bowlTabLabels = new Dictionary<IngredientCategory, Text>();
        private readonly Dictionary<string, Text> _ingredientCountLabels = new Dictionary<string, Text>();
        private readonly Dictionary<string, Image> _ingredientChipBgs = new Dictionary<string, Image>();
        private readonly Dictionary<string, GameObject> _ingredientSelectedTags = new Dictionary<string, GameObject>();
        private readonly Dictionary<string, Button> _ingredientSelectButtons = new Dictionary<string, Button>();

        public void Build(RectTransform parent,
            Action onOpenGrimoireClicked,
            Action onCauldronClicked,
            Action onTransmutePadClicked,
            Action<string> onIngredientChipClicked,
            Action onPinnedOrderClicked = null)
        {
            _bowlPanels.Clear();
            _bowlTabBackgrounds.Clear();
            _bowlTabLabels.Clear();
            _ingredientCountLabels.Clear();
            _ingredientChipBgs.Clear();
            _ingredientSelectedTags.Clear();
            _ingredientSelectButtons.Clear();

            Root = TinyUIFactory.CreatePanel(parent, "AlchemyTableRoot", Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero, Color.clear, Color.clear, 0);

            BuildSharedBackdrop(Root);

            RectTransform brewRoot = TinyUIFactory.CreatePanel(Root, "BrewingScreenGroup", Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero, Color.clear, Color.clear, 0);
            _brewingGroup = brewRoot.gameObject;

            BuildPinnedOrderStrip(brewRoot, onPinnedOrderClicked);
            BuildGrimoireStrip(brewRoot, onOpenGrimoireClicked);
            BuildCauldronAndAltar(brewRoot, onCauldronClicked, onTransmutePadClicked);
            BuildTabbedIngredientTray(brewRoot, onIngredientChipClicked);
            SelectBowlCategory(_activeBowlCategory, playSound: false);
        }

        public void SetBrewingScreenVisible(bool visible)
        {
            if (_brewingGroup != null) _brewingGroup.SetActive(visible);
        }

        public void SelectBowlCategory(IngredientCategory category, bool playSound = true)
        {
            _activeBowlCategory = category;
            if (playSound) ProceduralAudioService.Instance?.Play("click");

            foreach (var kv in _bowlPanels)
            {
                if (kv.Value != null) kv.Value.SetActive(kv.Key == category);
            }
            foreach (var kv in _bowlTabBackgrounds)
            {
                bool active = kv.Key == category;
                if (kv.Value != null)
                {
                    // Pure Tintable Art Bible contrast: Warm Honey Gold (active) vs Deep Twilight Plum (inactive)
                    kv.Value.color = active ? TinyAlchemistPalette.WoodGoldLight : TinyAlchemistPalette.WallDeep;
                }
                if (_bowlTabLabels.TryGetValue(kv.Key, out Text lbl) && lbl != null)
                {
                    lbl.color = active ? TinyAlchemistPalette.TextDarkInk : TinyAlchemistPalette.TextCreamLight;
                }
            }
        }

        private void BuildSharedBackdrop(RectTransform root)
        {
            Sprite roomBg = ProceduralArtService.GetAtelierRoomBackdropSprite();
            RectTransform wallRect = roomBg != null
                ? TinyUIFactory.CreateSpritePanel(root, "WallBg", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, roomBg, sliced: false, raycastTarget: false)
                : TinyUIFactory.CreatePanel(root, "WallBg", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, TinyAlchemistPalette.WallDeep, Color.clear, 0);
            _wallBgImage = wallRect.GetComponent<Image>();
            if (roomBg != null)
            {
                var fitter = wallRect.gameObject.AddComponent<AspectRatioFitter>();
                fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
                fitter.aspectRatio = 16f / 9f;
            }

            Sprite tableSp = ProceduralArtService.GetWorkbenchTableSprite();
            RectTransform tableRect = tableSp != null
                ? TinyUIFactory.CreateSpritePanel(root, "PurpleTablecloth", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, tableSp, sliced: false, raycastTarget: false)
                : TinyUIFactory.CreatePanel(root, "PurpleTablecloth", new Vector2(0.5f, 0.25f), new Vector2(0.5f, 0.25f),
                    Vector2.zero, new Vector2(1320, 460), TinyAlchemistPalette.TableclothBase, TinyAlchemistPalette.InkPlum, 5, 28);
            _tableClothImage = tableRect.GetComponent<Image>();
            if (tableSp != null)
            {
                var fitter = tableRect.gameObject.AddComponent<AspectRatioFitter>();
                fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
                fitter.aspectRatio = 16f / 9f;
            }
        }

        private void BuildPinnedOrderStrip(RectTransform root, Action onPinnedOrderClicked)
        {
            bool p = ResponsiveLayout.IsPortrait;
            Vector2 pos = p ? new Vector2(0.50f, 0.896f) : new Vector2(0.160f, 0.836f);
            Vector2 size = p ? new Vector2(676f, 62f) : new Vector2(368f, 76f);

            RectTransform strip = TinyUIFactory.CreatePanel(root, "PinnedOrderBanner", pos, pos, Vector2.zero, size,
                new Color(0.20f, 0.10f, 0.36f, 0.94f), TinyAlchemistPalette.PotionGlowPink, 2, 16);

            if (onPinnedOrderClicked != null)
            {
                TinyUIFactory.AddButtonWithJuice(strip.gameObject, () =>
                {
                    ProceduralAudioService.Instance?.Play("click");
                    onPinnedOrderClicked.Invoke();
                });
            }

            _pinnedCustomerPortrait = TinyUIFactory.CreateImage(strip, "CustIcon",
                new Vector2(p ? 0.065f : 0.115f, 0.50f),
                p ? new Vector2(46f, 46f) : new Vector2(54f, 54f),
                ProceduralArtService.GetCustomerPortraitSprite("cat_knight", Color.white));

            _pinnedOrderTitleText = TinyUIFactory.CreateLabelAt(strip, "OrderTitle", "Sir Whiskers  •  ~127g",
                p ? 17 : 14, TinyAlchemistPalette.GoldCoin, TextAnchor.MiddleLeft,
                new Vector2(p ? 0.43f : 0.56f, 0.69f), new Vector2(p ? 410f : 276f, 24f));

            _pinnedOrderNeedText = TinyUIFactory.CreateLabelAt(strip, "OrderNeed", "Needs: Healing (Q55+)",
                p ? 15 : 13, TinyAlchemistPalette.TextCreamLight, TextAnchor.MiddleLeft,
                new Vector2(p ? 0.43f : 0.56f, 0.30f), new Vector2(p ? 410f : 276f, 24f));

            // Compact right-hand "Auto Hint" / "Matched" badge on Portrait (or bottom-right on Landscape)
            RectTransform hintPill = TinyUIFactory.CreateTintablePanel(strip, "OrderHintPill",
                p ? new Vector2(0.865f, 0.50f) : new Vector2(0.825f, 0.69f),
                p ? new Vector2(0.865f, 0.50f) : new Vector2(0.825f, 0.69f),
                Vector2.zero, p ? new Vector2(154f, 38f) : new Vector2(106f, 24f),
                TinyAlchemistPalette.PanelVioletDim, borderThickness: 2, cornerRadius: 10);
            _pinnedOrderHintPillBg = hintPill.GetComponent<Image>();
            _pinnedOrderHintPillText = TinyUIFactory.CreateLabel(hintPill, "Txt", "Auto-Fill", p ? 14 : 11, Color.white, TextAnchor.MiddleCenter);
        }

        private void BuildGrimoireStrip(RectTransform root, Action onOpenGrimoireClicked)
        {
            bool p = ResponsiveLayout.IsPortrait;
            if (p)
            {
                RectTransform bookBar = TinyUIFactory.CreatePanel(root, "OpenGrimoireBook", new Vector2(0.50f, 0.728f), new Vector2(0.50f, 0.728f),
                    Vector2.zero, new Vector2(676f, 58f),
                    new Color(TinyAlchemistPalette.ShadowTwilight.r, TinyAlchemistPalette.ShadowTwilight.g, TinyAlchemistPalette.ShadowTwilight.b, 0.92f),
                    TinyAlchemistPalette.WoodGoldLight, 3, 18);
                TinyUIFactory.AddButtonWithJuice(bookBar.gameObject, () =>
                {
                    ProceduralAudioService.Instance?.Play("click");
                    onOpenGrimoireClicked?.Invoke();
                });

                TinyUIFactory.CreateImage(bookBar, "BookEmblem", new Vector2(0.085f, 0.50f), new Vector2(72f, 52f),
                    ProceduralArtService.GetOpenGrimoireSprite());

                Sprite fullStar = ProceduralArtService.GetUiIconSprite("ui_star_full");
                Sprite emptyStar = ProceduralArtService.GetUiIconSprite("ui_star_empty");
                for (int s = 0; s < 5; s++)
                {
                    float sx = 0.205f + s * 0.050f;
                    _grimoireStarIcons[s] = TinyUIFactory.CreateImage(bookBar, $"Star_{s}", new Vector2(sx, 0.68f), new Vector2(24f, 24f),
                        s < 2 ? fullStar : emptyStar);
                }
                _grimoireScoreText = TinyUIFactory.CreateLabelAt(bookBar, "StarsText", "2.00", 17, TinyAlchemistPalette.GoldCoin,
                    TextAnchor.MiddleLeft, new Vector2(0.51f, 0.68f), new Vector2(76f, 24f));

                _grimoireTitleText = TinyUIFactory.CreateLabelAt(bookBar, "BookRecipeTitle", "Rose Ribbon Elixir", 15,
                    TinyAlchemistPalette.TextCreamLight, TextAnchor.MiddleLeft, new Vector2(0.49f, 0.27f), new Vector2(400f, 24f));

                _grimoireRightBottle = TinyUIFactory.CreateImage(bookBar, "BookBottle", new Vector2(0.92f, 0.50f), new Vector2(52f, 52f), null);
            }
            else
            {
                // Clean Open Grimoire on right counter — NO cluttered duplicate icons pasted over its hand-drawn pages!
                GameObject bookGo = new GameObject("OpenGrimoireBook", typeof(RectTransform), typeof(Image));
                bookGo.transform.SetParent(root, false);
                RectTransform bookRect = bookGo.GetComponent<RectTransform>();
                bookRect.anchorMin = bookRect.anchorMax = new Vector2(0.845f, 0.805f);
                bookRect.sizeDelta = new Vector2(180f, 108f);
                Image bookImg = bookGo.GetComponent<Image>();
                bookImg.sprite = ProceduralArtService.GetOpenGrimoireSprite();
                bookImg.preserveAspect = true;
                TinyUIFactory.AddButtonWithJuice(bookGo, () =>
                {
                    ProceduralAudioService.Instance?.Play("click");
                    onOpenGrimoireClicked?.Invoke();
                });

                RectTransform starsPill = TinyUIFactory.CreatePanel(bookRect, "GrimoireStarsBar", new Vector2(0.5f, 1.12f), new Vector2(0.5f, 1.12f),
                    Vector2.zero, new Vector2(216f, 30f),
                    new Color(TinyAlchemistPalette.ShadowTwilight.r, TinyAlchemistPalette.ShadowTwilight.g, TinyAlchemistPalette.ShadowTwilight.b, 0.92f),
                    TinyAlchemistPalette.GoldCoin, 2, 14);
                Sprite fullStar = ProceduralArtService.GetUiIconSprite("ui_star_full");
                Sprite emptyStar = ProceduralArtService.GetUiIconSprite("ui_star_empty");
                for (int s = 0; s < 5; s++)
                {
                    float sx = 0.14f + s * 0.13f;
                    _grimoireStarIcons[s] = TinyUIFactory.CreateImage(starsPill, $"Star_{s}", new Vector2(sx, 0.5f), new Vector2(20, 20),
                        s < 2 ? fullStar : emptyStar);
                }
                _grimoireScoreText = TinyUIFactory.CreateLabelAt(starsPill, "StarsText", "2.00", 14, TinyAlchemistPalette.GoldCoin,
                    TextAnchor.MiddleCenter, new Vector2(0.86f, 0.5f), new Vector2(52, 22));

                RectTransform titlePill = TinyUIFactory.CreatePanel(bookRect, "BookTitlePill", new Vector2(0.5f, -0.14f), new Vector2(0.5f, -0.14f),
                    Vector2.zero, new Vector2(236f, 28f),
                    new Color(TinyAlchemistPalette.ShadowTwilight.r, TinyAlchemistPalette.ShadowTwilight.g, TinyAlchemistPalette.ShadowTwilight.b, 0.90f),
                    TinyAlchemistPalette.PanelLavender, 2, 12);
                _grimoireTitleText = TinyUIFactory.CreateLabel(titlePill, "BookRecipeTitle", "Rose Ribbon Elixir", 12,
                    TinyAlchemistPalette.TextCreamLight, TextAnchor.MiddleCenter);

                _grimoireRightBottle = null;
            }
        }

        private void BuildCauldronAndAltar(RectTransform root, Action onCauldronClicked, Action onTransmutePadClicked)
        {
            bool p = ResponsiveLayout.IsPortrait;

            // Main Bubbling Cast-Iron Cauldron positioned CLEANLY ABOVE the Ingredient Tray (zero clipping!)
            GameObject cauldronGo = new GameObject("MainCauldron", typeof(RectTransform), typeof(Image));
            cauldronGo.transform.SetParent(root, false);
            CauldronRect = cauldronGo.GetComponent<RectTransform>();
            CauldronRect.anchorMin = CauldronRect.anchorMax = p ? new Vector2(0.50f, 0.455f) : new Vector2(0.50f, 0.455f);
            CauldronRect.sizeDelta = p ? new Vector2(276f, 224f) : new Vector2(226f, 180f);
            Image cImg = cauldronGo.GetComponent<Image>();
            cImg.sprite = ProceduralArtService.GetCauldronSprite();
            cImg.preserveAspect = true;
            TinyUIFactory.AddButtonWithJuice(cauldronGo, () => onCauldronClicked?.Invoke());

            _cauldronLiquidTint = TinyUIFactory.CreateImage(CauldronRect, "LiquidGlow", new Vector2(0.5f, 0.64f),
                p ? new Vector2(132f, 32f) : new Vector2(108f, 26f),
                ProceduralArtService.GetNineSlicePanelSprite("liq_oval", 16, new Color(1f, 0.55f, 0.85f, 0.30f), Color.clear, 0));

            // Prominent "TAP TO BREW" button cleanly centered over lower belly of Cauldron — 100% VISIBLE!
            RectTransform cauldronActionPill = TinyUIFactory.CreatePanel(CauldronRect, "CauldronActionPill",
                new Vector2(0.5f, 0.14f), new Vector2(0.5f, 0.14f),
                Vector2.zero, p ? new Vector2(256f, 54f) : new Vector2(216f, 44f),
                TinyAlchemistPalette.PotionMagenta, TinyAlchemistPalette.InkPlum, 3, 20);
            _brewButtonLabel = TinyUIFactory.CreateLabel(cauldronActionPill, "BrewBtnText",
                LocalizationService.Get("hud.tap_brew", "TAP TO BREW"),
                p ? 22 : 16, Color.white, TextAnchor.MiddleCenter);

            // Glowing Ritual Transmutation / Enchant Altar neatly to the right of the Cauldron (Unlocked Chapter 3+)
            GameObject padGo = new GameObject("TransmutationPad", typeof(RectTransform), typeof(Image));
            padGo.transform.SetParent(root, false);
            _transmutePadObj = padGo;
            RectTransform padRect = padGo.GetComponent<RectTransform>();
            padRect.anchorMin = padRect.anchorMax = p ? new Vector2(0.81f, 0.460f) : new Vector2(0.82f, 0.455f);
            padRect.sizeDelta = p ? new Vector2(190f, 156f) : new Vector2(198f, 156f);
            Image padImg = padGo.GetComponent<Image>();
            padImg.sprite = ProceduralArtService.GetTransmutationPadSprite();
            padImg.preserveAspect = true;
            TinyUIFactory.AddButtonWithJuice(padGo, () => onTransmutePadClicked?.Invoke());

            RectTransform padCaption = TinyUIFactory.CreatePanel(padRect, "PadCaption", new Vector2(0.5f, -0.05f), new Vector2(0.5f, -0.05f),
                Vector2.zero, p ? new Vector2(186f, 34f) : new Vector2(176f, 28f),
                new Color(TinyAlchemistPalette.ShadowTwilight.r, TinyAlchemistPalette.ShadowTwilight.g, TinyAlchemistPalette.ShadowTwilight.b, 0.92f),
                TinyAlchemistPalette.ArcaneCyan, 2, 12);
            TinyUIFactory.CreateLabel(padCaption, "PadCaptionText",
                LocalizationService.Get("hud.transmute_btn", "Enchant / Fuse"),
                p ? 14 : 12, TinyAlchemistPalette.ArcaneCyan, TextAnchor.MiddleCenter);
        }

        private void BuildTabbedIngredientTray(RectTransform root, Action<string> onIngredientChipClicked)
        {
            bool p = ResponsiveLayout.IsPortrait;
            // Clean vertical clearance: strictly below Cauldron AND strictly above BottomNavDock!
            Vector2 trayPos = p ? new Vector2(0.50f, 0.228f) : new Vector2(0.50f, 0.214f);
            Vector2 traySize = p ? new Vector2(684f, 218f) : new Vector2(760f, 138f);

            RectTransform tray = TinyUIFactory.CreatePanel(root, "IngredientBowlTray", trayPos, trayPos,
                Vector2.zero, traySize,
                new Color(TinyAlchemistPalette.WoodPeachMid.r, TinyAlchemistPalette.WoodPeachMid.g, TinyAlchemistPalette.WoodPeachMid.b, 0.97f),
                TinyAlchemistPalette.InkPlum, 4, 22);

            TinyUIFactory.CreatePanel(tray, "TrayInner", new Vector2(0.02f, 0.05f), new Vector2(0.98f, 0.71f),
                Vector2.zero, Vector2.zero, TinyAlchemistPalette.WoodChestnut, TinyAlchemistPalette.InkPlum, 2, 16);

            var tabs = new[]
            {
                (IngredientCategory.Herb, "herb", LocalizationService.Get("bowl.herbs", "Herbs")),
                (IngredientCategory.Curio, "curio", LocalizationService.Get("bowl.curios", "Curios")),
                (IngredientCategory.Crystal, "crystal", LocalizationService.Get("bowl.crystals", "Crystals"))
            };

            float tabW = (traySize.x - 36f) / 3f;
            float tabH = p ? 50f : 36f;
            for (int t = 0; t < tabs.Length; t++)
            {
                var (cat, bowlKey, title) = tabs[t];
                float nx = (t + 0.5f) / 3f;
                RectTransform tabRect = TinyUIFactory.CreateTintablePanel(tray, $"BowlTab_{cat}",
                    new Vector2(nx, 0.855f), new Vector2(nx, 0.855f),
                    Vector2.zero, new Vector2(tabW, tabH),
                    TinyAlchemistPalette.WoodGoldLight, borderThickness: 3, cornerRadius: 14);
                _bowlTabBackgrounds[cat] = tabRect.GetComponent<Image>();

                Sprite bowlSp = ProceduralArtService.GetIngredientBowlSprite(bowlKey);
                if (bowlSp != null)
                {
                    float bSz = p ? 42f : 32f;
                    TinyUIFactory.CreateImage(tabRect, "BowlIcon", new Vector2(0.18f, 0.50f), new Vector2(bSz, bSz), bowlSp);
                }
                Text tabLbl = TinyUIFactory.CreateLabel(tabRect, "TabLbl", title, p ? 18 : 14, TinyAlchemistPalette.TextDarkInk, TextAnchor.MiddleLeft,
                    new Vector2(0.34f, 0f), new Vector2(0.96f, 1f), Vector2.zero, Vector2.zero);
                _bowlTabLabels[cat] = tabLbl;

                IngredientCategory capturedCat = cat;
                TinyUIFactory.AddButtonWithJuice(tabRect.gameObject, () => SelectBowlCategory(capturedCat));

                RectTransform bowlContainer = TinyUIFactory.CreatePanel(tray, $"Bowl_{cat}",
                    new Vector2(0.03f, 0.07f), new Vector2(0.97f, 0.69f),
                    Vector2.zero, Vector2.zero, Color.clear, Color.clear, 0);
                _bowlPanels[cat] = bowlContainer.gameObject;

                var items = GameContentDatabase.Ingredients.Where(i => i.category == cat).ToList();
                int count = items.Count;
                float chipW = (traySize.x * 0.94f) / count - 10f;
                float chipH = p ? 128f : 82f;
                float iconSz = p ? 60f : 42f;

                for (int idx = 0; idx < count; idx++)
                {
                    IngredientDef ing = items[idx];
                    float ix = (idx + 0.5f) / count;

                    RectTransform chip = TinyUIFactory.CreateTintablePanel(bowlContainer, $"Ing_{ing.id}",
                        new Vector2(ix, 0.50f), new Vector2(ix, 0.50f),
                        Vector2.zero, new Vector2(chipW, chipH),
                        TinyAlchemistPalette.ShadowTwilight, borderThickness: 2, cornerRadius: 14);
                    _ingredientChipBgs[ing.id] = chip.GetComponent<Image>();

                    string capturedId = ing.id;
                    Button selectBtn = TinyUIFactory.AddButtonWithJuice(chip.gameObject, () => onIngredientChipClicked?.Invoke(capturedId));
                    _ingredientSelectButtons[ing.id] = selectBtn;

                    TinyUIFactory.CreateImage(chip, "Icon", new Vector2(0.5f, 0.68f), new Vector2(iconSz, iconSz),
                        ProceduralArtService.GetIngredientIconSprite(ing.iconStyle, ing.primaryColor, ing.secondaryColor));

                    Text countTxt = TinyUIFactory.CreateLabelAt(chip, "CountLabel", $"{ShortName(ing.displayName)}\nx0",
                        p ? 15 : 12, Color.white, TextAnchor.MiddleCenter,
                        new Vector2(0.5f, 0.22f), new Vector2(chipW - 6f, p ? 42f : 30f));
                    _ingredientCountLabels[ing.id] = countTxt;

                    // Crisp "IN POT" tag shown when this ingredient is selected in Slot A or B!
                    RectTransform selTag = TinyUIFactory.CreatePanel(chip, "SelTag",
                        new Vector2(0.80f, 0.88f), new Vector2(0.80f, 0.88f),
                        Vector2.zero, p ? new Vector2(56f, 22f) : new Vector2(48f, 18f),
                        TinyAlchemistPalette.PotionMagenta, TinyAlchemistPalette.InkPlum, 2, 8);
                    TinyUIFactory.CreateLabel(selTag, "Txt", "IN", p ? 12 : 10, Color.white, TextAnchor.MiddleCenter);
                    selTag.gameObject.SetActive(false);
                    _ingredientSelectedTags[ing.id] = selTag.gameObject;
                }
            }
        }

        public void UpdatePinnedOrder(ActiveCustomerOrder pinnedOrder, GameSessionManager session, RecipeDef currentMatchedRecipe = null)
        {
            if (_pinnedOrderTitleText == null) return;
            bool vi = LocalizationService.CurrentLanguage == GameLanguage.Vietnamese;

            ActiveCustomerOrder target = pinnedOrder;
            if (target == null && session?.ActiveOrders != null && session.ActiveOrders.Count > 0)
            {
                target = session.ActiveOrders[0];
            }

            if (target != null)
            {
                CustomerDef cdef = GameContentDatabase.GetCustomer(target.customerId) ?? GameContentDatabase.Customers[0];
                if (_pinnedCustomerPortrait != null)
                {
                    _pinnedCustomerPortrait.enabled = true;
                    _pinnedCustomerPortrait.sprite = ProceduralArtService.GetCustomerPortraitSprite(cdef.speciesStyle, cdef.themeColor);
                }
                _pinnedOrderTitleText.text = $"{cdef.displayName}  •  ~{target.offeredGold}g";
                if (_pinnedOrderNeedText != null)
                {
                    _pinnedOrderNeedText.text = vi
                        ? $"Cần: {target.requestedType} (Q{target.minQualityScore}+)"
                        : $"Wants: {target.requestedType} (Q{target.minQualityScore}+)";
                }

                bool formulaMatches = currentMatchedRecipe != null && currentMatchedRecipe.potionType == target.requestedType;
                if (_pinnedOrderHintPillBg != null)
                {
                    _pinnedOrderHintPillBg.color = formulaMatches ? TinyAlchemistPalette.EmeraldSuccess : TinyAlchemistPalette.PotionMagenta;
                }
                if (_pinnedOrderHintPillText != null)
                {
                    _pinnedOrderHintPillText.text = formulaMatches
                        ? (vi ? "KHỚP!" : "READY!")
                        : (vi ? "Gợi ý >" : "Auto-Fill");
                }
            }
            else
            {
                if (_pinnedCustomerPortrait != null) _pinnedCustomerPortrait.enabled = false;
                _pinnedOrderTitleText.text = vi ? "Tự Do Pha Chế" : "Free Brewing";
                if (_pinnedOrderNeedText != null)
                {
                    _pinnedOrderNeedText.text = LocalizationService.Get("shift.pinned_none", "Experiment freely to discover new recipes!");
                }
                if (_pinnedOrderHintPillBg != null) _pinnedOrderHintPillBg.color = TinyAlchemistPalette.PanelVioletDim;
                if (_pinnedOrderHintPillText != null) _pinnedOrderHintPillText.text = vi ? "Thử" : "Wild";
            }
        }

        public void UpdateProgressiveUnlocks(GameSessionManager session)
        {
            if (session == null) return;
            bool padUnlocked = session.IsFeatureUnlocked(StudioFeatureId.TransmutationPad);
            if (_transmutePadObj != null) _transmutePadObj.SetActive(padUnlocked);
            if (CauldronRect != null)
            {
                bool p = ResponsiveLayout.IsPortrait;
                if (padUnlocked)
                {
                    CauldronRect.anchorMin = CauldronRect.anchorMax = p ? new Vector2(0.38f, 0.455f) : new Vector2(0.46f, 0.455f);
                }
                else
                {
                    CauldronRect.anchorMin = CauldronRect.anchorMax = p ? new Vector2(0.50f, 0.455f) : new Vector2(0.50f, 0.455f);
                }
                CauldronRect.anchoredPosition = Vector2.zero;
            }
        }

        public void TickIdleAnimations(float time, bool isBrewing)
        {
            if (CauldronRect != null && CauldronRect.gameObject.activeInHierarchy)
            {
                float scaleY = 1f + Mathf.Sin(time * 2.6f) * (isBrewing ? 0.035f : 0.012f);
                CauldronRect.localScale = new Vector3(1f, scaleY, 1f);
            }
        }

        public void UpdateIngredientCounts(GameSessionManager session, string selectedIngA = null, string selectedIngB = null, RecipeDef suggestedOrderRecipe = null)
        {
            if (session?.State == null) return;
            Color normalChipBg = new Color(0.18f, 0.09f, 0.31f, 0.96f);
            Color selectedChipBg = new Color(0.45f, 0.16f, 0.48f, 0.98f);
            Color hintedChipBg = new Color(0.14f, 0.34f, 0.32f, 0.96f);
            Color lockedChipBg = new Color(0.14f, 0.09f, 0.22f, 0.85f);

            foreach (IngredientDef ing in GameContentDatabase.Ingredients)
            {
                int cnt = session.GetIngredientCount(ing.id);
                bool unlocked = ing.unlockChapter <= session.State.currentChapter;
                bool isSelected = ing.id == selectedIngA || ing.id == selectedIngB;
                bool isHinted = suggestedOrderRecipe != null && (ing.id == suggestedOrderRecipe.ingredientA || ing.id == suggestedOrderRecipe.ingredientB);

                if (_ingredientCountLabels.TryGetValue(ing.id, out Text label) && label != null)
                {
                    label.text = unlocked ? $"{ShortName(ing.displayName)}\nx{cnt}" : $"Ch.{ing.unlockChapter}\n[LOCK]";
                    label.color = !unlocked
                        ? new Color(0.65f, 0.58f, 0.72f)
                        : (cnt > 0 ? Color.white : new Color(1f, 0.55f, 0.55f));
                }

                if (_ingredientChipBgs.TryGetValue(ing.id, out Image bg) && bg != null)
                {
                    bg.color = !unlocked ? lockedChipBg : (isSelected ? selectedChipBg : (isHinted ? hintedChipBg : normalChipBg));
                }

                if (_ingredientSelectedTags.TryGetValue(ing.id, out GameObject tagObj) && tagObj != null)
                {
                    tagObj.SetActive(unlocked && isSelected);
                }
            }
        }

        private void UpdateStarIcons(int filledCount, string scoreLabel)
        {
            Sprite fullStar = ProceduralArtService.GetUiIconSprite("ui_star_full");
            Sprite emptyStar = ProceduralArtService.GetUiIconSprite("ui_star_empty");
            for (int i = 0; i < _grimoireStarIcons.Length; i++)
            {
                if (_grimoireStarIcons[i] != null)
                {
                    _grimoireStarIcons[i].sprite = i < filledCount ? fullStar : emptyStar;
                }
            }
            if (_grimoireScoreText != null) _grimoireScoreText.text = scoreLabel;
        }

        public void UpdateDeskPreviewAndLiquid(IngredientDef defA, IngredientDef defB, RecipeDef matched, GameSessionManager session)
        {
            bool discovered = matched != null && session != null && session.IsRecipeDiscovered(matched.id);

            if (matched != null && discovered)
            {
                Sprite bottleSp = ProceduralArtService.GetPotionBottleSprite(matched.bottleStyle, matched.liquidColor, matched.accentColor);
                if (_grimoireRightBottle != null) _grimoireRightBottle.sprite = bottleSp;
                if (_grimoireTitleText != null) _grimoireTitleText.text = $"{matched.displayName} ({matched.basePrice}g)";
                int stars = Mathf.Clamp(matched.rarityStars, 1, 5);
                UpdateStarIcons(stars, $"{stars:0.00}");
                if (_cauldronLiquidTint != null)
                {
                    _cauldronLiquidTint.color = new Color(matched.liquidColor.r, matched.liquidColor.g, matched.liquidColor.b, 0.36f);
                }
            }
            else if (matched != null)
            {
                Sprite mysteryBottle = ProceduralArtService.GetPotionBottleSprite("round", new Color(0.76f, 0.56f, 0.96f), Color.white);
                if (_grimoireRightBottle != null) _grimoireRightBottle.sprite = mysteryBottle;
                if (_grimoireTitleText != null) _grimoireTitleText.text = "Uncharted Recipe — Brew!";
                UpdateStarIcons(2, "?.??");
                if (_cauldronLiquidTint != null && defA != null && defB != null)
                {
                    Color mix = Color.Lerp(defA.primaryColor, defB.primaryColor, 0.5f);
                    _cauldronLiquidTint.color = new Color(mix.r, mix.g, mix.b, 0.34f);
                }
            }
            else if (defA != null && defB != null)
            {
                Sprite expBottle = ProceduralArtService.GetPotionBottleSprite("tall", new Color(0.45f, 0.35f, 0.58f), new Color(0.95f, 0.52f, 0.78f));
                if (_grimoireRightBottle != null) _grimoireRightBottle.sprite = expBottle;
                if (_grimoireTitleText != null) _grimoireTitleText.text = "Wild Experiment Brew";
                UpdateStarIcons(1, "1.45");
                if (_cauldronLiquidTint != null)
                {
                    Color mix = Color.Lerp(defA.primaryColor, defB.primaryColor, 0.5f);
                    _cauldronLiquidTint.color = new Color(mix.r, mix.g, mix.b, 0.34f);
                }
            }
        }

        public void UpdateDecorTheme(ShopDecorThemeDef activeTheme)
        {
            if (activeTheme == null) return;
            if (_wallBgImage != null)
            {
                _wallBgImage.color = _wallBgImage.sprite != null
                    ? Color.Lerp(Color.white, activeTheme.wallColor, 0.22f)
                    : activeTheme.wallColor;
            }
            if (_tableClothImage != null)
            {
                _tableClothImage.color = _tableClothImage.sprite != null
                    ? Color.Lerp(Color.white, activeTheme.tableColor, 0.20f)
                    : activeTheme.tableColor;
            }
        }

        public void SetBrewButtonText(string label)
        {
            if (_brewButtonLabel != null) _brewButtonLabel.text = label;
        }

        public Color GetCauldronLiquidColor()
        {
            return _cauldronLiquidTint != null ? _cauldronLiquidTint.color : Color.magenta;
        }

        private static string ShortName(string full)
        {
            if (string.IsNullOrEmpty(full)) return "";
            string[] parts = full.Split(' ');
            return parts[parts.Length - 1];
        }
    }
}
