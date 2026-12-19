using System;
using UnityEngine;
using magus.battle;

namespace magus.master
{
    /// <summary>An enemy (SPEC.md, Enemies): its stats, element and intent pattern.</summary>
    [Serializable]
    public class EnemyMasterData : BaseMasterData
    {
        public string Name;
        public ElementType Element;
        public float MaxHp = 30f;
        public float MoveSpeed = 3f;
        [Tooltip("Poise pips: 0 for ordinary enemies, 2 for elites, 3 for the boss.")]
        public int MaxPoise;
        public float ThreatRating = 1f;
        public float DetectRange = 25f;
        [Tooltip("Ranged enemies keep between these distances from their target. 0 and 0 = melee: walk up to the next intent's range.")]
        public float PreferredRangeMin;
        public float PreferredRangeMax;
        [Tooltip("Played in order, looping.")]
        public IntentDefinition[] Intents;
    }
}
