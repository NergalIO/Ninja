using UnityEngine;
using Ninja.Gameplay.Utils;
using Ninja.Lighting;

namespace Ninja.Gameplay.Enemy
{
    /// <summary>
    /// Vision / line-of-sight sensor on XY plane.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class EnemyVisionSensor2D : MonoBehaviour
    {
        [SerializeField] private float viewDistance = 8f;
        [Range(1f, 179f)]
        [SerializeField] private float viewAngleDeg = 90f;
        [Header("Line of Sight")]
        [Tooltip("Слои препятствий, которые блокируют обзор (стены и т.п.). ВАЖНО: не ставь сюда Player/Enemy.")]
        [SerializeField] private LayerMask obstacleMask = -1;
        [Tooltip("Если true — Trigger-коллайдеры тоже блокируют обзор.")]
        [SerializeField] private bool includeTriggerBlockers = false;
        [Tooltip("Какие слои учитываются для проверки луча видимости. Обычно оставь Everything.")]
        [SerializeField] private LayerMask visibilityMask = -1;
        [Tooltip("Множитель скорости обнаружения, когда игрок в тени.")]
        [SerializeField] private float inShadowMultiplier = 0.35f;

        public float ViewDistance => viewDistance;
        public float ViewAngleDeg => viewAngleDeg;
        public LayerMask ObstacleMask => obstacleMask;
        public float InShadowMultiplier => inShadowMultiplier;

        public bool CanSee(EnemyContext ctx, out Vector3 playerPos)
        {
            playerPos = default;
            if (ctx.Player == null) return false;

            playerPos = ctx.Player.position;
            Vector2 toPlayer = (Vector2)(playerPos - Eye(ctx));
            float dist = toPlayer.magnitude;
            if (dist > viewDistance) return false;

            Vector2 forward = Fov2D.SafeDirection(ctx.LookDir, Vector2.right);
            Vector2 dir = toPlayer / Mathf.Max(0.0001f, dist);

            float angle = Vector2.Angle(forward, dir);
            if (angle > viewAngleDeg * 0.5f) return false;

            // LOS check:
            // - считаем "видит", если первый релевантный хит по лучу — это игрок
            // - препятствия блокируют только слои из obstacleMask
            // - свои коллайдеры игнорируем
            var hits = Physics2D.RaycastAll(Eye(ctx), dir, dist, visibilityMask);
            for (int i = 0; i < hits.Length; i++)
            {
                var h = hits[i];
                if (h.collider == null) continue;

                // ignore self colliders
                if (h.transform == ctx.Transform || h.transform.IsChildOf(ctx.Transform))
                    continue;

                // player is visible if it is the first relevant hit
                if (h.transform == ctx.Player || h.transform.IsChildOf(ctx.Player))
                    goto Visible;

                if (h.collider.isTrigger && !includeTriggerBlockers)
                    continue;

                int layer = h.collider.gameObject.layer;
                if (((1 << layer) & obstacleMask.value) != 0)
                    return false; // blocked by obstacle
            }

            // No obstacle hit in the way; treat as visible.
            goto Visible;

        Visible:
            ctx.LastSeenPlayerPos = playerPos;
            ctx.LastSeenTime = Time.time;
            return true;
        }

        public float DetectionMultiplierForVisibility(EnemyContext ctx)
        {
            if (ctx.Player == null) return 1f;
            return ShadowRuntimeAPI.IsInShadow(ctx.Player.position) ? inShadowMultiplier : 1f;
        }

        private static Vector3 Eye(EnemyContext ctx) => ctx.EyePoint != null ? ctx.EyePoint.position : ctx.Transform.position;
    }
}

