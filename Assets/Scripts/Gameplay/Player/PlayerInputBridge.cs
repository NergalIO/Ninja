using UnityEngine;
using Ninja.Core.Input;
using Ninja.Utils;
using InputSystemActions = Core.Input.@InputSystem;

namespace Ninja.Gameplay.Player
{
    /// <summary>
    /// Мост между системой ввода Unity и компонентами игрока.
    /// Читает текущие значения ввода напрямую из InputActions каждый кадр.
    /// </summary>
    public class PlayerInputBridge : MonoBehaviour
    {
        [Header("Logging Settings")]
        [SerializeField] private bool enableLogging = false;

        private InputSystemActions.GameplayActions _gameplayActions;
        private Vector2 _moveInput;
        private Vector2 _lookInput;
        private bool _isRunning;
        private bool _isCrouching;
        private bool _isInteracting;
        private bool _wasInteracting;

        public Vector2 MoveInput => _moveInput;
        public Vector2 LookInput => _lookInput;
        public bool IsRunning => _isRunning;
        public bool IsCrouching => _isCrouching;
        public bool IsInteracting => _isInteracting;

        private void Awake()
        {
            // Ждем инициализации InputManager
            if (!InputManager.HasInstance)
            {
                InputManager.WaitInitialized(Initialize);
            }
            else
            {
                Initialize();
            }
        }

        private void Initialize()
        {
            if (!InputManager.HasInstance)
            {
                GameLogger.Warning(this.name, "InputManager not initialized. Input will not work.", enableLogging);
                return;
            }

            var inputManager = InputManager.Instance;
            if (inputManager == null)
            {
                GameLogger.Warning(this.name, "InputManager instance is null.", enableLogging);
                return;
            }

            _gameplayActions = inputManager.InputActions.Gameplay;
            
            // Убеждаемся, что Gameplay action map включен
            if (_gameplayActions.Get().enabled == false)
            {
                _gameplayActions.Enable();
            }

            GameLogger.Log(this.name, "PlayerInputBridge initialized", enableLogging);
        }

        private void FixedUpdate()
        {
            ReadInputValues();
        }

        private void ReadInputValues()
        {
            // Читаем непрерывные значения (Move, Look)
            _moveInput = _gameplayActions.Move.ReadValue<Vector2>();
            _lookInput = _gameplayActions.Look.ReadValue<Vector2>();

            // Читаем булевые значения (Run, Crouch, Interact)
            _isRunning = _gameplayActions.Run.IsPressed();
            _isCrouching = _gameplayActions.Crouch.IsPressed();
            
            // Для Interact отслеживаем момент нажатия (переход с false на true)
            bool currentInteract = _gameplayActions.Interact.IsPressed();
            _isInteracting = currentInteract && !_wasInteracting;
            _wasInteracting = currentInteract;
        }
    }
}
