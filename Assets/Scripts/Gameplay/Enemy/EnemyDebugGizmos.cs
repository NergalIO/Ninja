using UnityEngine;
using Ninja.Gameplay.Utils;

namespace Ninja.Gameplay.Enemy
{
    /// <summary>
    /// Debug-only visualization (kept separate from brain/SRP).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class EnemyDebugGizmos : MonoBehaviour
    {
        [SerializeField] private bool drawGizmos = true;
        [SerializeField] private Color fovColor = new(1f, 1f, 0f, 0.35f);
        [SerializeField] private Color targetColor = Color.red;
        [SerializeField] private Color patrolColor = Color.green;

        private EnemyBrain _brain;
        private EnemyVisionSensor2D _vision;
        private EnemyPatrolRoute _patrol;
        private EnemyLookController _look;

        private void Awake()
        {
            _brain = GetComponent<EnemyBrain>();
            _vision = GetComponent<EnemyVisionSensor2D>();
            _patrol = GetComponent<EnemyPatrolRoute>();
            _look = GetComponent<EnemyLookController>();
        }

        private void OnDrawGizmosSelected()
        {
            if (!drawGizmos) return;

            // Patrol route
            if (_patrol != null && _patrol.Points != null && _patrol.Points.Length > 0)
            {
                Gizmos.color = patrolColor;
                var pts = _patrol.Points;
                for (int i = 0; i < pts.Length; i++)
                {
                    if (pts[i] == null) continue;
                    Gizmos.DrawWireSphere(pts[i].transform.position, 0.12f);
                    int j = (i + 1) % pts.Length;
                    if (pts[j] != null)
                        Gizmos.DrawLine(pts[i].transform.position, pts[j].transform.position);
                }
            }

            // FOV
            if (_vision != null)
            {
                Vector3 origin = transform.position;
                Vector2 forward = _look != null ? _look.DefaultLookDir : Vector2.right;
                if (_brain != null)
                    forward = Fov2D.SafeDirection((Vector2)transform.right, forward);

                float halfAngle = _vision.ViewAngleDeg * 0.5f;
                Fov2D.GetConeBoundaryDirections(forward, halfAngle, out Vector2 rightB, out Vector2 leftB);

                Gizmos.color = fovColor;
                Gizmos.DrawLine(origin, origin + (Vector3)(forward * _vision.ViewDistance));
                Gizmos.DrawLine(origin, origin + (Vector3)(rightB * _vision.ViewDistance));
                Gizmos.DrawLine(origin, origin + (Vector3)(leftB * _vision.ViewDistance));
            }

            // Targets
            if (_brain != null)
            {
                Gizmos.color = targetColor;
                Gizmos.DrawWireSphere(_brain.InvestigateTarget, 0.16f);
                Gizmos.DrawWireSphere(_brain.LastSeenPos, 0.12f);
                Gizmos.DrawWireSphere(_brain.LastHeardPos, 0.12f);
            }
        }
    }
}

