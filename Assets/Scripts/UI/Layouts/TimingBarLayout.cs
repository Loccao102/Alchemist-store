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
    /// V3 Polished Arcane Timing Gauge (Screen 2: Brewing Lab):
    /// - Cleanly inset 9-slot track inside frame_timing_bar (zero bottom overflow!)
    /// - High-visibility crystal pointer riding neatly along the track bottom
    /// - Left bubbling flask cleanly aligned with the bar
    /// - Prompt pill positioned cleanly ABOVE the gold top crest + 3 live Strike Crystal Pips (○ ○ ○)
    /// </summary>
    public sealed class TimingBarLayout
    {
        public RectTransform Root { get; private set; }

        private RectTransform _timingTrackRect;
        private RectTransform _timingNeedleRect;
        private readonly Image[] _timingSlotImages = new Image[CraftingSystem.TotalTimingSlots];
        private readonly Image[] _strikePipImages = new Image[3];
        private Text _brewPromptText;

        public void Build(RectTransform parent, Action onBarClicked)
        {
            bool p = ResponsiveLayout.IsPortrait;
            Vector2 barAnchor = p ? new Vector2(0.50f, 0.620f) : new Vector2(0.50f, 0.635f);
            Vector2 barSize = p ? new Vector2(664f, 110f) : new Vector2(548f, 94f);

            Sprite barFrameSp = ProceduralArtService.GetUiFrameSprite("frame_timing_bar");
            Root = barFrameSp != null
                ? TinyUIFactory.CreateSpritePanel(parent, "ArcaneTimingBarContainer", barAnchor, barAnchor, Vector2.zero, barSize, barFrameSp, sliced: true)
                : TinyUIFactory.CreatePanel(parent, "ArcaneTimingBarContainer", barAnchor, barAnchor, Vector2.zero, barSize,
                    TinyAlchemistPalette.WoodPeachMid, TinyAlchemistPalette.InkPlum, 4, 18);

            if (onBarClicked != null)
            {
                TinyUIFactory.AddButtonWithJuice(Root.gameObject, onBarClicked);
            }

            // Bubbling Flask cleanly hugging the left rim of the timing bar
            Sprite flaskSp = ProceduralArtService.GetTimingFlaskSprite()
                             ?? ProceduralArtService.GetPotionBottleSprite("round", new Color(0.98f, 0.32f, 0.64f), new Color(1f, 0.78f, 0.92f));
            TinyUIFactory.CreateImage(Root, "LeftBubblingFlask",
                p ? new Vector2(0.03f, 0.96f) : new Vector2(-0.04f, 0.48f),
                p ? new Vector2(72f, 72f) : new Vector2(88f, 88f),
                flaskSp);

            // 9-Slot Track centered cleanly inside the inner recessed parchment window
            Vector2 trackSize = p ? new Vector2(564f, 54f) : new Vector2(456f, 44f);
            float tileSz = p ? 56f : 44f;

            _timingTrackRect = TinyUIFactory.CreatePanel(Root, "TimingSlotsTrack", new Vector2(0.50f, 0.44f), new Vector2(0.50f, 0.44f),
                Vector2.zero, trackSize, Color.clear, Color.clear, 0);

            Sprite tileNormal = ProceduralArtService.GetUiIconSprite("ui_tile_normal");
            Sprite tileSparkle = ProceduralArtService.GetUiIconSprite("ui_tile_sparkle");
            Sprite tileOverheat = ProceduralArtService.GetUiIconSprite("ui_tile_overheat");

            for (int i = 0; i < CraftingSystem.TotalTimingSlots; i++)
            {
                float nx = (i + 0.5f) / CraftingSystem.TotalTimingSlots;
                TimingSlotType st = CraftingSystem.GetSlotType(i);

                Sprite tileSp = st == TimingSlotType.Sparkle ? tileSparkle : (st == TimingSlotType.Overheat ? tileOverheat : tileNormal);
                RectTransform slotRect;
                if (tileSp != null)
                {
                    slotRect = TinyUIFactory.CreateSpritePanel(_timingTrackRect, $"Slot_{i}", new Vector2(nx, 0.5f), new Vector2(nx, 0.5f),
                        Vector2.zero, new Vector2(tileSz, tileSz), tileSp, sliced: false, raycastTarget: false);
                    _timingSlotImages[i] = slotRect.GetComponent<Image>();
                    _timingSlotImages[i].preserveAspect = true;
                    if (st == TimingSlotType.Sparkle && i == CraftingSystem.CenterSparkleSlot)
                    {
                        slotRect.localScale = new Vector3(1.07f, 1.07f, 1f);
                    }
                }
                else
                {
                    Color slotColor = st == TimingSlotType.Sparkle ? TinyAlchemistPalette.PotionMagenta : TinyAlchemistPalette.ParchmentShade;
                    slotRect = TinyUIFactory.CreatePanel(_timingTrackRect, $"Slot_{i}", new Vector2(nx, 0.5f), new Vector2(nx, 0.5f),
                        Vector2.zero, new Vector2(tileSz - 4f, tileSz), slotColor, TinyAlchemistPalette.InkPlum, 2, 8);
                    _timingSlotImages[i] = slotRect.GetComponent<Image>();
                }
            }

            // High-Visibility Sweeping Crystal Needle riding cleanly along bottom edge of track
            Sprite pointerSp = ProceduralArtService.GetTimingPointerSprite();
            Vector2 needleSize = p ? new Vector2(44f, 58f) : new Vector2(36f, 48f);
            if (pointerSp != null)
            {
                _timingNeedleRect = TinyUIFactory.CreateSpritePanel(_timingTrackRect, "CrystalNeedle", new Vector2(0.72f, -0.24f), new Vector2(0.72f, -0.24f),
                    Vector2.zero, needleSize, pointerSp, sliced: false, raycastTarget: false);
                _timingNeedleRect.GetComponent<Image>().preserveAspect = true;
            }
            else
            {
                _timingNeedleRect = TinyUIFactory.CreatePanel(_timingTrackRect, "CrystalNeedle", new Vector2(0.72f, -0.24f), new Vector2(0.72f, -0.24f),
                    Vector2.zero, needleSize, TinyAlchemistPalette.PotionMagenta, TinyAlchemistPalette.InkPlum, 3, 12);
                TinyUIFactory.CreateLabel(_timingNeedleRect, "NeedleArrow", "^", p ? 22 : 18, Color.white, TextAnchor.MiddleCenter);
            }

            // Prompt Pill + 3 Strike Crystal Pips sitting cleanly ABOVE the top gold crest (never overlapping crest or Formula badge!)
            RectTransform promptPill = TinyUIFactory.CreatePanel(Root, "BrewPromptPill",
                new Vector2(0.50f, p ? 1.22f : 1.19f),
                new Vector2(0.50f, p ? 1.22f : 1.19f),
                Vector2.zero, p ? new Vector2(556f, 34f) : new Vector2(468f, 26f),
                new Color(TinyAlchemistPalette.ShadowTwilight.r, TinyAlchemistPalette.ShadowTwilight.g, TinyAlchemistPalette.ShadowTwilight.b, 0.94f),
                TinyAlchemistPalette.PotionGlowPink, 2, 12);

            _brewPromptText = TinyUIFactory.CreateLabel(promptPill, "PromptText",
                LocalizationService.Get("hud.strike_prompt", "Hit the Pink Sparkle Zone 3x when Brewing!"),
                p ? 16 : 13, TinyAlchemistPalette.TextCreamLight, TextAnchor.MiddleLeft,
                new Vector2(0.04f, 0f), new Vector2(0.79f, 1f), Vector2.zero, Vector2.zero);

            // 3 Live Strike Crystal Pips (right side of prompt pill)
            for (int k = 0; k < 3; k++)
            {
                float px = 0.84f + k * 0.055f;
                RectTransform pip = TinyUIFactory.CreateTintablePanel(promptPill, $"StrikePip_{k}",
                    new Vector2(px, 0.50f), new Vector2(px, 0.50f),
                    Vector2.zero, p ? new Vector2(22f, 22f) : new Vector2(18f, 18f),
                    new Color(0.32f, 0.22f, 0.46f), borderThickness: 2, cornerRadius: 9);
                _strikePipImages[k] = pip.GetComponent<Image>();
            }

            UpdateNeedlePosition(0.72f);
            ResetStrikePips();
        }

        public void SetVisible(bool visible)
        {
            if (Root != null) Root.gameObject.SetActive(visible);
        }

        public void ResetStrikePips()
        {
            Color idleColor = new Color(0.32f, 0.22f, 0.46f);
            for (int i = 0; i < _strikePipImages.Length; i++)
            {
                if (_strikePipImages[i] != null) _strikePipImages[i].color = idleColor;
            }
        }

        public void SetStrikePipResult(int strikeZeroBasedIdx, TimingSlotType slotType, bool isBullseye)
        {
            if (strikeZeroBasedIdx < 0 || strikeZeroBasedIdx >= _strikePipImages.Length) return;
            Image pip = _strikePipImages[strikeZeroBasedIdx];
            if (pip == null) return;

            pip.color = isBullseye
                ? TinyAlchemistPalette.GoldCoin
                : (slotType == TimingSlotType.Sparkle
                    ? TinyAlchemistPalette.PotionMagenta
                    : (slotType == TimingSlotType.Overheat ? TinyAlchemistPalette.CrimsonGem : TinyAlchemistPalette.PanelLavender));
            TinyTween.PunchScale(pip.transform, 0.35f, 0.22f);
        }

        public void UpdateNeedlePosition(float normalizedPos)
        {
            if (_timingNeedleRect == null) return;
            _timingNeedleRect.anchorMin = new Vector2(normalizedPos, -0.24f);
            _timingNeedleRect.anchorMax = new Vector2(normalizedPos, -0.24f);
            _timingNeedleRect.anchoredPosition = Vector2.zero;
        }

        public void SetPrompt(string prompt)
        {
            if (_brewPromptText != null) _brewPromptText.text = prompt;
        }

        public void PunchSlot(int slotIndex)
        {
            if (slotIndex >= 0 && slotIndex < _timingSlotImages.Length && _timingSlotImages[slotIndex] != null)
            {
                TinyTween.PunchScale(_timingSlotImages[slotIndex].transform, 0.22f, 0.20f);
            }
        }
    }
}
