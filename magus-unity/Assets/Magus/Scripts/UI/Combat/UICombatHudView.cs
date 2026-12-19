using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using tora.ui;
using magus.battle;
using magus.chara;

namespace magus.ui
{
    /// <summary>
    /// The combat HUD (SPEC.md, HUD; Docs/Mockups/hud.html): the action bar (Mote, Q, E, R, Dodge)
    /// with Resonance above it, HP bottom left, room top left, Aether top right, markers over
    /// enemies, the words, and the world-space rings. Built by Magus > UI > Build Combat HUD.
    /// </summary>
    public class UICombatHudView : UIViewBase
    {
        [Serializable]
        public struct SpellIcon
        {
            public string SpellId;
            public Sprite Icon;
        }

        [Header("Action bar")]
        [SerializeField] private CombatSlotView _mote;
        [SerializeField] private CombatSlotView[] _prepared = new CombatSlotView[3];
        [SerializeField] private CombatSlotView _dodge;
        [SerializeField] private Sprite _dodgeIcon;
        [SerializeField] private ResonanceView _resonance;
        [SerializeField] private TMP_Text _empoweredLabel;

        [Header("Corners")]
        [SerializeField] private HealthBarView _health;
        [SerializeField] private TMP_Text _roomTitle;
        [SerializeField] private TMP_Text _roomSubtitle;
        [SerializeField] private TMP_Text _aether;

        [Header("Layers")]
        [SerializeField] private EnemyMarkerLayer _markers;
        [SerializeField] private CombatWordLayer _words;
        [SerializeField] private CombatWorldVisuals _world;

        [Header("Content")]
        [SerializeField] private SpellIcon[] _icons = Array.Empty<SpellIcon>();

        private static readonly string[] Keys = { "", "Q", "E", "R" };

        private PlayerController _player;
        private readonly UnitSpellInstance[] _bound = new UnitSpellInstance[PlayerController.SlotCount];

        /// <summary>Shows the HUD for this player.</summary>
        public void Bind(PlayerController player)
        {
            if (_player != null)
            {
                _player.SpellSlotChanged -= OnSlotChanged;
            }
            _player = player;
            _player.SpellSlotChanged += OnSlotChanged;
            for (int i = 0; i < PlayerController.SlotCount; i++)
            {
                OnSlotChanged(i, player.GetSpell(i));
            }
            _dodge.Set(2, UiTheme.Cream, _dodgeIcon, "Dodge", "SPACE");
            _markers.Bind(player);
            _world.Bind(player);
            SetRoom("SANDBOX", "F1–F4 spawn   F5 clear");
            SetAether(0);
        }

        public void SetRoom(string title, string subtitle)
        {
            _roomTitle.text = title;
            _roomSubtitle.text = subtitle;
        }

        public void SetAether(int amount)
        {
            _aether.text = amount.ToString();
        }

        private void OnDestroy()
        {
            if (_player != null)
            {
                _player.SpellSlotChanged -= OnSlotChanged;
            }
        }

        private void OnSlotChanged(int slot, UnitSpellInstance spell)
        {
            if (slot < 0 || slot >= _bound.Length)
            {
                return;
            }
            _bound[slot] = spell;
            var view = slot == PlayerController.MoteSlot ? _mote : _prepared[slot - 1];
            if (spell == null)
            {
                view.SetEmpty();
                return;
            }
            if (slot == PlayerController.MoteSlot)
            {
                view.Set(2, UiTheme.Mote, IconFor(spell.Info.Id), spell.Info.Name, "");
            }
            else
            {
                view.Set((int)spell.Info.Category, UiTheme.Element(spell.Info.Element), IconFor(spell.Info.Id), spell.Info.Name, Keys[slot]);
            }
        }

        private Sprite IconFor(string spellId)
        {
            foreach (var entry in _icons)
            {
                if (entry.SpellId == spellId)
                {
                    return entry.Icon;
                }
            }
            return null;
        }

        private void Update()
        {
            if (_player == null)
            {
                return;
            }

            var unit = _player.Unit;
            _health.Set(unit.CurrentHp, unit.MaxHp);

            bool empowered = _player.Resonance != null && _player.Resonance.IsFull;
            if (_player.Resonance != null)
            {
                _resonance.SetPips(_player.Resonance.Pips, _player.Resonance.Max);
            }
            if (_empoweredLabel != null)
            {
                _empoweredLabel.enabled = empowered;
            }

            for (int i = 0; i < _bound.Length; i++)
            {
                var spell = _bound[i];
                if (spell == null)
                {
                    continue;
                }
                var view = i == PlayerController.MoteSlot ? _mote : _prepared[i - 1];
                float total = spell.LastCooldownDuration > 0f ? spell.LastCooldownDuration : spell.Info.Cooldown;
                view.SetCooldown(spell.CooldownRemaining, total);
                view.SetEmpowered(empowered && i != PlayerController.MoteSlot && spell.IsReady);
            }

            _dodge.SetCooldown(_player.DodgeCooldownRemaining, CombatSettings.Asset.DodgeCooldown);
        }

        public override void Show()
        {
            base.Show();
            _world.gameObject.SetActive(true);
        }

        public override void Hide()
        {
            base.Hide();
            if (_world != null)
            {
                _world.gameObject.SetActive(false);
            }
        }
    }
}
