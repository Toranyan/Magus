using System.Collections.Generic;
using TMPro;
using UnityEngine;
using tora.eventbus;
using magus.battle;

namespace magus.ui
{
    /// <summary>
    /// COUNTER, PERFECT and the Rupture's name, popped over the enemy (SPEC.md, HUD): they punch in
    /// bigger than their size, settle, rise and fade. Unscaled time, so hit stop doesn't freeze them.
    /// </summary>
    public class CombatWordLayer : MonoBehaviour
    {
        [SerializeField] private TMP_Text _template;
        [SerializeField] private float _lifetime = 1.0f;
        [SerializeField] private float _rise = 70f;

        private class Word
        {
            public TMP_Text Text;
            public Vector3 World;
            public float Age;
            public float Tilt;
        }

        private readonly List<Word> _words = new List<Word>();
        private readonly Stack<TMP_Text> _free = new Stack<TMP_Text>();
        private RectTransform _rect;

        private void Awake()
        {
            _rect = (RectTransform)transform;
            _template.gameObject.SetActive(false);
            EventBus.Subscribe<CounterLandedEvent>(OnCounter);
            EventBus.Subscribe<RuptureEvent>(OnRupture);
        }

        private void OnDestroy()
        {
            EventBus.Unsubscribe<CounterLandedEvent>(OnCounter);
            EventBus.Unsubscribe<RuptureEvent>(OnRupture);
        }

        private void OnCounter(CounterLandedEvent e)
        {
            if (e.IsPerfect)
            {
                Pop(e.Position, "PERFECT", UiTheme.Gold, UiTheme.WordBig);
            }
            else
            {
                Pop(e.Position, "COUNTER", Color.white, UiTheme.Word);
            }
        }

        private void OnRupture(RuptureEvent e)
        {
            Pop(e.Position + Vector3.up * 0.8f, e.Name.ToUpperInvariant(), UiTheme.Element(e.Status.ToBattle()), UiTheme.Word);
        }

        private void Pop(Vector3 world, string text, Color color, float size)
        {
            var label = _free.Count > 0 ? _free.Pop() : Instantiate(_template, transform);
            label.gameObject.SetActive(true);
            label.text = text;
            label.color = color;
            label.fontSize = size;
            _words.Add(new Word { Text = label, World = world, Tilt = Random.Range(-6f, 6f) });
        }

        private void LateUpdate()
        {
            var camera = Camera.main;
            for (int i = _words.Count - 1; i >= 0; i--)
            {
                var w = _words[i];
                w.Age += Time.unscaledDeltaTime;
                float t = w.Age / _lifetime;
                if (t >= 1f || camera == null)
                {
                    w.Text.gameObject.SetActive(false);
                    _free.Push(w.Text);
                    _words.RemoveAt(i);
                    continue;
                }
                var screen = camera.WorldToScreenPoint(w.World);
                RectTransformUtility.ScreenPointToLocalPointInRectangle(_rect, screen, null, out var local);
                var rect = w.Text.rectTransform;
                rect.anchoredPosition = local + Vector2.up * (_rise * EaseOut(t));
                // Punch: 1.6x at first, settling to 1x by 0.15 of its life.
                float punch = t < 0.15f ? Mathf.Lerp(1.6f, 1f, EaseOut(t / 0.15f)) : 1f;
                rect.localScale = Vector3.one * punch;
                rect.localRotation = Quaternion.Euler(0f, 0f, w.Tilt);
                var c = w.Text.color;
                c.a = t < 0.65f ? 1f : 1f - (t - 0.65f) / 0.35f;
                w.Text.color = c;
            }
        }

        private static float EaseOut(float t) => 1f - (1f - t) * (1f - t);
    }
}
