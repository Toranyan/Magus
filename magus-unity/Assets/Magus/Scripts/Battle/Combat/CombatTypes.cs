using magus.combat;

namespace magus.battle
{
    /// <summary>Conversions between the battle enums that assets serialize and the rules core's.
    /// Their values match one for one (Element, SpellKind).</summary>
    public static class CombatTypes
    {
        public static Element ToCore(this ElementType element) => (Element)(int)element;

        public static ElementType ToBattle(this Element element) => (ElementType)(int)element;

        public static SpellKind ToCore(this StrategicCategory category) => (SpellKind)(int)category;

        public static ModifierTag ToTag(this ElementType element)
        {
            switch (element)
            {
                case ElementType.Fire: return ModifierTag.Fire;
                case ElementType.Water: return ModifierTag.Water;
                case ElementType.Wind: return ModifierTag.Wind;
                case ElementType.Earth: return ModifierTag.Earth;
                case ElementType.Light: return ModifierTag.Light;
                default: return ModifierTag.Dark;
            }
        }

        public static ModifierTag ToTag(this StrategicCategory category)
        {
            switch (category)
            {
                case StrategicCategory.Offense: return ModifierTag.Offense;
                case StrategicCategory.Defense: return ModifierTag.Defense;
                default: return ModifierTag.Support;
            }
        }
    }
}
