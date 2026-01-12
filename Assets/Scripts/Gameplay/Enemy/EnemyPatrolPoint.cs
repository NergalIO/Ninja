using UnityEngine;
using Ninja.Gameplay.Utils;

namespace Ninja.Gameplay.Enemy
{
    /// <summary>
    /// Patrol point configuration: where to look, how wide to scan, and how long to stay.
    /// Attach this to a patrol point GameObject and assign it in EnemyPatrolRoute.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class EnemyPatrolPoint : MonoBehaviour
    {
        [Header("Look")]
        [Tooltip("Базовое направление взгляда на точке (в локальных координатах точки). Обычно Vector2.right.")]
        [SerializeField] private Vector2 localLookDirection = Vector2.right;

        [Tooltip("Угол, в пределах которого враг будет осматриваться (sweep) вокруг базового направления, в градусах (total).")]
        [Range(0f, 360f)]
        [SerializeField] private float lookSweepAngleDeg = 90f;

        [Header("Timing")]
        [Tooltip("Сколько секунд враг будет проводить на этой точке в состоянии осмотра.")]
        [Min(0f)]
        [SerializeField] private float lookAroundSeconds = 3f;

        public float LookAroundSeconds => lookAroundSeconds;
        public float LookSweepAngleDeg => lookSweepAngleDeg;

        public Vector2 WorldLookDirection
        {
            get
            {
                Vector2 dir = Fov2D.SafeDirection(localLookDirection, Vector2.right);
                // В 2D top-down считаем, что "вперёд" точки — это её transform.right.
                Vector2 world = (Vector2)(transform.rotation * (Vector3)dir);
                return Fov2D.SafeDirection(world, Vector2.right);
            }
        }

        private void OnDrawGizmosSelected()
        {
            Vector3 origin = transform.position;
            Vector2 baseDir = WorldLookDirection;
            float half = lookSweepAngleDeg * 0.5f;

            Fov2D.GetConeBoundaryDirections(baseDir, half, out Vector2 rightB, out Vector2 leftB);

            Gizmos.color = Color.cyan;
            Gizmos.DrawLine(origin, origin + (Vector3)(baseDir * 0.75f));
            Gizmos.color = new Color(0f, 1f, 1f, 0.35f);
            Gizmos.DrawLine(origin, origin + (Vector3)(rightB * 0.6f));
            Gizmos.DrawLine(origin, origin + (Vector3)(leftB * 0.6f));
        }
    }
}

