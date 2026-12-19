namespace magus.combat
{
    /// <summary>
    /// The combat numbers the spec marks tunable. The core holds no values of its own:
    /// the game fills this from CombatTuningAsset, tests from their own fixture.
    /// </summary>
    public sealed class CombatTuning
    {
        public float StaggerSeconds;              // a counter or Rupture on an ordinary enemy
        public float PerfectStaggerSeconds;       // a Perfect counter
        public float PoiseStaggerSeconds;         // an elite or boss whose Poise reaches zero
        public float StaggerDamageMultiplier;     // damage taken while Staggered
        public float GuardDamageMultiplier;       // damage taken while Guarding (0.2 = 80% less)
        public int CounterResonance;
        public int PerfectCounterResonance;
        public int RuptureResonance;
        public int ResonanceMax;
        public float RuptureDamage;               // to the ruptured target
        public float RuptureSplashDamage;         // to other enemies near it
        public float RuptureSplashRadius;
        public float EmpoweredDamageMultiplier;
        public float EmpoweredAreaMultiplier;
        public float EmpoweredDurationMultiplier;
    }
}
