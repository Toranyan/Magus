using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace magus.ui
{
    /// <summary>
    /// One slot on the action bar (SPEC.md, HUD): the frame's shape is the spell's kind, its
    /// outline the element's color, a dark sweep and the seconds left while on cooldown, a gold
    /// glow while the next cast is Empowered. Also used for the Mote and Dodge.
    /// </summary>
    public class CombatSlotView : MonoBehaviour
    {
        [SerializeField] private Image _glow;
        [SerializeField] private Image _fill;
        [SerializeField] private Image _icon;
        [SerializeField] private Image _sweep;
        [SerializeField] private Image _line;
        [SerializeField] private TMP_Text _cooldown;
        [SerializeField] private GameObject _keyCap;
        [SerializeField] private TMP_Text _key;
        [SerializeField] private TMP_Text _name;
        [Tooltip("Fill, line and glow sprites per kind: Offense, Defense, Support (StrategicCategory order).")]
        [SerializeField] private Sprite[] _fillByKind = new Sprite[3];
        [SerializeField] private Sprite[] _lineByKind = new Sprite[3];
        [SerializeField] private Sprite[] _glowByKind = new Sprite[3];
        [Tooltip("Show whole seconds above this, one decimal below.")]
        [SerializeField] private float _decimalsBelow = 2f;

        private float _glowTime;

        public void SetEmpty()
        {
            gameObject.SetActive(false);
        }

        public void Set(int kind, Color outline, Sprite icon, string name, string key)
        {
            gameObject.SetActive(true);
            kind = Mathf.Clamp(kind, 0, 2);
            _fill.sprite = _fillByKind[kind];
            _line.sprite = _lineByKind[kind];
            _sweep.sprite = _fillByKind[kind];
            if (_glow != null)
            {
                _glow.sprite = _glowByKind[kind];
            }
            _line.color = outline;
            _icon.sprite = icon;
            _icon.enabled = icon != null;
            if (_name != null)
            {
                _name.text = name;
            }
            if (_key != null)
            {
                _key.text = key;
            }
            if (_keyCap != null)
            {
                _keyCap.SetActive(!string.IsNullOrEmpty(key));
            }
            SetCooldown(0f, 1f);
            SetEmpowered(false);
        }

        public void SetCooldown(float remaining, float total)
        {
            bool cooling = remaining > 0.01f && total > 0f;
            _sweep.enabled = cooling;
            _sweep.fillAmount = cooling ? Mathf.Clamp01(remaining / total) : 0f;
            _icon.color = cooling ? new Color(0.75f, 0.75f, 0.8f, 1f) : Color.white;
            if (_cooldown != null)
            {
                _cooldown.enabled = cooling;
                if (cooling)
                {
                    _cooldown.text = remaining < _decimalsBelow ? remaining.ToString("0.0") : Mathf.CeilToInt(remaining).ToString();
                }
            }
        }

        public void SetEmpowered(bool empowered)
        {
            if (_glow == null)
            {
                return;
            }
            _glow.enabled = empowered;
            if (empowered)
            {
                _glowTime += Time.unscaledDeltaTime;
                var color = UiTheme.Gold;
                color.a = 0.65f + 0.35f * Mathf.Sin(_glowTime * 6f);
                _glow.color = color;
            }
        }
    }
}
