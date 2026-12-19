using UnityEngine;
using magus.battle;

namespace magus.ui
{
    /// <summary>
    /// The HUD's palette and type scale (Docs/Mockups/hud.html, notes). Sizes are canvas units at the
    /// 1920x1080 reference: the main canvas scales with the screen, so their ratios hold at any
    /// resolution. Nothing on the HUD is smaller than <see cref="Smallest"/>.
    /// </summary>
    public static class UiTheme
    {
        public static readonly Vector2 ReferenceResolution = new Vector2(1920f, 1080f);

        // Type scale.
        public const float Word = 52f;          // COUNTER, STEAM (PERFECT is WordBig)
        public const float WordBig = 60f;
        public const float Heading = 28f;       // Room 3 / 7, Aether
        public const float Cooldown = 34f;      // seconds left, in a prepared slot
        public const float Value = 22f;         // HP number
        public const float Key = 20f;           // key caps
        public const float Label = 17f;         // spell names, Fragment name
        public const float Small = 16f;         // intent names, hints
        public const float Smallest = 14f;

        // Palette.
        public static readonly Color Ink = Hex(0x151A2E);
        public static readonly Color InkSoft = Hex(0x262C48);
        public static readonly Color Cream = Hex(0xFFF3DA);
        public static readonly Color Gold = Hex(0xFFC94A);
        public static readonly Color Hp = Hex(0xF0485E);
        public static readonly Color HpChip = Hex(0xFFE2B0);
        public static readonly Color Mote = Hex(0xC9B8FF);
        public static readonly Color CooldownShade = new Color(0f, 0f, 0f, 0.62f);

        public static Color Element(ElementType element) => ElementColors.Of(element);

        public static Color Hex(int rgb, float alpha = 1f)
        {
            return new Color(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f, alpha);
        }
    }
}
