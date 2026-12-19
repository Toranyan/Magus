using UnityEngine;
using magus.combat;

namespace magus.battle
{
    /// <summary>
    /// Where combat code finds the tuning. CombatFeedback sets the scene's asset in Awake; with
    /// none set, the spec's defaults are used so a scene without one still plays.
    /// </summary>
    public static class CombatSettings
    {
        private static CombatTuningAsset _asset;
        private static CombatTuning _tuning;

        public static CombatTuningAsset Asset
        {
            get
            {
                if (_asset == null)
                {
                    _asset = ScriptableObject.CreateInstance<CombatTuningAsset>();
                    _tuning = null;
                }
                return _asset;
            }
            set
            {
                _asset = value;
                _tuning = null;
            }
        }

        /// <summary>The core's view of the asset. Rebuilt when the asset changes; call
        /// Refresh after editing the asset in Play mode.</summary>
        public static CombatTuning Tuning => _tuning ??= Asset.ToTuning();

        public static void Refresh()
        {
            _tuning = null;
        }
    }
}
