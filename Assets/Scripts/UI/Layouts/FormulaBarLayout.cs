using System;
using TinyAlchemist.Config;
using TinyAlchemist.Models;
using TinyAlchemist.Services;
using TinyAlchemist.Systems;
using UnityEngine;
using UnityEngine.UI;

namespace TinyAlchemist.UI.Layouts
{
    /// <summary>
    /// V3 Polished Formula Combination Banner (Screen 2: Brewing Lab):
    /// [Ingredient A] + [Ingredient B] > [Result Preview Bottle] with clean unclipped labels,
    /// live Order-Match glow badge ("MATCHES ORDER!"), Quick Brew & Cycle buttons.
    /// </summary>
    public sealed class FormulaBarLayout
    {
        public RectTransform Root { get; private set; }

        private Image _formulaIngAIcon;
        private Text _formulaIngALabel;
        private Image _formulaIngBIcon;
        private Text _formulaIngBLabel;
        private Image _formulaResultIcon;
        private Text _formulaResultLabel;
        private GameObject _matchBadgeObj;
        private Text _matchBadgeText;
        private Image _matchBadgeBg;

        public void Build(RectTransform parent,
            Action onCycleFormulaClicked,
            Action onQuickBrewClicked,
            Action onResultPreviewClicked)
        {
            bool p = ResponsiveLayout.IsPortrait;
            Vector2 pos = p ? new Vector2(0.50f, 0.822f) : new Vector2(0.50f, 0.858f);
            Vector2 size = p ? new Vector2(676f, 102f) : new Vector2(468f, 84f);

            Sprite bannerSp = ProceduralArtService.GetUiFrameSprite("frame_formula_banner");
            Root = bannerSp != null
                ? TinyUIFactory.CreateSpritePanel(parent, "TopFormulaBanner", pos, pos, Vector2.zero, size, bannerSp, sliced: false)
                : TinyUIFactory.CreatePanel(parent, "TopFormulaBanner", pos, pos, Vector2.zero, size,
                    TinyAlchemistPalette.ParchmentCream, TinyAlchemistPalette.InkPlum, 4, 22);

            float slotW = p ? 98f : 76f;
            float slotH = p ? 78f : 64f;
            float iconSz = p ? 48f : 40f;
            int lblFs = p ? 14 : 11;

            RectTransform slotABox = TinyUIFactory.CreatePanel(Root, "SlotA", new Vector2(0.235f, 0.50f), new Vector2(0.235f, 0.50f),
                Vector2.zero, new Vector2(slotW, slotH),
                new Color(0.95f, 0.91f, 0.99f), TinyAlchemistPalette.PanelLavender, 2, 14);
            _formulaIngAIcon = TinyUIFactory.CreateImage(slotABox, "IconA", new Vector2(0.5f, 0.62f), new Vector2(iconSz, iconSz), null);
            _formulaIngALabel = TinyUIFactory.CreateLabelAt(slotABox, "LblA", "Rose", lblFs, TinyAlchemistPalette.TextDarkInk,
                TextAnchor.MiddleCenter, new Vector2(0.5f, 0.16f), new Vector2(slotW - 4f, 20f));

            TinyUIFactory.CreateLabelAt(Root, "PlusSign", "+", p ? 32 : 26, TinyAlchemistPalette.TextDarkInk,
                TextAnchor.MiddleCenter, new Vector2(0.372f, 0.50f), new Vector2(30, 36));

            RectTransform slotBBox = TinyUIFactory.CreatePanel(Root, "SlotB", new Vector2(0.505f, 0.50f), new Vector2(0.505f, 0.50f),
                Vector2.zero, new Vector2(slotW, slotH),
                new Color(0.95f, 0.91f, 0.99f), TinyAlchemistPalette.PanelLavender, 2, 14);
            _formulaIngBIcon = TinyUIFactory.CreateImage(slotBBox, "IconB", new Vector2(0.5f, 0.62f), new Vector2(iconSz, iconSz), null);
            _formulaIngBLabel = TinyUIFactory.CreateLabelAt(slotBBox, "LblB", "Pouch", lblFs, TinyAlchemistPalette.TextDarkInk,
                TextAnchor.MiddleCenter, new Vector2(0.5f, 0.16f), new Vector2(slotW - 4f, 20f));

            TinyUIFactory.CreateLabelAt(Root, "ArrowSign", ">", p ? 30 : 24, TinyAlchemistPalette.TextDarkInk,
                TextAnchor.MiddleCenter, new Vector2(0.640f, 0.50f), new Vector2(30, 36));

            RectTransform resultBox = TinyUIFactory.CreatePanel(Root, "ResultSlot", new Vector2(0.775f, 0.50f), new Vector2(0.775f, 0.50f),
                Vector2.zero, new Vector2(slotW + 4f, slotH + 2f),
                new Color(0.93f, 0.87f, 0.98f), TinyAlchemistPalette.GoldDeep, 2, 18);
            TinyUIFactory.AddButtonWithJuice(resultBox.gameObject, () =>
            {
                ProceduralAudioService.Instance?.Play("click");
                onResultPreviewClicked?.Invoke();
            });
            _formulaResultIcon = TinyUIFactory.CreateImage(resultBox, "ResultIcon", new Vector2(0.5f, 0.60f), new Vector2(iconSz + 4f, iconSz + 4f), null);
            _formulaResultLabel = TinyUIFactory.CreateLabelAt(resultBox, "ResultLbl", "Known", lblFs, TinyAlchemistPalette.TextDarkInk,
                TextAnchor.MiddleCenter, new Vector2(0.5f, 0.15f), new Vector2(slotW + 2f, 20f));

            // Compact Quick Brew button tucked cleanly on left shoulder
            RectTransform quickBrewBtnRect = TinyUIFactory.CreatePanel(Root, "QuickBrewFormulaBtn",
                new Vector2(0.085f, 0.50f), new Vector2(0.085f, 0.50f),
                Vector2.zero, p ? new Vector2(82f, 40f) : new Vector2(62f, 32f),
                TinyAlchemistPalette.PanelVioletDim, TinyAlchemistPalette.InkPlum, 2, 12);
            TinyUIFactory.AddButtonWithJuice(quickBrewBtnRect.gameObject, () => onQuickBrewClicked?.Invoke());
            TinyUIFactory.CreateLabel(quickBrewBtnRect, "QuickTxt", LocalizationService.Get("hud.quick_brew", "Quick"), p ? 15 : 11, Color.white, TextAnchor.MiddleCenter);

            // Cycle Formula button tucked cleanly on right shoulder
            Sprite closeSp = ProceduralArtService.GetUiIconSprite("ui_close_x");
            float closeSz = p ? 42f : 34f;
            RectTransform clearBtnRect = closeSp != null
                ? TinyUIFactory.CreateSpritePanel(Root, "ClearFormulaBtn", new Vector2(0.935f, 0.50f), new Vector2(0.935f, 0.50f), Vector2.zero, new Vector2(closeSz, closeSz), closeSp)
                : TinyUIFactory.CreatePanel(Root, "ClearFormulaBtn", new Vector2(0.935f, 0.50f), new Vector2(0.935f, 0.50f), Vector2.zero, new Vector2(closeSz, closeSz), TinyAlchemistPalette.CrimsonGem, TinyAlchemistPalette.InkPlum, 3, 14);
            TinyUIFactory.AddButtonWithJuice(clearBtnRect.gameObject, () => onCycleFormulaClicked?.Invoke());
            if (closeSp == null)
            {
                TinyUIFactory.CreateLabel(clearBtnRect, "XText", "X", p ? 18 : 14, Color.white, TextAnchor.MiddleCenter);
            }

            // Live Order-Match Badge tucked cleanly underneath banner center (zero overlap!)
            RectTransform matchBadge = TinyUIFactory.CreateTintablePanel(Root, "OrderMatchBadge",
                new Vector2(0.50f, p ? -0.02f : -0.05f), new Vector2(0.50f, p ? -0.02f : -0.05f),
                Vector2.zero, p ? new Vector2(276f, 24f) : new Vector2(236f, 22f),
                TinyAlchemistPalette.EmeraldSuccess, borderThickness: 2, cornerRadius: 10);
            _matchBadgeObj = matchBadge.gameObject;
            _matchBadgeBg = matchBadge.GetComponent<Image>();
            _matchBadgeText = TinyUIFactory.CreateLabel(matchBadge, "MatchTxt", "MATCHES ORDER!", p ? 14 : 11, Color.white, TextAnchor.MiddleCenter);
            _matchBadgeObj.SetActive(false);
        }

        public void SetVisible(bool visible)
        {
            if (Root != null) Root.gameObject.SetActive(visible);
        }

        public void UpdateFormula(IngredientDef defA, IngredientDef defB, RecipeDef matched, GameSessionManager session, ActiveCustomerOrder pinnedOrder = null)
        {
            bool vi = LocalizationService.CurrentLanguage == GameLanguage.Vietnamese;

            if (defA != null)
            {
                if (_formulaIngAIcon != null)
                    _formulaIngAIcon.sprite = ProceduralArtService.GetIngredientIconSprite(defA.iconStyle, defA.primaryColor, defA.secondaryColor);
                if (_formulaIngALabel != null)
                    _formulaIngALabel.text = CompactName(defA.displayName);
            }

            if (defB != null)
            {
                if (_formulaIngBIcon != null)
                    _formulaIngBIcon.sprite = ProceduralArtService.GetIngredientIconSprite(defB.iconStyle, defB.primaryColor, defB.secondaryColor);
                if (_formulaIngBLabel != null)
                    _formulaIngBLabel.text = CompactName(defB.displayName);
            }

            bool isDiscovered = matched != null && session != null && session.IsRecipeDiscovered(matched.id);

            if (matched != null && isDiscovered)
            {
                Sprite bottleSp = ProceduralArtService.GetPotionBottleSprite(matched.bottleStyle, matched.liquidColor, matched.accentColor);
                if (_formulaResultIcon != null) _formulaResultIcon.sprite = bottleSp;
                if (_formulaResultLabel != null) _formulaResultLabel.text = CompactName(matched.displayName);
            }
            else if (matched != null)
            {
                Sprite mysteryBottle = ProceduralArtService.GetPotionBottleSprite("round", new Color(0.76f, 0.56f, 0.96f), Color.white);
                if (_formulaResultIcon != null) _formulaResultIcon.sprite = mysteryBottle;
                if (_formulaResultLabel != null) _formulaResultLabel.text = vi ? "Mới?" : "New?";
            }
            else
            {
                Sprite expBottle = ProceduralArtService.GetPotionBottleSprite("tall", new Color(0.45f, 0.35f, 0.58f), new Color(0.95f, 0.52f, 0.78f));
                if (_formulaResultIcon != null) _formulaResultIcon.sprite = expBottle;
                if (_formulaResultLabel != null) _formulaResultLabel.text = vi ? "Thử" : "Wild";
            }

            // Live Order-Match Badge feedback
            if (_matchBadgeObj != null)
            {
                ActiveCustomerOrder targetOrder = pinnedOrder ?? (session?.ActiveOrders != null && session.ActiveOrders.Count > 0 ? session.ActiveOrders[0] : null);
                if (targetOrder != null && matched != null && matched.potionType == targetOrder.requestedType)
                {
                    _matchBadgeObj.SetActive(true);
                    if (_matchBadgeBg != null) _matchBadgeBg.color = TinyAlchemistPalette.EmeraldSuccess;
                    if (_matchBadgeText != null)
                    {
                        _matchBadgeText.text = vi
                            ? $"KHỚP ĐƠN ({targetOrder.requestedType})! +25% Tip"
                            : $"MATCHES ORDER ({targetOrder.requestedType})!";
                    }
                }
                else if (matched != null && !isDiscovered)
                {
                    _matchBadgeObj.SetActive(true);
                    if (_matchBadgeBg != null) _matchBadgeBg.color = TinyAlchemistPalette.PotionMagenta;
                    if (_matchBadgeText != null)
                    {
                        _matchBadgeText.text = vi ? "CÔNG THỨC MỚI CHƯA KHÁM PHÁ!" : "NEW UNCHARTED RECIPE!";
                    }
                }
                else
                {
                    _matchBadgeObj.SetActive(false);
                }
            }
        }

        private static string CompactName(string full)
        {
            if (string.IsNullOrEmpty(full)) return "";
            string[] parts = full.Split(' ');
            string last = parts[parts.Length - 1];
            return last.Length > 10 ? last.Substring(0, 9) + "." : last;
        }
    }
}
