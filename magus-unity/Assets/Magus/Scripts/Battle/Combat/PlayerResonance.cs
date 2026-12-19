using UnityEngine;
using tora.eventbus;
using magus.combat;

namespace magus.battle
{
    /// <summary>The player's Resonance pips (SPEC.md, Resonance and Empowered spells).</summary>
    [DisallowMultipleComponent]
    public class PlayerResonance : MonoBehaviour
    {
        private ResonanceMeter _meter;

        public int Pips => Meter.Pips;
        public int Max => Meter.Max;
        public bool IsFull => Meter.IsFull;

        private ResonanceMeter Meter
        {
            get
            {
                if (_meter == null)
                {
                    _meter = new ResonanceMeter(Mathf.Max(1, CombatSettings.Tuning.ResonanceMax));
                    _meter.Changed += OnChanged;
                }
                return _meter;
            }
        }

        public void Add(int amount) => Meter.Add(amount);

        /// <summary>Called as a prepared spell is cast: true if it is Empowered.</summary>
        public bool TryEmpower() => Meter.TryConsumeForEmpower();

        public void ResetPips() => Meter.Reset();

        private void OnChanged(int pips)
        {
            EventBus.Publish(new ResonanceChangedEvent { Pips = pips, Max = Meter.Max });
        }
    }
}
