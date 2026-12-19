using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Cysharp.Threading.Tasks;
using tora.eventbus;
using magus.input;
using magus.dialogue;
using magus.battle;

namespace magus.chara
{
    /// <summary>
    /// The player (SPEC.md, Controls): moves, keeps a target, casts the Mote on its own and the
    /// three prepared spells on Q/E/R, dodges on Space, switches target on Tab. Counters,
    /// wards and Resonance are judged in CombatUnit; this only decides when to cast.
    /// </summary>
    public class PlayerController : MonoBehaviour
    {
        /// <summary>Slot 0 is the Mote; 1-3 are the prepared spells on Q, E and R.</summary>
        public const int MoteSlot = 0;
        public const int PreparedSlotCount = 3;
        public const int SlotCount = PreparedSlotCount + 1;

        private const float TargetRange = 30f;

        [SerializeField] private GameCharaController _charaController;
        [SerializeField] private PlayerProgression _progression;
        [Tooltip("Ground colliders hit-tested when aiming a manual-target (TargetPosition) spell.")]
        [SerializeField] private LayerMask _groundLayerMask;

        public Unit Unit => _charaController.Unit;
        public PlayerProgression Progression => _progression;
        public CombatUnit Combat { get; private set; }
        public PlayerResonance Resonance { get; private set; }
        public UnitWard Ward { get; private set; }

        /// <summary>False while anything holds an input lock - a cutscene (CutsceneManager), a
        /// dialogue (DialogueStartedEvent/DialogueEndedEvent, see Awake). Stops movement/
        /// targeting/casting input from being processed, both the polled kind (Update) and the
        /// callback kind, so a Timeline Animation Track can drive the same Animator without the
        /// player's own control fighting it. Locks are per owner, so a dialogue ending inside a
        /// cutscene doesn't hand control back early.</summary>
        public bool InputEnabled => _inputLocks.Count == 0;
        private readonly HashSet<object> _inputLocks = new HashSet<object>();

        /// <summary>Lock owner for any playing dialogue - one shared key, since only one
        /// conversation plays at a time.</summary>
        private static readonly object DialogueInputLock = new object();

        /// <summary>Fires once the death animation/ragdoll has fully played out and
        /// the player object has been deactivated - the correct point to reset and
        /// respawn, rather than reacting to Unit.Killed directly (which fires before
        /// the death sequence has finished).</summary>
        public event Action Died;

        /// <summary>A slot's spell changed (the HUD rebinds).</summary>
        public event Action<int, UnitSpellInstance> SpellSlotChanged;

        /// <summary>The target spells go to: the one picked with Tab, else the automatic pick.</summary>
        public Unit CurrentTarget { get; private set; }
        public bool IsTargetLocked => _lockedTarget != null;
        public float DodgeCooldownRemaining => _dodgeCooldown;

        private readonly UnitSpellInstance[] _spells = new UnitSpellInstance[SlotCount];
        private Unit _lockedTarget;
        private float _dodgeCooldown;

        // Manual targeting (SpellTargetingType.TargetPosition) with no target: set by the
        // spell key, resolved by the next Attack (left-click).
        private bool _isAiming;
        private UnitSpellInstance _aimingSpell;
        private int _aimingSlot;
        private Vector3 _aimPosition;

        private void Awake()
        {
            Combat = AddIfMissing<CombatUnit>();
            Ward = AddIfMissing<UnitWard>();
            Resonance = AddIfMissing<PlayerResonance>();
            Combat.KnockbackRequested += OnKnockbackRequested;

            _charaController.DeathAnimationFinished += OnDeathAnimationFinished;
            EventBus.Subscribe<DialogueStartedEvent>(OnDialogueStarted);
            EventBus.Subscribe<DialogueEndedEvent>(OnDialogueEnded);
        }

        private void OnDestroy()
        {
            Combat.KnockbackRequested -= OnKnockbackRequested;
            EventBus.Unsubscribe<DialogueStartedEvent>(OnDialogueStarted);
            EventBus.Unsubscribe<DialogueEndedEvent>(OnDialogueEnded);
        }

        private T AddIfMissing<T>() where T : Component
        {
            var found = GetComponent<T>();
            return found != null ? found : gameObject.AddComponent<T>();
        }

        private void OnDialogueStarted(DialogueStartedEvent e) => AddInputLock(DialogueInputLock);
        private void OnDialogueEnded(DialogueEndedEvent e) => RemoveInputLock(DialogueInputLock);

        public void Initialize()
        {
            var input = InputManager.Instance;
            input.AddActionCallback(InputManager.PlayerInputType.Attack,       InputManager.InputPhase.Performed, OnAttackInput);
            input.AddActionCallback(InputManager.PlayerInputType.Ability_01,   InputManager.InputPhase.Performed, c => OnSpellInput(1));
            input.AddActionCallback(InputManager.PlayerInputType.Ability_02,   InputManager.InputPhase.Performed, c => OnSpellInput(2));
            input.AddActionCallback(InputManager.PlayerInputType.Ability_03,   InputManager.InputPhase.Performed, c => OnSpellInput(3));
            input.AddActionCallback(InputManager.PlayerInputType.Dodge,        InputManager.InputPhase.Performed, OnDodgeInput);
            input.AddActionCallback(InputManager.PlayerInputType.SwitchTarget, InputManager.InputPhase.Performed, OnSwitchTargetInput);

            _charaController.Setup();
            Combat.ResetState();
        }

        public void Reset()
        {
            gameObject.SetActive(true);
            _charaController.Setup();
            Combat.ResetState();
            Resonance.ResetPips();
            _lockedTarget = null;
            _dodgeCooldown = 0f;
        }

        /// <summary>Takes input away until the same owner calls RemoveInputLock. Adding an
        /// owner that already holds a lock is a no-op.</summary>
        public void AddInputLock(object owner)
        {
            var wasEnabled = InputEnabled;
            _inputLocks.Add(owner);
            if (wasEnabled)
            {
                _isAiming = false;
                _charaController.SetMoveVector(Vector3.zero);
            }
        }

        public void RemoveInputLock(object owner)
        {
            _inputLocks.Remove(owner);
        }

        /// <summary>Puts a spell in a slot: 0 is the Mote (cast on its own), 1-3 are Q/E/R.</summary>
        public void SetSpell(int index, UnitSpellInstance spell)
        {
            if (index < 0 || index >= _spells.Length)
            {
                Debug.LogError($"[PlayerController] Spell slot index {index} out of range");
                return;
            }
            _spells[index] = spell;
            if (spell != null && index == MoteSlot)
            {
                spell.Autocast = true;
            }
            SpellSlotChanged?.Invoke(index, spell);
        }

        public UnitSpellInstance GetSpell(int index)
        {
            return (index >= 0 && index < _spells.Length) ? _spells[index] : null;
        }

        /// <summary>Casts the spell in a slot. Used by the HUD's buttons and the Q/E/R keys.</summary>
        public bool CastSpellSlot(int index)
        {
            var spell = GetSpell(index);
            if (spell == null || !spell.IsReady)
                return false;

            if (spell.Info.TargetingType == SpellTargetingType.TargetPosition)
            {
                // With a target, aimed spells go to its feet (SPEC.md, Controls); with none, aim.
                if (CurrentTarget != null)
                {
                    return TryCastAt(spell, index, CurrentTarget, CurrentTarget.transform.position);
                }
                BeginAiming(spell, index);
                return true;
            }

            return TryCastSpell(spell, index);
        }

        private void Update()
        {
            if (_dodgeCooldown > 0f)
            {
                _dodgeCooldown -= Time.deltaTime;
            }

            if (!Unit.IsAlive || !InputEnabled) return;

            UpdateMoveVector();
            UpdateTarget();
            TickSpells();
            AutocastMote();

            if (_isAiming)
                UpdateAiming();
        }

        private void UpdateMoveVector()
        {
            var inputVec = InputManager.Instance.PlayerInput.actions["Move"].ReadValue<Vector2>();
            _charaController.SetMoveVector(new Vector3(inputVec.x, 0f, inputVec.y));
        }

        private void TickSpells()
        {
            foreach (var spell in _spells)
                spell?.Tick(Time.deltaTime);
        }

        private void AutocastMote()
        {
            var mote = _spells[MoteSlot];
            if (mote != null && mote.Autocast && CurrentTarget != null && mote.IsReady
                && (CurrentTarget.transform.position - transform.position).sqrMagnitude <= mote.Info.Range * mote.Info.Range)
                TryCastSpell(mote, MoteSlot);
        }

        private void OnAttackInput(InputAction.CallbackContext context)
        {
            if (!InputEnabled) return;

            if (_isAiming)
            {
                ConfirmAiming();
            }
        }

        private void OnSpellInput(int index)
        {
            if (!InputEnabled || !Unit.IsAlive) return;

            if (GetSpell(index) == null)
            {
                Debug.LogWarning($"[PlayerController] No spell prepared in slot {index}");
                return;
            }
            CastSpellSlot(index);
        }

        // --- Dodge (SPEC.md, Dodge) ---

        private void OnDodgeInput(InputAction.CallbackContext context)
        {
            if (!InputEnabled || !Unit.IsAlive || _dodgeCooldown > 0f) return;

            var tuning = CombatSettings.Asset;
            var input = InputManager.Instance.PlayerInput.actions["Move"].ReadValue<Vector2>();
            var direction = input.sqrMagnitude > 0.01f ? new Vector3(input.x, 0f, input.y).normalized : -transform.forward;

            _dodgeCooldown = tuning.DodgeCooldown;
            _charaController.Model.AddDisplacement(direction * tuning.DodgeDistance, tuning.DodgeDuration);
            InvulnerableFor(tuning.DodgeInvulnerableSeconds).Forget();
        }

        private async UniTaskVoid InvulnerableFor(float seconds)
        {
            var owner = ModifierOwnerId.New();
            Unit.Modifiers.Add(new Modifier(ModifierType.Invulnerable, ModifierOperation.Flag, 0f, owner));
            try
            {
                await UniTask.Delay(TimeSpan.FromSeconds(seconds), cancellationToken: this.GetCancellationTokenOnDestroy());
            }
            finally
            {
                Unit.Modifiers.RemoveAll(owner);
            }
        }

        private void OnKnockbackRequested(Vector3 displacement, float seconds)
        {
            _charaController.Model.AddDisplacement(displacement, seconds);
        }

        // --- Targeting (SPEC.md, Controls) ---

        private void UpdateTarget()
        {
            if (_lockedTarget != null && !IsValidTarget(_lockedTarget))
            {
                _lockedTarget = null;
            }
            CurrentTarget = _lockedTarget != null ? _lockedTarget : FindAutoTarget();
        }

        /// <summary>Tab: the next enemy by threat, then distance; the pick holds until it dies.</summary>
        private void OnSwitchTargetInput(InputAction.CallbackContext context)
        {
            if (!InputEnabled) return;

            var candidates = FindTargets();
            if (candidates.Count == 0)
            {
                _lockedTarget = null;
                return;
            }
            int current = CurrentTarget != null ? candidates.IndexOf(CurrentTarget) : -1;
            _lockedTarget = candidates[(current + 1) % candidates.Count];
            CurrentTarget = _lockedTarget;
        }

        private bool IsValidTarget(Unit unit)
        {
            return unit != null && unit.IsAlive && unit.gameObject.activeInHierarchy && unit.TeamId != Unit.TeamId
                && (unit.transform.position - transform.position).sqrMagnitude <= TargetRange * TargetRange;
        }

        /// <summary>Enemies in range, highest threat first, ties by distance.</summary>
        private List<Unit> FindTargets()
        {
            var hits = Physics.OverlapSphere(transform.position, TargetRange, LayerMask.GetMask("Character"));
            var found = new List<Unit>();
            foreach (var hit in hits)
            {
                var unit = hit.GetComponentInParent<Unit>();
                if (unit != null && unit != Unit && !found.Contains(unit) && IsValidTarget(unit))
                {
                    found.Add(unit);
                }
            }
            var origin = transform.position;
            found.Sort((a, b) =>
            {
                int byThreat = b.ThreatRating.CompareTo(a.ThreatRating);
                return byThreat != 0
                    ? byThreat
                    : (a.transform.position - origin).sqrMagnitude.CompareTo((b.transform.position - origin).sqrMagnitude);
            });
            return found;
        }

        private Unit FindAutoTarget()
        {
            var targets = FindTargets();
            return targets.Count > 0 ? targets[0] : null;
        }

        // --- Casting ---

        // Enters aiming mode instead of casting immediately - the next Attack
        // (left-click) confirms the raycast ground position and casts from there.
        private void BeginAiming(UnitSpellInstance spell, int slot)
        {
            _aimingSpell = spell;
            _aimingSlot = slot;
            _isAiming = true;
            _aimPosition = transform.position + transform.forward * spell.Info.Range;
        }

        private void UpdateAiming()
        {
            var screenPos = InputManager.Instance.PlayerInput.actions["MovePointer"].ReadValue<Vector2>();
            var ray = Camera.main.ScreenPointToRay(screenPos);
            if (Physics.Raycast(ray, out var hit, 200f, _groundLayerMask))
            {
                _aimPosition = hit.point;
            }
        }

        private void ConfirmAiming()
        {
            _isAiming = false;
            var spell = _aimingSpell;
            _aimingSpell = null;
            TryCastAt(spell, _aimingSlot, null, _aimPosition);
        }

        private bool TryCastSpell(UnitSpellInstance spell, int slot)
        {
            var targetPos = CurrentTarget != null
                ? CurrentTarget.transform.position
                : transform.position + transform.forward * spell.Info.Range;
            return TryCastAt(spell, slot, CurrentTarget, targetPos);
        }

        private bool TryCastAt(UnitSpellInstance spell, int slot, Unit target, Vector3 targetPos)
        {
            if (spell == null || !spell.IsReady)
                return false;

            bool prepared = slot != MoteSlot;
            var context = new SpellCastContext
            {
                Info           = spell.Info,
                Caster         = Unit,
                Target         = target,
                CastPosition   = transform.position,
                TargetPosition = targetPos,
                IsPrepared     = prepared,
                // Full Resonance empowers the next prepared spell and is spent by it.
                IsEmpowered    = prepared && Resonance.TryEmpower(),
            };
            FaceToward(targetPos);
            return spell.TryCast(context);
        }

        private void FaceToward(Vector3 position)
        {
            var dir = position - transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.001f)
            {
                transform.rotation = Quaternion.LookRotation(dir, Vector3.up);
            }
        }

        private void OnDeathAnimationFinished()
        {
            gameObject.SetActive(false);
            Died?.Invoke();
        }
    }
}
