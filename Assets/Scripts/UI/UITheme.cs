using UnityEngine;

namespace NutCrown.UI
{
    /// <summary>Single source of truth for UI colors and sizes (consistent palette/spacing).</summary>
    public static class UITheme
    {
        public static readonly Vector2 ReferenceResolution = new Vector2(1080f, 1920f);

        // Backgrounds
        public static readonly Color BgTop = new Color(0.33f, 0.14f, 0.58f);
        public static readonly Color BgBottom = new Color(0.05f, 0.06f, 0.20f);
        public static readonly Color Dim = new Color(0.03f, 0.02f, 0.10f, 0.72f);

        // Panels (lavender-blue glossy card)
        public static readonly Color PanelTop = new Color(0.56f, 0.62f, 1.00f);
        public static readonly Color PanelBottom = new Color(0.43f, 0.36f, 0.90f);
        public static readonly Color PanelBorder = new Color(0.78f, 0.80f, 1.00f);
        public static readonly Color PanelDark = new Color(0.16f, 0.12f, 0.36f, 0.92f);
        public static readonly Color Ribbon = new Color(0.66f, 0.30f, 0.96f);

        // Buttons
        public static readonly Color Green = new Color(0.38f, 0.86f, 0.22f);
        public static readonly Color Orange = new Color(1.00f, 0.62f, 0.12f);
        public static readonly Color Yellow = new Color(1.00f, 0.80f, 0.16f);
        public static readonly Color Blue = new Color(0.26f, 0.58f, 1.00f);
        public static readonly Color Purple = new Color(0.58f, 0.34f, 0.95f);
        public static readonly Color Pink = new Color(1.00f, 0.40f, 0.64f);
        public static readonly Color Red = new Color(0.95f, 0.30f, 0.32f);
        public static readonly Color Grey = new Color(0.50f, 0.48f, 0.62f);

        // Text
        public static readonly Color Text = Color.white;
        public static readonly Color TextSoft = new Color(0.86f, 0.86f, 1f);
        public static readonly Color Heading = new Color(1.00f, 0.86f, 0.20f);
        public static readonly Color Outline = new Color(0.22f, 0.08f, 0.40f);
        public static readonly Color Gold = new Color(1.00f, 0.80f, 0.18f);

        // Sizes (reference pixels at 1080x1920)
        public const float FontHuge = 110f;
        public const float FontTitle = 78f;
        public const float FontLarge = 58f;
        public const float FontBody = 44f;
        public const float FontSmall = 34f;
        public const float ButtonHeight = 150f;
        public const float RoundButton = 150f;
        public const float Spacing = 32f;

        public static Color Darken(Color c, float k) => new Color(c.r * k, c.g * k, c.b * k, c.a);
        public static Color Lighten(Color c, float k) => Color.Lerp(c, Color.white, k);
    }
}
