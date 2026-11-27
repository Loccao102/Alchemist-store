using System;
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
    /// Responsive Royal Crown Quest Objectives modal:
    /// 1x4 stacked large mobile cards in Portrait (688x960) | 2x2 grid in Landscape (910x520).
    /// </summary>
    public sealed class CrownQuestModalLayout
    {
        public GameObject ModalRoot { get; private set; }
        public RectTransform FrameRect { get; private set; }
        public bool IsOpen => ModalRoot != null && ModalRoot.activeSelf;

        private RectTransform _cardsContainer;
        private Action<string> _onClaimObjective;

        public void Build(RectTransform parent, Action<string> onClaimObjective)
        {
            _onClaimObjective = onClaimObjective;
            bool p = ResponsiveLayout.IsPortrait;

            ModalRoot = TinyUIFactory.CreatePanel(parent, "CrownQuestModalOverlay", Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero, new Color(0.10f, 0.04f, 0.18f, 0.82f), Color.clear, 0).gameObject;

            Vector2 frameSize = p ? new Vector2(688f, 956f) : new Vector2(910f, 520f);
            Sprite modalFrameSp = ProceduralArtService.GetUiFrameSprite("frame_modal_ornate");
            FrameRect = modalFrameSp != null
                ? TinyUIFactory.CreateSpritePanel(ModalRoot.transform, "OrnateQuestFrame",
                    new Vector2(0.5f, 0.49f), new Vector2(0.5f, 0.49f), Vector2.zero, frameSize, modalFrameSp, sliced: true)
                : TinyUIFactory.CreatePanel(ModalRoot.transform, "OrnateQuestFrame",
                    new Vector2(0.5f, 0.49f), new Vector2(0.5f, 0.49f), Vector2.zero, frameSize,
                    TinyAlchemistPalette.PanelLavender, TinyAlchemistPalette.WoodPeachMid, 6, 26);

            TinyUIFactory.CreateImage(FrameRect, "TopCrownCrest", new Vector2(0.5f, 0.99f),
                p ? new Vector2(174f, 128f) : new Vector2(158f, 118f),
                ProceduralArtService.GetCrownBadgeSprite());

            Sprite closeSp = ProceduralArtService.GetUiIconSprite("ui_close_x");
            float closeSz = p ? 56f : 48f;
            RectTransform closeBtn = closeSp != null
                ? TinyUIFactory.CreateSpritePanel(FrameRect, "CloseModalBtn", new Vector2(0.955f, 0.955f), new Vector2(0.955f, 0.955f),
                    Vector2.zero, new Vector2(closeSz, closeSz), closeSp)
                : TinyUIFactory.CreatePanel(FrameRect, "CloseModalBtn", new Vector2(0.955f, 0.955f), new Vector2(0.955f, 0.955f),
                    Vector2.zero, new Vector2(closeSz, closeSz), TinyAlchemistPalette.CrimsonGem, TinyAlchemistPalette.InkPlum, 4, 22);
            TinyUIFactory.AddButtonWithJuice(closeBtn.gameObject, () =>
            {
                ProceduralAudioService.Instance?.Play("click");
                SetActive(false);
            });
            if (closeSp == null)
            {
                TinyUIFactory.CreateLabel(closeBtn, "X", "X", p ? 26 : 22, Color.white, TextAnchor.MiddleCenter);
            }

            _cardsContainer = TinyUIFactory.CreatePanel(FrameRect, "QuestCards2x2Grid",
                new Vector2(0.5f, 0.47f), new Vector2(0.5f, 0.47f),
                Vector2.zero, p ? new Vector2(616f, 770f) : new Vector2(800f, 360f),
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

        public void Refresh(GameSessionManager session)
        {
            if (_cardsContainer == null || session?.State?.activeObjectives == null) return;
            TinyUIFactory.ClearChildren(_cardsContainer);
            bool p = ResponsiveLayout.IsPortrait;

            Vector2[] cardPositions = p
                ? new[]
                {
                    new Vector2(0.50f, 0.87f),
                    new Vector2(0.50f, 0.65f),
                    new Vector2(0.50f, 0.43f),
                    new Vector2(0.50f, 0.21f)
                }
                : new[]
                {
                    new Vector2(0.25f, 0.74f),
                    new Vector2(0.75f, 0.74f),
                    new Vector2(0.25f, 0.26f),
                    new Vector2(0.75f, 0.26f)
                };

            Vector2 cardSize = p ? new Vector2(604f, 152f) : new Vector2(382f, 154f);
            Sprite cardFrameSp = ProceduralArtService.GetUiFrameSprite("frame_parchment_card");

            for (int i = 0; i < Mathf.Min(4, session.State.activeObjectives.Count); i++)
            {
                ObjectiveRuntimeState rt = session.State.activeObjectives[i];
                ObjectiveDef def = GameContentDatabase.Objectives.FirstOrDefault(o => o.id == rt.objectiveId);
                if (def == null) continue;

                RectTransform card = cardFrameSp != null
                    ? TinyUIFactory.CreateSpritePanel(_cardsContainer, $"QuestCard_{i}", cardPositions[i], cardPositions[i],
                        Vector2.zero, cardSize, cardFrameSp, sliced: true)
                    : TinyUIFactory.CreatePanel(_cardsContainer, $"QuestCard_{i}", cardPositions[i], cardPositions[i],
                        Vector2.zero, cardSize, TinyAlchemistPalette.ParchmentCream, TinyAlchemistPalette.InkPlum, 4, 16);

                RectTransform iconBox = TinyUIFactory.CreatePanel(card, "IconBox", new Vector2(p ? 0.13f : 0.165f, 0.50f), new Vector2(p ? 0.13f : 0.165f, 0.50f),
                    Vector2.zero, p ? new Vector2(98f, 102f) : new Vector2(88f, 96f),
                    new Color(0.94f, 0.90f, 0.97f), TinyAlchemistPalette.PanelLavender, 3, 12);

                Sprite questIcon = ResolveQuestIconSprite(def.iconStyle);
                TinyUIFactory.CreateImage(iconBox, "QuestIconImg", new Vector2(0.5f, 0.5f), p ? new Vector2(80f, 80f) : new Vector2(72f, 72f), questIcon);

                TinyUIFactory.CreateLabelAt(card, "QuestTitle", $"{def.title}\n({rt.currentValue}/{def.targetValue})",
                    p ? 18 : 14, TinyAlchemistPalette.TextDarkInk, TextAnchor.MiddleCenter,
                    new Vector2(p ? 0.50f : 0.58f, 0.67f), new Vector2(p ? 330f : 242f, p ? 62f : 54f));

                RectTransform progTrack = TinyUIFactory.CreatePanel(card, "ProgTrack", new Vector2(p ? 0.50f : 0.53f, 0.24f), new Vector2(p ? 0.50f : 0.53f, 0.24f),
                    Vector2.zero, new Vector2(p ? 300f : 192f, p ? 26f : 22f),
                    new Color(0.92f, 0.85f, 0.96f), TinyAlchemistPalette.InkPlum, 2, 10);

                float fillRatio = Mathf.Clamp01((float)rt.currentValue / Mathf.Max(1, def.targetValue));
                if (fillRatio > 0.01f)
                {
                    TinyUIFactory.CreatePanel(progTrack, "ProgFill", new Vector2(0f, 0f), new Vector2(fillRatio, 1f),
                        Vector2.zero, Vector2.zero, TinyAlchemistPalette.PanelLavender, Color.clear, 0, 8);
                }

                RectTransform rewardBox = TinyUIFactory.CreatePanel(card, "RewardBox", new Vector2(0.875f, 0.50f), new Vector2(0.875f, 0.50f),
                    Vector2.zero, p ? new Vector2(104f, 82f) : new Vector2(66f, 56f),
                    rt.isCompleted ? TinyAlchemistPalette.EmeraldSuccess : new Color(0.95f, 0.90f, 0.98f),
                    TinyAlchemistPalette.InkPlum, 3, 12);

                if (rt.isCompleted)
                {
                    TinyUIFactory.CreateLabel(rewardBox, "RewardTxt", "CLAIM!", p ? 17 : 12, Color.white, TextAnchor.MiddleCenter);
                }
                else
                {
                    TinyUIFactory.CreateImage(rewardBox, "RewardIcon", new Vector2(0.5f, 0.68f), p ? new Vector2(34f, 34f) : new Vector2(26f, 26f),
                        ProceduralArtService.GetUiIconSprite(def.rewardGold > 0 ? "ui_coin" : "ui_star_ribbon"));
                    TinyUIFactory.CreateLabelAt(rewardBox, "RewardTxt",
                        def.rewardGold > 0 ? $"+{def.rewardGold}g" : $"+{def.rewardRep} Rep",
                        p ? 14 : 10, TinyAlchemistPalette.TextDarkInk, TextAnchor.MiddleCenter,
                        new Vector2(0.5f, 0.22f), new Vector2(p ? 96f : 60f, 22f));
                }

                if (rt.isCompleted)
                {
                    string capturedId = def.id;
                    TinyUIFactory.AddButtonWithJuice(card.gameObject, () => _onClaimObjective?.Invoke(capturedId));
                }
            }

            // Bottom Crown Milestone Progress Bar
            int milestoneProg = session.State.totalQuestsClaimed % 4;
            float milestoneFill = Mathf.Clamp01(milestoneProg / 4f);
            RectTransform bottomTrack = TinyUIFactory.CreatePanel(_cardsContainer, "CrownMilestoneTrack",
                new Vector2(0.5f, 0.035f), new Vector2(0.5f, 0.035f),
                Vector2.zero, p ? new Vector2(596f, 38f) : new Vector2(680f, 24f),
                TinyAlchemistPalette.ParchmentCream, TinyAlchemistPalette.InkPlum, 2, 12);
            if (milestoneFill > 0.01f)
            {
                TinyUIFactory.CreatePanel(bottomTrack, "MilestoneFill", new Vector2(0f, 0f), new Vector2(milestoneFill, 1f),
                    Vector2.zero, Vector2.zero, TinyAlchemistPalette.GoldCoin, Color.clear, 0, 8);
            }
            TinyUIFactory.CreateLabel(bottomTrack, "MilestoneLbl",
                $"Royal Milestone Chest: {milestoneProg}/4 (+100g, +20 Rep, +1 RP)",
                p ? 15 : 11, TinyAlchemistPalette.TextDarkInk, TextAnchor.MiddleCenter);
        }

        private static Sprite ResolveQuestIconSprite(string iconStyle)
        {
            return iconStyle switch
            {
                "familiar" => ProceduralArtService.GetSleepingCatFamiliarSprite(),
                "paladin" => ProceduralArtService.GetStudioSprite("cust_v2_cat_knight"),
                "hex" => ProceduralArtService.GetStudioSprite("cust_v2_raccoon_thief"),
                "gold" => ProceduralArtService.GetUiIconSprite("ui_coin"),
                "book" => ProceduralArtService.GetOpenGrimoireSprite(),
                "upgrade" => ProceduralArtService.GetUiIconSprite("ui_nav_upgrades"),
                _ => ProceduralArtService.GetStudioSprite("potion_base_tall") ?? ProceduralArtService.GetCrownBadgeSprite()
            };
        }
    }
}
