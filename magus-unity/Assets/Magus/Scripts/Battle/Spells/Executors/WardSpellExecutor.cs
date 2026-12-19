using UnityEngine;

namespace magus.battle.spells.executors
{
    /// <summary>
    /// A Defense spell's ward around the caster (SPEC.md, Spells: Backdraft, Bubble, Updraft).
    /// Info.Duration is the window, resolved through the caster's Duration modifiers tagged with
    /// the spell's kind and element, doubled when Empowered.
    /// </summary>
    public class WardSpellExecutor : ISpellExecutor
    {
        private static readonly ModifierTag[] Scratch = new ModifierTag[2];

        public void Execute(SpellCastContext context)
        {
            var caster = context.Caster as Unit;
            var ward = ComponentLookup.Find<UnitWard>(caster);
            if (ward == null)
            {
                Debug.LogError($"[WardSpellExecutor] {context.Info.Name}: the caster has no UnitWard.");
                return;
            }
            Scratch[0] = context.Info.Category.ToTag();
            Scratch[1] = context.Info.Element.ToTag();
            float duration = caster.Modifiers.Resolve(ModifierType.Duration, context.Info.Duration, Scratch);
            if (context.IsEmpowered)
            {
                duration *= CombatSettings.Tuning.EmpoweredDurationMultiplier;
            }
            ward.Raise(SpellHitPayload.From(context), duration);
        }
    }
}
