namespace magus.combat
{
    /// <summary>
    /// Which spell kind beats which intent: shield blocks sword, spiral unwinds shield,
    /// sword cuts spiral (SPEC.md, Spell kinds and enemy intents).
    /// </summary>
    public static class CounterRules
    {
        public static bool Beats(SpellKind kind, IntentKind intent)
        {
            return intent != IntentKind.None && BeatenBy(intent) == kind;
        }

        /// <summary>The kind that counters an intent. Undefined for None.</summary>
        public static SpellKind BeatenBy(IntentKind intent)
        {
            switch (intent)
            {
                case IntentKind.Attack: return SpellKind.Defense;
                case IntentKind.Guard: return SpellKind.Support;
                default: return SpellKind.Offense;
            }
        }

        /// <summary>
        /// Whether an intent in this phase can be countered by a spell hitting the enemy.
        /// Guards and Channels can be, in windup and active. Attacks never are this way: they
        /// are countered by a ward when they reach the player (WardJudge).
        /// </summary>
        public static bool CounterableByHit(IntentKind intent, IntentPhase phase)
        {
            if (intent != IntentKind.Guard && intent != IntentKind.Channel)
            {
                return false;
            }
            return phase == IntentPhase.Windup || phase == IntentPhase.Active;
        }

        /// <summary>A counter is Perfect when the spell's element opposes the enemy's, or the
        /// spell was Empowered.</summary>
        public static bool IsPerfect(Element spellElement, Element enemyElement, bool empowered)
        {
            return empowered || Elements.Opposes(spellElement, enemyElement);
        }
    }
}
