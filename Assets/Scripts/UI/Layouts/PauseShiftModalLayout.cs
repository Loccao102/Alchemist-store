using System;
using TinyAlchemist.Config;
using TinyAlchemist.Services;
using TinyAlchemist.Systems;
using UnityEngine;
using UnityEngine.UI;

namespace TinyAlchemist.UI.Layouts
{
    /// <summary>
    /// Clean Pause Overlay during an Active Day Shift:
    /// Resume Shift, Open Settings, Close Shop Early (go to Shift Summary), or Return to Outside Lobby.
    /// </summary>
    public sealed class PauseShiftModalLayout
    {
        public GameObject RootObject => _modalObj;
        public bool IsOpen => _modalObj != null && _modalObj.activeSelf;

        private GameObject _modalObj;
        private RectTransform _card;
        private Text _statusSummaryText;

        public void Build(RectTransform root,
            Action onResume,
            Action onOpenSettings,
            Action onCloseShopEarly,
            Action onReturnToLobby)
        {
            bool p = ResponsiveLayout.IsPortrait;

            _modalObj = TinyUIFactory.CreatePanel(root, "PauseShiftModalOverlay", Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero, new Color(0.08f, 0.03f, 0.16f, 0.78f), Color.clear, 0).gameObject;

            Vector2 cardSize = p ? new Vector2(616f, 590f) : new Vector2(490f, 430f);
            Sprite cardSp = ProceduralArtService.GetUiFrameSprite("frame_parchment_card");
            _card = cardSp != null
                ? TinyUIFactory.CreateSpritePanel(_modalObj.transform, "PauseCard", new Vector2(0.5f, 0.52f), new Vector2(0.5f, 0.52f), Vector2.zero, cardSize, cardSp, sliced: true)
                : TinyUIFactory.CreatePanel(_modalObj.transform, "PauseCard", new Vector2(0.5f, 0.52f), new Vector2(0.5f, 0.52f), Vector2.zero, cardSize, TinyAlchemistPalette.ParchmentCream, TinyAlchemistPalette.GoldCoin, 4, 24);

            TinyUIFactory.CreateLabelAt(_card, "Title",
                LocalizationService.Get("shift.pause_title", "SHIFT PAUSED"),
                p ? 26 : 22, TinyAlchemistPalette.TextDarkInk, TextAnchor.MiddleCenter,
                new Vector2(0.50f, 0.875f), new Vector2(cardSize.x - 60f, 40f));

            _statusSummaryText = TinyUIFactory.CreateLabelAt(_card, "ShiftStatus", "",
                p ? 17 : 14, TinyAlchemistPalette.TextSoftInk, TextAnchor.MiddleCenter,
                new Vector2(0.50f, 0.775f), new Vector2(cardSize.x - 70f, 34f));

            float btnW = cardSize.x - 108f;
            float btnH = p ? 68f : 54f;
            int btnFs = p ? 20 : 16;

            Button AddBtn(string goName, string label, float yAnchor, Color bgColor, Action onClick)
            {
                Button b = TinyUIFactory.CreateNavButton(_card, goName, label, new Vector2(0.50f, yAnchor), new Vector2(btnW, btnH), bgColor, onClick);
                var lbl = b.GetComponentInChildren<Text>();
                if (lbl != null) lbl.fontSize = btnFs;
                return b;
            }

            AddBtn("ResumeShiftBtn", LocalizationService.Get("shift.btn_resume", "Resume Shift"), 0.62f,
                TinyAlchemistPalette.EmeraldSuccess, () =>
                {
                    SetActive(false);
                    onResume?.Invoke();
                });

            AddBtn("PauseSettingsBtn", LocalizationService.Get("modal.settings_title", "Settings & Guide"), 0.46f,
                TinyAlchemistPalette.PanelVioletDim, () =>
                {
                    SetActive(false);
                    onOpenSettings?.Invoke();
                });

            AddBtn("CloseShopEarlyBtn", LocalizationService.Get("shift.btn_close_early", "Close Shop & Summary"), 0.30f,
                TinyAlchemistPalette.GoldDeep, () =>
                {
                    SetActive(false);
                    onCloseShopEarly?.Invoke();
                });

            AddBtn("ReturnLobbyBtn", LocalizationService.Get("shift.btn_back_lobby", "Return to Outside Lobby"), 0.14f,
                TinyAlchemistPalette.CrimsonGem, () =>
                {
                    SetActive(false);
                    onReturnToLobby?.Invoke();
                });

            _modalObj.SetActive(false);
        }

        public void Open(GameSessionManager session)
        {
            if (_modalObj == null) return;
            if (_statusSummaryText != null && session?.State != null)
            {
                bool vi = LocalizationService.CurrentLanguage == GameLanguage.Vietnamese;
                int served = session.CurrentShift != null ? session.CurrentShift.customersServed : session.State.dayCustomersServed;
                int target = session.CurrentShift != null ? session.CurrentShift.targetCustomers : 3;
                int gold = session.CurrentShift != null ? session.CurrentShift.shiftGoldEarned : session.State.dayGoldEarned;
                _statusSummaryText.text = vi
                    ? $"Ngày {session.State.currentDay}  •  Khách: {served}/{target}  •  Vàng ca: +{gold}g"
                    : $"Day {session.State.currentDay}  •  Visitors: {served}/{target}  •  Shift Gold: +{gold}g";
            }
            _modalObj.SetActive(true);
            TinyTween.PopInModal(_card);
        }

        public void SetActive(bool active)
        {
            if (_modalObj == null) return;
            _modalObj.SetActive(active);
            if (active) TinyTween.PopInModal(_card);
        }
    }
}
