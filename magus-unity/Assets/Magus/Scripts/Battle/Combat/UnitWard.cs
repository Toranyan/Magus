using System;
using UnityEngine;

namespace magus.battle
{
    /// <summary>
    /// The ward a Defense spell raises around its caster (SPEC.md, Spells). While it's up,
    /// CombatUnit negates every hit and counters Attack intents.
    /// </summary>
    [DisallowMultipleComponent]
    public class UnitWard : MonoBehaviour
    {
        private float _remaining;

        public bool IsActive => _remaining > 0f;
        public float Remaining => _remaining;
        public float Duration { get; private set; }
        public SpellHitPayload Payload { get; private set; }
        public ElementType Element => Payload != null ? Payload.Info.Element : ElementType.Fire;
        public bool IsEmpowered => Payload != null && Payload.IsEmpowered;

        public event Action<UnitWard> Raised;
        public event Action<UnitWard> Lowered;

        public void Raise(SpellHitPayload payload, float duration)
        {
            Payload = payload;
            Duration = duration;
            _remaining = duration;
            Raised?.Invoke(this);
        }

        public void Lower()
        {
            if (!IsActive)
            {
                return;
            }
            _remaining = 0f;
            Lowered?.Invoke(this);
        }

        private void Update()
        {
            if (!IsActive)
            {
                return;
            }
            _remaining -= Time.deltaTime;
            if (_remaining <= 0f)
            {
                _remaining = 0f;
                Lowered?.Invoke(this);
            }
        }

        private void OnDisable()
        {
            _remaining = 0f;
        }
    }
}
