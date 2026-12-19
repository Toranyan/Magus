using System.Collections.Generic;
using UnityEngine;
using magus.battle;
using magus.chara;

namespace magus.ui
{
    /// <summary>Keeps one EnemyMarkerView over each living enemy, placed above its head on screen.</summary>
    public class EnemyMarkerLayer : MonoBehaviour
    {
        [SerializeField] private EnemyMarkerView _template;
        [Tooltip("World metres above the top of the enemy's collider.")]
        [SerializeField] private float _headroom = 0.35f;
        [SerializeField] private float _maxDistance = 40f;

        private readonly List<EnemyMarkerView> _views = new List<EnemyMarkerView>();
        private readonly Dictionary<CombatUnit, EnemyMarkerView> _byUnit = new Dictionary<CombatUnit, EnemyMarkerView>();
        private readonly List<CombatUnit> _gone = new List<CombatUnit>();
        private RectTransform _rect;
        private PlayerController _player;

        private void Awake()
        {
            _rect = (RectTransform)transform;
            _template.gameObject.SetActive(false);
        }

        public void Bind(PlayerController player)
        {
            _player = player;
        }

        private void LateUpdate()
        {
            var camera = Camera.main;
            if (_player == null || camera == null)
            {
                return;
            }

            _gone.Clear();
            foreach (var pair in _byUnit)
            {
                if (pair.Key == null || !pair.Key.isActiveAndEnabled || !pair.Key.Unit.IsAlive)
                {
                    _gone.Add(pair.Key);
                }
            }
            foreach (var unit in _gone)
            {
                Release(unit);
            }

            var canvas = GetComponentInParent<Canvas>().rootCanvas;
            var uiCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            foreach (var unit in CombatUnit.All)
            {
                if (unit == null || unit.Unit == null || !unit.Unit.IsAlive || unit.Unit.TeamId == _player.Unit.TeamId)
                {
                    continue;
                }
                if (!_byUnit.TryGetValue(unit, out var view))
                {
                    view = Acquire(unit);
                }

                var head = HeadPosition(unit);
                var screen = camera.WorldToScreenPoint(head);
                bool visible = screen.z > 0f && screen.z < _maxDistance;
                view.gameObject.SetActive(visible);
                if (!visible)
                {
                    continue;
                }
                RectTransformUtility.ScreenPointToLocalPointInRectangle(_rect, screen, uiCamera, out var local);
                ((RectTransform)view.transform).anchoredPosition = local;
                view.Refresh(_player.CurrentTarget == unit.Unit);
            }
        }

        private Vector3 HeadPosition(CombatUnit unit)
        {
            var collider = unit.GetComponent<Collider>();
            float top = collider != null ? collider.bounds.max.y : unit.transform.position.y + 2f;
            var p = unit.transform.position;
            return new Vector3(p.x, top + _headroom, p.z);
        }

        private EnemyMarkerView Acquire(CombatUnit unit)
        {
            EnemyMarkerView view = null;
            foreach (var v in _views)
            {
                if (v.Unit == null)
                {
                    view = v;
                    break;
                }
            }
            if (view == null)
            {
                view = Instantiate(_template, transform);
                _views.Add(view);
            }
            view.Bind(unit);
            _byUnit[unit] = view;
            return view;
        }

        private void Release(CombatUnit unit)
        {
            if (_byUnit.TryGetValue(unit, out var view))
            {
                view.Bind(null);
                _byUnit.Remove(unit);
            }
        }
    }
}
