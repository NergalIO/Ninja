using UnityEngine;

namespace Ninja.Gameplay.Utils
{
    /// <summary>
    /// Утилиты для построения и визуализации 2D FOV (конуса обзора) на плоскости XY.
    /// </summary>
    public static class Fov2D
    {
        /// <summary>
        /// Возвращает нормализованное направление; если вектор слишком мал — возвращает fallback.
        /// </summary>
        public static Vector2 SafeDirection(Vector2 direction, Vector2 fallback)
        {
            return direction.sqrMagnitude > 0.0001f ? direction.normalized : fallback;
        }

        /// <summary>
        /// Вычисляет направления левой и правой границы конуса обзора.
        /// </summary>
        public static void GetConeBoundaryDirections(Vector2 forwardNormalized, float halfAngleDeg, out Vector2 rightBoundary, out Vector2 leftBoundary)
        {
            Vector2 forward = SafeDirection(forwardNormalized, Vector2.right);

            rightBoundary = (Vector2)(Quaternion.Euler(0f, 0f, halfAngleDeg) * forward);
            leftBoundary = (Vector2)(Quaternion.Euler(0f, 0f, -halfAngleDeg) * forward);
        }

        /// <summary>
        /// Рисует Gizmos для направления взгляда, дистанции рейкаста, радиуса взаимодействия и угла FOV.
        /// </summary>
        public static void DrawInteractionFovGizmos(
            Transform origin,
            Vector2 lookDirection,
            float raycastDistance,
            float interactionRange,
            float interactionHalfAngleDeg,
            float overlapRadius,
            bool drawOverlapCircle,
            Color directionColor,
            Color interactionRangeColor,
            Color overlapCircleColor,
            Color fovColor)
        {
            if (origin == null)
                return;

            Vector3 originPos = origin.position;
            Vector2 forward = SafeDirection(lookDirection, Vector2.right);

            // Направление взгляда (длина — raycastDistance)
            Gizmos.color = directionColor;
            Gizmos.DrawLine(originPos, originPos + (Vector3)(forward * raycastDistance));

            // Радиус взаимодействия
            Gizmos.color = interactionRangeColor;
            Gizmos.DrawWireSphere(originPos, interactionRange);

            // OverlapCircle
            if (drawOverlapCircle)
            {
                Gizmos.color = overlapCircleColor;
                Gizmos.DrawWireSphere(originPos, overlapRadius);
            }

            // Границы FOV (длина — interactionRange)
            Gizmos.color = fovColor;
            GetConeBoundaryDirections(forward, interactionHalfAngleDeg, out Vector2 rightBoundary, out Vector2 leftBoundary);
            Gizmos.DrawLine(originPos, originPos + (Vector3)(rightBoundary * interactionRange));
            Gizmos.DrawLine(originPos, originPos + (Vector3)(leftBoundary * interactionRange));
        }
    }
}

