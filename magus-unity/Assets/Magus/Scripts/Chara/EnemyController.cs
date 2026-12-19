using System;
using UnityEngine;
using magus.battle;
using magus.combat;
using magus.master;

namespace magus.chara
{
    /// <summary>
    /// Drives an enemy: finds a target, moves to the range its next intent needs, and starts
    /// intents from its pattern (SPEC.md, Enemies). The intents themselves run in IntentRunner;
    /// counters, Stagger and statuses in CombatUnit. Stands still while an intent runs or while
    /// Staggered.
    /// </summary>
    public class EnemyController : MonoBehaviour
    {
        [SerializeField] private GameCharaController _charaController;
        [Tooltip("The enemy's stats and intent pattern. Without one, it only wanders.")]
        [SerializeField] private EnemyMasterDataUnity _data;
        [Tooltip("Used only when there is no data asset.")]
        [SerializeField] private float _detectRange = 20f;

        [Header("Idle Wander")]
        [SerializeField] private float _wanderRadius = 3f;
        [SerializeField] private float _wanderIntervalMin = 2f;
        [SerializeField] private float _wanderIntervalMax = 5f;

        private EnemyMasterData _assigned;
        private Unit _target;
        private CombatUnit _combat;
        private IntentRunner _intents;
        private Vector3 _wanderOrigin;
        private Vector3 _wanderTarget;
        private float _nextWanderPickTime;

        public event Action<EnemyController> Killed;

        public EnemyMasterData Data => _assigned ?? (_data != null ? _data.Data : null);

        /// <summary>Gives a spawned enemy its data (SandboxSpawner, room spawners) and restarts it.</summary>
        public void Configure(EnemyMasterData data)
        {
            _assigned = data;
            if (isActiveAndEnabled)
            {
                Setup();
            }
        }
        public Unit Target => _target;
        private Unit Unit => _charaController.Unit;

        private void Awake()
        {
            // Added here if the prefab lacks them, so an old enemy prefab only needs its data asset.
            _intents = GetComponent<IntentRunner>();
            if (_intents == null)
            {
                _intents = gameObject.AddComponent<IntentRunner>();
            }
            _combat = GetComponent<CombatUnit>();
            if (_combat == null)
            {
                _combat = gameObject.AddComponent<CombatUnit>();
            }
            _charaController.Killed += OnUnitKilled;
            _charaController.DeathAnimationFinished += OnDeathAnimationFinished;
            _combat.KnockbackRequested += OnMoveRequested;
            _intents.MoveRequested += OnMoveRequested;
        }

        private void OnDestroy()
        {
            _combat.KnockbackRequested -= OnMoveRequested;
            _intents.MoveRequested -= OnMoveRequested;
        }

        private void OnEnable()
        {
            Setup();
        }

        private void Setup()
        {
            var data = Data;
            if (data != null)
            {
                Unit.ApplyStats(data.MaxHp, data.ThreatRating);
                _charaController.Model.SetBaseMoveSpeed(data.MoveSpeed);
                _combat.Configure(data.Element, data.MaxPoise);
                _intents.Setup(data.Intents);
            }
            _charaController.Setup();
            _combat.ResetState();
            _target = null;
            _wanderOrigin = transform.position;
            _nextWanderPickTime = Time.time;
        }

        private void Update()
        {
            if (!Unit.IsAlive) return;

            if (_combat.IsStaggered || _intents.IsBusy)
            {
                _charaController.SetMoveVector(Vector3.zero);
                return;
            }

            if (!IsTargetValid())
            {
                _target = FindTarget();
            }
            if (_target == null)
            {
                Wander();
                return;
            }
            Engage();
        }

        private void Engage()
        {
            var next = _intents.PeekNext();
            var toTarget = _target.transform.position - transform.position;
            toTarget.y = 0f;
            float distance = toTarget.magnitude;
            var data = Data;

            if (next != null && _intents.TryStartNext(_target))
            {
                _charaController.SetMoveVector(Vector3.zero);
                return;
            }

            bool ranged = data != null && data.PreferredRangeMax > 0f;
            if (ranged && distance < data.PreferredRangeMin)
            {
                _charaController.SetMoveVector(-toTarget.normalized);
                return;
            }
            float wanted = ranged ? data.PreferredRangeMax : (next != null ? next.Range * 0.8f : 2f);
            if (distance > wanted)
            {
                _charaController.MoveToPosition(_target.transform.position, wanted, _target.transform);
                return;
            }
            _charaController.SetMoveVector(Vector3.zero);
            if (toTarget.sqrMagnitude > 0.001f)
            {
                transform.rotation = Quaternion.LookRotation(toTarget, Vector3.up);
            }
        }

        private void Wander()
        {
            if (Time.time >= _nextWanderPickTime)
            {
                Vector2 offset = UnityEngine.Random.insideUnitCircle * _wanderRadius;
                _wanderTarget = _wanderOrigin + new Vector3(offset.x, 0f, offset.y);
                _nextWanderPickTime = Time.time + UnityEngine.Random.Range(_wanderIntervalMin, _wanderIntervalMax);
            }
            _charaController.MoveToPosition(_wanderTarget);
        }

        private void OnMoveRequested(Vector3 displacement, float seconds)
        {
            _charaController.Model.AddDisplacement(displacement, seconds);
        }

        private bool IsTargetValid()
        {
            return _target != null && _target.IsAlive && _target.gameObject.activeInHierarchy;
        }

        private Unit FindTarget()
        {
            float range = Data != null ? Data.DetectRange : _detectRange;
            var colliders = Physics.OverlapSphere(transform.position, range, LayerMask.GetMask("Character"));
            Unit closest = null;
            float closestDistSqr = float.MaxValue;
            foreach (var col in colliders)
            {
                var unit = col.GetComponentInParent<Unit>();
                if (unit == null || unit == Unit || unit.TeamId == Unit.TeamId || !unit.IsAlive)
                    continue;
                float distSqr = (unit.transform.position - transform.position).sqrMagnitude;
                if (distSqr < closestDistSqr)
                {
                    closest = unit;
                    closestDistSqr = distSqr;
                }
            }
            return closest;
        }

        private void OnUnitKilled()
        {
            _intents.Interrupt();
            Killed?.Invoke(this);
        }

        private void OnDeathAnimationFinished()
        {
            var handle = GetComponent<PoolableHandler>();
            if (handle)
                handle.ReturnToPool();
            gameObject.SetActive(false);
        }
    }
}
