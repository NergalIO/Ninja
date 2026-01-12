using UnityEngine;
using Ninja.Utils;
using Ninja.Lighting;
using Ninja.Gameplay.Player.Models;

namespace Ninja.Gameplay.Player
{
    /// <summary>
    /// Основной контроллер игрока для топдаун 2D игры, управляющий движением и поведением.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class PlayerController : MonoBehaviour
    {
        [Header("Movement Settings")]
        [SerializeField] private float moveSpeed = 5f;
        [SerializeField] private float runSpeed = 8f;
        [SerializeField] private float crouchSpeed = 2f;
        [SerializeField] private float acceleration = 50f; // Увеличено для более резкого ускорения
        [SerializeField] private float deceleration = 50f; // Увеличено для более резкого остановки

        [Header("Rotation Settings")]
        [SerializeField] private bool rotateTowardsMouse = true;
        [SerializeField] private float rotationSpeed = 10f;

        [Header("Logging Settings")]
        [SerializeField] private bool enableLogging = false;

        private Rigidbody2D _rigidbody;
        private PlayerInputBridge _inputBridge;
        private PlayerMovementMotor2D _motor;
        private PlayerAimController2D _aim;

        // Backward-compatible API used by HUD/Noise/Audio/etc.
        public bool IsCrouching => _motor != null && _motor.IsCrouching;
        public bool IsRunning => _motor != null && _motor.IsRunning;
        public Vector2 Velocity => _motor != null ? _motor.Velocity : (_rigidbody != null ? _rigidbody.linearVelocity : Vector2.zero);
        public float MaxSpeed => runSpeed;

        public bool IsInShadow => ShadowRuntimeAPI.IsInShadow(transform.position);
        private void Awake()
        {
            _rigidbody = GetComponent<Rigidbody2D>();
            _inputBridge = GetComponent<PlayerInputBridge>();
            _motor = GetComponent<PlayerMovementMotor2D>();
            _aim = GetComponent<PlayerAimController2D>();

            if (_rigidbody == null)
            {
                GameLogger.Error(this.name, "Rigidbody2D component not found!", enableLogging);
                return;
            }

            if (_inputBridge == null)
            {
                GameLogger.Warning(this.name, "PlayerInputBridge not found. Adding component.", enableLogging);
                _inputBridge = gameObject.AddComponent<PlayerInputBridge>();
            }

            // Ensure SOLID components exist
            if (_motor == null) _motor = gameObject.AddComponent<PlayerMovementMotor2D>();
            if (_aim == null) _aim = gameObject.AddComponent<PlayerAimController2D>();

            ApplySettingsToComponents();
        }

        private void OnValidate()
        {
            // Keep settings in sync in editor.
            if (Application.isPlaying) return;
            ApplySettingsToComponents();
        }

        private void ApplySettingsToComponents()
        {
            if (_motor != null)
            {
                _motor.Configure(new PlayerMovementSettings(
                    walkSpeed: moveSpeed,
                    runSpeed: runSpeed,
                    crouchSpeed: crouchSpeed,
                    acceleration: acceleration,
                    deceleration: deceleration
                ));
            }

            if (_aim != null)
            {
                _aim.Configure(new PlayerAimSettings(
                    rotateTowardsPointer: rotateTowardsMouse,
                    rotationSpeed: rotationSpeed
                ));
            }
        }
    }
}
