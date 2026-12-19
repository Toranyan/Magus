using TMPro;
using UnityEngine;

namespace magus.ui
{
    /// <summary>
    /// A bar with a number (the player's HP) and a pale chip that trails behind the fill when it
    /// drops, so a hit reads as a hit. The fill and chip are sliced images whose right edge is
    /// moved, so their rounded ends never squash.
    /// </summary>
    public class HealthBarView : MonoBehaviour
    {
        [SerializeField] private RectTransform _fill;
        [SerializeField] private RectTransform _chip;
        [SerializeField] private TMP_Text _value;
        [SerializeField] private float _chipDelay = 0.35f;
        [SerializeField] private float _chipSpeed = 0.8f;

        private float _ratio = 1f;
        private float _chipRatio = 1f;
        private float _chipWait;
        private int _shownCurrent = -1;
        private int _shownMax = -1;

        public void Set(float current, float max)
        {
            float ratio = max > 0f ? Mathf.Clamp01(current / max) : 0f;
            if (ratio < _ratio)
            {
                _chipWait = _chipDelay;
            }
            else
            {
                _chipRatio = Mathf.Max(_chipRatio, ratio);
            }
            _ratio = ratio;
            SetRight(_fill, _ratio);

            int c = Mathf.CeilToInt(current);
            int m = Mathf.CeilToInt(max);
            if (_value != null && (c != _shownCurrent || m != _shownMax))
            {
                _value.text = $"{c} / {m}";
                _shownCurrent = c;
                _shownMax = m;
            }
        }

        private void Update()
        {
            if (_chip == null)
            {
                return;
            }
            if (_chipWait > 0f)
            {
                _chipWait -= Time.unscaledDeltaTime;
            }
            else if (_chipRatio > _ratio)
            {
                _chipRatio = Mathf.Max(_ratio, _chipRatio - _chipSpeed * Time.unscaledDeltaTime);
            }
            SetRight(_chip, _chipRatio);
        }

        private static void SetRight(RectTransform rect, float ratio)
        {
            if (rect == null)
            {
                return;
            }
            rect.anchorMax = new Vector2(ratio, rect.anchorMax.y);
            rect.gameObject.SetActive(ratio > 0.001f);
        }
    }
}
