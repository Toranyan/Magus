namespace magus.combat
{
    /// <summary>The enemy a spell reaches, at the moment it reaches it.</summary>
    public struct TargetState
    {
        public Element Element;
        public IntentKind Intent;
        public IntentPhase Phase;
        public bool IsStaggered;
        /// <summary>The elemental statuses it carries.</summary>
        public ElementSet Statuses;
        /// <summary>Elites and bosses: counters and Ruptures take Poise instead of Staggering.</summary>
        public bool HasPoise;

        public bool IsGuarding => Intent == IntentKind.Guard && Phase == IntentPhase.Active;
    }
}
