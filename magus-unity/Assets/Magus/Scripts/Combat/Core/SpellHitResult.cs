namespace magus.combat
{
    /// <summary>Everything a spell hit does, for the game to apply. Nothing here has happened yet.</summary>
    public struct SpellHitResult
    {
        /// <summary>Damage to the target from the hit itself, after guard, Stagger and Empowered.</summary>
        public float Damage;

        public bool IsCounter;
        public bool IsPerfect;
        /// <summary>The intent the counter made fail, or None.</summary>
        public IntentKind CounteredIntent;

        public bool IsRupture;
        /// <summary>The status the Rupture consumed.</summary>
        public Element RupturedStatus;
        public float RuptureDamage;
        public float RuptureSplashDamage;
        public float RuptureSplashRadius;

        /// <summary>Seconds of Stagger to apply (ordinary enemies). Zero for none.</summary>
        public float StaggerSeconds;
        /// <summary>Poise pips to remove (elites and bosses).</summary>
        public int PoiseDamage;

        public bool AppliesStatus;
        public Element StatusApplied;

        /// <summary>Resonance this hit would give; claim it through the cast's CastRecord.</summary>
        public int CounterResonance;
        public int RuptureResonance;

        /// <summary>Whether the spell's cooldown should be refunded; claim it through the CastRecord.</summary>
        public bool RefundsCooldown;
    }
}
