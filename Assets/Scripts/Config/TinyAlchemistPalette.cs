using UnityEngine;

namespace TinyAlchemist.Config
{
    /// <summary>
    /// Single source of truth for Tiny Alchemist's "Twilight Cozy Apothecary" Art Bible palette
    /// (aligned with Reference Art 1 & 2 and Unity craft-game-floors Art Direction floor).
    /// </summary>
    public static class TinyAlchemistPalette
    {
        // --- Ink & Structural Outlines (Never pure harsh #000000) ---
        public static readonly Color InkPlum        = Hex("#2B112E"); // Primary thick hand-drawn outline
        public static readonly Color InkMuted       = Hex("#4A2B56"); // Secondary soft sketch outline
        public static readonly Color ShadowTwilight = Hex("#24153D"); // Deep ambient shadow bounce

        // --- Backgrounds & Environment ---
        public static readonly Color WallDeep       = Hex("#463570"); // Twilight apothecary wall
        public static readonly Color WallMid        = Hex("#5E4892"); // Lit plaster & shelves
        public static readonly Color TableclothBase = Hex("#7363BA"); // Celestial workbench cloth
        public static readonly Color TableclothStar = Hex("#9888D6"); // Moon & star cloth motif

        // --- Warm Wood & Storybook Frames ---
        public static readonly Color WoodGoldLight  = Hex("#F2B87E"); // Lit bevel on peach-wood frames
        public static readonly Color WoodPeachMid   = Hex("#DF9A62"); // Signature warm frame body
        public static readonly Color WoodChestnut   = Hex("#8C4B38"); // Recessed wood trim & shelves
        public static readonly Color WoodDark       = Hex("#5A2C27"); // Cauldron table base & shadow

        // --- UI Panels & Cards ---
        public static readonly Color PanelLavender  = Hex("#9A82DE"); // Ornate modal fill (Ref 1)
        public static readonly Color PanelVioletDim = Hex("#6E54B3"); // Modal recessed strip / shadow
        public static readonly Color ParchmentCream = Hex("#FFF9EC"); // Quest card / formula banner fill
        public static readonly Color ParchmentShade = Hex("#EFE2CB"); // Card subtle bottom gradient

        // --- Magical Accents & Gameplay Feedback ---
        public static readonly Color PotionMagenta  = Hex("#FF4E9B"); // Cauldron liquid & sparkle highlight
        public static readonly Color PotionGlowPink = Hex("#FFA8D5"); // Bubbling potion sheen
        public static readonly Color GoldCoin       = Hex("#FFD24D"); // Gold currency, crown, stars
        public static readonly Color GoldDeep       = Hex("#D98E24"); // Gold rim shadow
        public static readonly Color EmeraldSuccess = Hex("#52CC7A"); // Ready / Claim / Growth feedback
        public static readonly Color CrimsonGem     = Hex("#C93658"); // Close button / modal jewel / alert
        public static readonly Color ArcaneCyan     = Hex("#8CF0FF"); // Transmutation rune & moon glow

        // --- Typography ---
        public static readonly Color TextDarkInk    = Hex("#361942"); // Primary dark text on parchment
        public static readonly Color TextSoftInk    = Hex("#684878"); // Secondary muted description text
        public static readonly Color TextCreamLight = Hex("#FFF7E6"); // Crisp light text on twilight panels

        public static Color Hex(string html)
        {
            if (ColorUtility.TryParseHtmlString(html, out Color c))
                return c;
            return Color.magenta;
        }
    }
}
