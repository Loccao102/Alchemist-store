using System;
using TinyAlchemist.Config;
using TinyAlchemist.Services;
using TinyAlchemist.Systems;
using UnityEngine;
using UnityEngine.UI;

namespace TinyAlchemist.UI.Layouts
{
    /// <summary>
    /// V2 Ultra-Clean Active Shift Top HUD (single balanced row on Mobile Portrait & Desktop Landscape)
    /// + Shared Floating Toast Snackbar:
    /// - Left: Day & Visitor Quota progress (Day 1 • 1/3)
    /// - Center: Animated Shift Gold & Live 1-3 KPI Stars
    /// - Right: Quick Grimoire & Pause Menu buttons
    /// </summary>
    public sealed class HudTopBarLayout
    {
        public RectTransform Root { get; private set; }

        private GameObject _shiftHudGroup;
        private Text _dayAndQuotaText;
        private Text _goldText;
        private RectTransform _coinIconRect;
        private readonly Image[] _shiftStarIcons = new Image[3];
        private float _displayedGold = -1f;
        private int _targetGold;

        private Text _perfBadgeText;
        private GameObject _perfBadgeObj;

        private RectTransform _toastBarRect;
        private GameObject _toastBarObj;
        private Text _toastText;
        private bool _isInLobbyMode;

        public void Build(RectTransform parent,
            Action onQuickGrimoireClicked,
            Action onPauseClicked)
        {
            _displayedGold = -1f;
            bool p = ResponsiveLayout.IsPortrait;

            Root = TinyUIFactory.CreatePanel(parent, "TopHUD", Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero, Color.clear, Color.clear, 0);

            RectTransform shiftGroup = TinyUIFactory.CreatePanel(Root, "ShiftHudGroup", Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero, Color.clear, Color.clear, 0);
            _shiftHudGroup = shiftGroup.gameObject;

            Color pillFill = new Color(TinyAlchemistPalette.ShadowTwilight.r, TinyAlchemistPalette.ShadowTwilight.g, TinyAlchemistPalette.ShadowTwilight.b, 0.94f);
            float topY = p ? 0.954f : 0.946f;
            float pillH = p ? 58f : 48f;

            // Left: Day + Visitor Quota Progress Pill
            RectTransform quotaPill = TinyUIFactory.CreatePanel(shiftGroup, "HudShiftQuota",
                new Vector2(p ? 0.215f : 0.145f, topY), new Vector2(p ? 0.215f : 0.145f, topY),
                Vector2.zero, p ? new Vector2(276f, pillH) : new Vector2(268f, pillH),
                pillFill, TinyAlchemistPalette.WoodGoldLight, 3, 18);
            TinyUIFactory.CreateImage(quotaPill, "DayIcon", new Vector2(0.12f, 0.50f),
                p ? new Vector2(34f, 34f) : new Vector2(28f, 28f),
                ProceduralArtService.GetUiIconSprite("ui_moon_endday"));
            _dayAndQuotaText = TinyUIFactory.CreateLabel(quotaPill, "QuotaTxt", "Day 1 • 0/3",
                p ? 20 : 17, TinyAlchemistPalette.TextCreamLight, TextAnchor.MiddleLeft,
                new Vector2(0.24f, 0f), new Vector2(0.96f, 1f), Vector2.zero, Vector2.zero);

            // Center: Shift Gold + Live 3-Star KPI Meter
            RectTransform goldPill = TinyUIFactory.CreatePanel(shiftGroup, "HudGold",
                new Vector2(p ? 0.595f : 0.500f, topY), new Vector2(p ? 0.595f : 0.500f, topY),
                Vector2.zero, p ? new Vector2(246f, pillH) : new Vector2(290f, pillH),
                pillFill, TinyAlchemistPalette.GoldCoin, 3, 18);
            _coinIconRect = TinyUIFactory.CreateImage(goldPill, "CoinIcon", new Vector2(0.11f, 0.50f),
                p ? new Vector2(34f, 34f) : new Vector2(30f, 30f),
                ProceduralArtService.GetUiIconSprite("ui_coin")).rectTransform;
            _goldText = TinyUIFactory.CreateLabel(goldPill, "GoldTxt", "150",
                p ? 22 : 19, TinyAlchemistPalette.GoldCoin, TextAnchor.MiddleLeft,
                new Vector2(0.23f, 0f), new Vector2(0.56f, 1f), Vector2.zero, Vector2.zero);

            Sprite emptyStar = ProceduralArtService.GetUiIconSprite("ui_star_empty");
            for (int s = 0; s < 3; s++)
            {
                float sx = 0.64f + s * 0.13f;
                _shiftStarIcons[s] = TinyUIFactory.CreateImage(goldPill, $"ShiftStar_{s}", new Vector2(sx, 0.50f),
                    p ? new Vector2(28f, 28f) : new Vector2(26f, 26f), emptyStar);
            }

            // Right: Quick Grimoire Button + Pause Menu Button
            Sprite bookSp = ProceduralArtService.GetUiIconSprite("ui_backpack");
            RectTransform grimBtn = TinyUIFactory.CreatePanel(shiftGroup, "ShiftGrimoireBtn",
                new Vector2(p ? 0.828f : 0.878f, topY), new Vector2(p ? 0.828f : 0.878f, topY),
                Vector2.zero, p ? new Vector2(62f, pillH) : new Vector2(56f, pillH),
                TinyAlchemistPalette.PanelLavender, TinyAlchemistPalette.WoodGoldLight, 3, 16);
            TinyUIFactory.CreateImage(grimBtn, "Icon", new Vector2(0.50f, 0.50f),
                p ? new Vector2(38f, 38f) : new Vector2(34f, 34f), bookSp);
            TinyUIFactory.AddButtonWithJuice(grimBtn.gameObject, () =>
            {
                ProceduralAudioService.Instance?.Play("click");
                onQuickGrimoireClicked?.Invoke();
            });

            RectTransform pauseBtn = TinyUIFactory.CreatePanel(shiftGroup, "PauseShiftBtn",
                new Vector2(p ? 0.930f : 0.945f, topY), new Vector2(p ? 0.930f : 0.945f, topY),
                Vector2.zero, p ? new Vector2(68f, pillH) : new Vector2(68f, pillH),
                TinyAlchemistPalette.WoodGoldLight, TinyAlchemistPalette.InkPlum, 3, 16);
            TinyUIFactory.CreateLabel(pauseBtn, "PauseLbl", "||", p ? 24 : 20, TinyAlchemistPalette.TextDarkInk, TextAnchor.MiddleCenter);
            TinyUIFactory.AddButtonWithJuice(pauseBtn.gameObject, () =>
            {
                ProceduralAudioService.Instance?.Play("click");
                onPauseClicked?.Invoke();
            });

            // Optional Perf Badge (Hidden by default; toggleable in Settings for QA)
            RectTransform perfPill = TinyUIFactory.CreatePanel(shiftGroup, "HudPerf",
                new Vector2(p ? 0.145f : 0.088f, p ? 0.916f : 0.896f),
                new Vector2(p ? 0.145f : 0.088f, p ? 0.916f : 0.896f),
                Vector2.zero, p ? new Vector2(174f, 24f) : new Vector2(150f, 24f),
                new Color(0.15f, 0.07f, 0.24f, 0.82f), TinyAlchemistPalette.EmeraldSuccess, 1, 8);
            _perfBadgeObj = perfPill.gameObject;
            _perfBadgeText = TinyUIFactory.CreateLabel(perfPill, "PerfTxt", "60 FPS | 12 MB", 12, TinyAlchemistPalette.EmeraldSuccess, TextAnchor.MiddleCenter);

            // Clean Transient Floating Toast Snackbar (auto-hides when idle so it NEVER overlaps Tray or Dock!)
            _toastBarRect = TinyUIFactory.CreatePanel(Root, "ToastBar",
                new Vector2(0.50f, p ? 0.912f : 0.902f), new Vector2(0.50f, p ? 0.912f : 0.902f),
                Vector2.zero, p ? new Vector2(648f, 40f) : new Vector2(620f, 32f),
                new Color(0.14f, 0.06f, 0.26f, 0.96f), TinyAlchemistPalette.GoldCoin, 2, 14);
            _toastBarObj = _toastBarRect.gameObject;
            _toastText = TinyUIFactory.CreateLabel(_toastBarRect, "ToastText", "",
                p ? 15 : 13, TinyAlchemistPalette.TextCreamLight, TextAnchor.MiddleCenter);
            _toastBarObj.SetActive(false);
        }

        public void SetFlowState(AppFlowState flowState)
        {
            _isInLobbyMode = flowState == AppFlowState.MainMenuLobby;
            if (_shiftHudGroup != null) _shiftHudGroup.SetActive(!_isInLobbyMode);

            bool p = ResponsiveLayout.IsPortrait;
            if (_toastBarRect != null)
            {
                float ty = _isInLobbyMode ? (p ? 0.024f : 0.036f) : (p ? 0.912f : 0.902f);
                _toastBarRect.anchorMin = _toastBarRect.anchorMax = new Vector2(0.50f, ty);
                _toastBarRect.anchoredPosition = Vector2.zero;
            }
            if (_toastBarObj != null)
            {
                _toastBarObj.SetActive(false);
            }
        }

        public void UpdateValues(GameSessionManager session)
        {
            if (session?.State == null) return;

            int newGold = session.State.gold;
            if (!Application.isPlaying || _displayedGold < 0f)
            {
                _displayedGold = _targetGold = newGold;
                if (_goldText != null) _goldText.text = $"{newGold}";
            }
            else if (newGold != _targetGold)
            {
                bool gained = newGold > _targetGold;
                _targetGold = newGold;
                if (gained && _coinIconRect != null) TinyTween.PunchScale(_coinIconRect, 0.24f, 0.22f);
            }

            bool vi = LocalizationService.CurrentLanguage == GameLanguage.Vietnamese;
            int served = session.CurrentShift != null && session.CurrentShift.isActive
                ? session.CurrentShift.customersServed
                : session.State.dayCustomersServed;
            int target = session.CurrentShift != null && session.CurrentShift.isActive
                ? session.CurrentShift.targetCustomers
                : session.GetShiftCustomerQuota(session.State.currentDay, session.State.currentChapter);

            if (_dayAndQuotaText != null)
            {
                string dayLbl = vi ? $"Ngày {session.State.currentDay}" : $"Day {session.State.currentDay}";
                string custLbl = vi ? $"Khách {served}/{target}" : $"Guests {served}/{target}";
                _dayAndQuotaText.text = $"{dayLbl} • {custLbl}";
            }

            int stars = session.CurrentShift != null && session.CurrentShift.isActive ? session.EvaluateCurrentShiftStars() : 0;
            Sprite fullStar = ProceduralArtService.GetUiIconSprite("ui_star_full");
            Sprite emptyStar = ProceduralArtService.GetUiIconSprite("ui_star_empty");
            for (int s = 0; s < _shiftStarIcons.Length; s++)
            {
                if (_shiftStarIcons[s] != null)
                {
                    _shiftStarIcons[s].sprite = s < stars ? fullStar : emptyStar;
                }
            }
        }

        public void TickCounters(float dt)
        {
            if (_displayedGold >= 0f && Mathf.Abs(_displayedGold - _targetGold) > 0.2f)
            {
                _displayedGold = Mathf.Lerp(_displayedGold, _targetGold, Mathf.Clamp01(dt * 12f));
                if (Mathf.Abs(_displayedGold - _targetGold) <= 0.6f) _displayedGold = _targetGold;
                if (_goldText != null) _goldText.text = $"{Mathf.RoundToInt(_displayedGold)}";
            }
        }

        public void SetToast(string message, bool isTransientToast = true)
        {
            if (_toastText != null) _toastText.text = message;
            if (_toastBarObj != null)
            {
                _toastBarObj.SetActive(isTransientToast && !string.IsNullOrEmpty(message));
            }
        }

        public void HideToastIfIdle()
        {
            if (_toastBarObj != null)
            {
                _toastBarObj.SetActive(false);
            }
        }

        public void UpdatePerfBadge(float fps, long memMb)
        {
            if (_perfBadgeText != null && _perfBadgeObj != null && _perfBadgeObj.activeInHierarchy)
            {
                _perfBadgeText.text = $"{Mathf.RoundToInt(fps)} FPS | {memMb} MB";
            }
        }

        public void SetPerfBadgeVisible(bool visible)
        {
            if (_perfBadgeObj != null) _perfBadgeObj.SetActive(visible);
        }
    }
}
