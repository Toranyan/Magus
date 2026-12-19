using System;
using UnityEngine;
using magus.battle;

namespace magus.master
{
    [Serializable]
    public class StatusEffectMasterData : BaseMasterData
    {
        public string Name;
        public string Description;
        public string Icon;

        public StatusEffectCategory Category;
        public StackRule StackRule;

        public float Duration;       // <= 0 means Permanent (Passive Skill, Item)
        public float TickInterval;   // <= 0 means no periodic side effect

        public ModifierTemplate[] Modifiers;

        [Tooltip("An element's status (Burning, Wet, Rooted, Swept): Ruptures read it, and a spell of this element applies it.")]
        public bool IsElemental;
        public ElementType Element;
        public float TickDamage;     // damage per TickInterval (Burning)
    }
}
