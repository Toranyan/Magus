namespace magus.battle
{
    /// <summary>An enemy intent's hit (DamageInfo.Intent), so a ward can tell an Attack intent
    /// from any other hit and reach back to the attacker to Stagger it.</summary>
    public sealed class IntentHitPayload
    {
        public IntentRunner Runner;
        public CombatUnit Attacker;
        public ElementType Element;
        public bool IsAttack;
        public float Damage;
        /// <summary>Set for projectile attacks, so Bubble can send one back.</summary>
        public string ProjectileId;
        public float ProjectileSpeed;
    }
}
