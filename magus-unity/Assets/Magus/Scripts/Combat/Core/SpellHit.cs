namespace magus.combat
{
    /// <summary>A player's spell reaching an enemy: what the judge needs to know about it.</summary>
    public struct SpellHit
    {
        public float Damage;
        public SpellKind Kind;
        public Element Element;
        /// <summary>False for the Mote: it never counters and never ruptures.</summary>
        public bool IsPrepared;
        public bool IsEmpowered;
        /// <summary>Whether the spell applies its element's status on a hit.</summary>
        public bool AppliesStatus;
    }
}
