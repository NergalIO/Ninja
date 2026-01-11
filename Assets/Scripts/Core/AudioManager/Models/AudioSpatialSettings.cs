using UnityEngine;

namespace Ninja.Core.Audio.Models
{
    public readonly struct AudioSpatialSettings
    {
        public readonly bool Is3D;
        public readonly float MinDistance;
        public readonly float MaxDistance;
        public readonly float SpatialBlend;
        public readonly bool HasPosition;
        public readonly Vector3 Position;
        public readonly Transform FollowTarget;

        public AudioSpatialSettings(
            bool is3D,
            float minDistance = 1f,
            float maxDistance = 500f,
            Vector3? position = null,
            Transform followTarget = null)
        {
            Is3D = is3D;
            MinDistance = minDistance;
            MaxDistance = maxDistance;
            SpatialBlend = is3D ? 1f : 0f;
            
            if (followTarget != null)
            {
                HasPosition = true;
                Position = followTarget.position;
                FollowTarget = followTarget;
            }
            else if (position.HasValue)
            {
                HasPosition = true;
                Position = position.Value;
                FollowTarget = null;
            }
            else
            {
                HasPosition = false;
                Position = Vector3.zero;
                FollowTarget = null;
            }
        }
    }
}
