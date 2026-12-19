namespace magus.battle
{
    /// <summary>How an Attack intent delivers its hit.</summary>
    public enum AttackForm
    {
        Strike = 0,          // hits a target within Radius in front, as Active begins
        Lunge = 1,           // dashes LungeDistance over Active, then hits a target within Radius
        Projectile = 2,      // fires ProjectileCount projectiles as Active begins
        AreaAroundSelf = 3,  // hits everything within Radius of itself, as Active begins
    }
}
