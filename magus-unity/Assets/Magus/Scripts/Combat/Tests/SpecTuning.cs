namespace magus.combat
{
    /// <summary>The spec's numbers, for tests. The game reads them from CombatTuningAsset.</summary>
    public static class SpecTuning
    {
        public static CombatTuning Create()
        {
            return new CombatTuning
            {
                StaggerSeconds = 1.5f,
                PerfectStaggerSeconds = 3f,
                PoiseStaggerSeconds = 4f,
                StaggerDamageMultiplier = 1.5f,
                GuardDamageMultiplier = 0.2f,
                CounterResonance = 1,
                PerfectCounterResonance = 2,
                RuptureResonance = 1,
                ResonanceMax = 3,
                RuptureDamage = 20f,
                RuptureSplashDamage = 10f,
                RuptureSplashRadius = 3f,
                EmpoweredDamageMultiplier = 2f,
                EmpoweredAreaMultiplier = 1.5f,
                EmpoweredDurationMultiplier = 2f,
            };
        }
    }
}
