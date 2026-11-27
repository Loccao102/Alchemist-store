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
    /// Manages the 8-tab Studio & Contracts modal layout:
    /// Tab 0: Equipment Upgrades & Lab Breakthroughs
    /// Tab 1: Guild Contracts & Prestige Scaling
    /// Tab 2: Market Restock & Deco Themes
    /// Tab 3: 60-Day Progression Map & Philosopher's Stone Forge
    /// Tab 4: Window Herb Garden
    /// Tab 5: Foraging Expeditions & 8 Achievements
    /// Tab 6: Oak Aging Cellar & Traveling Encounters
    /// Tab 7: Animal Companions, Friendship Hearts & Relic Sanctuary
    /// </summary>
    public sealed class StudioContractsModalLayout
    {
        public GameObject ModalRoot { get; private set; }
        public RectTransform FrameRect { get; private set; }
        public int ActiveTab { get; private set; } = 0;
        public bool IsOpen => ModalRoot != null && ModalRoot.activeSelf;

        private Text _modalTabTitle;
        private RectTransform _contentArea;
        private GameSessionManager _session;
        private Action<string, float> _showToast;
        private Action _onStateChanged;
        private Func<string> _getSelectedSeedId;

        public void Build(RectTransform parent, GameSessionManager session,
            Action<string, float> showToast, Action onStateChanged, Func<string> getSelectedSeedId = null)
        {
            _session = session;
            _showToast = showToast;
            _onStateChanged = onStateChanged;
            _getSelectedSeedId = getSelectedSeedId;

            bool p = ResponsiveLayout.IsPortrait;
            ModalRoot = TinyUIFactory.CreatePanel(parent, "ContractsModalOverlay", Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero, new Color(0.10f, 0.04f, 0.18f, 0.82f), Color.clear, 0).gameObject;

            Vector2 frameSize = p ? new Vector2(694f, 1060f) : new Vector2(968f, 580f);
            Sprite modalFrameSp = ProceduralArtService.GetUiFrameSprite("frame_modal_ornate");
            FrameRect = modalFrameSp != null
                ? TinyUIFactory.CreateSpritePanel(ModalRoot.transform as RectTransform, "ContractsFrame",
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, frameSize, modalFrameSp, sliced: true)
                : TinyUIFactory.CreatePanel(ModalRoot.transform as RectTransform, "ContractsFrame",
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, frameSize,
                    TinyAlchemistPalette.PanelLavender, TinyAlchemistPalette.WoodPeachMid, 5, 24);

            RectTransform titleBanner = TinyUIFactory.CreatePanel(FrameRect, "TabTitleBg",
                new Vector2(p ? 0.46f : 0.49f, p ? 0.942f : 0.925f),
                new Vector2(p ? 0.46f : 0.49f, p ? 0.942f : 0.925f),
                Vector2.zero, p ? new Vector2(546f, 44f) : new Vector2(680f, 38f),
                new Color(TinyAlchemistPalette.ShadowTwilight.r, TinyAlchemistPalette.ShadowTwilight.g, TinyAlchemistPalette.ShadowTwilight.b, 0.90f),
                TinyAlchemistPalette.WoodGoldLight, 2, 14);
            _modalTabTitle = TinyUIFactory.CreateLabel(titleBanner, "TabTitle", "STUDIO EQUIPMENT UPGRADES", p ? 17 : 18,
                TinyAlchemistPalette.GoldCoin, TextAnchor.MiddleCenter);

            // Top Tab Buttons: 2 rows x 4 columns in Portrait Mobile | 1 row x 8 columns in Landscape
            var tabSpecs = new[]
            {
                ("TabUpg",        "ui_nav_upgrades",  LocalizationService.Get("tab.upgrades", "Upgrades"), 0, TinyAlchemistPalette.PanelVioletDim, 98f),
                ("TabCon",        "ui_nav_contracts", LocalizationService.Get("tab.guild", "Guild"),       1, TinyAlchemistPalette.WoodChestnut,   92f),
                ("TabMkt",        "ui_nav_market",    LocalizationService.Get("tab.market", "Market"),     2, new Color(0.28f, 0.64f, 0.54f),      94f),
                ("TabGrd",        "ui_nav_garden",    LocalizationService.Get("tab.garden", "Garden"),     4, TinyAlchemistPalette.EmeraldSuccess, 94f),
                ("TabExp",        "ui_day_map",       LocalizationService.Get("tab.exp", "Expeditions"),   5, TinyAlchemistPalette.GoldDeep,       112f),
                ("TabCellar",     "aging_barrel_v2",  LocalizationService.Get("tab.cellar", "Cellar"),     6, new Color(0.66f, 0.40f, 0.28f),      102f),
                ("TabCompanions", "heart_v1_full",    LocalizationService.Get("tab.friends", "Friends"),   7, TinyAlchemistPalette.PotionMagenta,  126f),
                ("TabMap",        "crown_badge_v2",   LocalizationService.Get("tab.map", "Map"),           3, new Color(0.36f, 0.56f, 0.88f),      96f),
            };
            float[] landXs = { 0.085f, 0.190f, 0.294f, 0.398f, 0.515f, 0.635f, 0.768f, 0.896f };
            for (int t = 0; t < tabSpecs.Length; t++)
            {
                var (goName, iconKey, lbl, tabIdx, col, lw) = tabSpecs[t];
                Vector2 tPos = p
                    ? new Vector2(0.155f + (t % 4) * 0.230f, t < 4 ? 0.875f : 0.822f)
                    : new Vector2(landXs[t], 0.835f);
                Vector2 tSz = p ? new Vector2(150f, 46f) : new Vector2(lw, 38f);
                int capturedIdx = tabIdx;
                Button b = TinyUIFactory.CreateIconNavButton(FrameRect, goName, iconKey, lbl, tPos, tSz, col, () => OpenTab(capturedIdx));
                if (p)
                {
                    var txt = b.GetComponentInChildren<Text>();
                    if (txt != null) txt.fontSize = 15;
                }
            }

            // Close Button (Crimson Wax X Medallion)
            Sprite closeSp = ProceduralArtService.GetUiIconSprite("ui_close_x");
            float closeSz = p ? 52f : 46f;
            RectTransform closeBtn = closeSp != null
                ? TinyUIFactory.CreateSpritePanel(FrameRect, "CloseBtn",
                    new Vector2(p ? 0.942f : 0.955f, p ? 0.942f : 0.925f),
                    new Vector2(p ? 0.942f : 0.955f, p ? 0.942f : 0.925f),
                    Vector2.zero, new Vector2(closeSz, closeSz), closeSp)
                : TinyUIFactory.CreatePanel(FrameRect, "CloseBtn",
                    new Vector2(0.95f, 0.935f), new Vector2(0.95f, 0.935f),
                    Vector2.zero, new Vector2(closeSz, closeSz), TinyAlchemistPalette.CrimsonGem, TinyAlchemistPalette.InkPlum, 3, 18);
            TinyUIFactory.AddButtonWithJuice(closeBtn.gameObject, () =>
            {
                ProceduralAudioService.Instance?.Play("click");
                SetActive(false);
            });
            if (closeSp == null)
            {
                TinyUIFactory.CreateLabel(closeBtn, "X", "X", p ? 24 : 20, Color.white, TextAnchor.MiddleCenter);
            }

            // Inner ContentArea: crisp uniform scale-fit in Portrait so all 8 rich Studio tabs fit 100% cleanly within 694px width!
            _contentArea = TinyUIFactory.CreatePanel(FrameRect, "ContentArea",
                new Vector2(0.5f, p ? 0.42f : 0.415f), new Vector2(0.5f, p ? 0.42f : 0.415f),
                Vector2.zero, p ? new Vector2(886f, 680f) : new Vector2(886f, 404f), Color.clear, Color.clear, 0);
            if (p)
            {
                _contentArea.localScale = new Vector3(0.73f, 1.06f, 1f);
            }

            ModalRoot.SetActive(false);
        }

        public void OpenTab(int tabIndex)
        {
            ActiveTab = tabIndex;
            SetActive(true);
            RefreshContent();
        }

        public void SetActive(bool active)
        {
            if (ModalRoot != null)
            {
                ModalRoot.SetActive(active);
                if (active) TinyTween.PopInModal(FrameRect);
            }
        }

        public void RefreshContent()
        {
            if (_contentArea == null || _session?.State == null) return;
            TinyUIFactory.ClearChildren(_contentArea);

            switch (ActiveTab)
            {
                case 0: RenderUpgradesTab(); break;
                case 1: RenderContractsTab(); break;
                case 2: RenderMarketTab(); break;
                case 3: RenderMapTab(); break;
                case 4: RenderGardenTab(); break;
                case 5: RenderExpeditionsTab(); break;
                case 6: RenderCellarTab(); break;
                case 7: RenderCompanionsTab(); break;
            }
        }

        private void RenderUpgradesTab()
        {
            _modalTabTitle.text = $"EQUIPMENT UPGRADES ( {_session.State.gold}g) &  RP LAB ( RP {_session.State.researchPoints} RP)";

            // Left Column: 5 Equipment Upgrades
            for (int i = 0; i < GameContentDatabase.Upgrades.Count; i++)
            {
                UpgradeDef u = GameContentDatabase.Upgrades[i];
                int lv = _session.GetUpgradeLevel(u.upgradeType);
                int cost = GameContentDatabase.GetUpgradeCost(u.upgradeType, lv);
                float ny = 0.86f - i * 0.185f;

                RectTransform row = TinyUIFactory.CreatePanel(_contentArea, $"Upg_{u.id}", new Vector2(0.26f, ny), new Vector2(0.26f, ny),
                    Vector2.zero, new Vector2(420, 68),
                    new Color(0.96f, 0.92f, 0.98f), ProceduralArtService.OutlinePlum, 2, 12);

                string info = $"<b>{u.displayName}</b> (Lv.{lv}/10)\n{u.gameplayBenefitText}";
                TinyUIFactory.CreateLabel(row, "Info", info, 10, ProceduralArtService.OutlinePlum, TextAnchor.MiddleLeft,
                    new Vector2(0.40f, 0.5f), new Vector2(0.40f, 0.5f), Vector2.zero, new Vector2(270, 56));

                RectTransform btn = TinyUIFactory.CreatePanel(row, "Btn", new Vector2(0.86f, 0.5f), new Vector2(0.86f, 0.5f),
                    Vector2.zero, new Vector2(86, 38),
                    new Color(0.38f, 0.74f, 0.48f), ProceduralArtService.OutlinePlum, 2, 8);

                var capUpg = u.upgradeType;
                TinyUIFactory.AddButtonWithJuice(btn.gameObject, () =>
                {
                    if (_session.TryUpgradeEquipment(capUpg, out string msg))
                    {
                        ProceduralAudioService.Instance?.Play("fanfare");
                        _showToast?.Invoke(msg, 4f);
                    }
                    else
                    {
                        ProceduralAudioService.Instance?.Play("burn");
                        _showToast?.Invoke(msg, 3f);
                    }
                    RefreshContent();
                    _onStateChanged?.Invoke();
                });
                TinyUIFactory.CreateLabel(btn, "Txt", $"{cost}g", 11, Color.white, TextAnchor.MiddleCenter);
            }

            // Right Column: 4 Arcane Lab Breakthroughs
            for (int j = 0; j < GameContentDatabase.LabResearchNodes.Count; j++)
            {
                var tech = GameContentDatabase.LabResearchNodes[j];
                int rLv = _session.GetLabResearchLevel(tech.id);
                int rCost = tech.costResearchPoints;
                float ny = 0.82f - j * 0.23f;

                RectTransform techCard = TinyUIFactory.CreatePanel(_contentArea, $"Lab_{tech.id}", new Vector2(0.74f, ny), new Vector2(0.74f, ny),
                    Vector2.zero, new Vector2(430, 84),
                    new Color(0.92f, 0.96f, 0.94f), ProceduralArtService.OutlinePlum, 2, 12);

                string tInfo = $"RP <b>{tech.title}</b> (Lv.{rLv}/{tech.maxLevel})\n<size=9>{tech.description}</size>";
                TinyUIFactory.CreateLabel(techCard, "Info", tInfo, 10, ProceduralArtService.OutlinePlum, TextAnchor.MiddleLeft,
                    new Vector2(0.40f, 0.5f), new Vector2(0.40f, 0.5f), Vector2.zero, new Vector2(280, 72));

                RectTransform rBtn = TinyUIFactory.CreatePanel(techCard, "Btn", new Vector2(0.87f, 0.5f), new Vector2(0.87f, 0.5f),
                    Vector2.zero, new Vector2(80, 38),
                    new Color(0.34f, 0.68f, 0.88f), ProceduralArtService.OutlinePlum, 2, 8);

                string capTechId = tech.id;
                TinyUIFactory.AddButtonWithJuice(rBtn.gameObject, () =>
                {
                    if (_session.TryUpgradeLabResearch(capTechId, out string msg))
                    {
                        ProceduralAudioService.Instance?.Play("fanfare");
                        _showToast?.Invoke(msg, 4f);
                    }
                    else
                    {
                        ProceduralAudioService.Instance?.Play("burn");
                        _showToast?.Invoke(msg, 3f);
                    }
                    RefreshContent();
                    _onStateChanged?.Invoke();
                });
                TinyUIFactory.CreateLabel(rBtn, "Txt", $"{rCost} RP", 11, Color.white, TextAnchor.MiddleCenter);
            }
        }

        private void RenderContractsTab()
        {
            _modalTabTitle.text = $"GUILD CONTRACTS (Prestige Cycle #{_session.State.contractCycleCount})";
            for (int i = 0; i < GameContentDatabase.Contracts.Count; i++)
            {
                var c = GameContentDatabase.Contracts[i];
                var cs = _session.State.contractStates.FirstOrDefault(s => s.contractId == c.id);
                int del = cs != null ? cs.deliveredCount : 0;
                bool isDone = cs != null && cs.isCompleted;

                int col = i % 2;
                int row = i / 2;
                float cx = col == 0 ? 0.26f : 0.74f;
                float cy = 0.88f - row * 0.155f;

                RectTransform card = TinyUIFactory.CreatePanel(_contentArea, $"Con_{c.id}", new Vector2(cx, cy), new Vector2(cx, cy),
                    Vector2.zero, new Vector2(420, 54),
                    isDone ? new Color(0.90f, 0.98f, 0.90f) : new Color(0.98f, 0.94f, 0.90f),
                    ProceduralArtService.OutlinePlum, 2, 10);

                string cInfo = $"<b>{c.title}</b> ({del}/{c.requiredCount})\n{c.requiredPotionType} (Q{c.minQualityScore}+) -> +{c.rewardGold}g, +{c.rewardRep} Rep";
                TinyUIFactory.CreateLabel(card, "Info", cInfo, 10, ProceduralArtService.OutlinePlum, TextAnchor.MiddleLeft,
                    new Vector2(0.40f, 0.5f), new Vector2(0.40f, 0.5f), Vector2.zero, new Vector2(280, 48));

                RectTransform delBtn = TinyUIFactory.CreatePanel(card, "DelBtn", new Vector2(0.87f, 0.5f), new Vector2(0.87f, 0.5f),
                    Vector2.zero, new Vector2(85, 34),
                    isDone ? Color.gray : new Color(0.92f, 0.65f, 0.22f), ProceduralArtService.OutlinePlum, 2, 8);

                string capCId = c.id;
                if (!isDone)
                {
                    TinyUIFactory.AddButtonWithJuice(delBtn.gameObject, () =>
                    {
                        var match = _session.State.potionInventory.FirstOrDefault(p => p.potionType == c.requiredPotionType && p.qualityScore >= c.minQualityScore);
                        if (match != null && _session.TryDeliverToContract(capCId, match, out string msg))
                        {
                            ProceduralAudioService.Instance?.Play("fanfare");
                            _showToast?.Invoke(msg, 4.5f);
                        }
                        else
                        {
                            ProceduralAudioService.Instance?.Play("burn");
                            _showToast?.Invoke($"Need a {c.requiredPotionType} (Q{c.minQualityScore}+) on your shelf!", 3f);
                        }
                        RefreshContent();
                        _onStateChanged?.Invoke();
                    });
                }
                TinyUIFactory.CreateLabel(delBtn, "Txt", isDone ? "COMPLETED" : "Deliver", 10, Color.white, TextAnchor.MiddleCenter);
            }
        }

        private void RenderMarketTab()
        {
            _modalTabTitle.text = $"BOTANICAL MARKET ({_session.State.gold}g  •  Chapter {_session.State.currentChapter})";
            for (int i = 0; i < GameContentDatabase.Ingredients.Count; i++)
            {
                var ing = GameContentDatabase.Ingredients[i];
                int count = _session.GetIngredientCount(ing.id);
                int cost1 = _session.GetEffectiveIngredientBuyCost(ing.id);
                int cost2 = cost1 * 2;
                bool isLocked = ing.unlockChapter > _session.State.currentChapter;
                bool canAfford1 = !isLocked && _session.State.gold >= cost1;
                bool canAfford2 = !isLocked && _session.State.gold >= cost2;

                int col = i % 3;
                int row = i / 3;
                float mx = 0.18f + col * 0.32f;
                float my = 0.85f - row * 0.22f;

                RectTransform card = TinyUIFactory.CreatePanel(_contentArea, $"Mkt_{ing.id}", new Vector2(mx, my), new Vector2(mx, my),
                    Vector2.zero, new Vector2(268, 78),
                    isLocked ? new Color(0.84f, 0.82f, 0.88f) : new Color(0.96f, 0.94f, 0.98f),
                    ProceduralArtService.OutlinePlum, 2, 12);

                TinyUIFactory.CreateImage(card, "Icon", new Vector2(0.13f, 0.5f), new Vector2(42, 42),
                    ProceduralArtService.GetIngredientIconSprite(ing.iconStyle, ing.primaryColor, ing.secondaryColor));

                string stockTag = isLocked ? $"[Lock]  Unlocks Ch.{ing.unlockChapter}" : $"Stock: x{count}  •  {cost1}g";
                string mInfo = $"<b>{ing.displayName}</b>\n<size=9>{stockTag} | {ing.category}</size>";
                TinyUIFactory.CreateLabel(card, "Info", mInfo, 10, ProceduralArtService.OutlinePlum, TextAnchor.MiddleLeft,
                    new Vector2(0.47f, 0.5f), new Vector2(0.47f, 0.5f), Vector2.zero, new Vector2(130, 56));

                if (isLocked)
                {
                    RectTransform lockPill = TinyUIFactory.CreatePanel(card, "LockPill", new Vector2(0.84f, 0.5f), new Vector2(0.84f, 0.5f),
                        Vector2.zero, new Vector2(64, 34), new Color(0.56f, 0.50f, 0.62f), ProceduralArtService.OutlinePlum, 2, 8);
                    TinyUIFactory.CreateLabel(lockPill, "Txt", $"[Lock]  Ch.{ing.unlockChapter}", 9, Color.white, TextAnchor.MiddleCenter);
                    continue;
                }

                string capIngId = ing.id;

                RectTransform buy1Btn = TinyUIFactory.CreatePanel(card, "Buy1Btn", new Vector2(0.85f, 0.69f), new Vector2(0.85f, 0.69f),
                    Vector2.zero, new Vector2(60, 28),
                    canAfford1 ? new Color(0.38f, 0.74f, 0.48f) : new Color(0.58f, 0.54f, 0.62f), ProceduralArtService.OutlinePlum, 2, 7);
                TinyUIFactory.AddButtonWithJuice(buy1Btn.gameObject, () =>
                {
                    if (_session.TryBuyIngredient(capIngId, 1, out string msg))
                    {
                        ProceduralAudioService.Instance?.Play("clink");
                        _showToast?.Invoke(msg, 2.5f);
                    }
                    else
                    {
                        ProceduralAudioService.Instance?.Play("burn");
                        _showToast?.Invoke(msg, 2.5f);
                    }
                    RefreshContent();
                    _onStateChanged?.Invoke();
                });
                TinyUIFactory.CreateLabel(buy1Btn, "Txt", $"+1 ({cost1}g)", 9, Color.white, TextAnchor.MiddleCenter);

                RectTransform buy2Btn = TinyUIFactory.CreatePanel(card, "Buy2Btn", new Vector2(0.85f, 0.29f), new Vector2(0.85f, 0.29f),
                    Vector2.zero, new Vector2(60, 28),
                    canAfford2 ? new Color(0.28f, 0.62f, 0.84f) : new Color(0.58f, 0.54f, 0.62f), ProceduralArtService.OutlinePlum, 2, 7);
                TinyUIFactory.AddButtonWithJuice(buy2Btn.gameObject, () =>
                {
                    if (_session.TryBuyIngredient(capIngId, 2, out string msg))
                    {
                        ProceduralAudioService.Instance?.Play("clink");
                        _showToast?.Invoke(msg, 2.5f);
                    }
                    else
                    {
                        ProceduralAudioService.Instance?.Play("burn");
                        _showToast?.Invoke(msg, 2.5f);
                    }
                    RefreshContent();
                    _onStateChanged?.Invoke();
                });
                TinyUIFactory.CreateLabel(buy2Btn, "Txt", $"+2 ({cost2}g)", 9, Color.white, TextAnchor.MiddleCenter);
            }
        }

        private void RenderGardenTab()
        {
            _session.EnsureGardenAndDecorInitialized();
            var activeTheme = _session.GetActiveDecorTheme();
            _modalTabTitle.text = $"WINDOW HERB GARDEN &  DECOR  |  Theme: {(activeTheme != null ? activeTheme.displayName : "Twilight Plum")}";

            // Resolve preferred Herb seed (selected herb in bowl or first available unlocked herb in stock)
            string preferredSeedId = _getSelectedSeedId?.Invoke();
            IngredientDef chosenHerb = !string.IsNullOrEmpty(preferredSeedId) ? GameContentDatabase.GetIngredient(preferredSeedId) : null;
            if (chosenHerb == null || chosenHerb.category != IngredientCategory.Herb ||
                chosenHerb.unlockChapter > _session.State.currentChapter || _session.GetIngredientCount(chosenHerb.id) <= 0)
            {
                chosenHerb = GameContentDatabase.Ingredients.FirstOrDefault(i =>
                    i.category == IngredientCategory.Herb &&
                    i.unlockChapter <= _session.State.currentChapter &&
                    _session.GetIngredientCount(i.id) > 0);
            }

            // Top Half: 3 Window Planter Pots
            for (int p = 0; p < 3; p++)
            {
                var plot = _session.State.gardenPlots[p];
                float px = 0.18f + p * 0.32f;

                RectTransform potCard = TinyUIFactory.CreatePanel(_contentArea, $"Pot_{p}", new Vector2(px, 0.72f), new Vector2(px, 0.72f),
                    Vector2.zero, new Vector2(268, 195),
                    new Color(0.96f, 0.92f, 0.98f), ProceduralArtService.OutlinePlum, 3, 14);

                IngredientDef plantedDef = !string.IsNullOrEmpty(plot.plantedIngredientId) ? GameContentDatabase.GetIngredient(plot.plantedIngredientId) : null;
                if (plantedDef != null)
                {
                    TinyUIFactory.CreateImage(potCard, "HerbIcon", new Vector2(0.5f, 0.78f), new Vector2(44, 44),
                        ProceduralArtService.GetIngredientIconSprite(plantedDef.iconStyle, plantedDef.primaryColor, plantedDef.secondaryColor));
                }

                string plantName = plantedDef == null ? "Empty Planter Pot" : plantedDef.displayName;
                string status = plantedDef == null
                    ? (chosenHerb != null ? $"Ready to plant: {chosenHerb.displayName}" : "Need 1 Herb on shelf to plant")
                    : (plot.growthProgress >= 2 ? "READY TO HARVEST!" : (plot.isWateredToday ? "Watered (Grows overnight)" : "Needs Moon-Dew Water!"));

                TinyUIFactory.CreateLabel(potCard, "Title", $"<b>Pot #{p + 1}</b> • {plantName}\n<color=#663399>{status}</color>", 10,
                    ProceduralArtService.OutlinePlum, TextAnchor.MiddleCenter,
                    new Vector2(0.5f, plantedDef != null ? 0.48f : 0.62f),
                    new Vector2(0.5f, plantedDef != null ? 0.48f : 0.62f),
                    Vector2.zero, new Vector2(246, 52));

                int capPlot = p;
                if (plantedDef != null)
                {
                    if (plot.growthProgress >= 2)
                    {
                        RectTransform hBtn = TinyUIFactory.CreatePanel(potCard, "HarvestBtn", new Vector2(0.5f, 0.19f), new Vector2(0.5f, 0.19f),
                            Vector2.zero, new Vector2(190, 38), new Color(0.38f, 0.74f, 0.48f), ProceduralArtService.OutlinePlum, 2, 9);
                        TinyUIFactory.AddButtonWithJuice(hBtn.gameObject, () =>
                        {
                            if (_session.TryHarvestGardenPlot(capPlot, out string msg))
                            {
                                ProceduralAudioService.Instance?.Play("sparkle");
                                _showToast?.Invoke(msg, 4f);
                            }
                            RefreshContent();
                            _onStateChanged?.Invoke();
                        });
                        TinyUIFactory.CreateLabel(hBtn, "Txt", "Harvest Herbs!", 11, Color.white, TextAnchor.MiddleCenter);
                    }
                    else if (!plot.isWateredToday)
                    {
                        RectTransform wBtn = TinyUIFactory.CreatePanel(potCard, "WaterBtn", new Vector2(0.5f, 0.19f), new Vector2(0.5f, 0.19f),
                            Vector2.zero, new Vector2(190, 38), new Color(0.35f, 0.65f, 0.92f), ProceduralArtService.OutlinePlum, 2, 9);
                        TinyUIFactory.AddButtonWithJuice(wBtn.gameObject, () =>
                        {
                            if (_session.TryWaterGardenPlot(capPlot, out string msg))
                            {
                                ProceduralAudioService.Instance?.Play("clink");
                                _showToast?.Invoke(msg, 3.5f);
                            }
                            RefreshContent();
                            _onStateChanged?.Invoke();
                        });
                        TinyUIFactory.CreateLabel(wBtn, "Txt", "Water Pot", 11, Color.white, TextAnchor.MiddleCenter);
                    }
                    else
                    {
                        RectTransform waitPill = TinyUIFactory.CreatePanel(potCard, "WaitPill", new Vector2(0.5f, 0.19f), new Vector2(0.5f, 0.19f),
                            Vector2.zero, new Vector2(190, 34), new Color(0.68f, 0.62f, 0.76f), ProceduralArtService.OutlinePlum, 2, 9);
                        TinyUIFactory.CreateLabel(waitPill, "Txt", "Growing Overnight...", 10, Color.white, TextAnchor.MiddleCenter);
                    }
                }
                else
                {
                    string capSeedId = chosenHerb != null ? chosenHerb.id : "";
                    RectTransform plantBtn = TinyUIFactory.CreatePanel(potCard, "PlantBtn", new Vector2(0.5f, 0.19f), new Vector2(0.5f, 0.19f),
                        Vector2.zero, new Vector2(195, 38),
                        chosenHerb != null ? new Color(0.85f, 0.65f, 0.25f) : Color.gray, ProceduralArtService.OutlinePlum, 2, 9);
                    TinyUIFactory.AddButtonWithJuice(plantBtn.gameObject, () =>
                    {
                        if (!string.IsNullOrEmpty(capSeedId) && _session.TryPlantSeedInGarden(capPlot, capSeedId, out string msg))
                        {
                            ProceduralAudioService.Instance?.Play("clink");
                            _showToast?.Invoke(msg, 3.5f);
                        }
                        else
                        {
                            ProceduralAudioService.Instance?.Play("burn");
                            _showToast?.Invoke("Need at least 1 Herb in inventory (select an herb in your bowls)!", 3f);
                        }
                        RefreshContent();
                        _onStateChanged?.Invoke();
                    });
                    TinyUIFactory.CreateLabel(plantBtn, "Txt", chosenHerb != null ? $"Plant {chosenHerb.displayName}" : "No Herb Seed", 10, Color.white, TextAnchor.MiddleCenter);
                }
            }

            // Bottom Half: 4 Cozy Atelier Decor Themes
            TinyUIFactory.CreateLabel(_contentArea, "DecorHdr", "COZY ATELIER DECOR THEMES (Permanent Wall/Table Theme + Tip Bonus)", 11,
                ProceduralArtService.OutlinePlum, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.44f), new Vector2(0.5f, 0.44f), Vector2.zero, new Vector2(820, 24));

            for (int d = 0; d < GameContentDatabase.ShopDecorThemes.Count; d++)
            {
                var theme = GameContentDatabase.ShopDecorThemes[d];
                bool isOwned = _session.State.unlockedDecorThemeIds.Contains(theme.id);
                bool isEquipped = _session.State.activeDecorThemeId == theme.id;
                float dx = 0.14f + d * 0.24f;

                RectTransform dCard = TinyUIFactory.CreatePanel(_contentArea, $"Decor_{theme.id}", new Vector2(dx, 0.23f), new Vector2(dx, 0.23f),
                    Vector2.zero, new Vector2(204, 152),
                    isEquipped ? new Color(0.90f, 0.98f, 0.92f) : new Color(0.96f, 0.94f, 0.98f),
                    ProceduralArtService.OutlinePlum, 2, 12);

                // Dual Color Swatch (Wall + Table)
                TinyUIFactory.CreatePanel(dCard, "SwatchWall", new Vector2(0.32f, 0.82f), new Vector2(0.32f, 0.82f),
                    Vector2.zero, new Vector2(44, 22), theme.wallColor, ProceduralArtService.OutlinePlum, 2, 6);
                TinyUIFactory.CreatePanel(dCard, "SwatchTable", new Vector2(0.68f, 0.82f), new Vector2(0.68f, 0.82f),
                    Vector2.zero, new Vector2(44, 22), theme.tableColor, ProceduralArtService.OutlinePlum, 2, 6);

                string tipStr = theme.bonusTipMultiplier > 0f ? $"+{Mathf.RoundToInt(theme.bonusTipMultiplier * 100)}% Tips" : "Starter Set";
                TinyUIFactory.CreateLabel(dCard, "Info", $"<b>{theme.displayName}</b>\n<size=9>{tipStr} • {theme.requiredRep} Rep Req</size>", 10,
                    ProceduralArtService.OutlinePlum, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.52f), new Vector2(0.5f, 0.52f), Vector2.zero, new Vector2(188, 52));

                RectTransform dBtn = TinyUIFactory.CreatePanel(dCard, "Btn", new Vector2(0.5f, 0.18f), new Vector2(0.5f, 0.18f),
                    Vector2.zero, new Vector2(160, 32),
                    isEquipped ? new Color(0.32f, 0.72f, 0.44f) : (isOwned ? new Color(0.48f, 0.40f, 0.80f) : new Color(0.92f, 0.65f, 0.22f)),
                    ProceduralArtService.OutlinePlum, 2, 8);

                string capThemeId = theme.id;
                TinyUIFactory.AddButtonWithJuice(dBtn.gameObject, () =>
                {
                    if (_session.TryUnlockOrEquipDecorTheme(capThemeId, out string msg))
                    {
                        ProceduralAudioService.Instance?.Play("sparkle");
                        _showToast?.Invoke(msg, 4f);
                    }
                    else
                    {
                        ProceduralAudioService.Instance?.Play("burn");
                        _showToast?.Invoke(msg, 3f);
                    }
                    RefreshContent();
                    _onStateChanged?.Invoke();
                });
                TinyUIFactory.CreateLabel(dBtn, "Txt", isEquipped ? "EQUIPPED" : (isOwned ? "Equip Theme" : $"Unlock ({theme.costGold}g)"), 10, Color.white, TextAnchor.MiddleCenter);
            }
        }

        private void RenderExpeditionsTab()
        {
            _modalTabTitle.text = "BRAMBLE'S FORAGING EXPEDITIONS &  8 ALCHEMIST ACHIEVEMENTS";
            var activeExp = _session.State.activeExpedition;

            // Left Column: Active Expedition Banner + 3 Foraging Zones
            RectTransform expBox = TinyUIFactory.CreatePanel(_contentArea, "ExpBox", new Vector2(0.25f, 0.5f), new Vector2(0.25f, 0.5f),
                Vector2.zero, new Vector2(420, 405), new Color(0.96f, 0.92f, 0.98f), ProceduralArtService.OutlinePlum, 3, 16);

            // Active Status Banner
            if (activeExp != null && (activeExp.isActive || activeExp.isReadyToClaim))
            {
                var curZone = GameContentDatabase.GetExpeditionZone(activeExp.zoneId);
                string zTitle = curZone != null ? curZone.displayName : activeExp.zoneId;
                RectTransform banner = TinyUIFactory.CreatePanel(expBox, "ActiveBanner", new Vector2(0.5f, 0.88f), new Vector2(0.5f, 0.88f),
                    Vector2.zero, new Vector2(396, 62),
                    activeExp.isReadyToClaim ? new Color(1f, 0.94f, 0.72f) : new Color(0.88f, 0.92f, 0.98f),
                    ProceduralArtService.OutlinePlum, 2, 10);

                if (activeExp.isReadyToClaim)
                {
                    TinyUIFactory.CreateLabel(banner, "Txt", $"<b>Bramble returned from {zTitle}!</b>\nForaged crate ready to open!", 10,
                        ProceduralArtService.OutlinePlum, TextAnchor.MiddleLeft, new Vector2(0.35f, 0.5f), new Vector2(0.35f, 0.5f), Vector2.zero, new Vector2(230, 50));

                    RectTransform claimBtn = TinyUIFactory.CreatePanel(banner, "ClaimBtn", new Vector2(0.83f, 0.5f), new Vector2(0.83f, 0.5f),
                        Vector2.zero, new Vector2(118, 38), new Color(0.36f, 0.78f, 0.44f), ProceduralArtService.OutlinePlum, 2, 8);
                    TinyUIFactory.AddButtonWithJuice(claimBtn.gameObject, () =>
                    {
                        if (_session.TryClaimExpedition(out string msg))
                        {
                            ProceduralAudioService.Instance?.Play("fanfare");
                            _showToast?.Invoke(msg, 4.5f);
                        }
                        RefreshContent();
                        _onStateChanged?.Invoke();
                    });
                    TinyUIFactory.CreateLabel(claimBtn, "Txt", "Claim Loot!", 10, Color.white, TextAnchor.MiddleCenter);
                }
                else
                {
                    TinyUIFactory.CreateLabel(banner, "Txt", $"<b>Bramble scouting {zTitle}...</b>\nProgress: {activeExp.currentProgress}/{activeExp.requiredProgress} Brews (or End Day)", 10,
                        ProceduralArtService.OutlinePlum, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(370, 50));
                }
            }
            else
            {
                RectTransform idleBanner = TinyUIFactory.CreatePanel(expBox, "IdleBanner", new Vector2(0.5f, 0.88f), new Vector2(0.5f, 0.88f),
                    Vector2.zero, new Vector2(396, 52), new Color(0.92f, 0.88f, 0.96f), ProceduralArtService.OutlinePlum, 2, 10);
                TinyUIFactory.CreateLabel(idleBanner, "Txt", $"Bramble awaits orders! Expeditions completed: {_session.State.totalExpeditionsCompleted}", 10,
                    ProceduralArtService.OutlinePlum, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(375, 42));
            }

            // 3 Expedition Zones
            bool expBusy = activeExp != null && (activeExp.isActive || activeExp.isReadyToClaim);
            for (int i = 0; i < GameContentDatabase.ExpeditionZones.Count; i++)
            {
                var z = GameContentDatabase.ExpeditionZones[i];
                bool zLocked = z.unlockChapter > _session.State.currentChapter;
                float zy = 0.65f - i * 0.24f;

                RectTransform zCard = TinyUIFactory.CreatePanel(expBox, $"Zone_{z.id}", new Vector2(0.5f, zy), new Vector2(0.5f, zy),
                    Vector2.zero, new Vector2(396, 86),
                    zLocked ? new Color(0.84f, 0.82f, 0.88f) : new Color(0.98f, 0.96f, 0.94f),
                    ProceduralArtService.OutlinePlum, 2, 10);

                string rewardNote = z.bonusResearchPoints > 0 ? $"+{z.bonusRep} Rep +{z.bonusResearchPoints} RP" : $"+{z.bonusRep} Rep";
                TinyUIFactory.CreateLabel(zCard, "Title", $"<b>{z.displayName}</b> ({rewardNote})\n<size=9>{z.description}</size>", 9,
                    ProceduralArtService.OutlinePlum, TextAnchor.MiddleLeft, new Vector2(0.36f, 0.5f), new Vector2(0.36f, 0.5f), Vector2.zero, new Vector2(256, 72));

                RectTransform zBtn = TinyUIFactory.CreatePanel(zCard, "ZoneBtn", new Vector2(0.84f, 0.5f), new Vector2(0.84f, 0.5f),
                    Vector2.zero, new Vector2(106, 38),
                    (zLocked || expBusy) ? Color.gray : new Color(0.85f, 0.65f, 0.25f), ProceduralArtService.OutlinePlum, 2, 8);

                string capZone = z.id;
                if (!zLocked && !expBusy)
                {
                    TinyUIFactory.AddButtonWithJuice(zBtn.gameObject, () =>
                    {
                        if (_session.TryStartExpedition(capZone, out string msg))
                        {
                            ProceduralAudioService.Instance?.Play("fanfare");
                            _showToast?.Invoke(msg, 4f);
                        }
                        else
                        {
                            ProceduralAudioService.Instance?.Play("burn");
                            _showToast?.Invoke(msg, 3f);
                        }
                        RefreshContent();
                        _onStateChanged?.Invoke();
                    });
                }
                TinyUIFactory.CreateLabel(zBtn, "Txt", zLocked ? $"[Lock]  Ch.{z.unlockChapter}" : (expBusy ? "Busy" : $"Scout ({z.costGold}g)"), 9, Color.white, TextAnchor.MiddleCenter);
            }

            // Right Column: 8 Permanent Alchemist Achievements & Honorific Titles
            RectTransform achBox = TinyUIFactory.CreatePanel(_contentArea, "AchBox", new Vector2(0.75f, 0.5f), new Vector2(0.75f, 0.5f),
                Vector2.zero, new Vector2(430, 405), new Color(0.96f, 0.94f, 0.98f), ProceduralArtService.OutlinePlum, 3, 16);

            TinyUIFactory.CreateLabel(achBox, "AchHdr", $"Alchemist Milestones ({_session.State.claimedAchievementIds.Count}/{GameContentDatabase.Achievements.Count} Claimed)", 11,
                ProceduralArtService.OutlinePlum, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.94f), new Vector2(0.5f, 0.94f), Vector2.zero, new Vector2(400, 22));

            for (int a = 0; a < GameContentDatabase.Achievements.Count; a++)
            {
                var ach = GameContentDatabase.Achievements[a];
                bool unlocked = _session.IsAchievementUnlocked(ach.id);
                bool claimed = _session.IsAchievementClaimed(ach.id);
                float ay = 0.855f - a * 0.11f;

                RectTransform aRow = TinyUIFactory.CreatePanel(achBox, $"Ach_{ach.id}", new Vector2(0.5f, ay), new Vector2(0.5f, ay),
                    Vector2.zero, new Vector2(406, 39),
                    claimed ? new Color(0.90f, 0.98f, 0.90f) : (unlocked ? new Color(1f, 0.96f, 0.78f) : new Color(0.94f, 0.92f, 0.96f)),
                    ProceduralArtService.OutlinePlum, 1, 8);

                string rwd = $"+{ach.rewardGold}g +{ach.rewardRep} Rep" + (ach.rewardResearchPoints > 0 ? $"+{ach.rewardResearchPoints} RP" : "");
                TinyUIFactory.CreateLabel(aRow, "Txt", $"<b>{ach.title}</b> ({rwd})\n<size=8>{ach.description}</size>", 9,
                    ProceduralArtService.OutlinePlum, TextAnchor.MiddleLeft, new Vector2(0.40f, 0.5f), new Vector2(0.40f, 0.5f), Vector2.zero, new Vector2(305, 34));

                RectTransform aBtn = TinyUIFactory.CreatePanel(aRow, "Btn", new Vector2(0.88f, 0.5f), new Vector2(0.88f, 0.5f),
                    Vector2.zero, new Vector2(78, 28),
                    claimed ? new Color(0.46f, 0.72f, 0.52f) : (unlocked ? new Color(0.92f, 0.65f, 0.22f) : Color.gray),
                    ProceduralArtService.OutlinePlum, 1, 6);

                string capAch = ach.id;
                if (unlocked && !claimed)
                {
                    TinyUIFactory.AddButtonWithJuice(aBtn.gameObject, () =>
                    {
                        if (_session.TryClaimAchievement(capAch, out string msg))
                        {
                            ProceduralAudioService.Instance?.Play("fanfare");
                            _showToast?.Invoke(msg, 4.5f);
                        }
                        RefreshContent();
                        _onStateChanged?.Invoke();
                    });
                }
                TinyUIFactory.CreateLabel(aBtn, "Txt", claimed ? "[OK]  Claimed" : (unlocked ? "Claim" : "Locked"), 9, Color.white, TextAnchor.MiddleCenter);
            }
        }

        private void RenderCellarTab()
        {
            var weather = _session.GetCurrentWeather();
            _modalTabTitle.text = $"OAK AGING CELLAR &  TRAVELING VISITORS  |  {weather.icon} {weather.displayName}";
            _session.EnsureGardenAndDecorInitialized();

            // Left: 2 Oak Aging Barrels
            for (int b = 0; b < 2; b++)
            {
                int capSlot = b;
                var slotState = _session.State.agingCellarSlots[b];
                float by = 0.72f - b * 0.42f;

                RectTransform barrelCard = TinyUIFactory.CreatePanel(_contentArea, $"Barrel_{b}", new Vector2(0.26f, by), new Vector2(0.26f, by),
                    Vector2.zero, new Vector2(410, 145),
                    slotState.potion != null ? (slotState.isReady ? new Color(1f, 0.96f, 0.78f) : new Color(0.92f, 0.90f, 0.96f)) : new Color(0.98f, 0.98f, 0.98f),
                    ProceduralArtService.OutlinePlum, 2, 12);

                TinyUIFactory.CreateImage(barrelCard, "BarrelIcon", new Vector2(0.16f, 0.50f), new Vector2(75, 80),
                    ProceduralArtService.GetAgingBarrelSprite());

                if (slotState.potion != null)
                {
                    string status = slotState.isReady
                        ? $"<color=#008822><b> READY TO UNSEAL!</b></color>\n(+{(slotState.targetDays >= 2 ? "24": "12")}Q, x{(slotState.targetDays >= 2 ? "2.0": "1.4")}g)"
                        : $"Aging: Day {slotState.daysAged}/{slotState.targetDays}";

                    TinyUIFactory.CreateLabel(barrelCard, "Info",
                        $"<b>Oak Barrel #{b + 1}</b>: {slotState.potion.displayName}\nScore: Q{slotState.potion.qualityScore} | {status}",
                        10, ProceduralArtService.OutlinePlum, TextAnchor.MiddleLeft, new Vector2(0.56f, 0.52f), new Vector2(0.56f, 0.52f), Vector2.zero, new Vector2(210, 80));

                    if (slotState.isReady)
                    {
                        RectTransform unsealBtn = TinyUIFactory.CreatePanel(barrelCard, "UnsealBtn", new Vector2(0.85f, 0.28f), new Vector2(0.85f, 0.28f),
                            Vector2.zero, new Vector2(96, 32), new Color(0.36f, 0.78f, 0.44f), ProceduralArtService.OutlinePlum, 2, 8);
                        TinyUIFactory.AddButtonWithJuice(unsealBtn.gameObject, () =>
                        {
                            if (_session.TryWithdrawAgedPotionFromCellar(capSlot, out CraftedPotion aged, out string msg))
                            {
                                ProceduralAudioService.Instance?.Play("sparkle");
                                _showToast?.Invoke(msg, 5f);
                            }
                            RefreshContent();
                            _onStateChanged?.Invoke();
                        });
                        TinyUIFactory.CreateLabel(unsealBtn, "Txt", "Unseal!", 11, Color.white, TextAnchor.MiddleCenter);
                    }
                }
                else
                {
                    var bestPotion = _session.State.potionInventory.OrderByDescending(p => p.qualityScore).FirstOrDefault();
                    string prompt = bestPotion != null
                        ? $"Barrel #{b + 1} Empty.\nShelf Best: {bestPotion.displayName} (Q{bestPotion.qualityScore})"
                        : $"Barrel #{b + 1} Empty.\nBrew a potion on the table first!";

                    TinyUIFactory.CreateLabel(barrelCard, "Empty", prompt, 10,
                        new Color(0.40f, 0.32f, 0.50f), TextAnchor.MiddleLeft, new Vector2(0.56f, 0.62f), new Vector2(0.56f, 0.62f), Vector2.zero, new Vector2(210, 50));

                    if (bestPotion != null)
                    {
                        var capP = bestPotion;
                        RectTransform age1Btn = TinyUIFactory.CreatePanel(barrelCard, "Age1", new Vector2(0.46f, 0.24f), new Vector2(0.46f, 0.24f),
                            Vector2.zero, new Vector2(100, 28), new Color(0.82f, 0.64f, 0.26f), ProceduralArtService.OutlinePlum, 2, 6);
                        TinyUIFactory.AddButtonWithJuice(age1Btn.gameObject, () =>
                        {
                            if (_session.TryDepositPotionInAgingCellar(capSlot, capP, 1, out string msg))
                            {
                                ProceduralAudioService.Instance?.Play("clink");
                                _showToast?.Invoke(msg, 4.5f);
                            }
                            else
                            {
                                ProceduralAudioService.Instance?.Play("burn");
                                _showToast?.Invoke(msg, 3f);
                            }
                            RefreshContent();
                            _onStateChanged?.Invoke();
                        });
                        TinyUIFactory.CreateLabel(age1Btn, "Txt", "Age 1 Day (+12Q)", 9, Color.white, TextAnchor.MiddleCenter);

                        RectTransform age2Btn = TinyUIFactory.CreatePanel(barrelCard, "Age2", new Vector2(0.77f, 0.24f), new Vector2(0.77f, 0.24f),
                            Vector2.zero, new Vector2(104, 28), new Color(0.68f, 0.42f, 0.88f), ProceduralArtService.OutlinePlum, 2, 6);
                        TinyUIFactory.AddButtonWithJuice(age2Btn.gameObject, () =>
                        {
                            if (_session.TryDepositPotionInAgingCellar(capSlot, capP, 2, out string msg))
                            {
                                ProceduralAudioService.Instance?.Play("clink");
                                _showToast?.Invoke(msg, 4.5f);
                            }
                            else
                            {
                                ProceduralAudioService.Instance?.Play("burn");
                                _showToast?.Invoke(msg, 3f);
                            }
                            RefreshContent();
                            _onStateChanged?.Invoke();
                        });
                        TinyUIFactory.CreateLabel(age2Btn, "Txt", "Age 2 Days (+24Q)", 9, Color.white, TextAnchor.MiddleCenter);
                    }
                }
            }

            // Right: Weather & Story Encounter
            RectTransform rightBox = TinyUIFactory.CreatePanel(_contentArea, "RightBox", new Vector2(0.74f, 0.5f), new Vector2(0.74f, 0.5f),
                Vector2.zero, new Vector2(430, 390), new Color(0.96f, 0.94f, 0.98f), ProceduralArtService.OutlinePlum, 3, 16);

            // Weather Card
            RectTransform weatherCard = TinyUIFactory.CreatePanel(rightBox, "WeatherCard", new Vector2(0.5f, 0.78f), new Vector2(0.5f, 0.78f),
                Vector2.zero, new Vector2(400, 130), new Color(1f, 0.96f, 0.88f), ProceduralArtService.OutlinePlum, 2, 12);
            TinyUIFactory.CreateImage(weatherCard, "WIcon", new Vector2(0.14f, 0.55f), new Vector2(64, 64),
                ProceduralArtService.GetWeatherIconSprite(weather.id));
            TinyUIFactory.CreateLabel(weatherCard, "WTitle", $"<b>{weather.icon} {weather.displayName}</b>\n{weather.description}", 11,
                ProceduralArtService.OutlinePlum, TextAnchor.MiddleLeft, new Vector2(0.58f, 0.55f), new Vector2(0.58f, 0.55f), Vector2.zero, new Vector2(230, 80));

            // Story Encounter Card
            var enc = _session.GetActiveStoryEncounter();
            RectTransform encCard = TinyUIFactory.CreatePanel(rightBox, "EncCard", new Vector2(0.5f, 0.31f), new Vector2(0.5f, 0.31f),
                Vector2.zero, new Vector2(400, 195),
                enc != null ? new Color(1f, 0.92f, 0.95f) : new Color(0.92f, 0.90f, 0.94f),
                ProceduralArtService.OutlinePlum, 2, 12);

            if (enc != null)
            {
                TinyUIFactory.CreateImage(encCard, "Port", new Vector2(0.15f, 0.65f), new Vector2(64, 64),
                    ProceduralArtService.GetCustomerPortraitSprite(enc.characterSpecies, new Color(0.85f, 0.55f, 0.88f)));
                TinyUIFactory.CreateLabel(encCard, "Title", $"<b>{enc.title} ({enc.characterName})</b>\n\"{enc.storyText}\"", 10,
                    ProceduralArtService.OutlinePlum, TextAnchor.MiddleLeft, new Vector2(0.60f, 0.65f), new Vector2(0.60f, 0.65f), Vector2.zero, new Vector2(230, 70));

                RectTransform optA = TinyUIFactory.CreatePanel(encCard, "OptA", new Vector2(0.30f, 0.18f), new Vector2(0.30f, 0.18f),
                    Vector2.zero, new Vector2(175, 34), new Color(0.38f, 0.74f, 0.48f), ProceduralArtService.OutlinePlum, 2, 8);
                TinyUIFactory.AddButtonWithJuice(optA.gameObject, () =>
                {
                    _session.TryResolveStoryEncounter(true, out string msg);
                    _showToast?.Invoke(msg, 4.5f);
                    RefreshContent();
                    _onStateChanged?.Invoke();
                });
                TinyUIFactory.CreateLabel(optA, "Txt", enc.optionAText, 9, Color.white, TextAnchor.MiddleCenter);

                RectTransform optB = TinyUIFactory.CreatePanel(encCard, "OptB", new Vector2(0.77f, 0.18f), new Vector2(0.77f, 0.18f),
                    Vector2.zero, new Vector2(150, 34), new Color(0.72f, 0.60f, 0.78f), ProceduralArtService.OutlinePlum, 2, 8);
                TinyUIFactory.AddButtonWithJuice(optB.gameObject, () =>
                {
                    _session.TryResolveStoryEncounter(false, out string msg);
                    _showToast?.Invoke(msg, 3.5f);
                    RefreshContent();
                    _onStateChanged?.Invoke();
                });
                TinyUIFactory.CreateLabel(optB, "Txt", enc.optionBText, 9, Color.white, TextAnchor.MiddleCenter);
            }
            else
            {
                TinyUIFactory.CreateLabel(encCard, "NoEnc", "Studio Hearth\n\nNo travelers today. Next visitor arrives in the morning!", 11,
                    new Color(0.48f, 0.40f, 0.58f), TextAnchor.MiddleCenter);
            }
        }

        private void RenderCompanionsTab()
        {
            var curToy = _session.GetEquippedFamiliarToy();
            string toyDesc = curToy != null ? $"{curToy.icon} {curToy.displayName}" : "None";
            _modalTabTitle.text = $"ANIMAL COMPANIONS &  RELICS  |  Toy: {toyDesc}";
            _session.EnsureGardenAndDecorInitialized();

            // Left: 8 Animal Patrons
            RectTransform friendsBox = TinyUIFactory.CreatePanel(_contentArea, "FriendsBox", new Vector2(0.26f, 0.5f), new Vector2(0.26f, 0.5f),
                Vector2.zero, new Vector2(420, 390), new Color(0.96f, 0.92f, 0.98f), ProceduralArtService.OutlinePlum, 3, 16);

            TinyUIFactory.CreateLabel(friendsBox, "Title", "Animal Patrons & Friendship Hearts (0–5)", 12,
                ProceduralArtService.OutlinePlum, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.94f), new Vector2(0.5f, 0.94f), Vector2.zero, new Vector2(400, 24));

            for (int c = 0; c < GameContentDatabase.Customers.Count; c++)
            {
                var cust = GameContentDatabase.Customers[c];
                var f = _session.GetCustomerFriendship(cust.id);
                int hl = f != null ? f.heartLevel : 0;
                string hearts = $"Heart Lv.{hl}/5";
                float fy = 0.855f - c * 0.11f;

                RectTransform fCard = TinyUIFactory.CreatePanel(friendsBox, $"P_{cust.id}", new Vector2(0.5f, fy), new Vector2(0.5f, fy),
                    Vector2.zero, new Vector2(396, 38),
                    hl >= 5 ? new Color(1f, 0.96f, 0.82f) : new Color(0.96f, 0.94f, 0.98f),
                    ProceduralArtService.OutlinePlum, 1, 8);

                TinyUIFactory.CreateImage(fCard, "Port", new Vector2(0.065f, 0.5f), new Vector2(30, 30),
                    ProceduralArtService.GetCustomerPortraitSprite(cust.speciesStyle, cust.themeColor));

                TinyUIFactory.CreateLabel(fCard, "Txt", $"<b>{cust.displayName}</b> <color=#CC2255>{hearts}</color> | Prefers: {cust.preferredType}", 9,
                    ProceduralArtService.OutlinePlum, TextAnchor.MiddleLeft, new Vector2(0.56f, 0.5f), new Vector2(0.56f, 0.5f), Vector2.zero, new Vector2(328, 32));
            }

            // Right: Familiar Toy Chest & Companion Relics
            RectTransform rightBox = TinyUIFactory.CreatePanel(_contentArea, "RightBox", new Vector2(0.74f, 0.5f), new Vector2(0.74f, 0.5f),
                Vector2.zero, new Vector2(430, 390), new Color(0.96f, 0.94f, 0.98f), ProceduralArtService.OutlinePlum, 3, 16);

            // 4 Toys
            TinyUIFactory.CreateLabel(rightBox, "ToyTitle", "Familiar Wardrobe (Equip Accessories)", 12,
                ProceduralArtService.OutlinePlum, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.94f), new Vector2(0.5f, 0.94f), Vector2.zero, new Vector2(400, 24));

            for (int t = 0; t < GameContentDatabase.FamiliarToys.Count; t++)
            {
                var toy = GameContentDatabase.FamiliarToys[t];
                int col = t % 2;
                int row = t / 2;
                float tx = col == 0 ? 0.27f : 0.73f;
                float ty = 0.78f - row * 0.17f;

                bool isOwned = _session.State.ownedFamiliarToyIds.Contains(toy.id);
                bool isEquipped = _session.State.equippedFamiliarToyId == toy.id;

                RectTransform tCard = TinyUIFactory.CreatePanel(rightBox, $"Toy_{toy.id}", new Vector2(tx, ty), new Vector2(tx, ty),
                    Vector2.zero, new Vector2(198, 56),
                    isEquipped ? new Color(0.85f, 0.98f, 0.88f) : (isOwned ? new Color(0.94f, 0.92f, 0.98f) : new Color(0.98f, 0.96f, 0.94f)),
                    ProceduralArtService.OutlinePlum, 2, 8);

                TinyUIFactory.CreateImage(tCard, "Icon", new Vector2(0.11f, 0.5f), new Vector2(28, 28),
                    ProceduralArtService.GetFamiliarToySprite(toy.id));

                TinyUIFactory.CreateLabel(tCard, "Info", $"<b>{toy.displayName}</b>\n<size=8>{toy.perkDescription}</size>", 9,
                    ProceduralArtService.OutlinePlum, TextAnchor.MiddleLeft, new Vector2(0.45f, 0.5f), new Vector2(0.45f, 0.5f), Vector2.zero, new Vector2(96, 48));

                RectTransform actBtn = TinyUIFactory.CreatePanel(tCard, "ActBtn", new Vector2(0.83f, 0.5f), new Vector2(0.83f, 0.5f),
                    Vector2.zero, new Vector2(56, 32),
                    isEquipped ? new Color(0.32f, 0.72f, 0.44f) : (isOwned ? new Color(0.48f, 0.40f, 0.80f) : new Color(0.92f, 0.65f, 0.22f)),
                    ProceduralArtService.OutlinePlum, 2, 6);

                string capToy = toy.id;
                TinyUIFactory.AddButtonWithJuice(actBtn.gameObject, () =>
                {
                    string msg;
                    bool ok;
                    if (isEquipped) ok = _session.TryEquipFamiliarToy("", out msg);
                    else if (isOwned) ok = _session.TryEquipFamiliarToy(capToy, out msg);
                    else ok = _session.TryBuyFamiliarToy(capToy, out msg);

                    ProceduralAudioService.Instance?.Play(ok ? "sparkle" : "burn");
                    if (!string.IsNullOrEmpty(msg)) _showToast?.Invoke(msg, 3.5f);
                    RefreshContent();
                    _onStateChanged?.Invoke();
                });
                TinyUIFactory.CreateLabel(actBtn, "Txt", isEquipped ? "ON" : (isOwned ? "Equip" : $"{toy.costGold}g"), 9, Color.white, TextAnchor.MiddleCenter);
            }

            // 5 Relics
            TinyUIFactory.CreateLabel(rightBox, "RelicTitle", "Legendary Companion Relics (Heart 5 Gifts)", 12,
                ProceduralArtService.OutlinePlum, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.44f), new Vector2(0.5f, 0.44f), Vector2.zero, new Vector2(400, 22));

            for (int r = 0; r < GameContentDatabase.CompanionRelics.Count; r++)
            {
                var relic = GameContentDatabase.CompanionRelics[r];
                bool hasRelic = _session.HasCompanionRelic(relic.id);
                float ry = 0.32f - r * 0.075f;

                RectTransform rRow = TinyUIFactory.CreatePanel(rightBox, $"Relic_{relic.id}", new Vector2(0.5f, ry), new Vector2(0.5f, ry),
                    Vector2.zero, new Vector2(400, 26),
                    hasRelic ? new Color(1f, 0.94f, 0.75f) : new Color(0.90f, 0.88f, 0.92f),
                    ProceduralArtService.OutlinePlum, 1, 6);

                TinyUIFactory.CreateImage(rRow, "RelicIcon", new Vector2(0.05f, 0.5f), new Vector2(20, 20),
                    ProceduralArtService.GetCompanionRelicSprite(relic.id));

                string rInfo = hasRelic
                    ? $"<b>{relic.displayName}</b>: {relic.permanentPassiveVi}"
                    : $"[Lock]  <i>Unlock at Heart 5 with {GameContentDatabase.GetCustomer(relic.ownerCustomerId)?.displayName}</i>";
                TinyUIFactory.CreateLabel(rRow, "Txt", rInfo, 9,
                    hasRelic ? new Color(0.32f, 0.16f, 0.44f) : new Color(0.55f, 0.48f, 0.60f),
                    TextAnchor.MiddleLeft, new Vector2(0.54f, 0.5f), new Vector2(0.54f, 0.5f), Vector2.zero, new Vector2(348, 24));
            }
        }

        private void RenderMapTab()
        {
            _modalTabTitle.text = $"60-DAY PROGRESSION MAP (10 CHAPTERS) |  Seals: {_session.State.royalSealsEarned} |  Stones: {_session.State.philosophersStoneCount}";
            for (int i = 0; i < GameContentDatabase.Chapters.Count; i++)
            {
                var ch = GameContentDatabase.Chapters[i];
                bool unlocked = _session.State.currentChapter >= ch.chapterNumber;
                int col = i % 2;
                int row = i / 2;
                float nx = col == 0 ? 0.26f : 0.74f;
                float ny = 0.89f - row * 0.165f;

                RectTransform cCard = TinyUIFactory.CreatePanel(_contentArea, $"Ch_{ch.chapterNumber}", new Vector2(nx, ny), new Vector2(nx, ny),
                    Vector2.zero, new Vector2(422, 58),
                    unlocked ? new Color(0.98f, 0.94f, 0.90f) : new Color(0.80f, 0.76f, 0.86f),
                    ProceduralArtService.OutlinePlum, 2, 12);

                string chInfo = $"{ch.title} (Day {ch.requiredDay}+, {ch.requiredRep} Rep)\n{ch.unlockedMechanicDesc}";
                TinyUIFactory.CreateLabel(cCard, "Info", chInfo, 10, ProceduralArtService.OutlinePlum, TextAnchor.MiddleLeft,
                    new Vector2(0.39f, 0.5f), new Vector2(0.39f, 0.5f), Vector2.zero, new Vector2(305, 50));

                RectTransform badge = TinyUIFactory.CreatePanel(cCard, "Badge", new Vector2(0.87f, 0.5f), new Vector2(0.87f, 0.5f),
                    Vector2.zero, new Vector2(92, 38),
                    unlocked ? ch.badgeColor : new Color(0.52f, 0.46f, 0.58f), ProceduralArtService.OutlinePlum, 2, 10);
                TinyUIFactory.CreateLabel(badge, "Txt", unlocked ? "OPEN" : $"[Lock]  {ch.requiredRep} Rep", 10, Color.white, TextAnchor.MiddleCenter);
            }

            // Philosopher's Stone Forge Bar at bottom
            int stoneCost = _session.GetPhilosophersStoneCost();
            RectTransform stoneBar = TinyUIFactory.CreatePanel(_contentArea, "StoneBar", new Vector2(0.5f, 0.05f), new Vector2(0.5f, 0.05f),
                Vector2.zero, new Vector2(860, 44),
                new Color(0.28f, 0.14f, 0.44f), new Color(1f, 0.86f, 0.36f), 3, 12);

            TinyUIFactory.CreateLabel(stoneBar, "Info", $"PHILOSOPHER'S STONE ASCENSION (Forged: {_session.State.philosophersStoneCount} -> +{_session.State.philosophersStoneCount * 25}% Gold & Rep)", 12,
                new Color(1f, 0.94f, 0.76f), TextAnchor.MiddleLeft, new Vector2(0.38f, 0.5f), new Vector2(0.38f, 0.5f), Vector2.zero, new Vector2(610, 36));

            RectTransform forgeBtn = TinyUIFactory.CreatePanel(stoneBar, "ForgeBtn", new Vector2(0.87f, 0.5f), new Vector2(0.87f, 0.5f),
                Vector2.zero, new Vector2(185, 34),
                new Color(0.92f, 0.66f, 0.20f), ProceduralArtService.OutlinePlum, 2, 10);

            TinyUIFactory.AddButtonWithJuice(forgeBtn.gameObject, () =>
            {
                if (_session.TryForgePhilosophersStone(out string msg))
                {
                    ProceduralAudioService.Instance?.Play("fanfare");
                    _showToast?.Invoke(msg, 5.5f);
                }
                else
                {
                    ProceduralAudioService.Instance?.Play("burn");
                    _showToast?.Invoke(msg, 3.5f);
                }
                RefreshContent();
                _onStateChanged?.Invoke();
            });
            TinyUIFactory.CreateLabel(forgeBtn, "Txt", $"Forge Stone ({stoneCost}g)", 11, Color.white, TextAnchor.MiddleCenter);
        }
    }
}
