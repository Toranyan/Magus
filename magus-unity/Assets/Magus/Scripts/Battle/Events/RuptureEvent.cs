using UnityEngine;
using magus.combat;

namespace magus.battle
{
    /// <summary>A Rupture happened (SPEC.md, Rupture).</summary>
    public class RuptureEvent
    {
        public Unit Target;
        public Vector3 Position;
        /// <summary>The status that burst.</summary>
        public Element Status;
        public string Name;
    }
}
