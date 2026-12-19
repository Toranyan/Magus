using System;
using UnityEngine;
using tora.eventbus;
using magus.combat;
using magus.master;

namespace magus.battle
{
    /// <summary>
    /// The combat state of one unit, player or enemy: its element, Stagger, Poise, statuses and
    /// ward, and the judge of every hit it receives (SPEC.md, Spell kinds and enemy intents,
    /// Elements). The rules themselves are in magus.combat (HitJudge, WardJudge); this applies
    /// what they decide.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Unit))]
    public class CombatUnit : MonoBehaviour, IHitInterceptor
    {
        [SerializeField] private ElementType _element;
        [Tooltip("Poise pips for elites and bosses; 0 for ordinary units.")]
        [SerializeField] private int _maxPoise;

        private Unit _unit;
        private StatusEffectController _statuses;
        private IntentRunner _intentsCache;
        private UnitWard _wardCache;
        private PlayerResonance _resonanceCache;

        // Looked up when first needed: controllers add these at runtime, in any order.
        private IntentRunner _intents => _intentsCache != null ? _intentsCache : (_intentsCache = ComponentLookup.Find<IntentRunner>(this));
        private UnitWard _ward => _wardCache != null ? _wardCache : (_wardCache = ComponentLookup.Find<UnitWard>(this));
        private PlayerResonance _resonance => _resonanceCache != null ? _resonanceCache : (_resonanceCache = ComponentLookup.Find<PlayerResonance>(this));
        private PoiseMeter _poise;

        private static readonly System.Collections.Generic.List<CombatUnit> _all = new System.Collections.Generic.List<CombatUnit>();

        /// <summary>Every active combat unit (the HUD's enemy markers walk this).</summary>
        public static System.Collections.Generic.IReadOnlyList<CombatUnit> All => _all;
        private float _staggerRemaining;

        public Unit Unit => _unit;
        public ElementType Element => _element;
        public IntentRunner Intents => _intents;
        public StatusEffectController Statuses => _statuses;
        public UnitWard Ward => _ward;
        public PlayerResonance Resonance => _resonance;
        public bool HasPoise => _poise != null;
        public int PoisePips => _poise?.Pips ?? 0;
        public int MaxPoise => _poise?.Max ?? 0;
        public bool IsStaggered => _staggerRemaining > 0f;
        public float StaggerRemaining => _staggerRemaining;

        /// <summary>Seconds of Stagger just applied.</summary>
        public event Action<float> Staggered;
        /// <summary>A push to apply to this unit: displacement and seconds. The unit's controller
        /// moves it (CombatUnit doesn't know about movement).</summary>
        public event Action<Vector3, float> KnockbackRequested;

        private void Awake()
        {
            _unit = GetComponent<Unit>();
            _statuses = GetComponent<StatusEffectController>();
            if (_statuses == null)
            {
                _statuses = gameObject.AddComponent<StatusEffectController>();
            }
            _unit.SetHitInterceptor(this);
            _statuses.Applied += OnStatusApplied;
            ConfigurePoise();
        }

        private void OnEnable()
        {
            _all.Add(this);
        }

        private void OnDisable()
        {
            _all.Remove(this);
        }

        private void OnDestroy()
        {
            if (_statuses != null)
            {
                _statuses.Applied -= OnStatusApplied;
            }
        }

        /// <summary>Sets the element and Poise from data (EnemyController does this from its
        /// EnemyMasterData before Setup).</summary>
        public void Configure(ElementType element, int maxPoise)
        {
            _element = element;
            _maxPoise = maxPoise;
            ConfigurePoise();
        }

        /// <summary>Back to a fresh state: no Stagger, full Poise, no statuses.</summary>
        public void ResetState()
        {
            _staggerRemaining = 0f;
            ConfigurePoise();
            _statuses.Clear();
            _ward?.Lower();
        }

        private void ConfigurePoise()
        {
            _poise = _maxPoise > 0 ? new PoiseMeter(_maxPoise) : null;
        }

        private void Update()
        {
            if (_staggerRemaining > 0f)
            {
                _staggerRemaining = Mathf.Max(0f, _staggerRemaining - Time.deltaTime);
            }
        }

        public void Stagger(float seconds)
        {
            if (seconds <= 0f || !_unit.IsAlive)
            {
                return;
            }
            _staggerRemaining = Mathf.Max(_staggerRemaining, seconds);
            _intents?.Interrupt();
            Staggered?.Invoke(seconds);
        }

        /// <summary>Removes Poise pips; Staggers if that breaks it.</summary>
        public void DamagePoise(int pips)
        {
            if (_poise == null || pips <= 0)
            {
                return;
            }
            if (_poise.Damage(pips))
            {
                Stagger(CombatSettings.Tuning.PoiseStaggerSeconds);
            }
        }

        public void RequestKnockback(Vector3 displacement, float seconds)
        {
            KnockbackRequested?.Invoke(displacement, seconds);
        }

        public ElementSet ElementalStatuses()
        {
            var set = ElementSet.Empty;
            foreach (var status in _statuses.Active)
            {
                if (status.Data.IsElemental)
                {
                    set = set.With(status.Data.Element.ToCore());
                }
            }
            return set;
        }

        /// <summary>Applies an element's status, unless it's this unit's own element or the
        /// opposing status is on it (opposed statuses never sit together; a hit that meets the
        /// opposing status ruptures it instead, in HitJudge).</summary>
        public void ApplyElementalStatus(ElementType element, bool empowered)
        {
            if (element == _element && _intents != null)
            {
                return;
            }
            if (ElementalStatuses().Has(Elements.Opposite(element.ToCore())))
            {
                return;
            }
            var id = CombatSettings.Asset.StatusIdFor(element);
            if (string.IsNullOrEmpty(id))
            {
                return;
            }
            var data = MasterData.GetMasterData<StatusEffectMasterData>(id);
            if (data == null)
            {
                return;
            }
            var instance = _statuses.Apply(data);
            if (empowered && instance != null)
            {
                instance.ExtendDuration();
            }
        }

        public bool Intercept(Unit unit, ref DamageInfo info)
        {
            if (info.Spell != null && info.Spell.Caster != null && info.Spell.Caster != _unit)
            {
                JudgeSpellHit(ref info);
                return true;
            }

            if (_ward != null && _ward.IsActive)
            {
                JudgeWardedHit(info);
                return false;
            }

            // Any other hit: an enemy intent on the player, a Rupture splash routed here, etc.
            var tuning = CombatSettings.Tuning;
            if (info.Type != DamageType.True)
            {
                if (_intents != null && _intents.IsGuarding)
                {
                    info.Amount *= tuning.GuardDamageMultiplier;
                }
                if (IsStaggered)
                {
                    info.Amount *= tuning.StaggerDamageMultiplier;
                }
            }
            return true;
        }

        private TargetState CurrentTargetState()
        {
            return new TargetState
            {
                Element = _element.ToCore(),
                Intent = _intents != null ? _intents.CurrentKind : IntentKind.None,
                Phase = _intents != null ? _intents.Phase : IntentPhase.Idle,
                IsStaggered = IsStaggered,
                Statuses = ElementalStatuses(),
                HasPoise = HasPoise,
            };
        }

        private void JudgeSpellHit(ref DamageInfo info)
        {
            var payload = info.Spell;
            var tuning = CombatSettings.Tuning;
            var result = HitJudge.Judge(payload.ToHit(info.Amount), CurrentTargetState(), tuning);
            info.Amount = result.Damage;

            if (result.IsCounter)
            {
                _intents?.Interrupt();
                PayCaster(payload, result.RefundsCooldown, payload.Cast.ClaimCounterResonance(result.CounterResonance));
                EventBus.Publish(new CounterLandedEvent
                {
                    Target = _unit,
                    Position = HeadPosition(),
                    Intent = result.CounteredIntent,
                    IsPerfect = result.IsPerfect,
                });
            }

            if (result.IsRupture)
            {
                RemoveElementalStatus(result.RupturedStatus.ToBattle());
                info.Amount += result.RuptureDamage;
                Splash(result.RuptureSplashDamage, result.RuptureSplashRadius, payload.Caster, result.RupturedStatus.ToBattle());
                PayCaster(payload, false, payload.Cast.ClaimRuptureResonance(result.RuptureResonance));
                EventBus.Publish(new RuptureEvent
                {
                    Target = _unit,
                    Position = HeadPosition(),
                    Status = result.RupturedStatus,
                    Name = Elements.RuptureName(result.RupturedStatus),
                });
            }

            if (result.AppliesStatus)
            {
                ApplyElementalStatus(result.StatusApplied.ToBattle(), payload.IsEmpowered);
            }

            if (result.StaggerSeconds > 0f)
            {
                Stagger(result.StaggerSeconds);
            }
            DamagePoise(result.PoiseDamage);

            if (payload.Info.Knockback > 0f && payload.Caster != null)
            {
                var away = transform.position - payload.Caster.transform.position;
                away.y = 0f;
                RequestKnockback(away.normalized * payload.Info.Knockback, 0.2f);
            }
        }

        private void JudgeWardedHit(DamageInfo info)
        {
            var intent = info.Intent;
            var attacker = intent?.Attacker;
            var ward = _ward.Payload;
            var tuning = CombatSettings.Tuning;
            var result = WardJudge.Judge(new WardedHit
            {
                WardActive = true,
                WardElement = _ward.Element.ToCore(),
                WardEmpowered = _ward.IsEmpowered,
                FromAttackIntent = intent != null && intent.IsAttack && attacker != null,
                AttackerElement = intent != null ? intent.Element.ToCore() : magus.combat.Element.Fire,
                AttackerHasPoise = attacker != null && attacker.HasPoise,
            }, tuning);

            if (!result.IsCounter || ward == null)
            {
                return;
            }

            attacker.Intents?.Interrupt();
            if (result.StaggerSeconds > 0f)
            {
                attacker.Stagger(result.StaggerSeconds);
            }
            attacker.DamagePoise(result.PoiseDamage);
            PayCaster(ward, result.RefundsCooldown, ward.Cast.ClaimCounterResonance(result.CounterResonance));

            // The ward's own punish (SPEC.md, Spells: Backdraft, Bubble, Updraft).
            if (ward.Info.WardCounterDamage > 0f)
            {
                float damage = ward.Info.WardCounterDamage * (ward.IsEmpowered ? tuning.EmpoweredDamageMultiplier : 1f);
                attacker.Unit.ReceiveDirectDamage(new DamageInfo
                {
                    Amount = damage,
                    Type = DamageType.Magical,
                    Element = ward.Info.Element,
                    Source = _unit,
                    SourceTeamId = _unit.TeamId,
                    HitPosition = attacker.HeadPosition(),
                });
            }
            if (ward.Info.WardCounterStatus)
            {
                attacker.ApplyElementalStatus(ward.Info.Element, ward.IsEmpowered);
            }
            if (ward.Info.Knockback > 0f)
            {
                var away = attacker.transform.position - transform.position;
                away.y = 0f;
                attacker.RequestKnockback(away.normalized * ward.Info.Knockback, 0.25f);
            }
            if (ward.Info.WardReflects && !string.IsNullOrEmpty(intent.ProjectileId))
            {
                Reflector.SendBack(intent, _unit, attacker);
            }

            EventBus.Publish(new CounterLandedEvent
            {
                Target = attacker.Unit,
                Position = attacker.HeadPosition(),
                Intent = IntentKind.Attack,
                IsPerfect = result.IsPerfect,
            });
        }

        private static void PayCaster(SpellHitPayload payload, bool refund, int resonance)
        {
            if (refund && payload.Cast.TryClaimRefund())
            {
                payload.Instance?.RefundCooldown();
            }
            if (resonance > 0)
            {
                payload.CasterCombat?.Resonance?.Add(resonance);
            }
        }

        private void RemoveElementalStatus(ElementType element)
        {
            for (int i = _statuses.Active.Count - 1; i >= 0; i--)
            {
                var status = _statuses.Active[i];
                if (status.Data.IsElemental && status.Data.Element == element)
                {
                    _statuses.RemoveInstance(status);
                }
            }
        }

        private void Splash(float damage, float radius, Unit caster, ElementType element)
        {
            if (damage <= 0f || radius <= 0f)
            {
                return;
            }
            var hits = Physics.OverlapSphere(transform.position, radius, LayerMask.GetMask("Character"));
            foreach (var hit in hits)
            {
                var other = hit.GetComponentInParent<Unit>();
                if (other == null || other == _unit || !other.IsAlive)
                {
                    continue;
                }
                if (caster != null && other.TeamId == caster.TeamId)
                {
                    continue;
                }
                other.ReceiveDirectDamage(new DamageInfo
                {
                    Amount = damage,
                    Type = DamageType.Magical,
                    Element = element,
                    Source = caster,
                    SourceTeamId = caster != null ? caster.TeamId : -1,
                    HitPosition = other.transform.position + Vector3.up,
                });
            }
        }

        private void OnStatusApplied(StatusEffectInstance instance)
        {
            if (instance.Data.TickDamage <= 0f)
            {
                return;
            }
            instance.Ticked += OnStatusTicked;
        }

        private void OnStatusTicked(StatusEffectInstance instance)
        {
            _unit.ReceiveDirectDamage(new DamageInfo
            {
                Amount = instance.Data.TickDamage,
                Type = DamageType.True,
                Element = instance.Data.Element,
                HitPosition = HeadPosition(),
            });
        }

        public Vector3 HeadPosition() => transform.position + Vector3.up * 2f;
    }
}
