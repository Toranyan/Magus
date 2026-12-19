using System;

namespace magus.combat
{
    /// <summary>
    /// Judges a player's spell reaching an enemy (SPEC.md: Counter, Rupture, Stagger and Poise,
    /// Resonance). Pure: it reads the hit and the target and says what happens.
    /// </summary>
    public static class HitJudge
    {
        public static SpellHitResult Judge(SpellHit hit, TargetState target, CombatTuning tuning)
        {
            if (tuning == null)
            {
                throw new ArgumentNullException(nameof(tuning));
            }

            var result = new SpellHitResult();

            // Counter: the right kind meeting a Guard or Channel in windup or active.
            bool counters = hit.IsPrepared
                && CounterRules.CounterableByHit(target.Intent, target.Phase)
                && CounterRules.Beats(hit.Kind, target.Intent);
            if (counters)
            {
                result.IsCounter = true;
                result.CounteredIntent = target.Intent;
                result.IsPerfect = CounterRules.IsPerfect(hit.Element, target.Element, hit.IsEmpowered);
                result.CounterResonance = result.IsPerfect ? tuning.PerfectCounterResonance : tuning.CounterResonance;
                result.RefundsCooldown = true;
            }

            // Damage. The hit that breaks a guard isn't reduced by it, and Stagger's bonus
            // applies only if the target was already Staggered.
            float damage = hit.Damage;
            if (hit.IsEmpowered)
            {
                damage *= tuning.EmpoweredDamageMultiplier;
            }
            if (target.IsGuarding && !counters)
            {
                damage *= tuning.GuardDamageMultiplier;
            }
            if (target.IsStaggered)
            {
                damage *= tuning.StaggerDamageMultiplier;
            }
            result.Damage = damage;

            // Rupture: the opposing element's status bursts, and this hit applies no status.
            var opposed = Elements.Opposite(hit.Element);
            if (hit.IsPrepared && target.Statuses.Has(opposed))
            {
                result.IsRupture = true;
                result.RupturedStatus = opposed;
                result.RuptureDamage = tuning.RuptureDamage;
                result.RuptureSplashDamage = tuning.RuptureSplashDamage;
                result.RuptureSplashRadius = tuning.RuptureSplashRadius;
                result.RuptureResonance = tuning.RuptureResonance;
            }
            else if (hit.AppliesStatus && hit.Element != target.Element)
            {
                // An enemy ignores its own element's status.
                result.AppliesStatus = true;
                result.StatusApplied = hit.Element;
            }

            // Stagger or Poise.
            if (target.HasPoise)
            {
                int pips = 0;
                if (result.IsCounter)
                {
                    pips += result.IsPerfect ? 2 : 1;
                }
                if (result.IsRupture)
                {
                    pips += 1;
                }
                result.PoiseDamage = pips;
            }
            else
            {
                float stagger = 0f;
                if (result.IsCounter)
                {
                    stagger = result.IsPerfect ? tuning.PerfectStaggerSeconds : tuning.StaggerSeconds;
                }
                if (result.IsRupture)
                {
                    stagger = Math.Max(stagger, tuning.StaggerSeconds);
                }
                result.StaggerSeconds = stagger;
            }

            return result;
        }
    }
}
