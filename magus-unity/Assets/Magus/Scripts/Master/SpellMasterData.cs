using System;
using magus.battle;

namespace magus.master
{
    [Serializable]
    public class SpellMasterData : BaseMasterData
    {
        public string Name;
        public string Description;
        public string IconAssetKey;   // Addressables key for the spell's UI icon sprite

        public SpellType SpellType;
        public SpellExecutorType ExecutorType;
        public ElementType Element;
        public StrategicCategory Category;
        public SpellTargetingType TargetingType;

        public float BaseCastTime;
        public float BaseManaCost;
        public float BaseDamage;
        public float BaseCooldown;
        public float BaseDuration;
        public float BaseSpeed;
        public float BaseRange;
        public float BaseSize;
        public float BaseCount;

        public string[] AssetIds;   // [0] = main prefab, additional entries spell-specific

        public float[] Params;      // spell-specific extra parameters

        public string[] StatusEffectIds;   // StatusEffectMasterData ids applied by Buff/Debuff executor types

        // Combat fields (SPEC.md, Spells). Category is the spell's kind.
        public bool AppliesStatus;         // applies its element's status on a hit
        public float BaseKnockback;        // metres the target is pushed
        public bool WardReflects;          // Ward: a countered projectile is sent back at its owner
        public float WardCounterDamage;    // Ward: damage to a countered attacker
        public bool WardCounterStatus;     // Ward: a countered attacker gets this spell's status
    }
}
