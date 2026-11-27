using UnityEngine;

namespace TinyAlchemist.UI.Layouts
{
    /// <summary>
    /// High-level V2 application flow separating the Outside Home Lobby / Meta-Prep
    /// from the focused Active Day Shift gameplay loop.
    /// </summary>
    public enum AppFlowState
    {
        MainMenuLobby = 0,
        ActiveShift = 1
    }

    /// <summary>
    /// Clean 2-screen active shift navigation inside the shop:
    /// - Counter: Shop Visitors, Pinned Requests, 'Brew This Order' shortcut & Brewed Potion Shelf
    /// - Brewing: Pinned Order Reminder, Formula Banner, Arcane Timing Bar, Cauldron & 3-Bowl Ingredient Tray
    /// </summary>
    public enum ShiftScreen
    {
        Counter = 0,
        Brewing = 1
    }

    /// <summary>
    /// Shared responsive screen & typography helper supporting both Portrait Mobile (720x1280, Match Width)
    /// and Landscape Desktop (1280x720, Match Height) with larger mobile-legible font scaling.
    /// </summary>
    public static class ResponsiveLayout
    {
        public static bool IsPortrait { get; private set; }
        public static bool? ForcedPortraitForTest { get; set; }

        public static Vector2 ReferenceResolution => IsPortrait ? new Vector2(720f, 1280f) : new Vector2(1280f, 720f);
        public static float MatchWidthOrHeight => IsPortrait ? 0f : 1f;

        public static void RefreshOrientation()
        {
            if (ForcedPortraitForTest.HasValue)
            {
                IsPortrait = ForcedPortraitForTest.Value;
                return;
            }
            IsPortrait = Screen.width < Screen.height;
        }

        public static int Fs(int landscapeSize, int portraitSize) => IsPortrait ? portraitSize : landscapeSize;
        public static float Val(float landscapeVal, float portraitVal) => IsPortrait ? portraitVal : landscapeVal;
        public static Vector2 Vec(float lx, float ly, float px, float py) => IsPortrait ? new Vector2(px, py) : new Vector2(lx, ly);
    }
}
