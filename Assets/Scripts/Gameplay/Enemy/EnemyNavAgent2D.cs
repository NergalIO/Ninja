using UnityEngine;
using UnityEngine.AI;
using Ninja.Core.Audio;
using Ninja.Core.Audio.Models;

namespace Ninja.Gameplay.Enemy
{
    /// <summary>
    /// Single-responsibility wrapper around NavMeshAgent configured for 2D (XY plane).
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(NavMeshAgent))]
    public sealed class EnemyNavAgent2D : MonoBehaviour
    {
        [SerializeField] private float arriveDistance = 0.2f;

        [Header("Footsteps (SFX)")]
        [SerializeField] private bool enableFootsteps = true;
        [SerializeField] private AudioId footstepAudioId = AudioId.Sfx_Footstep;
        [SerializeField] private float minSpeedToPlay = 0.1f;
        [Tooltip("Минимальная скорость для нормализации (обычно 0).")]
        [SerializeField] private float minSpeedForFootsteps = 0f;
        [Tooltip("Максимальная скорость для нормализации (поставь сюда speed из Chase, напр. 4.5).")]
        [SerializeField] private float maxSpeedForFootsteps = 4.5f;
        [SerializeField] private float minStepInterval = 0.25f; // at max speed
        [SerializeField] private float maxStepInterval = 0.7f;  // at low speed
        [SerializeField] private float minVolume = 0.2f;
        [SerializeField] private float maxVolume = 0.9f;

        private NavMeshAgent _agent;
        private float _timeSinceLastFootstep;

        public float ArriveDistance => arriveDistance;
        public Vector3 Velocity => _agent != null ? _agent.velocity : Vector3.zero;
        public bool IsStopped
        {
            get => _agent != null && _agent.isStopped;
            set { if (_agent != null) _agent.isStopped = value; }
        }

        private void Awake()
        {
            _agent = GetComponent<NavMeshAgent>();
            ConfigureFor2D();
        }

        public void FixedUpdate()
        {
            if (!enableFootsteps) return;
            if (_agent == null || !_agent.enabled) return;
            if (_agent.isStopped) return;

            float speed = _agent.velocity.magnitude;
            if (speed < minSpeedToPlay) return;

            float denom = Mathf.Max(0.01f, maxSpeedForFootsteps - minSpeedForFootsteps);
            float normalized = Mathf.Clamp01((speed - minSpeedForFootsteps) / denom);

            float interval = Mathf.Lerp(maxStepInterval, minStepInterval, normalized);
            float volume = Mathf.Lerp(minVolume, maxVolume, normalized);

            _timeSinceLastFootstep += Time.fixedDeltaTime;
            if (_timeSinceLastFootstep >= interval)
            {
                AudioSpatialSettings spatialSettings = new(is3D: true, position: transform.position);
                AudioFacade.Play(footstepAudioId, spatial: spatialSettings, volume: volume);
                _timeSinceLastFootstep = 0f;
            }
        }

        public void ConfigureFor2D()
        {
            if (_agent == null) return;
            _agent.updateRotation = false;
            _agent.updateUpAxis = false;
            _agent.angularSpeed = 0f;
            _agent.acceleration = 50f;
            _agent.stoppingDistance = arriveDistance;
        }

        public void SetSpeed(float speed)
        {
            if (_agent == null) return;
            _agent.speed = speed;
        }

        public void SetDestination(Vector3 worldPos)
        {
            if (_agent == null || !_agent.enabled) return;
            worldPos.z = transform.position.z;
            _agent.SetDestination(worldPos);
        }

        public bool Arrived()
        {
            if (_agent == null || !_agent.enabled) return true;
            if (_agent.pathPending) return false;

            if (_agent.remainingDistance > _agent.stoppingDistance + 0.01f)
                return false;

            return !_agent.hasPath || _agent.velocity.sqrMagnitude < 0.01f;
        }
    }
}

