using UnityEngine;
using Ninja.Utils;
using Ninja.Gameplay.VFX;

namespace Ninja.Gameplay.Player
{
    /// <summary>
    /// Контроллер шума игрока.
    /// Отслеживает и управляет уровнем шума, создаваемым действиями игрока.
    /// </summary>
    public class PlayerNoiseController : MonoBehaviour
    {
        [Header("Noise Settings")]
        [SerializeField] private float baseNoiseLevel = 0f;
        [SerializeField] private float walkingNoiseLevel = 0.3f;
        [SerializeField] private float runningNoiseLevel = 0.8f;
        [SerializeField] private float crouchingNoiseLevel = 0.1f;
        [SerializeField] private float maxNoiseLevel = 1f;

        [Header("Noise Decay")]
        [SerializeField] private float noiseDecayRate = 1f;
        [SerializeField] private float noiseDecayDelay = 0.5f;

        [Header("References")]
        [SerializeField] private PlayerController playerController;
        [SerializeField] private PlayerInputBridge inputBridge;

        [Header("Logging Settings")]
        [SerializeField] private bool enableLogging = false;

        private float _currentNoiseLevel;
        private float _targetNoiseLevel;
        private float _timeSinceLastMovement;
        private bool _wasMoving;

        public float CurrentNoiseLevel => _currentNoiseLevel;
        public float NormalizedNoiseLevel => _currentNoiseLevel / maxNoiseLevel;

        private void Awake()
        {
            if (playerController == null)
            {
                playerController = GetComponent<PlayerController>();
            }

            if (inputBridge == null)
            {
                inputBridge = GetComponent<PlayerInputBridge>();
            }

            _currentNoiseLevel = baseNoiseLevel;
            _targetNoiseLevel = baseNoiseLevel;
        }

        private void Update()
        {
            UpdateNoiseLevel();
            ApplyNoiseDecay();
        }

        private void UpdateNoiseLevel()
        {
            if (playerController == null || inputBridge == null)
            {
                _targetNoiseLevel = baseNoiseLevel;
                return;
            }

            Vector2 moveInput = inputBridge.MoveInput;
            bool isMoving = moveInput.magnitude > 0.1f;

            if (isMoving)
            {
                _timeSinceLastMovement = 0f;
                _wasMoving = true;

                if (playerController.IsCrouching)
                {
                    _targetNoiseLevel = crouchingNoiseLevel;
                }
                else if (playerController.IsRunning)
                {
                    _targetNoiseLevel = runningNoiseLevel;
                }
                else
                {
                    _targetNoiseLevel = walkingNoiseLevel;
                }
            }
            else
            {
                if (_wasMoving)
                {
                    _timeSinceLastMovement += Time.deltaTime;
                    
                    if (_timeSinceLastMovement >= noiseDecayDelay)
                    {
                        _targetNoiseLevel = baseNoiseLevel;
                    }
                }
                else
                {
                    _targetNoiseLevel = baseNoiseLevel;
                }
            }

            // Smoothly interpolate to target noise level
            if (!Mathf.Approximately(_currentNoiseLevel, _targetNoiseLevel))
            {
                float changeSpeed = isMoving ? 5f : noiseDecayRate;
                _currentNoiseLevel = Mathf.MoveTowards(
                    _currentNoiseLevel,
                    _targetNoiseLevel,
                    changeSpeed * Time.deltaTime
                );
            }
            else
            {
                _currentNoiseLevel = _targetNoiseLevel;
            }

            _currentNoiseLevel = Mathf.Clamp(_currentNoiseLevel, 0f, maxNoiseLevel);
        }

        private void ApplyNoiseDecay()
        {
            if (!_wasMoving && _timeSinceLastMovement >= noiseDecayDelay)
            {
                if (_currentNoiseLevel > baseNoiseLevel)
                {
                    _currentNoiseLevel = Mathf.Max(
                        baseNoiseLevel,
                        _currentNoiseLevel - noiseDecayRate * Time.deltaTime
                    );
                }
            }
        }

        /// <summary>
        /// Добавляет дополнительный шум к текущему уровню.
        /// </summary>
        /// <param name="amount">Величина добавляемого шума</param>
        public void AddNoise(float amount)
        {
            float before = _currentNoiseLevel;
            _currentNoiseLevel = Mathf.Clamp(_currentNoiseLevel + amount, 0f, maxNoiseLevel);
            _targetNoiseLevel = _currentNoiseLevel;
        }

        /// <summary>
        /// Устанавливает уровень шума напрямую.
        /// </summary>
        /// <param name="noiseLevel">Уровень шума</param>
        public void SetNoiseLevel(float noiseLevel)
        {
            float before = _currentNoiseLevel;
            _currentNoiseLevel = Mathf.Clamp(noiseLevel, 0f, maxNoiseLevel);
            _targetNoiseLevel = _currentNoiseLevel;
        }

        /// <summary>
        /// Сбрасывает уровень шума до базового значения.
        /// </summary>
        public void ResetNoise()
        {
            _currentNoiseLevel = baseNoiseLevel;
            _targetNoiseLevel = baseNoiseLevel;
            _timeSinceLastMovement = 0f;
            _wasMoving = false;
        }
    }
}
