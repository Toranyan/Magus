namespace magus.battle
{
    /// <summary>Judges a hit before a Unit applies it. Return false to negate it; change info to
    /// change what lands. CombatUnit is the one implementation.</summary>
    public interface IHitInterceptor
    {
        bool Intercept(Unit unit, ref DamageInfo info);
    }
}
