using System;
using UnityEngine;
using magus.combat;

namespace magus.battle
{
    /// <summary>
    /// One action in an enemy's pattern (SPEC.md, Enemies). One concrete class with a Kind,
    /// so the default inspector edits it; fields that don't apply to the Kind are ignored.
    /// </summary>
    [Serializable]
    public class IntentDefinition
    {
        public string Name;
        public IntentKind Kind = IntentKind.Attack;

        [Tooltip("Seconds of windup (at least 0.6: SPEC.md, Pillars). Wet makes it longer.")]
        public float Windup = 1f;
        [Tooltip("Attack: the hit's window. Guard: how long the guard is up. Channel: how long it channels.")]
        public float Active = 0.2f;
        public float Recovery = 1f;

        [Tooltip("Starts only when the target is within this distance.")]
        public float Range = 3f;

        [Header("Attack")]
        public AttackForm Form;
        public float Damage = 10f;
        [Tooltip("Strike and Lunge: reach of the hit. AreaAroundSelf: radius.")]
        public float Radius = 1.5f;
        public float LungeDistance = 2f;
        public string ProjectileId;
        public float ProjectileSpeed = 12f;
        public int ProjectileCount = 1;
        public float SpreadAngle = 30f;

        [Header("Channel")]
        public ChannelEffect Effect;
        public float EffectAmount = 0.3f;
        public float EffectRadius = 10f;
    }
}
