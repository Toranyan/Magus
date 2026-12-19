namespace magus.battle
{
    public enum ModifierType
    {
        CastTime,
        Cooldown,
        Speed,
        Range,
        Size,
        ProjectileCount,
        Damage,
        MoveSpeed,

        // Flag-only types — resolved via ModifierCollection.HasFlag, not Resolve.
        Stunned,
        Silenced,
        Rooted,
        Disarmed,
        Invulnerable,
        // Appended Dec 2026 (values are serialized as ints: only ever append).
        WindupTime,    // an intent's windup (Wet makes it 25% longer)
        Duration,      // ward windows, statuses (runes, Empowered)
        // TODO: extend as new alterable stats / flags are identified
    }

    public enum ModifierOperation
    {
        AddToBase,
        Percent,
        AddToFinal,
        Override,
        Flag,
    }

    public enum ModifierTag
    {
        Fire,
        Water,
        Wind,
        Earth,
        Light,
        Dark,
        Projectile,
        AoE,
        Melee,
        // Spell kinds, appended Dec 2026 for runes (SPEC.md, Runes).
        Offense,
        Defense,
        Support,
        // TODO: work in progress, extend as needed
    }
}
