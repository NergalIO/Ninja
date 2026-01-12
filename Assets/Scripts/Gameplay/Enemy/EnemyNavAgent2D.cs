using UnityEngine;
using UnityEngine.AI;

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

        private NavMeshAgent _agent;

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

