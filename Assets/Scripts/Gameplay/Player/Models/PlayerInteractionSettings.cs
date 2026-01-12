using System;
using UnityEngine;

namespace Ninja.Gameplay.Player.Models
{
    /// <summary>
    /// Serializable settings for player interaction detection.
    /// </summary>
    [Serializable]
    public struct PlayerInteractionSettings
    {
        [Header("Interaction")]
        [Min(0f)] public float InteractionRange;
        [Range(0f, 180f)] public float InteractionAngleDeg;
        public LayerMask InteractionLayerMask;

        [Header("Detection")]
        public bool UseRaycast;
        [Min(0f)] public float RaycastDistance;
        public bool UseOverlapCircle;
        [Min(0f)] public float OverlapRadius;

        [Header("Look Direction")]
        [Tooltip("If camera looks at XY plane from the 'back side', mirror Y to match visual cursor direction.")]
        public bool MirrorYWhenCameraBackSide;

        [Min(0f)] public float MinLookMagnitude;

        public static PlayerInteractionSettings Default => new PlayerInteractionSettings
        {
            InteractionRange = 2f,
            InteractionAngleDeg = 45f,
            InteractionLayerMask = -1,
            UseRaycast = true,
            RaycastDistance = 2f,
            UseOverlapCircle = true,
            OverlapRadius = 1.5f,
            MirrorYWhenCameraBackSide = true,
            MinLookMagnitude = 0.1f
        };
    }
}

