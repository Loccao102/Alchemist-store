using System;
using System.Collections.Generic;
using UnityEngine;

namespace TinyAlchemist.Services
{
    public enum GameLanguage
    {
        English = 0,
        Vietnamese = 1
    }

    /// <summary>
    /// Lightweight zero-allocation Localization Service supporting English (EN) and Vietnamese (VI).
    /// </summary>
    public static class LocalizationService
    {
        private const string PrefKey = "TinyAlchemist_Lang";
        public static GameLanguage CurrentLanguage { get; private set; } = GameLanguage.Vietnamese;

        public static event Action OnLanguageChanged;

        private static readonly Dictionary<string, (string en, string vi)> Table = new Dictionary<string, (string en, string vi)>
        {
            // HUD & Bottom Navigation (WebGL-safe crisp Roboto-Bold typography paired with real 2D studio icon sprites)
            { "hud.end_day", ("End Day", "Qua Ngày") },
            { "hud.quests", ("Quests", "Nhiệm Vụ") },
            { "hud.contracts", ("Contracts", "Hợp Đồng") },
            { "hud.market", ("Market", "Chợ") },
            { "hud.garden", ("Garden", "Vườn") },
            { "hud.upgrades", ("Upgrades", "Nâng Cấp") },
            { "hud.visitors", ("SHOP VISITORS & REQUESTS", "KHÁCH HÀNG & YÊU CẦU") },
            { "hud.shelf", ("POTION SHELF", "KỆ THUỐC ĐÃ PHA") },
            { "hud.shelf_empty", ("Shelf is empty.\nSelect 2 ingredients from the bowls\nand tap the Cauldron to brew!", "Kệ đang trống.\nHãy chọn 2 nguyên liệu ở tô gỗ\nvà bấm vào Vạc Thuốc để nấu!") },
            { "hud.tap_brew", ("TAP TO BREW", "BẤM ĐỂ NẤU") },
            { "hud.strike_prompt", ("Hit the Pink Sparkle Zone 3x when Brewing!", "Canh kim pha lê trúng ô hồng Sparkle 3 lần!") },
            { "hud.transmute_btn", ("Enchant / Fuse", "Cường Hóa / Hợp Nhất") },
            { "hud.upgrades_btn", ("Upgrades", "Nâng Cấp") },
            { "hud.quick_brew", ("Quick", "Nhanh") },
            { "hud.default_tip", ("Tip: Combine 2 ingredients in the wooden bowls & strike the Pink Sparkle tiles!", "Mẹo: Chọn 2 nguyên liệu ở 3 tô gỗ & canh kim trúng ô hồng Sparkle để nấu thuốc chất lượng cao!") },

            // Tutorial Steps
            { "tut.step1", ("Tutorial (1/3): Tap any 2 ingredients in the 3 wooden bowls on the left!", "Tân thủ (1/3): Hãy chọn 2 nguyên liệu từ 3 tô gỗ bên trái!") },
            { "tut.step2", ("Tutorial (2/3): Tap the Cauldron & strike when the needle enters the pink Sparkle zone!", "Tân thủ (2/3): Bấm vào Vạc Thuốc & canh kim trúng vùng hồng Sparkle!") },
            { "tut.step3", ("Tutorial (3/3): Serve your potion to a Visitor on the right or Claim a Crown Quest!", "Tân thủ (3/3): Giao thuốc cho Khách Hàng bên phải hoặc mở Nhiệm Vụ nhận thưởng!") },
            { "tut.complete", ("Apprentice Tutorial Complete! Bonus: +50 Gold & +1 Research Point!", "Hoàn thành Tân Thủ! Thưởng: +50 Vàng & +1 Điểm Nghiên Cứu!") },

            // Settings & Modals
            { "modal.settings_title", ("STUDIO SETTINGS & HOW TO PLAY", "CÀI ĐẶT & HƯỚNG DẪN CHƠI") },
            { "modal.settings_guide", (
                "QUICK ALCHEMIST GUIDE:\n" +
                "1. Tap any 2 ingredients in the 3 wooden bowls (Herbs, Curios, Crystals).\n" +
                "2. Tap the Cauldron (or Arcane Pad / Spacebar) to start brewing.\n" +
                "3. Strike 3 times when the crystal pointer enters the Pink Sparkle tiles!\n" +
                "4. Serve visitors on the right, pet your Cat Familiar, & claim Royal Quests!",
                "HƯỚNG DẪN CHƠI NHANH:\n" +
                "1. Chọn 2 nguyên liệu trong 3 tô gỗ (Thảo mộc, Dị vật, Tinh thể).\n" +
                "2. Bấm vào Vạc Thuốc (hoặc phím Space) để bắt đầu pha chế.\n" +
                "3. Bấm canh nhịp 3 lần đúng lúc kim pha lê đi qua ô hồng Sparkle!\n" +
                "4. Giao thuốc cho khách bên phải, cưng Mèo & nhận thưởng Nhiệm vụ!") },
            { "modal.btn_audio", ("SFX & Audio Mute", "Bật / Tắt Âm Thanh") },
            { "modal.btn_bgm", ("Cozy BGM Loop", "Bật / Tắt Nhạc Nền") },
            { "modal.btn_lang", ("Language: ENGLISH", "Ngôn ngữ: TIẾNG VIỆT") },
            { "modal.btn_fps", ("Toggle FPS Badge", "Ẩn / Hiện FPS") },
            { "modal.btn_reset", ("Start Fresh Save (Day 1)", "Chơi Lại Từ Đầu (Ngày 1)") },
            { "modal.grimoire_title", ("ROYAL ALCHEMIST GRIMOIRE — DISCOVERABLE RECIPES", "ĐẠI TỪ ĐIỂN GIẢ KIM — CÔNG THỨC THUỐC") },
            { "modal.prev", ("< Prev", "< Trước") },
            { "modal.next", ("Next >", "Sau >") },
            { "modal.collect", ("Collect to Shelf", "Nhận Vào Kệ") },

            // Bottom 4-Tab Screen Dock & Ingredient Bowl Tabs
            { "nav.brew", ("Brew", "Pha Chế") },
            { "nav.counter", ("Shop", "Khách") },
            { "nav.studio", ("Studio", "Xưởng") },
            { "nav.book", ("Grimoire", "Sổ Thuốc") },
            { "bowl.herbs", ("Herbs", "Thảo Mộc") },
            { "bowl.curios", ("Curios", "Dị Vật") },
            { "bowl.crystals", ("Crystals", "Tinh Thể") },
            { "counter.go_brew", ("Go to Brew Lab", "Sang Bàn Pha Chế") },
            { "studio.hub_title", ("ALCHEMIST STUDIO & GUILD HUB", "XƯỞNG GIẢ KIM & HỘI THUẬT SĨ") },

            // Studio Modal Tabs
            { "tab.upgrades", ("Upgrades", "Nâng Cấp") },
            { "tab.guild", ("Guild", "Hội Thuốc") },
            { "tab.market", ("Market", "Chợ") },
            { "tab.garden", ("Garden", "Vườn") },
            { "tab.exp", ("Expeditions", "Thám Hiểm") },
            { "tab.cellar", ("Cellar", "Hầm Ủ") },
            { "tab.friends", ("Friends & Relics", "Bạn Bè") },
            { "tab.map", ("Map", "Bản Đồ") },

            // V2 Outside Lobby, Shift Modes, Pinned Orders & Pause Menu
            { "lobby.title", ("TINY ALCHEMIST", "TIỆM THUỐC GIẢ KIM") },
            { "lobby.subtitle", ("Moonlit Potion Atelier", "Xưởng Pha Chế Dưới Trăng") },
            { "lobby.mode_header", ("SELECT TODAY'S SHIFT MODE", "CHỌN CHẾ ĐỘ CA HÔM NAY") },
            { "lobby.mode_cozy", ("Cozy", "Thư Giãn") },
            { "lobby.mode_normal", ("Normal", "Tiêu Chuẩn") },
            { "lobby.mode_master", ("Master +35%", "Cao Thủ +35%") },
            { "lobby.start_shift", ("OPEN SHOP — START DAY {0}", "MỞ CỬA — BẮT ĐẦU NGÀY {0}") },
            { "lobby.resume_shift", ("RESUME SHIFT — DAY {0}", "TIẾP TỤC CA — NGÀY {0}") },
            { "lobby.prep_title", ("OUTSIDE SHOP & PREPARATION", "KHU VỰC CHUẨN BỊ NGOÀI TIỆM") },
            { "lobby.low_stock_warn", ("Low stock ({0} items) — Visit Market before opening!", "Sắp hết nguyên liệu ({0} món) — Hãy ghé Chợ trước khi mở tiệm!") },
            { "shift.brew_this", ("Brew This >", "Pha Đơn Này >") },
            { "shift.serve_now", ("Serve Now", "Giao Ngay") },
            { "shift.pinned_none", ("Pick a visitor at the Counter or experiment freely!", "Chọn đơn ở Quầy Khách hoặc tự do thử nghiệm công thức!") },
            { "shift.pause_title", ("SHIFT PAUSED", "TẠM DỪNG CA BÁN HÀNG") },
            { "shift.btn_resume", ("Resume Shift", "Tiếp Tục Bán Hàng") },
            { "shift.btn_close_early", ("Close Shop & Summary", "Đóng Cửa & Tổng Kết") },
            { "shift.btn_back_lobby", ("Return to Outside Lobby", "Quay Về Màn Ngoài") },
            { "summary.back_lobby", ("Outside Lobby (Prep)", "Về Màn Ngoài (Chuẩn Bị)") },
            { "summary.next_shift", ("Start Day {0} Now", "Vào Luôn Ngày {0}") },
            { "summary.deliver_now", ("Go Serve Customer", "Sang Quầy Giao Ngay") }
        };

        static LocalizationService()
        {
            int saved = PlayerPrefs.GetInt(PrefKey, (int)GameLanguage.Vietnamese);
            CurrentLanguage = saved == 0 ? GameLanguage.English : GameLanguage.Vietnamese;
        }

        public static void SetLanguage(GameLanguage lang)
        {
            if (CurrentLanguage == lang) return;
            CurrentLanguage = lang;
            PlayerPrefs.SetInt(PrefKey, (int)lang);
            PlayerPrefs.Save();
            OnLanguageChanged?.Invoke();
        }

        public static void ToggleLanguage()
        {
            SetLanguage(CurrentLanguage == GameLanguage.English ? GameLanguage.Vietnamese : GameLanguage.English);
        }

        public static string Get(string key, string fallback = "")
        {
            if (Table.TryGetValue(key, out var pair))
            {
                return CurrentLanguage == GameLanguage.Vietnamese ? pair.vi : pair.en;
            }
            return fallback;
        }
    }
}

