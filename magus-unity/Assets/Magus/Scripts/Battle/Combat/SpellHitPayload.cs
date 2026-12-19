using magus.combat;

namespace magus.battle
{
    /// <summary>
    /// One cast of a player's spell, carried on every hit it deals (DamageInfo.Spell) so the
    /// target can judge counters and Ruptures and pay the caster back (refund, Resonance).
    /// </summary>
    public sealed class SpellHitPayload
    {
        public SpellInfo Info;
        public UnitSpellInstance Instance;
        public Unit Caster;
        public CombatUnit CasterCombat;
        /// <summary>False for the Mote.</summary>
        public bool IsPrepared;
        public bool IsEmpowered;
        public CastRecord Cast;

        public static SpellHitPayload From(SpellCastContext context)
        {
            var caster = context.Caster as Unit;
            return new SpellHitPayload
            {
                Info = context.Info,
                Instance = context.Instance,
                Caster = caster,
                CasterCombat = ComponentLookup.Find<CombatUnit>(caster),
                IsPrepared = context.IsPrepared,
                IsEmpowered = context.IsEmpowered,
                Cast = context.Cast ?? new CastRecord(),
            };
        }

        public SpellHit ToHit(float damage)
        {
            return new SpellHit
            {
                Damage = damage,
                Kind = Info.Category.ToCore(),
                Element = Info.Element.ToCore(),
                IsPrepared = IsPrepared,
                IsEmpowered = IsEmpowered,
                AppliesStatus = Info.AppliesStatus,
            };
        }
    }
}
