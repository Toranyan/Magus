using UnityEngine;
using magus.combat;

namespace magus.battle
{
    /// <summary>A counter happened (SPEC.md, Counter). For feedback, the HUD and the Codex.</summary>
    public class CounterLandedEvent
    {
        public Unit Target;
        public Vector3 Position;
        public IntentKind Intent;
        public bool IsPerfect;
    }
}
