namespace magus.battle
{
    /// <summary>What a Channel intent does when it finishes uninterrupted.</summary>
    public enum ChannelEffect
    {
        None = 0,
        /// <summary>Tide Caller: heals other enemies within EffectRadius by EffectAmount of their
        /// max HP; if none are near when it starts, it's Surge instead (the next projectile
        /// attack fires three).</summary>
        MendOrSurge = 1,
    }
}
