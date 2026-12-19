namespace magus.combat
{
    /// <summary>A hit reaching the player while a ward may be up.</summary>
    public struct WardedHit
    {
        public bool WardActive;
        public Element WardElement;
        public bool WardEmpowered;
        /// <summary>True if the hit came from an enemy's Attack intent (only those are countered).</summary>
        public bool FromAttackIntent;
        public Element AttackerElement;
        public bool AttackerHasPoise;
    }

    public struct WardResult
    {
        public bool Negated;
        public bool IsCounter;
        public bool IsPerfect;
        public float StaggerSeconds;
        public int PoiseDamage;
        public int CounterResonance;
        public bool RefundsCooldown;
    }

    /// <summary>
    /// A ward negates every hit while it's up, and counters only hits from an Attack intent
    /// (SPEC.md, Intents).
    /// </summary>
    public static class WardJudge
    {
        public static WardResult Judge(WardedHit hit, CombatTuning tuning)
        {
            var result = new WardResult();
            if (!hit.WardActive)
            {
                return result;
            }

            result.Negated = true;
            if (!hit.FromAttackIntent)
            {
                return result;
            }

            result.IsCounter = true;
            result.IsPerfect = CounterRules.IsPerfect(hit.WardElement, hit.AttackerElement, hit.WardEmpowered);
            result.CounterResonance = result.IsPerfect ? tuning.PerfectCounterResonance : tuning.CounterResonance;
            result.RefundsCooldown = true;
            if (hit.AttackerHasPoise)
            {
                result.PoiseDamage = result.IsPerfect ? 2 : 1;
            }
            else
            {
                result.StaggerSeconds = result.IsPerfect ? tuning.PerfectStaggerSeconds : tuning.StaggerSeconds;
            }
            return result;
        }
    }
}
