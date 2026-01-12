using UnityEngine;
using Ninja.Gameplay.Utils;

namespace Ninja.Gameplay.Enemy
{
    /// <summary>
    /// Handles 2D look direction and rotation on XY plane.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class EnemyLookController : MonoBehaviour
    {
        [Tooltip("Базовое направление взгляда, если нет движения/цели.")]
        [SerializeField] private Vector2 defaultLookDir = Vector2.right;

        public Vector2 DefaultLookDir => defaultLookDir;

        public void ApplyLookRotation(Vector2 dir)
        {
            Vector2 d = Fov2D.SafeDirection(dir, defaultLookDir);
            float angle = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.AngleAxis(angle, Vector3.forward);
        }

        public Vector2 FromVelocity(Vector3 velocity, Vector2 fallback)
        {
            Vector2 v = (Vector2)velocity;
            return v.sqrMagnitude > 0.05f ? v.normalized : Fov2D.SafeDirection(fallback, defaultLookDir);
        }
    }
}

