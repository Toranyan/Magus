using UnityEngine;
using UnityEngine.UI;

namespace magus.ui
{
    /// <summary>The Resonance gems above the slots (SPEC.md, Resonance). A gem pops when it fills.</summary>
    public class ResonanceView : MonoBehaviour
    {
        [SerializeField] private Image[] _pips = new Image[3];
        [SerializeField] private Sprite _full;
        [SerializeField] private Sprite _empty;

        private int _shown = -1;
        private readonly float[] _pop = new float[8];

        public void SetPips(int pips, int max)
        {
            for (int i = 0; i < _pips.Length; i++)
            {
                _pips[i].gameObject.SetActive(i < max);
                bool full = i < pips;
                if (full && _shown >= 0 && i >= _shown)
                {
                    _pop[i] = 1f;
                }
                _pips[i].sprite = full ? _full : _empty;
            }
            _shown = pips;
        }

        private void Update()
        {
            for (int i = 0; i < _pips.Length; i++)
            {
                if (_pop[i] <= 0f)
                {
                    continue;
                }
                _pop[i] = Mathf.Max(0f, _pop[i] - Time.unscaledDeltaTime * 4f);
                _pips[i].rectTransform.localScale = Vector3.one * (1f + 0.6f * _pop[i]);
            }
        }
    }
}
