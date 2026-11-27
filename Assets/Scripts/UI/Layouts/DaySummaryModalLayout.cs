using System;
using TinyAlchemist.Config;
using TinyAlchemist.Models;
using TinyAlchemist.Services;
using UnityEngine;
using UnityEngine.UI;

namespace TinyAlchemist.UI.Layouts
{
    /// <summary>
    /// V2 Responsive Potion Result popup & 1-3 Star Shift Summary modal (Portrait Mobile + Landscape Desktop):
    /// - Potion Result: Quality stars + 'Collect to Shelf' + 'Go Serve Customer' 1-tap jump
    /// - Shift Summary: 1-3 Shift Stars + Bonus Gold + Unlock Notice + 'Outside Lobby (Prep)' & 'Start Next Day'
    /// </summary>
    public class DaySummaryModalLayout
    {
        public GameObject RootObject => _resultModal;
        public bool IsOpen => _resultModal != null && _resultModal.activeSelf;

        private GameObject _resultModal;
        private RectTransform _resultCard;
        private Image _resultBottleImg;
        private readonly Image[] _starIcons = new Image[5];
        private GameObject _starRowObj;
        private Text _resultTitleText;
        private Text _resultQualityText;
        private Text _resultDetailsText;

        private RectTransform _primaryBtnRect;
        private Text _primaryBtnText;
        private RectTransform _secondaryBtnRect;
        private GameObject _secondaryBtnObj;
        private Text _secondaryBtnText;

        private bool _isShowingShiftSummary;
        private Action _onCollectPotion;
        private Action _onGoServeAfterBrew;
        private Action _onReturnToLobbyAfterSummary;
        private Action _onStartNextShiftAfterSummary;

        public void Build(RectTransform root,
            Action onCollectPotion,
            Action onGoServeAfterBrew,
            Action onReturnToLobbyAfterSummary,
            Action onStartNextShiftAfterSummary)
        {
            _onCollectPotion = onCollectPotion;
            _onGoServeAfterBrew = onGoServeAfterBrew;
            _onReturnToLobbyAfterSummary = onReturnToLobbyAfterSummary;
            _onStartNextShiftAfterSummary = onStartNextShiftAfterSummary;

            bool p = ResponsiveLayout.IsPortrait;

            _resultModal = TinyUIFactory.CreatePanel(root, "PotionResultModal", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero,
                new Color(0.10f, 0.04f, 0.18f, 0.82f), Color.clear, 0).gameObject;

            Vector2 cardSize = p ? new Vector2(656f, 710f) : new Vector2(560f, 476f);
            Sprite cardSp = ProceduralArtService.GetUiFrameSprite("frame_parchment_card");
            _resultCard = cardSp != null
                ? TinyUIFactory.CreateSpritePanel(_resultModal.transform, "ResultCard",
                    new Vector2(0.5f, 0.52f), new Vector2(0.5f, 0.52f), Vector2.zero, cardSize, cardSp, sliced: true)
                : TinyUIFactory.CreatePanel(_resultModal.transform, "ResultCard",
                    new Vector2(0.5f, 0.52f), new Vector2(0.5f, 0.52f), Vector2.zero, cardSize,
                    TinyAlchemistPalette.ParchmentCream, TinyAlchemistPalette.GoldCoin, 5, 24);

            _resultBottleImg = TinyUIFactory.CreateImage(_resultCard, "BottleImg", new Vector2(0.5f, 0.77f),
                p ? new Vector2(158f, 158f) : new Vector2(118f, 118f), null);

            RectTransform starRow = TinyUIFactory.CreatePanel(_resultCard, "ResultStarsRow", new Vector2(0.5f, 0.59f), new Vector2(0.5f, 0.59f),
                Vector2.zero, p ? new Vector2(260f, 48f) : new Vector2(200f, 36f), Color.clear, Color.clear, 0);
            _starRowObj = starRow.gameObject;
            Sprite fullStar = ProceduralArtService.GetUiIconSprite("ui_star_full");
            for (int i = 0; i < 5; i++)
            {
                float sx = 0.14f + i * 0.18f;
                _starIcons[i] = TinyUIFactory.CreateImage(starRow, $"ResStar_{i}", new Vector2(sx, 0.5f),
                    p ? new Vector2(42f, 42f) : new Vector2(32f, 32f), fullStar);
            }

            _resultTitleText = TinyUIFactory.CreateLabel(_resultCard, "PotionName", "Rose Ribbon Elixir",
                p ? 27 : 22, TinyAlchemistPalette.TextDarkInk, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0.495f), new Vector2(0.5f, 0.495f), Vector2.zero, new Vector2(cardSize.x - 60f, 40f));
            _resultQualityText = TinyUIFactory.CreateLabel(_resultCard, "QualityLine", "PERFECT (98/100)",
                p ? 21 : 17, TinyAlchemistPalette.PotionMagenta, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0.418f), new Vector2(0.5f, 0.418f), Vector2.zero, new Vector2(cardSize.x - 60f, 34f));
            _resultDetailsText = TinyUIFactory.CreateLabel(_resultCard, "DetailsLine", "Value: 119 Gold",
                p ? 17 : 14, TinyAlchemistPalette.TextSoftInk, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0.285f), new Vector2(0.5f, 0.285f), Vector2.zero, new Vector2(cardSize.x - 72f, p ? 140f : 96f));

            // Primary Action Button (CollectBtn — crisp margins & clean gap from secondary button!)
            Button primaryBtn = TinyUIFactory.CreateNavButton(_resultCard, "CollectBtn",
                LocalizationService.Get("modal.collect", "Collect to Shelf"),
                p ? new Vector2(0.50f, 0.162f) : new Vector2(0.285f, 0.115f),
                p ? new Vector2(500f, 58f) : new Vector2(214f, 46f),
                TinyAlchemistPalette.PanelVioletDim, () =>
                {
                    _resultModal.SetActive(false);
                    if (_isShowingShiftSummary) _onReturnToLobbyAfterSummary?.Invoke();
                    else _onCollectPotion?.Invoke();
                });
            _primaryBtnRect = primaryBtn.GetComponent<RectTransform>();
            _primaryBtnText = primaryBtn.GetComponentInChildren<Text>();
            if (_primaryBtnText != null) _primaryBtnText.fontSize = p ? 19 : 14;

            // Secondary Fast-Flow Button (Go Serve Customer OR Start Next Shift Directly!)
            Button secondaryBtn = TinyUIFactory.CreateNavButton(_resultCard, "SecondaryActionBtn",
                LocalizationService.Get("summary.deliver_now", "Go Serve Customer"),
                p ? new Vector2(0.50f, 0.072f) : new Vector2(0.715f, 0.115f),
                p ? new Vector2(500f, 54f) : new Vector2(214f, 46f),
                TinyAlchemistPalette.EmeraldSuccess, () =>
                {
                    _resultModal.SetActive(false);
                    if (_isShowingShiftSummary) _onStartNextShiftAfterSummary?.Invoke();
                    else _onGoServeAfterBrew?.Invoke();
                });
            _secondaryBtnRect = secondaryBtn.GetComponent<RectTransform>();
            _secondaryBtnObj = secondaryBtn.gameObject;
            _secondaryBtnText = secondaryBtn.GetComponentInChildren<Text>();
            if (_secondaryBtnText != null) _secondaryBtnText.fontSize = p ? 18 : 14;

            _resultModal.SetActive(false);
        }

        public void ShowPotionResult(CraftedPotion potion, bool showServeShortcut = true)
        {
            if (_resultModal == null || potion == null) return;
            _isShowingShiftSummary = false;

            RecipeDef r = GameContentDatabase.GetRecipe(potion.recipeId);
            Color liq = r != null ? r.liquidColor : new Color(0.55f, 0.42f, 0.72f);
            Color acc = r != null ? r.accentColor : new Color(0.92f, 0.56f, 0.85f);
            string style = r != null ? r.bottleStyle : "tall";

            _resultBottleImg.sprite = ProceduralArtService.GetPotionBottleSprite(style, liq, acc);
            ConfigureStars(totalStars: 5, filledStars: potion.starRating);

            _resultTitleText.text = potion.displayName;
            _resultQualityText.text = $"{potion.qualityTier.ToString().ToUpper()}  ({potion.qualityScore}/100)";

            string badges = "";
            if (potion.isNewDiscovery) badges += "[NEW RECIPE DISCOVERED!]  ";
            if (potion.isPersonalRecord) badges += "[NEW QUALITY RECORD!]";
            _resultDetailsText.text = $"Estimated Value: {potion.sellValue} Gold\n{badges}";

            if (_primaryBtnText != null) _primaryBtnText.text = LocalizationService.Get("modal.collect", "Collect to Shelf");
            if (_secondaryBtnObj != null) _secondaryBtnObj.SetActive(showServeShortcut);
            if (_secondaryBtnText != null) _secondaryBtnText.text = LocalizationService.Get("summary.deliver_now", "Go Serve Customer");

            _resultModal.SetActive(true);
            TinyTween.PopInModal(_resultCard);
            TinyTween.PunchScale(_resultBottleImg.transform, 0.22f, 0.28f);
        }

        public void ShowDaySummary(DayEndSummaryReport report)
        {
            if (_resultModal == null || report == null) return;
            _isShowingShiftSummary = true;

            _resultBottleImg.sprite = ProceduralArtService.GetCrownBadgeSprite();
            ConfigureStars(totalStars: 3, filledStars: Mathf.Clamp(report.shiftStarsEarned, 0, 3));

            bool vi = LocalizationService.CurrentLanguage == GameLanguage.Vietnamese;
            _resultTitleText.text = vi ? $"Tổng Kết Ca — Ngày {report.completedDay}" : $"Day {report.completedDay} Shift Summary";

            string starSummary = report.shiftStarsEarned switch
            {
                3 => vi ? "XUẤT SẮC 3 SAO!" : "3-STAR MASTER SHIFT!",
                2 => vi ? "CA BÁN HÀNG 2 SAO!" : "2-STAR GREAT SHIFT!",
                1 => vi ? "HOÀN THÀNH CA 1 SAO" : "1-STAR SHIFT COMPLETE",
                _ => vi ? $"Sẵn Sàng Cho Ngày {report.nextDay}" : $"Ready for Day {report.nextDay}"
            };
            _resultQualityText.text = $"{starSummary}  •  {(vi ? "Chương" : "Ch.")} {report.currentChapter}";

            string bonusLine = report.shiftStarBonusGold > 0
                ? (vi ? $" (+{report.shiftStarBonusGold}g thưởng Sao!)" : $" (+{report.shiftStarBonusGold}g Star Bonus!)")
                : "";
            string unlockLine = !string.IsNullOrEmpty(report.newlyUnlockedFeatureNotice) ? $"\n{report.newlyUnlockedFeatureNotice}" : "";
            string weatherLine = !string.IsNullOrEmpty(report.morningWeatherForecast) ? $"\n{report.morningWeatherForecast}" : "";
            int targetGuests = report.shiftTargetCustomers > 0 ? report.shiftTargetCustomers : Mathf.Max(1, report.customersServed);

            _resultDetailsText.text =
                (vi
                    ? $"Khách phục vụ: {report.customersServed}/{targetGuests}  |  Thuốc pha: {report.potionsBrewed}\nDoanh thu: +{report.goldEarned}g{bonusLine}  |  Uy tín: {report.currentReputation}"
                    : $"Visitors Served: {report.customersServed}/{targetGuests}  |  Brewed: {report.potionsBrewed}\nGold Earned: +{report.goldEarned}g{bonusLine}  |  Rep: {report.currentReputation}") +
                unlockLine + weatherLine;

            if (_primaryBtnText != null) _primaryBtnText.text = LocalizationService.Get("summary.back_lobby", "Outside Lobby (Prep)");
            if (_secondaryBtnObj != null) _secondaryBtnObj.SetActive(true);
            if (_secondaryBtnText != null)
            {
                _secondaryBtnText.text = string.Format(LocalizationService.Get("summary.next_shift", "Start Day {0} Now"), report.nextDay);
            }

            _resultModal.SetActive(true);
            TinyTween.PopInModal(_resultCard);
        }

        private void ConfigureStars(int totalStars, int filledStars)
        {
            if (_starRowObj != null) _starRowObj.SetActive(true);
            Sprite fullStar = ProceduralArtService.GetUiIconSprite("ui_star_full");
            Sprite emptyStar = ProceduralArtService.GetUiIconSprite("ui_star_empty");

            for (int i = 0; i < _starIcons.Length; i++)
            {
                if (_starIcons[i] == null) continue;
                bool visible = i < totalStars;
                _starIcons[i].gameObject.SetActive(visible);
                if (!visible) continue;

                _starIcons[i].sprite = i < filledStars ? fullStar : emptyStar;
                RectTransform rt = _starIcons[i].rectTransform;
                float nx = totalStars == 3 ? (0.24f + i * 0.26f) : (0.14f + i * 0.18f);
                rt.anchorMin = rt.anchorMax = new Vector2(nx, 0.5f);
                rt.anchoredPosition = Vector2.zero;
            }
        }

        public void Hide()
        {
            if (_resultModal != null) _resultModal.SetActive(false);
        }
    }
}
