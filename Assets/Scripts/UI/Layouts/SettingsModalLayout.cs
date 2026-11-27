using System;
using TinyAlchemist.Config;
using TinyAlchemist.Services;
using UnityEngine;
using UnityEngine.UI;

namespace TinyAlchemist.UI.Layouts
{
    /// <summary>
    /// Responsive Studio Settings, Quick Guide & Profiler Modal (Portrait Mobile + Landscape Desktop).
    /// </summary>
    public class SettingsModalLayout
    {
        public GameObject RootObject => _settingsModal;
        public bool IsOpen => _settingsModal != null && _settingsModal.activeSelf;

        private GameObject _settingsModal;
        private RectTransform _settingsFrame;

        public void Build(RectTransform root,
            Action onClose,
            Action onToggleAudio,
            Action onToggleBgm,
            Action onToggleLanguage,
            Action onToggleFps,
            Action onResetSave)
        {
            bool p = ResponsiveLayout.IsPortrait;

            _settingsModal = TinyUIFactory.CreatePanel(root, "SettingsModalOverlay", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero,
                new Color(0.10f, 0.04f, 0.18f, 0.82f), Color.clear, 0).gameObject;

            Vector2 frameSize = p ? new Vector2(664f, 760f) : new Vector2(580f, 446f);
            Sprite cardSp = ProceduralArtService.GetUiFrameSprite("frame_parchment_card");
            _settingsFrame = cardSp != null
                ? TinyUIFactory.CreateSpritePanel(_settingsModal.transform, "SettingsCard",
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, frameSize, cardSp, sliced: true)
                : TinyUIFactory.CreatePanel(_settingsModal.transform, "SettingsCard",
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, frameSize,
                    TinyAlchemistPalette.ParchmentCream, TinyAlchemistPalette.InkPlum, 5, 24);

            TinyUIFactory.CreateLabel(_settingsFrame, "Header",
                LocalizationService.Get("modal.settings_title", "STUDIO SETTINGS & HOW TO PLAY"),
                p ? 24 : 20, TinyAlchemistPalette.TextDarkInk, TextAnchor.MiddleCenter,
                new Vector2(0.47f, 0.905f), new Vector2(0.47f, 0.905f),
                Vector2.zero, new Vector2(p ? 530f : 470f, 42f));

            Sprite closeSp = ProceduralArtService.GetUiIconSprite("ui_close_x");
            float closeSz = p ? 52f : 44f;
            RectTransform closeBtn = closeSp != null
                ? TinyUIFactory.CreateSpritePanel(_settingsFrame, "CloseSettingsBtn",
                    new Vector2(0.935f, 0.905f), new Vector2(0.935f, 0.905f), Vector2.zero, new Vector2(closeSz, closeSz), closeSp)
                : TinyUIFactory.CreatePanel(_settingsFrame, "CloseSettingsBtn",
                    new Vector2(0.935f, 0.905f), new Vector2(0.935f, 0.905f), Vector2.zero, new Vector2(closeSz, closeSz),
                    TinyAlchemistPalette.CrimsonGem, TinyAlchemistPalette.InkPlum, 3, 18);
            TinyUIFactory.AddButtonWithJuice(closeBtn.gameObject, () =>
            {
                ProceduralAudioService.Instance?.Play("click");
                onClose?.Invoke();
            });
            if (closeSp == null) TinyUIFactory.CreateLabel(closeBtn, "X", "X", p ? 24 : 18, Color.white, TextAnchor.MiddleCenter);

            TinyUIFactory.CreateLabel(_settingsFrame, "HowToPlay",
                LocalizationService.Get("modal.settings_guide",
                    "QUICK ALCHEMIST GUIDE:\n" +
                    "1. Tap any 2 ingredients in the wooden bowls.\n" +
                    "2. Tap the Cauldron to start brewing.\n" +
                    "3. Strike 3 times on the pink Sparkle tiles!\n" +
                    "4. Visit Shop to serve visitors & Studio to upgrade!"),
                p ? 18 : 13, TinyAlchemistPalette.TextDarkInk, TextAnchor.MiddleLeft,
                new Vector2(0.5f, p ? 0.65f : 0.60f), new Vector2(0.5f, p ? 0.65f : 0.60f),
                Vector2.zero, p ? new Vector2(560f, 220f) : new Vector2(490f, 130f));

            Vector2 btnSz = p ? new Vector2(276f, 62f) : new Vector2(210f, 40f);
            int btnFs = p ? 17 : 13;

            void MakeSettingBtn(string goName, string lbl, Vector2 pos, Vector2 sz, Color col, Action cb)
            {
                Button b = TinyUIFactory.CreateNavButton(_settingsFrame, goName, lbl, pos, sz, col, cb);
                Text t = b.GetComponentInChildren<Text>();
                if (t != null) t.fontSize = btnFs;
            }

            MakeSettingBtn("ToggleAudioBtn", LocalizationService.Get("modal.btn_audio", "SFX & Audio Mute"),
                new Vector2(0.28f, p ? 0.37f : 0.34f), btnSz, TinyAlchemistPalette.PanelVioletDim, () => onToggleAudio?.Invoke());

            MakeSettingBtn("ToggleBgmBtn", LocalizationService.Get("modal.btn_bgm", "Cozy BGM Loop"),
                new Vector2(0.72f, p ? 0.37f : 0.34f), btnSz, new Color(0.42f, 0.54f, 0.88f), () => onToggleBgm?.Invoke());

            MakeSettingBtn("ToggleLangBtn", LocalizationService.Get("modal.btn_lang", "Language (EN / VI)"),
                new Vector2(0.28f, p ? 0.24f : 0.22f), btnSz, new Color(0.28f, 0.62f, 0.74f), () => onToggleLanguage?.Invoke());

            MakeSettingBtn("ToggleFpsBtn", LocalizationService.Get("modal.btn_fps", "Toggle FPS Badge"),
                new Vector2(0.72f, p ? 0.24f : 0.22f), btnSz, TinyAlchemistPalette.EmeraldSuccess, () => onToggleFps?.Invoke());

            MakeSettingBtn("ResetSaveBtn", LocalizationService.Get("modal.btn_reset", "Start Fresh Save (Day 1)"),
                new Vector2(0.50f, p ? 0.11f : 0.10f), p ? new Vector2(360f, 62f) : new Vector2(260f, 40f),
                TinyAlchemistPalette.CrimsonGem, () => onResetSave?.Invoke());

            _settingsModal.SetActive(false);
        }

        public void SetActive(bool active)
        {
            if (_settingsModal == null) return;
            _settingsModal.SetActive(active);
            if (active && _settingsFrame != null)
            {
                TinyTween.PopInModal(_settingsFrame);
            }
        }
    }
}
