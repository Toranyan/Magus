using System;
using Cysharp.Threading.Tasks;
using UnityEngine;
using magus.combat;

namespace magus.battle
{
    /// <summary>
    /// Plays an enemy's intents in order, each through windup, active and recovery (SPEC.md,
    /// Intents), and delivers what each does. EnemyController decides when to start the next
    /// one and moves the enemy; this never moves it, it asks through MoveRequested.
    /// </summary>
    [DisallowMultipleComponent]
    public class IntentRunner : MonoBehaviour
    {
        private Unit _unit;
        private CombatUnit _combatCache;
        private CombatUnit _combat => _combatCache != null ? _combatCache : (_combatCache = ComponentLookup.Find<CombatUnit>(this));
        private IntentDefinition[] _pattern = Array.Empty<IntentDefinition>();
        private int _next;
        private float _phaseRemaining;
        private float _phaseDuration;
        private Unit _target;
        private bool _surge;
        private bool _channelIsSurge;

        public IntentDefinition Current { get; private set; }
        public IntentPhase Phase { get; private set; } = IntentPhase.Idle;
        public IntentKind CurrentKind => Current != null && Phase != IntentPhase.Idle && Phase != IntentPhase.Recovery ? Current.Kind : IntentKind.None;
        public bool IsBusy => Phase != IntentPhase.Idle;
        public bool IsGuarding => Current != null && Current.Kind == IntentKind.Guard && Phase == IntentPhase.Active;
        /// <summary>0 to 1 through the current phase.</summary>
        public float PhaseProgress => _phaseDuration > 0f ? 1f - Mathf.Clamp01(_phaseRemaining / _phaseDuration) : 1f;
        /// <summary>The name shown for the current intent (Mend or Surge for MendOrSurge).</summary>
        public string CurrentName => Current == null ? null : (Current.Effect == ChannelEffect.MendOrSurge ? (_channelIsSurge ? "Surge" : "Mend") : Current.Name);

        public event Action<IntentRunner> IntentStarted;
        public event Action<IntentRunner> PhaseChanged;
        /// <summary>True if the intent was interrupted (countered or Staggered).</summary>
        public event Action<IntentRunner, bool> IntentEnded;
        /// <summary>A displacement over seconds (a lunge); the controller moves the unit.</summary>
        public event Action<Vector3, float> MoveRequested;

        private void Awake()
        {
            _unit = GetComponent<Unit>();
        }

        public void Setup(IntentDefinition[] pattern)
        {
            _pattern = pattern ?? Array.Empty<IntentDefinition>();
            _next = 0;
            _surge = false;
            Current = null;
            Phase = IntentPhase.Idle;
        }

        public IntentDefinition PeekNext()
        {
            return _pattern.Length == 0 ? null : _pattern[_next % _pattern.Length];
        }

        /// <summary>Starts the next intent at the target, if idle and in its range.</summary>
        public bool TryStartNext(Unit target)
        {
            var next = PeekNext();
            if (IsBusy || next == null || target == null || !_unit.IsAlive)
            {
                return false;
            }
            if (Flat(target.transform.position - transform.position).magnitude > next.Range)
            {
                return false;
            }

            _next = (_next + 1) % _pattern.Length;
            _target = target;
            Current = next;
            _channelIsSurge = next.Kind == IntentKind.Channel && next.Effect == ChannelEffect.MendOrSurge && !HasAlliesNear(next.EffectRadius);
            float windup = _unit.Modifiers.Resolve(ModifierType.WindupTime, next.Windup);
            EnterPhase(IntentPhase.Windup, windup);
            IntentStarted?.Invoke(this);
            return true;
        }

        /// <summary>Cancels the current intent with no effect: it was countered, or the unit was
        /// Staggered. A lunge in flight stops where it is.</summary>
        public void Interrupt()
        {
            if (!IsBusy)
            {
                return;
            }
            bool wasActing = Phase != IntentPhase.Recovery;
            Phase = IntentPhase.Idle;
            Current = null;
            PhaseChanged?.Invoke(this);
            IntentEnded?.Invoke(this, wasActing);
        }

        private void EnterPhase(IntentPhase phase, float seconds)
        {
            Phase = phase;
            _phaseDuration = Mathf.Max(0f, seconds);
            _phaseRemaining = _phaseDuration;
            PhaseChanged?.Invoke(this);
        }

        private void Update()
        {
            if (!IsBusy)
            {
                return;
            }
            if (!_unit.IsAlive)
            {
                Interrupt();
                return;
            }
            if (Phase == IntentPhase.Windup && _target != null)
            {
                FaceTarget();
            }

            _phaseRemaining -= Time.deltaTime;
            if (_phaseRemaining > 0f)
            {
                return;
            }

            switch (Phase)
            {
                case IntentPhase.Windup:
                    EnterPhase(IntentPhase.Active, Current.Active);
                    OnActiveBegan();
                    break;
                case IntentPhase.Active:
                    var finished = Current;
                    OnActiveEnded();
                    if (Current == finished)
                    {
                        EnterPhase(IntentPhase.Recovery, finished.Recovery);
                    }
                    break;
                case IntentPhase.Recovery:
                    Phase = IntentPhase.Idle;
                    Current = null;
                    PhaseChanged?.Invoke(this);
                    IntentEnded?.Invoke(this, false);
                    break;
            }
        }

        private void OnActiveBegan()
        {
            if (Current.Kind != IntentKind.Attack)
            {
                return;
            }
            switch (Current.Form)
            {
                case AttackForm.Strike:
                    HitTargetWithin(Current.Radius, requireFront: true);
                    break;
                case AttackForm.AreaAroundSelf:
                    HitTargetWithin(Current.Radius, requireFront: false);
                    break;
                case AttackForm.Projectile:
                    FireProjectiles();
                    break;
                case AttackForm.Lunge:
                    MoveRequested?.Invoke(transform.forward * Current.LungeDistance, Mathf.Max(0.05f, Current.Active));
                    break;
            }
        }

        private void OnActiveEnded()
        {
            if (Current.Kind == IntentKind.Attack && Current.Form == AttackForm.Lunge)
            {
                HitTargetWithin(Current.Radius, requireFront: false);
            }
            else if (Current.Kind == IntentKind.Channel)
            {
                FinishChannel();
            }
        }

        private void FinishChannel()
        {
            if (Current.Effect != ChannelEffect.MendOrSurge)
            {
                return;
            }
            if (_channelIsSurge)
            {
                _surge = true;
                return;
            }
            foreach (var ally in AlliesNear(Current.EffectRadius))
            {
                ally.Heal(ally.MaxHp * Current.EffectAmount);
            }
        }

        private void HitTargetWithin(float radius, bool requireFront)
        {
            if (_target == null || !_target.IsAlive)
            {
                return;
            }
            var toTarget = Flat(_target.transform.position - transform.position);
            if (toTarget.magnitude > radius)
            {
                return;
            }
            if (requireFront && Vector3.Dot(transform.forward, toTarget.normalized) < 0.3f)
            {
                return;
            }
            var receiver = _target.GetComponentInChildren<DamageReceiver>();
            var info = new DamageInfo
            {
                Amount = Current.Damage,
                Type = DamageType.Magical,
                Element = _combat != null ? _combat.Element : ElementType.Fire,
                Source = _unit,
                SourceTeamId = _unit.TeamId,
                HitPosition = _target.transform.position + Vector3.up,
                Intent = MakePayload(),
            };
            if (receiver != null)
            {
                receiver.Damage(info);
            }
            else
            {
                _target.ReceiveDamage(info);
            }
        }

        private void FireProjectiles()
        {
            int count = Mathf.Max(1, Current.ProjectileCount);
            float spread = Current.SpreadAngle;
            if (_surge)
            {
                count = Mathf.Max(count, 3);
                spread = Mathf.Max(spread, 30f);
                _surge = false;
            }
            var aim = _target != null ? Flat(_target.transform.position - transform.position).normalized : transform.forward;
            for (int i = 0; i < count; i++)
            {
                float angle = count == 1 ? 0f : Mathf.Lerp(-spread * 0.5f, spread * 0.5f, i / (float)(count - 1));
                FireAsync(Quaternion.Euler(0f, angle, 0f) * aim, Current, MakePayload()).Forget();
            }
        }

        private async UniTaskVoid FireAsync(Vector3 direction, IntentDefinition definition, IntentHitPayload payload)
        {
            var manager = BattleController.Instance != null ? BattleController.Instance.ProjectileManager : null;
            if (manager == null || string.IsNullOrEmpty(definition.ProjectileId))
            {
                Debug.LogWarning($"[IntentRunner] {name}: no ProjectileManager or ProjectileId for {definition.Name}.");
                return;
            }
            var proj = await manager.CreateProjectile(definition.ProjectileId, _unit);
            if (!_unit.IsAlive)
            {
                proj.Kill(immediate: true);
                return;
            }
            proj.transform.SetParent(null);
            proj.transform.position = (_unit.ProjectileOrigin != null ? _unit.ProjectileOrigin.position : transform.position + Vector3.up);
            if (proj.DamageDealer != null)
            {
                proj.DamageDealer.Damage = definition.Damage;
                proj.DamageDealer.Element = payload.Element;
                proj.DamageDealer.SpellPayload = null;
                proj.DamageDealer.IntentPayload = payload;
            }
            proj.Setup(direction * definition.ProjectileSpeed);
        }

        private IntentHitPayload MakePayload()
        {
            return new IntentHitPayload
            {
                Runner = this,
                Attacker = _combat,
                Element = _combat != null ? _combat.Element : ElementType.Fire,
                IsAttack = Current != null && Current.Kind == IntentKind.Attack,
                Damage = Current != null ? Current.Damage : 0f,
                ProjectileId = Current != null && Current.Form == AttackForm.Projectile ? Current.ProjectileId : null,
                ProjectileSpeed = Current != null ? Current.ProjectileSpeed : 0f,
            };
        }

        private void FaceTarget()
        {
            var dir = Flat(_target.transform.position - transform.position);
            if (dir.sqrMagnitude > 0.001f)
            {
                transform.rotation = Quaternion.LookRotation(dir, Vector3.up);
            }
        }

        private bool HasAlliesNear(float radius)
        {
            foreach (var _ in AlliesNear(radius))
            {
                return true;
            }
            return false;
        }

        private System.Collections.Generic.IEnumerable<Unit> AlliesNear(float radius)
        {
            var hits = Physics.OverlapSphere(transform.position, radius, LayerMask.GetMask("Character"));
            var seen = new System.Collections.Generic.HashSet<Unit>();
            foreach (var hit in hits)
            {
                var other = hit.GetComponentInParent<Unit>();
                if (other == null || other == _unit || !other.IsAlive || other.TeamId != _unit.TeamId || !seen.Add(other))
                {
                    continue;
                }
                yield return other;
            }
        }

        private static Vector3 Flat(Vector3 v)
        {
            v.y = 0f;
            return v;
        }
    }
}
