using TMPro;
using UnityEngine;
using UnityEngine.UI;
using magus.battle;
using magus.combat;

namespace magus.ui
{
    /// <summary>
    /// What floats over one enemy (SPEC.md, HUD), top to bottom: the intent icon in its windup
    /// ring (only while it has an intent), the intent's name, statuses and Poise pips, the HP bar.
    /// Screen-space, so it reads the same at any distance.
    /// </summary>
    public class EnemyMarkerView : MonoBehaviour
    {
        [SerializeField] private GameObject _intentRoot;
        [SerializeField] private Image _ring;
        [SerializeField] private Image _glyph;
        [SerializeField] private TMP_Text _intentName;
        [SerializeField] private Image[] _statusIcons = new Image[4];
        [SerializeField] private Image[] _poisePips = new Image[3];
        [SerializeField] private RectTransform _hpFill;
        [SerializeField] private GameObject _staggered;
        [Tooltip("Sword, shield, spiral (IntentKind Attack, Guard, Channel).")]
        [SerializeField] private Sprite[] _glyphs = new Sprite[3];
        [Tooltip("Burning, Wet, Swept, Rooted (by element: Fire, Water, Wind, Earth).")]
        [SerializeField] private Sprite[] _statusByElement = new Sprite[4];

        private CanvasGroup _group;
        private float _activePulse;

        public CombatUnit Unit { get; private set; }

        private void Awake()
        {
            _group = GetComponent<CanvasGroup>();
        }

        public void Bind(CombatUnit unit)
        {
            Unit = unit;
            gameObject.SetActive(unit != null);
        }

        public void Refresh(bool isTarget)
        {
            var unit = Unit;
            var intents = unit.Intents;
            var color = UiTheme.Element(unit.Element);

            bool showIntent = intents != null && intents.IsBusy && intents.Phase != IntentPhase.Recovery && intents.Current != null;
            _intentRoot.SetActive(showIntent);
            if (showIntent)
            {
                int kind = Mathf.Clamp((int)intents.Current.Kind - 1, 0, 2);
                _glyph.sprite = _glyphs[kind];
                _glyph.color = color;
                _ring.color = color;
                bool windup = intents.Phase == IntentPhase.Windup;
                _ring.fillAmount = windup ? intents.PhaseProgress : 1f;
                _intentName.text = intents.CurrentName;
                // Active: the icon throbs, the hit is coming now.
                _activePulse = windup ? 0f : _activePulse + Time.deltaTime;
                float scale = windup ? 1f + 0.12f * intents.PhaseProgress : 1.12f + 0.06f * Mathf.Sin(_activePulse * 30f);
                _intentRoot.transform.localScale = Vector3.one * scale;
            }

            if (_staggered != null)
            {
                _staggered.SetActive(unit.IsStaggered);
            }

            int s = 0;
            if (unit.Statuses != null)
            {
                foreach (var status in unit.Statuses.Active)
                {
                    if (!status.Data.IsElemental || s >= _statusIcons.Length)
                    {
                        continue;
                    }
                    int e = (int)status.Data.Element;
                    if (e >= _statusByElement.Length)
                    {
                        continue;
                    }
                    _statusIcons[s].sprite = _statusByElement[e];
                    _statusIcons[s].gameObject.SetActive(true);
                    s++;
                }
            }
            for (; s < _statusIcons.Length; s++)
            {
                _statusIcons[s].gameObject.SetActive(false);
            }

            for (int i = 0; i < _poisePips.Length; i++)
            {
                bool shown = i < unit.MaxPoise;
                _poisePips[i].gameObject.SetActive(shown);
                if (shown)
                {
                    _poisePips[i].color = i < unit.PoisePips ? UiTheme.Gold : new Color(UiTheme.Ink.r, UiTheme.Ink.g, UiTheme.Ink.b, 0.8f);
                }
            }

            var hp = unit.Unit;
            float ratio = hp.MaxHp > 0f ? Mathf.Clamp01(hp.CurrentHp / hp.MaxHp) : 0f;
            _hpFill.anchorMax = new Vector2(ratio, _hpFill.anchorMax.y);

            if (_group != null)
            {
                // Untargeted enemies with nothing going on step back a little.
                _group.alpha = isTarget || showIntent ? 1f : 0.8f;
            }
        }
    }
}
