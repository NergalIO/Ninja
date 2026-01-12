using UnityEngine;
using Ninja.Gameplay.Player.Models;

namespace Ninja.Gameplay.Player
{
    /// <summary>
    /// Single responsibility: calculate and maintain player's noise level over time.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PlayerNoiseMeter : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private PlayerController playerController;
        [SerializeField] private PlayerInputBridge inputBridge;

        [Header("Settings")]
        [SerializeField] private PlayerNoiseSettings settings = default;

        private float _currentNoise;
        private float _targetNoise;
        private float _timeSinceLastMovement;
        private bool _wasMoving;

        public float CurrentNoiseLevel => _currentNoise;
        public float NormalizedNoiseLevel => settings.MaxNoiseLevel <= 0.0001f ? 0f : _currentNoise / settings.MaxNoiseLevel;

        private void Awake()
        {
            // If user didn't touch settings in inspector, default(struct) will be zeros. Use sane defaults.
            if (settings.MaxNoiseLevel <= 0.0001f && settings.WalkingNoiseLevel <= 0.0001f && settings.RunningNoiseLevel <= 0.0001f)
                settings = PlayerNoiseSettings.Default;

            if (playerController == null) playerController = GetComponent<PlayerController>();
            if (inputBridge == null) inputBridge = GetComponent<PlayerInputBridge>();

            _currentNoise = settings.BaseNoiseLevel;
            _targetNoise = settings.BaseNoiseLevel;
        }

        private void Update()
        {
            Tick(Time.deltaTime);
        }

        public void Configure(in PlayerNoiseSettings newSettings)
        {
            settings = newSettings;
            // keep values clamped after config changes
            _currentNoise = Mathf.Clamp(_currentNoise, 0f, settings.MaxNoiseLevel);
            _targetNoise = Mathf.Clamp(_targetNoise, 0f, settings.MaxNoiseLevel);
        }

        public void Tick(float dt)
        {
            UpdateTargetNoise(dt);
            ApplyDecay(dt);
        }

        private void UpdateTargetNoise(float dt)
        {
            if (playerController == null || inputBridge == null)
            {
                _targetNoise = settings.BaseNoiseLevel;
                return;
            }

            Vector2 moveInput = inputBridge.MoveInput;
            bool isMoving = moveInput.magnitude > settings.MovingThreshold;

            if (isMoving)
            {
                _timeSinceLastMovement = 0f;
                _wasMoving = true;

                if (playerController.IsCrouching) _targetNoise = settings.CrouchingNoiseLevel;
                else if (playerController.IsRunning) _targetNoise = settings.RunningNoiseLevel;
                else _targetNoise = settings.WalkingNoiseLevel;
            }
            else
            {
                if (_wasMoving)
                {
                    _timeSinceLastMovement += dt;
                    if (_timeSinceLastMovement >= settings.NoiseDecayDelay)
                        _targetNoise = settings.BaseNoiseLevel;
                }
                else
                {
                    _targetNoise = settings.BaseNoiseLevel;
                }
            }

            float changeSpeed = isMoving ? settings.ChangeSpeedWhileMoving : settings.NoiseDecayRate;
            if (!Mathf.Approximately(_currentNoise, _targetNoise))
            {
                _currentNoise = Mathf.MoveTowards(_currentNoise, _targetNoise, changeSpeed * dt);
            }
            else
            {
                _currentNoise = _targetNoise;
            }

            _currentNoise = Mathf.Clamp(_currentNoise, 0f, settings.MaxNoiseLevel);
        }

        private void ApplyDecay(float dt)
        {
            if (!_wasMoving && _timeSinceLastMovement >= settings.NoiseDecayDelay)
            {
                if (_currentNoise > settings.BaseNoiseLevel)
                {
                    _currentNoise = Mathf.Max(settings.BaseNoiseLevel, _currentNoise - settings.NoiseDecayRate * dt);
                }
            }
        }

        public void AddNoise(float amount)
        {
            _currentNoise = Mathf.Clamp(_currentNoise + amount, 0f, settings.MaxNoiseLevel);
            _targetNoise = _currentNoise;
        }

        public void SetNoiseLevel(float noiseLevel)
        {
            _currentNoise = Mathf.Clamp(noiseLevel, 0f, settings.MaxNoiseLevel);
            _targetNoise = _currentNoise;
        }

        public void ResetNoise()
        {
            _currentNoise = settings.BaseNoiseLevel;
            _targetNoise = settings.BaseNoiseLevel;
            _timeSinceLastMovement = 0f;
            _wasMoving = false;
        }
    }
}

