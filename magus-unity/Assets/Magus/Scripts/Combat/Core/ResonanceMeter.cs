using System;

namespace magus.combat
{
    /// <summary>
    /// Resonance pips (SPEC.md, Resonance and Empowered spells). Full pips make the next prepared
    /// spell Empowered, which uses them all.
    /// </summary>
    public sealed class ResonanceMeter
    {
        public ResonanceMeter(int max)
        {
            if (max <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(max));
            }
            Max = max;
        }

        public int Max { get; }
        public int Pips { get; private set; }
        public bool IsFull => Pips >= Max;

        public event Action<int> Changed;

        public void Add(int amount)
        {
            if (amount <= 0)
            {
                return;
            }
            int next = Math.Min(Max, Pips + amount);
            if (next == Pips)
            {
                return;
            }
            Pips = next;
            Changed?.Invoke(Pips);
        }

        /// <summary>Called as a prepared spell is cast: true if it is Empowered (and the pips are spent).</summary>
        public bool TryConsumeForEmpower()
        {
            if (!IsFull)
            {
                return false;
            }
            Pips = 0;
            Changed?.Invoke(Pips);
            return true;
        }

        public void Reset()
        {
            if (Pips == 0)
            {
                return;
            }
            Pips = 0;
            Changed?.Invoke(Pips);
        }
    }
}
