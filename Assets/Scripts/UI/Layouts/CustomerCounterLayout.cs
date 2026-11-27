using System;
using System.Collections.Generic;
using TinyAlchemist.Config;
using TinyAlchemist.Models;
using TinyAlchemist.Services;
using TinyAlchemist.Systems;
using TinyAlchemist.UI.Components;
using UnityEngine;
using UnityEngine.UI;

namespace TinyAlchemist.UI.Layouts
{
    /// <summary>
    /// V2 Focused Active Shift Counter Screen + Ultra-Clean 2-Tab Bottom Shift Dock:
    /// - Screen 1 (Counter): Spacious Customer Orders (with 1-tap "Brew This >" shortcut or "Serve"),
    ///   Crafted Potions Shelf, and progressive Counter companions (Cat Familiar Ch.2+, Quests Plaque Day 2+)
    /// - Shared 2-Tab Bottom Shift Dock: [ Shop Counter ]  |  [ Brewing Lab ]
    /// (All Studio/Market/Upgrade/Garden/Cellar management now lives cleanly in HomeLobbyLayout outside!)
    /// </summary>
    public sealed class CustomerCounterLayout
    {
        public RectTransform Root { get; private set; }

        private GameObject _counterScreenGroup;
        private GameObject _bottomDockObj;

        // Progressive upper counter companions
        private RectTransform _catFamiliarRect;
        private GameObject _catFamiliarObj;
        private GameObject _questsPlaqueObj;
        private GameObject _shiftHintBannerObj;
        private Text _shiftHintBannerText;

        // Counter Screen: Orders & Shelf
        private RectTransform _customerCardsContainer;
        private readonly List<CustomerOrderSlotView> _customerOrderViews = new List<CustomerOrderSlotView>(2);
        private RectTransform _shelfQuickBarContainer;
        private Text _shelfHeaderTitle;
        private Text _shelfEmptyPlaceholder;
        private GameObject _goBrewCtaObj;
        private readonly List<PotionShelfSlotView> _potionShelfViews = new List<PotionShelfSlotView>(3);

        // Ultra-Clean 2-Tab Bottom Shift Dock
        private readonly Dictionary<ShiftScreen, Image> _navTabBgs = new Dictionary<ShiftScreen, Image>();
        private Text _navCounterLabel;
        private Text _navBrewLabel;

        private Action<ShiftScreen> _onSwitchShiftScreen;
        private Action<ActiveCustomerOrder> _onBrewForOrder;
        private Action _onCustomerServed;

        public void Build(RectTransform parent,
            Action<ShiftScreen> onSwitchShiftScreen,
            Action<ActiveCustomerOrder> onBrewForOrder,
            Action onCustomerServed,
            Action onOpenCrownQuests,
            Action onCatClicked)
        {
            _customerOrderViews.Clear();
            _potionShelfViews.Clear();
            _navTabBgs.Clear();
            _shelfHeaderTitle = null;
            _shelfEmptyPlaceholder = null;
            _goBrewCtaObj = null;

            _onSwitchShiftScreen = onSwitchShiftScreen;
            _onBrewForOrder = onBrewForOrder;
            _onCustomerServed = onCustomerServed;

            Root = TinyUIFactory.CreatePanel(parent, "CustomerAndShelfRoot", Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero, Color.clear, Color.clear, 0);

            BuildCounterScreen(Root, onOpenCrownQuests, onCatClicked);
            BuildTwoTabShiftDock(Root, onSwitchShiftScreen);
        }

        public void SetShiftVisibility(bool inActiveShift, ShiftScreen activeShiftScreen)
        {
            if (_bottomDockObj != null) _bottomDockObj.SetActive(inActiveShift);
            if (_counterScreenGroup != null) _counterScreenGroup.SetActive(inActiveShift && activeShiftScreen == ShiftScreen.Counter);

            foreach (var kv in _navTabBgs)
            {
                if (kv.Value == null) continue;
                bool active = kv.Key == activeShiftScreen;
                kv.Value.color = active
                    ? TinyAlchemistPalette.PotionMagenta
                    : new Color(TinyAlchemistPalette.PanelVioletDim.r, TinyAlchemistPalette.PanelVioletDim.g, TinyAlchemistPalette.PanelVioletDim.b, 0.96f);
            }
        }

        public void TickIdleAnimations(float time)
        {
            if (_catFamiliarRect != null && _catFamiliarRect.gameObject.activeInHierarchy)
            {
                float breath = 1f + Mathf.Sin(time * 1.8f) * 0.025f;
                _catFamiliarRect.localScale = new Vector3(1f, breath, 1f);
            }
        }

        private void BuildCounterScreen(RectTransform root, Action onOpenCrownQuests, Action onCatClicked)
        {
            bool p = ResponsiveLayout.IsPortrait;
            RectTransform group = TinyUIFactory.CreatePanel(root, "CounterScreenGroup", Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero, Color.clear, Color.clear, 0);
            _counterScreenGroup = group.gameObject;

            // Upper Strip: Clean Shift Goal Banner (shown on Day 1 before Cat/Quests unlock)
            RectTransform hintBanner = TinyUIFactory.CreatePanel(group, "ShiftGoalBanner",
                p ? new Vector2(0.50f, 0.840f) : new Vector2(0.50f, 0.815f),
                p ? new Vector2(0.50f, 0.840f) : new Vector2(0.50f, 0.815f),
                Vector2.zero, p ? new Vector2(684f, 96f) : new Vector2(780f, 74f),
                new Color(0.20f, 0.10f, 0.34f, 0.92f), TinyAlchemistPalette.GoldCoin, 3, 18);
            _shiftHintBannerObj = hintBanner.gameObject;
            _shiftHintBannerText = TinyUIFactory.CreateLabel(hintBanner, "HintTxt", "",
                p ? 18 : 15, TinyAlchemistPalette.TextCreamLight, TextAnchor.MiddleCenter);

            // Progressive Companion 1: Sleeping White Cat (Unlocked Ch.2+)
            GameObject catGo = new GameObject("SleepingCatFamiliar", typeof(RectTransform), typeof(Image));
            catGo.transform.SetParent(group, false);
            _catFamiliarObj = catGo;
            _catFamiliarRect = catGo.GetComponent<RectTransform>();
            _catFamiliarRect.anchorMin = _catFamiliarRect.anchorMax = p ? new Vector2(0.28f, 0.822f) : new Vector2(0.32f, 0.805f);
            _catFamiliarRect.sizeDelta = p ? new Vector2(210f, 140f) : new Vector2(188f, 128f);
            Image catImg = catGo.GetComponent<Image>();
            catImg.sprite = ProceduralArtService.GetSleepingCatFamiliarSprite();
            catImg.preserveAspect = true;
            TinyUIFactory.AddButtonWithJuice(catGo, () => onCatClicked?.Invoke());

            RectTransform catTag = TinyUIFactory.CreatePanel(_catFamiliarRect, "CatFeedTag", new Vector2(0.5f, -0.02f), new Vector2(0.5f, -0.02f),
                Vector2.zero, p ? new Vector2(164f, 32f) : new Vector2(144f, 26f),
                new Color(TinyAlchemistPalette.ShadowTwilight.r, TinyAlchemistPalette.ShadowTwilight.g, TinyAlchemistPalette.ShadowTwilight.b, 0.92f),
                TinyAlchemistPalette.PotionGlowPink, 2, 12);
            TinyUIFactory.CreateLabel(catTag, "CatTagText", "Pet / Feed Cat", p ? 15 : 13, TinyAlchemistPalette.TextCreamLight, TextAnchor.MiddleCenter);

            // Progressive Companion 2: Royal Quests Plaque (Unlocked Day 2+)
            Sprite modalMini = ProceduralArtService.GetUiFrameSprite("frame_modal_ornate");
            Vector2 questPos = p ? new Vector2(0.74f, 0.822f) : new Vector2(0.68f, 0.805f);
            Vector2 questSize = p ? new Vector2(174f, 130f) : new Vector2(158f, 118f);
            RectTransform bulletinBtnRect = modalMini != null
                ? TinyUIFactory.CreateSpritePanel(group, "WallBulletinBoard", questPos, questPos, Vector2.zero, questSize, modalMini, sliced: false)
                : TinyUIFactory.CreatePanel(group, "WallBulletinBoard", questPos, questPos, Vector2.zero, questSize,
                    TinyAlchemistPalette.PanelLavender, TinyAlchemistPalette.WoodPeachMid, 4, 20);
            if (modalMini != null) bulletinBtnRect.GetComponent<Image>().preserveAspect = true;
            _questsPlaqueObj = bulletinBtnRect.gameObject;
            TinyUIFactory.AddButtonWithJuice(bulletinBtnRect.gameObject, () =>
            {
                ProceduralAudioService.Instance?.Play("click");
                onOpenCrownQuests?.Invoke();
            });
            TinyUIFactory.CreateImage(bulletinBtnRect, "BoardCrown", new Vector2(0.5f, 0.62f), p ? new Vector2(68f, 52f) : new Vector2(58f, 46f),
                ProceduralArtService.GetCrownBadgeSprite());
            TinyUIFactory.CreateLabelAt(bulletinBtnRect, "BoardIcon", LocalizationService.Get("hud.quests", "Quests").ToUpperInvariant(),
                p ? 16 : 13, TinyAlchemistPalette.TextCreamLight, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.24f), new Vector2(138, 26));

            // Hero Customer Orders Panel (Generous mobile-legible width & height!)
            _customerCardsContainer = TinyUIFactory.CreatePanel(group, "CustomerOrdersPanel",
                p ? new Vector2(0.50f, 0.565f) : new Vector2(0.32f, 0.445f),
                p ? new Vector2(0.50f, 0.565f) : new Vector2(0.32f, 0.445f),
                Vector2.zero, p ? new Vector2(684f, 408f) : new Vector2(590f, 356f),
                new Color(0.22f, 0.11f, 0.36f, 0.93f), TinyAlchemistPalette.InkPlum, 4, 22);

            // Hero Crafted Potions Shelf (Spacious 3-slot display!)
            _shelfQuickBarContainer = TinyUIFactory.CreatePanel(group, "CraftedPotionsShelf",
                p ? new Vector2(0.50f, 0.268f) : new Vector2(0.755f, 0.445f),
                p ? new Vector2(0.50f, 0.268f) : new Vector2(0.755f, 0.445f),
                Vector2.zero, p ? new Vector2(684f, 250f) : new Vector2(490f, 356f),
                new Color(0.22f, 0.11f, 0.36f, 0.93f), TinyAlchemistPalette.InkPlum, 4, 22);
        }

        private void BuildTwoTabShiftDock(RectTransform root, Action<ShiftScreen> onSwitchShiftScreen)
        {
            bool p = ResponsiveLayout.IsPortrait;
            float dockW = p ? 684f : 620f;
            float dockH = p ? 86f : 62f;
            float dockY = p ? 0.046f : 0.050f;

            RectTransform dock = TinyUIFactory.CreatePanel(root, "BottomNavDock",
                new Vector2(0.50f, dockY), new Vector2(0.50f, dockY),
                Vector2.zero, new Vector2(dockW, dockH),
                new Color(TinyAlchemistPalette.ShadowTwilight.r, TinyAlchemistPalette.ShadowTwilight.g, TinyAlchemistPalette.ShadowTwilight.b, 0.96f),
                TinyAlchemistPalette.WoodGoldLight, 3, 22);
            _bottomDockObj = dock.gameObject;

            float btnW = (dockW - 30f) / 2f;
            float btnH = dockH - 14f;
            float iconSz = p ? 46f : 36f;
            int lblFs = p ? 21 : 17;

            void AddDockTab(int idx, string goName, string iconKey, string label, ShiftScreen target, out Text lblRef)
            {
                float nx = idx == 0 ? 0.258f : 0.742f;
                RectTransform btnRect = TinyUIFactory.CreateTintablePanel(dock, goName, new Vector2(nx, 0.5f), new Vector2(nx, 0.5f),
                    Vector2.zero, new Vector2(btnW, btnH),
                    TinyAlchemistPalette.PanelVioletDim, borderThickness: 3, cornerRadius: 16);
                _navTabBgs[target] = btnRect.GetComponent<Image>();
                TinyUIFactory.AddButtonWithJuice(btnRect.gameObject, () =>
                {
                    ProceduralAudioService.Instance?.Play("click");
                    onSwitchShiftScreen?.Invoke(target);
                });

                TinyUIFactory.CreateImage(btnRect, "Icon", new Vector2(0.18f, 0.5f), new Vector2(iconSz, iconSz),
                    ProceduralArtService.GetStudioSprite(iconKey));
                lblRef = TinyUIFactory.CreateLabel(btnRect, "Label", label, lblFs, Color.white, TextAnchor.MiddleLeft,
                    new Vector2(0.32f, 0f), new Vector2(0.95f, 1f), Vector2.zero, Vector2.zero);
            }

            AddDockTab(0, "NavCounterBtn", "cust_v2_cat_knight", LocalizationService.Get("nav.counter", "Shop Counter"), ShiftScreen.Counter, out _navCounterLabel);
            AddDockTab(1, "NavBrewBtn", "cauldron_main_v2", LocalizationService.Get("nav.brew", "Brewing Lab"), ShiftScreen.Brewing, out _navBrewLabel);
        }

        public void UpdateDockBadgesAndUnlocks(GameSessionManager session)
        {
            if (session?.State == null) return;
            bool vi = LocalizationService.CurrentLanguage == GameLanguage.Vietnamese;

            bool catUnlocked = session.IsFeatureUnlocked(StudioFeatureId.CatFamiliar);
            bool questsUnlocked = session.IsFeatureUnlocked(StudioFeatureId.CrownQuests);

            if (_catFamiliarObj != null) _catFamiliarObj.SetActive(catUnlocked);
            if (_questsPlaqueObj != null) _questsPlaqueObj.SetActive(questsUnlocked);
            if (_shiftHintBannerObj != null)
            {
                bool showBanner = !catUnlocked && !questsUnlocked;
                _shiftHintBannerObj.SetActive(showBanner);
                if (showBanner && _shiftHintBannerText != null)
                {
                    int quota = session.CurrentShift != null && session.CurrentShift.isActive
                        ? session.CurrentShift.targetCustomers
                        : session.GetShiftCustomerQuota(session.State.currentDay, session.State.currentChapter);
                    int s3 = session.CurrentShift != null && session.CurrentShift.isActive
                        ? session.CurrentShift.star3GoldTarget
                        : session.GetShiftStarGoldTargets(session.State.currentDay, session.State.currentChapter).star3;
                    _shiftHintBannerText.text = vi
                        ? $"CA NGÀY {session.State.currentDay}: Phục vụ {quota} khách để hoàn thành ca!\nMục tiêu 3 Sao: {s3}g • Bấm 'Pha Đơn Này' trên thẻ khách để bắt đầu."
                        : $"DAY {session.State.currentDay} SHIFT: Serve {quota} visitors to finish the day!\n3-Star Goal: {s3}g • Tap 'Brew This' on any visitor card to begin.";
                }
            }

            int waiting = session.ActiveOrders != null ? session.ActiveOrders.Count : 0;
            int pots = session.State.potionInventory != null ? session.State.potionInventory.Count : 0;

            if (_navCounterLabel != null)
            {
                string baseCounter = LocalizationService.Get("nav.counter", "Counter");
                _navCounterLabel.text = waiting > 0 ? $"{baseCounter} ({waiting})" : baseCounter;
            }
            if (_navBrewLabel != null)
            {
                string baseBrew = LocalizationService.Get("nav.brew", "Brew");
                _navBrewLabel.text = pots > 0 ? $"{baseBrew} [{pots}]" : baseBrew;
            }
        }

        public void TickPatienceBars(GameSessionManager session)
        {
            if (session?.ActiveOrders == null) return;
            for (int i = 0; i < _customerOrderViews.Count && i < session.ActiveOrders.Count; i++)
            {
                var view = _customerOrderViews[i];
                var order = session.ActiveOrders[i];
                if (view.PatienceFillRect != null && order.maxPatience > 0.1f)
                {
                    float ratio = Mathf.Clamp01(order.remainingPatience / order.maxPatience);
                    view.PatienceFillRect.anchorMax = new Vector2(ratio, 1f);
                    Image fillImg = view.PatienceFillRect.GetComponent<Image>();
                    if (fillImg != null)
                    {
                        fillImg.color = ratio >= 0.65f
                            ? TinyAlchemistPalette.EmeraldSuccess
                            : (ratio >= 0.30f ? TinyAlchemistPalette.GoldCoin : TinyAlchemistPalette.CrimsonGem);
                    }
                }
            }
        }

        public void UpdateOrders(GameSessionManager session, Action<string, float> showToast)
        {
            if (_customerCardsContainer == null || session == null) return;
            bool p = ResponsiveLayout.IsPortrait;
            bool vi = LocalizationService.CurrentLanguage == GameLanguage.Vietnamese;

            if (_customerOrderViews.Count == 0)
            {
                TinyUIFactory.ClearChildren(_customerCardsContainer);
                TinyUIFactory.CreateLabelAt(_customerCardsContainer, "Header",
                    LocalizationService.Get("hud.visitors", "SHOP VISITORS & REQUESTS"),
                    p ? 20 : 16, TinyAlchemistPalette.GoldCoin, TextAnchor.MiddleCenter,
                    new Vector2(0.5f, 0.925f), new Vector2(p ? 640f : 540f, 30f));

                Sprite cardSp = ProceduralArtService.GetUiFrameSprite("frame_parchment_card");
                float cardW = p ? 648f : 550f;
                float cardH = p ? 160f : 140f;

                for (int slotIdx = 0; slotIdx < 2; slotIdx++)
                {
                    float yCenter = slotIdx == 0 ? 0.655f : 0.245f;
                    RectTransform card = cardSp != null
                        ? TinyUIFactory.CreateSpritePanel(_customerCardsContainer, $"CustOrder_{slotIdx}", new Vector2(0.5f, yCenter), new Vector2(0.5f, yCenter),
                            Vector2.zero, new Vector2(cardW, cardH), cardSp, sliced: true)
                        : TinyUIFactory.CreatePanel(_customerCardsContainer, $"CustOrder_{slotIdx}", new Vector2(0.5f, yCenter), new Vector2(0.5f, yCenter),
                            Vector2.zero, new Vector2(cardW, cardH), TinyAlchemistPalette.ParchmentCream, TinyAlchemistPalette.InkPlum, 3, 16);

                    Image portrait = TinyUIFactory.CreateImage(card, "Portrait", new Vector2(0.115f, 0.50f),
                        p ? new Vector2(92f, 92f) : new Vector2(80f, 80f), null);
                    Text nameAndNeed = TinyUIFactory.CreateLabelAt(card, "NameAndNeed", "",
                        p ? 17 : 14, TinyAlchemistPalette.TextDarkInk, TextAnchor.UpperLeft,
                        new Vector2(0.470f, 0.655f), new Vector2(cardW * 0.49f, p ? 46f : 40f));
                    Text dialogueLbl = TinyUIFactory.CreateLabelAt(card, "DialogueLine", "",
                        p ? 14 : 12, TinyAlchemistPalette.TextSoftInk, TextAnchor.UpperLeft,
                        new Vector2(0.470f, 0.365f), new Vector2(cardW * 0.49f, p ? 40f : 34f));

                    RectTransform patTrack = TinyUIFactory.CreatePanel(card, "PatienceTrack", new Vector2(0.470f, 0.165f), new Vector2(0.470f, 0.165f),
                        Vector2.zero, new Vector2(cardW * 0.48f, p ? 12f : 10f),
                        new Color(0.86f, 0.78f, 0.92f), TinyAlchemistPalette.InkPlum, 1, 5);
                    RectTransform patFill = TinyUIFactory.CreatePanel(patTrack, "PatienceFill", new Vector2(0f, 0f), new Vector2(1f, 1f),
                        Vector2.zero, Vector2.zero,
                        TinyAlchemistPalette.EmeraldSuccess, Color.clear, 0, 4);

                    RectTransform serveBtnRect = TinyUIFactory.CreateTintablePanel(card, "ServeBtn", new Vector2(0.855f, 0.50f), new Vector2(0.855f, 0.50f),
                        Vector2.zero, p ? new Vector2(154f, 82f) : new Vector2(132f, 66f),
                        TinyAlchemistPalette.EmeraldSuccess, borderThickness: 3, cornerRadius: 14);
                    Text serveBtnLabel = TinyUIFactory.CreateLabel(serveBtnRect, "Txt", "", p ? 17 : 14, Color.white, TextAnchor.MiddleCenter);

                    var view = new CustomerOrderSlotView
                    {
                        RootCard = card,
                        PortraitImage = portrait,
                        NameAndNeedLabel = nameAndNeed,
                        DialogueLabel = dialogueLbl,
                        PatienceFillRect = patFill,
                        ServeButtonBg = serveBtnRect.GetComponent<Image>(),
                        ServeButtonLabel = serveBtnLabel
                    };

                    TinyUIFactory.AddButtonWithJuice(serveBtnRect.gameObject, view.InvokeServe);
                    _customerOrderViews.Add(view);
                }
            }

            for (int i = 0; i < _customerOrderViews.Count; i++)
            {
                CustomerOrderSlotView view = _customerOrderViews[i];
                if (i >= session.ActiveOrders.Count)
                {
                    view.RootCard.gameObject.SetActive(false);
                    continue;
                }

                ActiveCustomerOrder order = session.ActiveOrders[i];
                CustomerDef cdef = GameContentDatabase.GetCustomer(order.customerId) ?? GameContentDatabase.Customers[0];
                view.RootCard.gameObject.SetActive(true);

                view.PortraitImage.sprite = ProceduralArtService.GetCustomerPortraitSprite(cdef.speciesStyle, cdef.themeColor);

                string prefix = order.isBossTrialOrder ? "[ROYAL TRIAL] " : (order.isVipOrder ? "[VIP] " : "");
                string starNote = $" (Q{order.minQualityScore}+)";
                var fs = session.GetCustomerFriendship(cdef.id);
                int flv = fs != null ? fs.heartLevel : 0;
                bool isSpeedyWindow = order.maxPatience > 0.1f && (order.remainingPatience / order.maxPatience) >= 0.65f;
                string fastTag = isSpeedyWindow ? (vi ? " • NHANH +15%" : " • FAST +15%") : "";
                view.NameAndNeedLabel.text = $"{prefix}{cdef.displayName} [Lv.{flv}]\n{(vi ? "Cần" : "Wants")}: {order.requestedType}{starNote}{fastTag}";
                if (view.DialogueLabel != null)
                {
                    RecipeDef hintRec = session.FindBestKnownRecipeForCustomer(order);
                    if (hintRec != null && session.IsRecipeDiscovered(hintRec.id))
                    {
                        var ia = GameContentDatabase.GetIngredient(hintRec.ingredientA);
                        var ib = GameContentDatabase.GetIngredient(hintRec.ingredientB);
                        view.DialogueLabel.text = vi
                            ? $"Gợi ý công thức: {ShortName(ia?.displayName)} + {ShortName(ib?.displayName)} -> {hintRec.displayName}"
                            : $"Known Formula: {ShortName(ia?.displayName)} + {ShortName(ib?.displayName)} -> {hintRec.displayName}";
                    }
                    else
                    {
                        view.DialogueLabel.text = $"\"{order.dialogueText}\"";
                    }
                }
                if (view.PatienceFillRect != null && order.maxPatience > 0.1f)
                {
                    float ratio = Mathf.Clamp01(order.remainingPatience / order.maxPatience);
                    view.PatienceFillRect.anchorMax = new Vector2(ratio, 1f);
                    Image fillImg = view.PatienceFillRect.GetComponent<Image>();
                    if (fillImg != null)
                    {
                        fillImg.color = ratio >= 0.65f
                            ? TinyAlchemistPalette.EmeraldSuccess
                            : (ratio >= 0.30f ? TinyAlchemistPalette.GoldCoin : TinyAlchemistPalette.CrimsonGem);
                    }
                }

                CraftedPotion bestPotion = null;
                int bestScore = -1;
                for (int pIdx = 0; pIdx < session.State.potionInventory.Count; pIdx++)
                {
                    var pot = session.State.potionInventory[pIdx];
                    int score = (pot.potionType == order.requestedType ? 1000 : 0) + pot.qualityScore;
                    if (score > bestScore)
                    {
                        bestScore = score;
                        bestPotion = pot;
                    }
                }

                if (view.ServeButtonBg != null)
                {
                    view.ServeButtonBg.color = bestPotion != null
                        ? (order.isBossTrialOrder ? new Color(0.72f, 0.28f, 0.92f) : (order.isVipOrder ? new Color(0.92f, 0.68f, 0.22f) : TinyAlchemistPalette.EmeraldSuccess))
                        : TinyAlchemistPalette.PotionMagenta;
                }
                view.ServeButtonLabel.text = bestPotion != null
                    ? (order.isBossTrialOrder
                        ? $"Pass Trial\n~{order.offeredGold}g"
                        : (order.isVipOrder ? $"VIP Serve\n~{order.offeredGold}g" : $"{LocalizationService.Get("shift.serve_now", "Serve")}\n~{order.offeredGold}g"))
                    : $"{LocalizationService.Get("shift.brew_this", "Brew This >")}\n~{order.offeredGold}g";

                ActiveCustomerOrder capturedOrder = order;
                CraftedPotion capturedPotion = bestPotion;
                view.CurrentServeAction = () =>
                {
                    if (capturedPotion == null)
                    {
                        // Jump straight to Brewing Lab with this customer order pinned & formula hinted!
                        ProceduralAudioService.Instance?.Play("click");
                        _onBrewForOrder?.Invoke(capturedOrder);
                        return;
                    }
                    if (session.TryServeCustomer(capturedOrder, capturedPotion, out int g, out int rep, out string msg))
                    {
                        ProceduralAudioService.Instance?.Play("coin");
                        showToast?.Invoke(msg, 4f);
                        UIVfxService.Instance?.SpawnFloatingText($"+{g}g  +{rep} Rep", new Vector2(0.50f, 0.86f), TinyAlchemistPalette.GoldCoin, 22);
                        UIVfxService.Instance?.SpawnSparkleBurst(new Vector2(0.50f, 0.55f), TinyAlchemistPalette.GoldCoin, 10);
                        Sprite coinSp = ProceduralArtService.GetUiIconSprite("ui_coin");
                        UIVfxService.Instance?.SpawnFlyingIcon(coinSp, new Vector2(0.50f, 0.55f), new Vector2(0.58f, 0.95f), 90f, 0.44f);
                        if (capturedOrder.isVipOrder || capturedOrder.isBossTrialOrder)
                        {
                            UIVfxService.Instance?.PlayScreenFlash(TinyAlchemistPalette.GoldCoin, 0.22f, 0.14f);
                            UIVfxService.Instance?.SpawnConfettiBurst(new Vector2(0.50f, 0.58f), 20);
                        }
                        _onCustomerServed?.Invoke();
                    }
                };
            }
        }

        public void UpdateShelf(GameSessionManager session, Action<string, float> showToast)
        {
            if (_shelfQuickBarContainer == null || session?.State == null) return;
            bool p = ResponsiveLayout.IsPortrait;

            if (_potionShelfViews.Count == 0)
            {
                TinyUIFactory.ClearChildren(_shelfQuickBarContainer);
                _shelfHeaderTitle = TinyUIFactory.CreateLabelAt(_shelfQuickBarContainer, "ShelfTitle",
                    LocalizationService.Get("hud.shelf", "POTION SHELF"),
                    p ? 19 : 16, TinyAlchemistPalette.GoldCoin, TextAnchor.MiddleCenter,
                    new Vector2(0.5f, p ? 0.895f : 0.92f), new Vector2(p ? 640f : 440f, 28f));

                _shelfEmptyPlaceholder = TinyUIFactory.CreateLabelAt(_shelfQuickBarContainer, "EmptyTxt",
                    LocalizationService.Get("hud.shelf_empty", "Shelf is empty.\nTap 'Brew This' on a customer or switch to the Brewing Lab!"),
                    p ? 16 : 14, new Color(0.90f, 0.84f, 0.98f), TextAnchor.MiddleCenter,
                    new Vector2(0.5f, p ? 0.56f : 0.58f), new Vector2(p ? 600f : 420f, 96f));

                Button goBrewBtn = TinyUIFactory.CreateIconNavButton(_shelfQuickBarContainer, "GoBrewBtn", "cauldron_main_v2",
                    LocalizationService.Get("counter.go_brew", "Go to Brew Lab"),
                    new Vector2(0.50f, p ? 0.22f : 0.25f), p ? new Vector2(290f, 54f) : new Vector2(238f, 48f),
                    TinyAlchemistPalette.PotionMagenta, () => _onSwitchShiftScreen?.Invoke(ShiftScreen.Brewing));
                var gbLbl = goBrewBtn.GetComponentInChildren<Text>();
                if (gbLbl != null) gbLbl.fontSize = p ? 18 : 14;
                _goBrewCtaObj = goBrewBtn.gameObject;

                float slotW = p ? 208f : 146f;
                float slotH = p ? 174f : 240f;
                float bottleSz = p ? 76f : 72f;

                for (int i = 0; i < 3; i++)
                {
                    float nx = (i + 0.5f) / 3f;
                    RectTransform slot = TinyUIFactory.CreatePanel(_shelfQuickBarContainer, $"Potion_{i}",
                        new Vector2(nx, p ? 0.43f : 0.46f), new Vector2(nx, p ? 0.43f : 0.46f),
                        Vector2.zero, new Vector2(slotW, slotH),
                        new Color(0.36f, 0.22f, 0.54f), TinyAlchemistPalette.PanelLavender, 3, 14);

                    Image bottleImg = TinyUIFactory.CreateImage(slot, "Bottle", new Vector2(0.5f, 0.67f), new Vector2(bottleSz, bottleSz), null);
                    Text infoLbl = TinyUIFactory.CreateLabelAt(slot, "Info", "", p ? 15 : 13,
                        Color.white, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.24f), new Vector2(slotW - 10f, 54f));

                    var view = new PotionShelfSlotView
                    {
                        RootSlot = slot,
                        BottleImage = bottleImg,
                        InfoLabel = infoLbl
                    };

                    TinyUIFactory.AddButtonWithJuice(slot.gameObject, view.InvokeSell);
                    _potionShelfViews.Add(view);
                }
            }

            int count = session.State.potionInventory.Count;
            if (_shelfHeaderTitle != null)
            {
                bool vi = LocalizationService.CurrentLanguage == GameLanguage.Vietnamese;
                _shelfHeaderTitle.text = vi ? $"KỆ THUỐC ({count} Bình)" : $"POTION SHELF ({count} Brewed)";
            }

            if (_shelfEmptyPlaceholder != null) _shelfEmptyPlaceholder.gameObject.SetActive(count == 0);
            if (_goBrewCtaObj != null) _goBrewCtaObj.SetActive(count == 0);

            for (int i = 0; i < _potionShelfViews.Count; i++)
            {
                PotionShelfSlotView view = _potionShelfViews[i];
                if (i >= count)
                {
                    view.RootSlot.gameObject.SetActive(false);
                    continue;
                }

                CraftedPotion pot = session.State.potionInventory[i];
                view.RootSlot.gameObject.SetActive(true);

                RecipeDef r = GameContentDatabase.GetRecipe(pot.recipeId);
                Color liq = r != null ? r.liquidColor : new Color(0.52f, 0.40f, 0.66f);
                Color acc = r != null ? r.accentColor : new Color(0.92f, 0.56f, 0.85f);
                string bstyle = r != null ? r.bottleStyle : "tall";

                view.BottleImage.sprite = ProceduralArtService.GetPotionBottleSprite(bstyle, liq, acc);
                view.InfoLabel.text = $"{ShortName(pot.displayName)}\nQ{pot.qualityScore} | {pot.sellValue}g";

                CraftedPotion capturedPot = pot;
                view.CurrentSellAction = () =>
                {
                    if (session.QuickSellPotion(capturedPot, out int goldEarned))
                    {
                        ProceduralAudioService.Instance?.Play("coin");
                        showToast?.Invoke($"Quick-sold {capturedPot.displayName} for +{goldEarned}g!", 4f);
                        UIVfxService.Instance?.SpawnFloatingText($"+{goldEarned}g", new Vector2(0.50f, 0.30f), TinyAlchemistPalette.GoldCoin, 20);
                        Sprite coinSp = ProceduralArtService.GetUiIconSprite("ui_coin");
                        UIVfxService.Instance?.SpawnFlyingIcon(coinSp, new Vector2(0.50f, 0.25f), new Vector2(0.58f, 0.95f), 85f, 0.42f);
                    }
                };
            }
        }

        private static string ShortName(string full)
        {
            if (string.IsNullOrEmpty(full)) return "";
            string[] parts = full.Split(' ');
            return parts[parts.Length - 1];
        }
    }
}
