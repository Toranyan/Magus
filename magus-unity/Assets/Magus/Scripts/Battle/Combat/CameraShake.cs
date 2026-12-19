using UnityEngine;

namespace magus.battle
{
    /// <summary>
    /// Shakes the camera it sits on by offsetting it after the follow camera has placed it, and
    /// taking the offset back before the next frame, so the follow camera never sees it. Added
    /// to the main camera on first use.
    /// </summary>
    [DefaultExecutionOrder(10000)]
    public class CameraShake : MonoBehaviour
    {
        private Vector3 _applied;
        private float _amplitude;
        private float _remaining;
        private float _duration;

        public static void ShakeMain(float amplitude, float seconds)
        {
            var camera = Camera.main;
            if (camera == null || amplitude <= 0f || seconds <= 0f)
            {
                return;
            }
            var shake = camera.GetComponent<CameraShake>();
            if (shake == null)
            {
                shake = camera.gameObject.AddComponent<CameraShake>();
            }
            shake.Shake(amplitude, seconds);
        }

        public void Shake(float amplitude, float seconds)
        {
            _amplitude = Mathf.Max(_amplitude * (_remaining / Mathf.Max(_duration, 0.0001f)), amplitude);
            _duration = seconds;
            _remaining = seconds;
        }

        private void Update()
        {
            // Early in the frame: undo last frame's offset before anything moves the camera.
            transform.position -= _applied;
            _applied = Vector3.zero;
        }

        private void LateUpdate()
        {
            if (_remaining <= 0f)
            {
                return;
            }
            _remaining -= Time.unscaledDeltaTime;
            float strength = _amplitude * Mathf.Clamp01(_remaining / _duration);
            _applied = Random.insideUnitSphere * strength;
            transform.position += _applied;
        }
    }
}
