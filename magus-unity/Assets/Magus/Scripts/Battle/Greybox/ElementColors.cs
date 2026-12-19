using UnityEngine;

namespace magus.battle
{
    /// <summary>The element colors (SPEC.md, Spell kinds and enemy intents: colors are elements,
    /// never kinds), as in Docs/Mockups/hud.html.</summary>
    public static class ElementColors
    {
        public static Color Of(ElementType element)
        {
            switch (element)
            {
                case ElementType.Fire: return new Color32(0xFF, 0x7A, 0x2E, 0xFF);
                case ElementType.Water: return new Color32(0x3A, 0xA8, 0xFF, 0xFF);
                case ElementType.Wind: return new Color32(0x5E, 0xE6, 0xA0, 0xFF);
                case ElementType.Earth: return new Color32(0xD6, 0x9A, 0x52, 0xFF);
                case ElementType.Light: return new Color32(0xFF, 0xE3, 0x6E, 0xFF);
                default: return new Color32(0x9C, 0x6B, 0xFF, 0xFF);
            }
        }
    }
}
