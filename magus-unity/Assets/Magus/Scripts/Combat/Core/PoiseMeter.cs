using System;

namespace magus.combat
{
    /// <summary>
    /// Poise pips on elites and bosses (SPEC.md, Stagger and Poise). At zero the enemy is
    /// Staggered and the pips refill.
    /// </summary>
    public sealed class PoiseMeter
    {
        public PoiseMeter(int max)
        {
            if (max <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(max));
            }
            Max = max;
            Pips = max;
        }

        public int Max { get; }
        public int Pips { get; private set; }

        public event Action<int> Changed;

        /// <summary>Removes pips; returns true if this broke the Poise (it is then refilled).</summary>
        public bool Damage(int pips)
        {
            if (pips <= 0)
            {
                return false;
            }
            Pips -= pips;
            bool broke = Pips <= 0;
            if (broke)
            {
                Pips = Max;
            }
            Changed?.Invoke(Pips);
            return broke;
        }
    }
}
