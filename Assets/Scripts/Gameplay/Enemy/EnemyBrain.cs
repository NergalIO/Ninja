using UnityEngine;
using Ninja.Gameplay.Enemy.States;
using Ninja.Gameplay.VFX;
using Ninja.Gameplay.Utils;
using Ninja.Core.Audio;
using Ninja.Core.Audio.Models;

namespace Ninja.Gameplay.Enemy
{
    /// <summary>
    /// Orchestrates enemy behaviour (state machine) using separate components (SOLID).
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(EnemyNavAgent2D))]
    public sealed class EnemyBrain : MonoBehaviour
    {
        private enum BrainState
        {
            Patrol,
            LookAround,
            AlertInvestigate,
            Chase
        }

        [Header("References")]
        [SerializeField] private string playerTag = "Player";
        [SerializeField] private Transform eyePoint;

        [Header("Speeds")]
        [SerializeField] private float patrolSpeed = 2.0f;
        [SerializeField] private float alertSpeed = 3.25f;
        [SerializeField] private float chaseSpeed = 4.5f;

        [Header("Look Around")]
        [SerializeField] private float defaultLookAroundSeconds = 3f;
        [SerializeField] private float defaultLookSweepAngleDeg = 90f;

        [Header("Chase")]
        [SerializeField] private float forgetAfterSeconds = 5f;

        private EnemyNavAgent2D _nav;
        private EnemyPatrolRoute _patrol;
        private EnemyLookController _look;
        private EnemyVisionSensor2D _vision;
        private EnemyHearingReceiver _hearing;
        private EnemyDetectionMeter _detection;

        private EnemyContext _ctx;

        private IEnemyState _patrolState;
        private IEnemyState _lookState;
        private IEnemyState _alertState;
        private IEnemyState _chaseState;
        private IEnemyState _current;
        private BrainState _currentId;

        public float Detection01 => _ctx != null ? _ctx.Detection01 : 0f;
        public Vector3 LastSeenPos => _ctx != null ? _ctx.LastSeenPlayerPos : transform.position;
        public Vector3 LastHeardPos => _ctx != null ? _ctx.LastHeardPos : transform.position;
        public Vector3 InvestigateTarget => _ctx != null ? _ctx.InvestigateTarget : transform.position;
        public bool SeesPlayer => _ctx != null && _ctx.SeesPlayer;
        public bool HearsPlayer => _ctx != null && _ctx.HearsPlayer;

        private void Awake()
        {
            _nav = GetComponent<EnemyNavAgent2D>();
            _patrol = GetComponent<EnemyPatrolRoute>();
            _look = GetComponent<EnemyLookController>();
            _vision = GetComponent<EnemyVisionSensor2D>();
            _hearing = GetComponent<EnemyHearingReceiver>();
            _detection = GetComponent<EnemyDetectionMeter>();

            if (_look == null) _look = gameObject.AddComponent<EnemyLookController>();
            if (_vision == null) _vision = gameObject.AddComponent<EnemyVisionSensor2D>();
            if (_detection == null) _detection = gameObject.AddComponent<EnemyDetectionMeter>();
            if (_hearing == null) _hearing = gameObject.AddComponent<EnemyHearingReceiver>();

            _ctx = new EnemyContext(transform, eyePoint);
            _ctx.LookDir = Fov2D.SafeDirection(_ctx.LookDir, _look.DefaultLookDir);
            _ctx.LookAroundSeconds = defaultLookAroundSeconds;
            _ctx.LookSweepAngleDeg = defaultLookSweepAngleDeg;

            _patrolState = new EnemyPatrolState(_nav, _patrol, patrolSpeed);
            _lookState = new EnemyLookAroundState(_nav, _look, defaultLookAroundSeconds, defaultLookSweepAngleDeg);
            _alertState = new EnemyAlertInvestigateState(_nav, alertSpeed);
            _chaseState = new EnemyChaseState(_nav, chaseSpeed, forgetAfterSeconds);
        }

        private void OnEnable()
        {
            if (_hearing != null)
                _hearing.Heard += OnHeardSound;
        }

        private void OnDisable()
        {
            if (_hearing != null)
                _hearing.Heard -= OnHeardSound;
        }

        private void Start()
        {
            ResolvePlayer();

            if (_patrol != null && _patrol.HasRoute)
                SwitchTo(BrainState.Patrol);
            else
                SwitchTo(BrainState.LookAround);
        }

        private void Update()
        {
            ResolvePlayerIfLost();

            float dt = Time.deltaTime;

            // Perception
            Vector3 playerPos = default;
            _ctx.SeesPlayer = _vision != null && _vision.CanSee(_ctx, out playerPos);
            _ctx.CurrentPlayerPos = playerPos;
            _ctx.HearsPlayer = _hearing != null && _hearing.IsSoundFresh(_ctx.LastHeardTime);

            // Look direction
            if (_ctx.SeesPlayer)
            {
                Vector2 to = (Vector2)(_ctx.CurrentPlayerPos - transform.position);
                _ctx.LookDir = Fov2D.SafeDirection(to, _ctx.LookDir);
                _look.ApplyLookRotation(_ctx.LookDir);
            }
            else if (_nav != null)
            {
                _ctx.LookDir = _look.FromVelocity(_nav.Velocity, _ctx.LookDir);
                _look.ApplyLookRotation(_ctx.LookDir);
            }

            // Detection
            float visMult = _vision != null ? _vision.DetectionMultiplierForVisibility(_ctx) : 1f;
            _ctx.Detection01 = _detection != null
                ? _detection.Tick(_ctx.Detection01, _ctx.SeesPlayer, _ctx.HearsPlayer, dt, visMult)
                : _ctx.Detection01;

            // Global threshold transitions
            if (_detection != null && _detection.IsChase(_ctx.Detection01) && _currentId != BrainState.Chase)
            {
                AudioSpatialSettings spatialSettings = new(is3D: true, position: transform.position);
                AudioFacade.Play(AudioId.Sfx_GuardAlert, spatial: spatialSettings);
                SwitchTo(BrainState.Chase);
            }
            else if (_detection != null && _detection.IsAlert(_ctx.Detection01) && (_currentId == BrainState.Patrol || _currentId == BrainState.LookAround))
            {
                PrepareInvestigateTarget();
                SwitchTo(BrainState.AlertInvestigate);
            }

            // State tick
            _current?.Tick(_ctx, dt);

            // State completion-driven transitions
            if (_currentId == BrainState.Patrol)
            {
                if (_nav != null && _nav.Arrived())
                {
                    ApplyCurrentPatrolPointLookConfig();
                    SwitchTo(BrainState.LookAround);
                }
            }
            else if (_currentId == BrainState.LookAround)
            {
                if (_ctx.StateTime >= _ctx.LookAroundSeconds)
                {
                    if (_detection != null && _detection.IsAlert(_ctx.Detection01))
                    {
                        PrepareInvestigateTarget();
                        SwitchTo(BrainState.AlertInvestigate);
                    }
                    else
                    {
                        // Next patrol point
                        if (_patrol != null && _patrol.HasRoute)
                            _patrol.AdvanceAndGetNext();
                        ApplyCurrentPatrolPointLookConfig();
                        SwitchTo((_patrol != null && _patrol.HasRoute) ? BrainState.Patrol : BrainState.LookAround);
                    }
                }
            }
            else if (_currentId == BrainState.AlertInvestigate)
            {
                if (_nav != null && _nav.Arrived())
                {
                    ApplyDefaultLookConfig();
                    SwitchTo(BrainState.LookAround);
                }
            }
            else if (_currentId == BrainState.Chase)
            {
                // Forget logic: if lost too long -> investigate last seen and look around there.
                if (!_ctx.SeesPlayer && !_ctx.HearsPlayer && _ctx.LostTimer >= forgetAfterSeconds)
                {
                    _ctx.Detection01 = _detection != null ? Mathf.Min(_ctx.Detection01, _detection.AlertThreshold01) : _ctx.Detection01;
                    _ctx.InvestigateTarget = _ctx.LastSeenPlayerPos;
                    SwitchTo(BrainState.AlertInvestigate);
                }
            }
        }

        private void SwitchTo(BrainState next)
        {
            if (_current != null) _current.Exit(_ctx);

            _currentId = next;
            _current = next switch
            {
                BrainState.Patrol => _patrolState,
                BrainState.LookAround => _lookState,
                BrainState.AlertInvestigate => _alertState,
                BrainState.Chase => _chaseState,
                _ => _lookState
            };

            _current?.Enter(_ctx);

            // For patrol state: ensure destination points to current point
            if (next == BrainState.Patrol && _patrol != null && _patrol.HasRoute)
            {
                var p = _patrol.CurrentPoint();
                if (p != null) _nav.SetDestination(p.transform.position);
            }
        }

        private void ResolvePlayer()
        {
            var go = GameObject.FindGameObjectWithTag(playerTag);
            _ctx.Player = go != null ? go.transform : null;
        }

        private void ResolvePlayerIfLost()
        {
            if (_ctx.Player == null)
                ResolvePlayer();
        }

        private void OnHeardSound(SoundWaveHitInfo hit)
        {
            // "в сторону откуда пришёл" -> используем источник волны
            _ctx.LastHeardPos = new Vector3(hit.WaveOrigin.x, hit.WaveOrigin.y, transform.position.z);
            _ctx.LastHeardTime = Time.time;

            if (_detection != null)
                _ctx.Detection01 = _detection.ApplySoundAlertClamp(_ctx.Detection01);

            if (_currentId == BrainState.Patrol || _currentId == BrainState.LookAround)
            {
                PrepareInvestigateTarget();
                SwitchTo(BrainState.AlertInvestigate);
            }
        }

        private void PrepareInvestigateTarget()
        {
            bool hasFreshSound = _hearing != null && _hearing.IsSoundFresh(_ctx.LastHeardTime);
            if (hasFreshSound)
            {
                _ctx.InvestigateTarget = _ctx.LastHeardPos;
                return;
            }

            if (_ctx.LastSeenTime > -900f)
            {
                _ctx.InvestigateTarget = _ctx.LastSeenPlayerPos;
                return;
            }

            _ctx.InvestigateTarget = transform.position;
        }

        private void ApplyDefaultLookConfig()
        {
            _ctx.LookAroundSeconds = defaultLookAroundSeconds;
            _ctx.LookSweepAngleDeg = defaultLookSweepAngleDeg;
        }

        private void ApplyCurrentPatrolPointLookConfig()
        {
            if (_patrol == null || !_patrol.HasRoute)
            {
                ApplyDefaultLookConfig();
                return;
            }

            var p = _patrol.CurrentPoint();
            if (p == null)
            {
                ApplyDefaultLookConfig();
                return;
            }

            _ctx.LookDir = p.WorldLookDirection;
            _look.ApplyLookRotation(_ctx.LookDir);
            _ctx.LookAroundSeconds = p.LookAroundSeconds;
            _ctx.LookSweepAngleDeg = p.LookSweepAngleDeg;
        }
    }
}

