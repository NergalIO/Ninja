using UnityEngine;
using Ninja.Gameplay.Player.Models;

namespace Ninja.Gameplay.Player
{
    /// <summary>
    /// Single responsibility: rotate player towards pointer (mouse/touch/pen) on XY plane.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PlayerAimController2D : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Camera cameraOverride;
        [SerializeField] private Transform rotateTarget; // if null -> self
        [SerializeField] private PlayerMovementMotor2D motor; // optional for using body position

        private PlayerAimSettings _settings;
        private bool _configured;

        private void Awake()
        {
            if (rotateTarget == null) rotateTarget = transform;
            if (motor == null) motor = GetComponent<PlayerMovementMotor2D>();
        }

        public void Configure(in PlayerAimSettings settings)
        {
            _settings = settings;
            _configured = true;
        }

        private void LateUpdate()
        {
            if (!_configured) return;
            if (!_settings.RotateTowardsPointer) return;

            Camera cam = PlayerCameraResolver.Resolve(cameraOverride);
            if (cam == null) return;

            Vector2 screen = PlayerPointerUtils.GetPointerScreenPosition();
            if (!PlayerPointerUtils.TryGetWorldPositionOnPlane(cam, screen, rotateTarget.position.z, out Vector3 mouseWorld))
                return;

            Vector2 from = motor != null ? (Vector2)motor.transform.position : (Vector2)rotateTarget.position;
            Vector2 dir = ((Vector2)mouseWorld - from);
            if (dir.sqrMagnitude < 0.0001f) return;
            dir.Normalize();

            float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;

            // If camera looks at XY plane from the "back side", compensate mirror.
            if (Vector3.Dot(cam.transform.forward, Vector3.forward) < 0f)
                angle = -angle;

            Quaternion targetRot = Quaternion.AngleAxis(angle, Vector3.forward);
            float t = 1f - Mathf.Exp(-_settings.RotationSpeed * Time.deltaTime);
            rotateTarget.rotation = Quaternion.Slerp(rotateTarget.rotation, targetRot, t);
        }
    }
}

