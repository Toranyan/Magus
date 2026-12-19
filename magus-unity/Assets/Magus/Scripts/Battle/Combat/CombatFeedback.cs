using System;
using Cysharp.Threading.Tasks;
using UnityEngine;
using tora.eventbus;

namespace magus.battle
{
    /// <summary>
    /// The scene's combat settings and feel (SPEC.md, Feel): hands its tuning asset to
    /// CombatSettings, and on counters and Ruptures plays hit stop and camera shake and pops
    /// the word (the HUD's CombatWordLayer shows the words). One per battle scene.
    /// </summary>
    public class CombatFeedback : MonoBehaviour
    {
        [SerializeField] private CombatTuningAsset _tuning;
        private float _hitStopUntil;

        private void Awake()
        {
            if (_tuning != null)
            {
                CombatSettings.Asset = _tuning;
            }
            EventBus.Subscribe<CounterLandedEvent>(OnCounter);
            EventBus.Subscribe<RuptureEvent>(OnRupture);
        }

        private void OnDestroy()
        {
            EventBus.Unsubscribe<CounterLandedEvent>(OnCounter);
            EventBus.Unsubscribe<RuptureEvent>(OnRupture);
            Time.timeScale = 1f;
        }

        private void OnCounter(CounterLandedEvent e)
        {
            var tuning = CombatSettings.Asset;
            HitStop(tuning.CounterHitStop);
            CameraShake.ShakeMain(tuning.CounterShake, tuning.ShakeSeconds);
        }

        private void OnRupture(RuptureEvent e)
        {
            var tuning = CombatSettings.Asset;
            HitStop(tuning.RuptureHitStop);
            CameraShake.ShakeMain(tuning.RuptureShake, tuning.ShakeSeconds);
        }

        private void HitStop(float seconds)
        {
            if (seconds <= 0f)
            {
                return;
            }
            bool running = _hitStopUntil > Time.unscaledTime;
            _hitStopUntil = Mathf.Max(_hitStopUntil, Time.unscaledTime + seconds);
            if (!running)
            {
                HitStopAsync().Forget();
            }
        }

        private async UniTaskVoid HitStopAsync()
        {
            Time.timeScale = 0f;
            while (Time.unscaledTime < _hitStopUntil)
            {
                await UniTask.Yield(PlayerLoopTiming.Update, this.GetCancellationTokenOnDestroy());
            }
            Time.timeScale = 1f;
        }
    }
}
