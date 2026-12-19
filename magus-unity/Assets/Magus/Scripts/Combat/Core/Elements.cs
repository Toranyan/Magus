namespace magus.combat
{
    /// <summary>Element opposition: Fire and Water, Wind and Earth, Light and Dark.</summary>
    public static class Elements
    {
        public static Element Opposite(Element element)
        {
            switch (element)
            {
                case Element.Fire: return Element.Water;
                case Element.Water: return Element.Fire;
                case Element.Wind: return Element.Earth;
                case Element.Earth: return Element.Wind;
                case Element.Light: return Element.Dark;
                default: return Element.Light;
            }
        }

        public static bool Opposes(Element a, Element b) => Opposite(a) == b;

        /// <summary>The Rupture's name for an opposed pair (SPEC.md, Rupture).</summary>
        public static string RuptureName(Element element)
        {
            switch (element)
            {
                case Element.Fire:
                case Element.Water:
                    return "Steam";
                case Element.Wind:
                case Element.Earth:
                    return "Shatter";
                default:
                    return "Eclipse";
            }
        }
    }
}
