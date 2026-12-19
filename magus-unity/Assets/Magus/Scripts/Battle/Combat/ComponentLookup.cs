using UnityEngine;

namespace magus.battle
{
    /// <summary>
    /// GetComponent that returns a real null. In the Editor a missing component comes back as a
    /// "fake null" object, which == treats as null but ?. and ?? don't.
    /// </summary>
    public static class ComponentLookup
    {
        public static T Find<T>(Component owner) where T : Component
        {
            if (owner == null)
            {
                return null;
            }
            var found = owner.GetComponent<T>();
            return found != null ? found : null;
        }
    }
}
