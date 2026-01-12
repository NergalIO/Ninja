using UnityEngine;

namespace Ninja.Gameplay.Enemy
{
    /// <summary>
    /// Shared runtime data for Enemy brain + states (blackboard).
    /// Keeps transient info (last seen/heard, investigate target, timers).
    /// </summary>
    public sealed class EnemyContext
    {
        public Transform Transform { get; }
        public Transform EyePoint { get; }
        public Transform Player { get; set; }

        public Vector2 LookDir { get; set; } = Vector2.right;

        public bool SeesPlayer { get; set; }
        public bool HearsPlayer { get; set; }
        public Vector3 CurrentPlayerPos { get; set; }

        public float LookAroundSeconds { get; set; } = 3f;
        public float LookSweepAngleDeg { get; set; } = 90f;

        public float Detection01 { get; set; }

        public Vector3 LastSeenPlayerPos { get; set; }
        public float LastSeenTime { get; set; } = -999f;

        public Vector3 LastHeardPos { get; set; }
        public float LastHeardTime { get; set; } = -999f;

        public Vector3 InvestigateTarget { get; set; }
        public float LostTimer { get; set; }

        public float StateTime { get; set; }

        public EnemyContext(Transform transform, Transform eyePoint)
        {
            Transform = transform;
            EyePoint = eyePoint != null ? eyePoint : transform;
        }
    }
}

