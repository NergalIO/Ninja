using UnityEngine;
using Ninja.Gameplay.Player.Models;

namespace Ninja.Gameplay.Player
{
    /// <summary>
    /// Single responsibility: apply movement to Rigidbody2D based on input and movement settings.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class PlayerMovementMotor2D : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Rigidbody2D body;
        [SerializeField] private PlayerInputBridge input;

        [Header("Input")]
        [Tooltip("Deadzone for MoveInput magnitude to avoid micro-jitter.")]
        [Range(0f, 1f)]
        [SerializeField] private float moveDeadzone = 0.1f;

        private PlayerMovementSettings _settings;
        private Vector2 _currentVelocity;
        private bool _configured;

        public bool IsRunning { get; private set; }
        public bool IsCrouching { get; private set; }
        public Vector2 Velocity => body != null ? body.linearVelocity : Vector2.zero;

        private void Awake()
        {
            if (body == null) body = GetComponent<Rigidbody2D>();
            if (input == null) input = GetComponent<PlayerInputBridge>();

            if (body != null)
            {
                body.gravityScale = 0f;
                body.linearDamping = 0f;
                body.freezeRotation = true;
                // Smooth visual motion between physics ticks (reduces perceived "jerkiness").
                body.interpolation = RigidbodyInterpolation2D.Interpolate;
            }
        }

        public void Configure(in PlayerMovementSettings settings)
        {
            _settings = settings;
            _configured = true;
        }

        private void FixedUpdate()
        {
            if (!_configured || body == null || input == null) return;

            Vector2 moveInput = Vector2.ClampMagnitude(input.MoveInput, 1f);
            if (moveInput.magnitude < moveDeadzone)
                moveInput = Vector2.zero;

            bool isRunningInput = input.IsRunning;
            bool isCrouchingInput = input.IsCrouching;

            IsCrouching = isCrouchingInput;
            IsRunning = isRunningInput && !IsCrouching;

            float speed = IsCrouching ? _settings.CrouchSpeed : (IsRunning ? _settings.RunSpeed : _settings.WalkSpeed);
            // Important: do NOT normalize; use analog magnitude to avoid snapping/jitter.
            Vector2 targetVelocity = moveInput * speed;

            float rate = moveInput.sqrMagnitude > 0.0001f ? _settings.Acceleration : _settings.Deceleration;
            _currentVelocity = Vector2.MoveTowards(_currentVelocity, targetVelocity, rate * Time.fixedDeltaTime);

            body.linearVelocity = _currentVelocity;
        }
    }
}

