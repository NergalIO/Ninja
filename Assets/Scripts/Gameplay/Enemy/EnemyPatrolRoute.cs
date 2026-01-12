using UnityEngine;

namespace Ninja.Gameplay.Enemy
{
    /// <summary>
    /// Patrol route data and iteration logic.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class EnemyPatrolRoute : MonoBehaviour
    {
        [Tooltip("Точки патруля по порядку. После последней идём к первой.")]
        [SerializeField] private EnemyPatrolPoint[] patrolPoints;
        [SerializeField] private int startPatrolIndex = 0;

        private int _index;

        public bool HasRoute => patrolPoints != null && patrolPoints.Length > 0;

        private void Awake()
        {
            _index = Mathf.Clamp(startPatrolIndex, 0, Mathf.Max(0, (patrolPoints?.Length ?? 0) - 1));
        }

        public EnemyPatrolPoint CurrentPoint()
        {
            if (!HasRoute) return null;
            return patrolPoints[_index];
        }

        public EnemyPatrolPoint AdvanceAndGetNext()
        {
            if (!HasRoute) return null;
            _index = (_index + 1) % patrolPoints.Length;
            return patrolPoints[_index];
        }

        public EnemyPatrolPoint[] Points => patrolPoints;
    }
}

