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
    /// Responsive Open Grimoire (Recipe Book) modal:
    /// Portrait Mobile (688x1020, 6 large single-column rows, 2x3 filter tabs)
    /// Landscape Desktop (960x576, 8 two-column rows, 1x6 filter tabs).
    /// </summary>
    public sealed class GrimoireModalLayout
    {
        public GameObject ModalRoot { get; private set; }
        public RectTransform FrameRect { get; private set; }
        public bool IsOpen => ModalRoot != null && ModalRoot.activeSelf;

        private RectTransform _cardsContainer;
        private Text _headerText;
        private readonly Image[] _filterTabBgs = new Image[6];
        private int _selectedCategoryTab;
        private int _pageIndex;
        private GameSessionManager _session;
        private Action<RecipeDef> _onLoadRecipe;
        private Action<string, float> _showToast;

        public void Build(RectTransform parent, Action<RecipeDef> onLoadRecipe, Action<string, float> showToast)
        {
            _onLoadRecipe = onLoadRecipe;
            _showToast = showToast;
            bool p = ResponsiveLayout.IsPortrait;

            ModalRoot = TinyUIFactory.CreatePanel(parent, "GrimoireModalOverlay", Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero, new Color(0.10f, 0.04f, 0.18f, 0.82f), Color.clear, 0).gameObject;

            Vector2 frameSize = p ? new Vector2(688f, 1020f) : new Vector2(960f, 576f);
            Sprite cardSp = ProceduralArtService.GetUiFrameSprite("frame_parchment_card");
            FrameRect = cardSp != null
                ? TinyUIFactory.CreateSpritePanel(ModalRoot.transform, "GrimoireFrame",
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, frameSize, cardSp, sliced: true)
                : TinyUIFactory.CreatePanel(ModalRoot.transform, "GrimoireFrame",
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, frameSize,
                    TinyAlchemistPalette.ParchmentCream, TinyAlchemistPalette.InkPlum, 5, 24);

            _headerText = TinyUIFactory.CreateLabelAt(FrameRect, "Header",
                LocalizationService.Get("modal.grimoire_title", "ROYAL ALCHEMIST GRIMOIRE"),
                p ? 17 : 18, TinyAlchemistPalette.TextDarkInk, TextAnchor.MiddleCenter,
                p ? new Vector2(0.46f, 0.916f) : new Vector2(0.41f, 0.915f),
                p ? new Vector2(500f, 38f) : new Vector2(650f, 38f));

            Sprite closeSp = ProceduralArtService.GetUiIconSprite("ui_close_x");
            float closeSz = p ? 48f : 44f;
            RectTransform closeBtn = closeSp != null
                ? TinyUIFactory.CreateSpritePanel(FrameRect, "CloseGrimoireBtn", new Vector2(0.935f, 0.928f), new Vector2(0.935f, 0.928f),
                    Vector2.zero, new Vector2(closeSz, closeSz), closeSp)
                : TinyUIFactory.CreatePanel(FrameRect, "CloseGrimoireBtn", new Vector2(0.935f, 0.928f), new Vector2(0.935f, 0.928f),
                    Vector2.zero, new Vector2(closeSz, closeSz), TinyAlchemistPalette.CrimsonGem, TinyAlchemistPalette.InkPlum, 3, 20);
            TinyUIFactory.AddButtonWithJuice(closeBtn.gameObject, () =>
            {
                ProceduralAudioService.Instance?.Play("click");
                SetActive(false);
            });
            if (closeSp == null) TinyUIFactory.CreateLabel(closeBtn, "X", "X", p ? 24 : 20, Color.white, TextAnchor.MiddleCenter);

            // Prev / Next Page Buttons (tucked comfortably inside parchment ink borders!)
            Button prevBtn = TinyUIFactory.CreateNavButton(FrameRect, "PrevPageBtn",
                LocalizationService.Get("modal.prev", "< Prev"),
                p ? new Vector2(0.26f, 0.068f) : new Vector2(0.77f, 0.915f),
                p ? new Vector2(174f, 44f) : new Vector2(86f, 36f),
                TinyAlchemistPalette.PanelVioletDim, () =>
                {
                    int totalPages = GetTotalPages(GetFilteredRecipes().Count);
                    _pageIndex = (_pageIndex - 1 + totalPages) % totalPages;
                    Refresh(_session);
                });
            Button nextBtn = TinyUIFactory.CreateNavButton(FrameRect, "NextPageBtn",
                LocalizationService.Get("modal.next", "Next >"),
                p ? new Vector2(0.74f, 0.068f) : new Vector2(0.865f, 0.915f),
                p ? new Vector2(174f, 44f) : new Vector2(86f, 36f),
                TinyAlchemistPalette.PanelVioletDim, () =>
                {
                    int totalPages = GetTotalPages(GetFilteredRecipes().Count);
                    _pageIndex = (_pageIndex + 1) % totalPages;
                    Refresh(_session);
                });
            if (p)
            {
                prevBtn.GetComponentInChildren<Text>().fontSize = 17;
                nextBtn.GetComponentInChildren<Text>().fontSize = 17;
            }

            // Category Filter Tabs (2x3 in Portrait, 1x6 in Landscape) with active tint feedback
            string[] tabs = { "All", "Healing", "FireGuard", "Nature", "Mana", "Royal/Elixir" };
            for (int t = 0; t < tabs.Length; t++)
            {
                int capT = t;
                Vector2 tPos = p
                    ? new Vector2(0.21f + (t % 3) * 0.29f, t < 3 ? 0.858f : 0.808f)
                    : new Vector2(0.115f + t * 0.154f, 0.840f);
                Vector2 tSz = p ? new Vector2(180f, 38f) : new Vector2(132f, 30f);

                RectTransform tabRect = TinyUIFactory.CreateTintablePanel(FrameRect, $"Tab_{t}", tPos, tPos, Vector2.zero, tSz,
                    t == 0 ? TinyAlchemistPalette.PotionMagenta : TinyAlchemistPalette.PanelVioletDim, borderThickness: 2, cornerRadius: 12);
                _filterTabBgs[t] = tabRect.GetComponent<Image>();
                TinyUIFactory.CreateLabel(tabRect, "Label", tabs[t], p ? 15 : 13, Color.white, TextAnchor.MiddleCenter);
                TinyUIFactory.AddButtonWithJuice(tabRect.gameObject, () =>
                {
                    ProceduralAudioService.Instance?.Play("click");
                    _selectedCategoryTab = capT;
                    _pageIndex = 0;
                    Refresh(_session);
                });
            }

            _cardsContainer = TinyUIFactory.CreatePanel(FrameRect, "RecipeGrid",
                p ? new Vector2(0.5f, 0.448f) : new Vector2(0.5f, 0.42f),
                p ? new Vector2(0.5f, 0.448f) : new Vector2(0.5f, 0.42f),
                Vector2.zero, p ? new Vector2(604f, 650f) : new Vector2(880f, 412f),
                Color.clear, Color.clear, 0);

            ModalRoot.SetActive(false);
        }

        public void SetActive(bool active)
        {
            if (ModalRoot != null)
            {
                ModalRoot.SetActive(active);
                if (active) TinyTween.PopInModal(FrameRect);
            }
        }

        private List<RecipeDef> GetFilteredRecipes()
        {
            var recipes = GameContentDatabase.Recipes;
            if (_selectedCategoryTab == 1) return recipes.Where(r => r.potionType == PotionType.Healing).ToList();
            if (_selectedCategoryTab == 2) return recipes.Where(r => r.potionType == PotionType.FireGuard).ToList();
            if (_selectedCategoryTab == 3) return recipes.Where(r => r.potionType == PotionType.NatureGrowth).ToList();
            if (_selectedCategoryTab == 4) return recipes.Where(r => r.potionType == PotionType.ArcaneMana).ToList();
            if (_selectedCategoryTab == 5) return recipes.Where(r => r.potionType == PotionType.RoyalElixir || r.potionType == PotionType.CharmLuck).ToList();
            return recipes;
        }

        private static int GetPerPage() => ResponsiveLayout.IsPortrait ? 6 : 8;
        private static int GetTotalPages(int totalCount) => Mathf.Max(1, Mathf.CeilToInt(totalCount / (float)GetPerPage()));

        public void Refresh(GameSessionManager session)
        {
            _session = session;
            if (_cardsContainer == null || session?.State == null) return;
            TinyUIFactory.ClearChildren(_cardsContainer);
            bool p = ResponsiveLayout.IsPortrait;

            var filtered = GetFilteredRecipes();
            int totalAll = GameContentDatabase.Recipes.Count;
            int perPage = GetPerPage();
            int totalPages = GetTotalPages(filtered.Count);
            _pageIndex = Mathf.Clamp(_pageIndex, 0, totalPages - 1);

            if (_headerText != null)
            {
                int mastered = session.GetMasteredRecipeCount();
                _headerText.text =
                    $"GRIMOIRE ({session.State.discoveredRecipeIds.Count}/{totalAll} | {mastered} Mastered) P.{_pageIndex + 1}/{totalPages} | {session.State.researchPoints} RP";
            }

            for (int t = 0; t < _filterTabBgs.Length; t++)
            {
                if (_filterTabBgs[t] != null)
                {
                    _filterTabBgs[t].color = t == _selectedCategoryTab
                        ? TinyAlchemistPalette.PotionMagenta
                        : TinyAlchemistPalette.PanelVioletDim;
                }
            }

            int startIdx = _pageIndex * perPage;
            int endIdx = Mathf.Min(filtered.Count, startIdx + perPage);

            for (int i = startIdx; i < endIdx; i++)
            {
                RecipeDef r = filtered[i];
                int localIdx = i - startIdx;
                float nx, ny;
                Vector2 cardSz;
                if (p)
                {
                    nx = 0.50f;
                    ny = 0.915f - localIdx * 0.165f;
                    cardSz = new Vector2(588f, 98f);
                }
                else
                {
                    int col = localIdx % 2;
                    int row = localIdx / 2;
                    nx = col == 0 ? 0.25f : 0.75f;
                    ny = 0.86f - row * 0.24f;
                    cardSz = new Vector2(424f, 76f);
                }

                bool discovered = session.IsRecipeDiscovered(r.id);
                int bestQ = session.GetBestRecipeQuality(r.id);

                RectTransform itemCard = TinyUIFactory.CreatePanel(_cardsContainer, $"Rec_{r.id}",
                    new Vector2(nx, ny), new Vector2(nx, ny), Vector2.zero, cardSz,
                    discovered ? TinyAlchemistPalette.ParchmentCream : TinyAlchemistPalette.ParchmentShade,
                    TinyAlchemistPalette.InkPlum, 3, 14);

                Image bottleImg = TinyUIFactory.CreateImage(itemCard, "Bottle", new Vector2(0.095f, 0.5f),
                    p ? new Vector2(68f, 68f) : new Vector2(56f, 56f),
                    ProceduralArtService.GetPotionBottleSprite(r.bottleStyle,
                        discovered ? r.liquidColor : new Color(0.45f, 0.40f, 0.50f),
                        discovered ? r.accentColor : Color.gray));
                if (!discovered && bottleImg != null)
                {
                    bottleImg.color = new Color(0.42f, 0.36f, 0.54f, 0.88f);
                }

                IngredientDef ia = GameContentDatabase.GetIngredient(r.ingredientA);
                IngredientDef ib = GameContentDatabase.GetIngredient(r.ingredientB);
                string formulaStr = discovered
                    ? $"{ia?.displayName} + {ib?.displayName} | Best: {bestQ} | {r.basePrice}g"
                    : $"Hint: {r.discoveryHint}";

                TinyUIFactory.CreateLabelAt(itemCard, "Desc",
                    discovered ? $"[{r.rarityStars}-Star] {r.displayName}\n{formulaStr}" : $"? Undiscovered ({r.potionType})\n{formulaStr}",
                    p ? 14 : 12, TinyAlchemistPalette.TextDarkInk, TextAnchor.MiddleLeft,
                    new Vector2(p ? 0.485f : 0.50f, 0.5f), new Vector2(p ? 344f : 272f, p ? 82f : 64f));

                RectTransform useBtn = TinyUIFactory.CreatePanel(itemCard, "SelectBtn", new Vector2(0.895f, 0.5f), new Vector2(0.895f, 0.5f),
                    Vector2.zero, p ? new Vector2(106f, 58f) : new Vector2(74f, 44f),
                    discovered ? TinyAlchemistPalette.PanelVioletDim : TinyAlchemistPalette.EmeraldSuccess,
                    TinyAlchemistPalette.InkPlum, 2, 12);

                RecipeDef captured = r;
                bool capDiscovered = discovered;
                TinyUIFactory.AddButtonWithJuice(useBtn.gameObject, () =>
                {
                    if (!capDiscovered)
                    {
                        if (session.TryResearchRecipe(captured.id, out string resMsg))
                        {
                            ProceduralAudioService.Instance?.Play("fanfare");
                            _showToast?.Invoke(resMsg, 5f);
                            Refresh(session);
                            return;
                        }
                    }
                    ProceduralAudioService.Instance?.Play("click");
                    SetActive(false);
                    _onLoadRecipe?.Invoke(captured);
                });

                string btnLabel = discovered ? "Load" : (session.State.researchPoints > 0 ? "1 RP" : "45g");
                TinyUIFactory.CreateLabel(useBtn, "Txt", btnLabel, p ? 16 : 12, Color.white, TextAnchor.MiddleCenter);
            }
        }
    }
}
