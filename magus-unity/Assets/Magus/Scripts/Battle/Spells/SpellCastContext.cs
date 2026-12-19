using UnityEngine;
using magus.combat;

namespace magus.battle
{
    public class SpellCastContext
    {
        public SpellInfo Info;

        public IBattleEntity Caster;
        public IBattleEntity Target;    // null if untargeted

        public Vector3 CastPosition;
        public Vector3 TargetPosition;

        // Info.CastTime resolved through the caster's Modifiers at the moment
        // TryCast committed to this cast. UnitSpellInstance.CastAsync waits this long
        // (if > 0) before invoking the executor - executors themselves always run
        // post-cast-time and don't need to read this.
        public float ResolvedCastTime;

        /// <summary>The spell slot this cast came from; set by UnitSpellInstance.TryCast so a
        /// counter can refund it.</summary>
        public UnitSpellInstance Instance;
        /// <summary>A prepared spell (Q/E/R); false for the Mote, which never counters or ruptures.</summary>
        public bool IsPrepared;
        /// <summary>Cast with full Resonance (SPEC.md, Resonance and Empowered spells).</summary>
        public bool IsEmpowered;
        /// <summary>One per cast: refunds and Resonance are paid once per cast.</summary>
        public CastRecord Cast;
    }
}
