namespace magus.combat
{
    /// <summary>
    /// One cast of a prepared spell. An area spell can counter or rupture several enemies, but
    /// its cooldown is refunded once, and it gives counter Resonance once and Rupture Resonance
    /// once (SPEC.md, Counter).
    /// </summary>
    public sealed class CastRecord
    {
        private bool _refundClaimed;
        private bool _counterResonanceClaimed;
        private bool _ruptureResonanceClaimed;

        public bool TryClaimRefund()
        {
            if (_refundClaimed)
            {
                return false;
            }
            _refundClaimed = true;
            return true;
        }

        /// <summary>Returns the Resonance to give now: amount the first time, 0 after.</summary>
        public int ClaimCounterResonance(int amount)
        {
            if (_counterResonanceClaimed || amount <= 0)
            {
                return 0;
            }
            _counterResonanceClaimed = true;
            return amount;
        }

        public int ClaimRuptureResonance(int amount)
        {
            if (_ruptureResonanceClaimed || amount <= 0)
            {
                return 0;
            }
            _ruptureResonanceClaimed = true;
            return amount;
        }
    }
}
