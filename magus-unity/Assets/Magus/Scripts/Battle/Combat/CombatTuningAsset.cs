using UnityEngine;
using magus.combat;

namespace magus.battle
{
    /// <summary>
    /// The combat numbers the spec marks tunable (SPEC.md: Counter, Rupture, Resonance, Dodge,
    /// Feel). Defaults are the spec's values. One lives in Data/Combat/; CombatFeedback hands it
    /// to CombatSettings.
    /// </summary>
    [CreateAssetMenu(fileName = "combat_tuning", menuName = "Magus/Combat Tuning")]
    public class CombatTuningAsset : ScriptableObject
    {
        [Header("Counter and Stagger")]
        public float StaggerSeconds = 1.5f;
        public float PerfectStaggerSeconds = 3f;
        public float PoiseStaggerSeconds = 4f;
        public float StaggerDamageMultiplier = 1.5f;
        public float GuardDamageMultiplier = 0.2f;

        [Header("Resonance")]
        public int CounterResonance = 1;
        public int PerfectCounterResonance = 2;
        public int RuptureResonance = 1;
        public int ResonanceMax = 3;

        [Header("Rupture")]
        public float RuptureDamage = 20f;
        public float RuptureSplashDamage = 10f;
        public float RuptureSplashRadius = 3f;

        [Header("Empowered")]
        public float EmpoweredDamageMultiplier = 2f;
        public float EmpoweredAreaMultiplier = 1.5f;
        public float EmpoweredDurationMultiplier = 2f;

        [Header("Statuses, by element (Fire, Water, Wind, Earth, Light, Dark)")]
        public string[] ElementStatusIds = { "status_burning", "status_wet", "status_swept", "status_rooted", "", "" };

        [Header("Dodge")]
        public float DodgeDistance = 4f;
        public float DodgeDuration = 0.2f;
        public float DodgeInvulnerableSeconds = 0.25f;
        public float DodgeCooldown = 1.2f;

        [Header("Feel")]
        public float CounterHitStop = 0.08f;
        public float RuptureHitStop = 0.05f;
        public float CounterShake = 0.15f;
        public float RuptureShake = 0.1f;
        public float ShakeSeconds = 0.2f;

        public string StatusIdFor(ElementType element)
        {
            int i = (int)element;
            return ElementStatusIds != null && i < ElementStatusIds.Length ? ElementStatusIds[i] : null;
        }

        public CombatTuning ToTuning()
        {
            return new CombatTuning
            {
                StaggerSeconds = StaggerSeconds,
                PerfectStaggerSeconds = PerfectStaggerSeconds,
                PoiseStaggerSeconds = PoiseStaggerSeconds,
                StaggerDamageMultiplier = StaggerDamageMultiplier,
                GuardDamageMultiplier = GuardDamageMultiplier,
                CounterResonance = CounterResonance,
                PerfectCounterResonance = PerfectCounterResonance,
                RuptureResonance = RuptureResonance,
                ResonanceMax = ResonanceMax,
                RuptureDamage = RuptureDamage,
                RuptureSplashDamage = RuptureSplashDamage,
                RuptureSplashRadius = RuptureSplashRadius,
                EmpoweredDamageMultiplier = EmpoweredDamageMultiplier,
                EmpoweredAreaMultiplier = EmpoweredAreaMultiplier,
                EmpoweredDurationMultiplier = EmpoweredDurationMultiplier,
            };
        }
    }
}
