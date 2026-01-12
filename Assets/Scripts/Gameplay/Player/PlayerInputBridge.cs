using UnityEngine;
using Ninja.Core.EventDriven;
using Ninja.Core.Input.Events;
using Ninja.Utils;

namespace Ninja.Gameplay.Player
{
    /// <summary>
    /// Мост между системой ввода Unity и компонентами игрока.
    /// Подписывается на события ввода через EventController и предоставляет удобный доступ к данным ввода.
    /// </summary>
    public class PlayerInputBridge : MonoBehaviour
    {
        [Header("Logging Settings")]
        [SerializeField] private bool enableLogging = false;

        private Vector2 _moveInput;
        private Vector2 _lookInput;
        private bool _isRunning;
        private bool _isCrouching;
        private bool _interactPressedThisFrame;

        private SubscriptionToken? _moveToken;
        private SubscriptionToken? _lookToken;
        private SubscriptionToken? _interactToken;
        private SubscriptionToken? _crouchToken;
        private SubscriptionToken? _runToken;
        private bool _isSubscribed;

        public Vector2 MoveInput => _moveInput;
        public Vector2 LookInput => _lookInput;
        public bool IsRunning => _isRunning;
        public bool IsCrouching => _isCrouching;
        /// <summary>True только один кадр, когда пришёл InteractInputChanged(performed=true).</summary>
        public bool IsInteracting => _interactPressedThisFrame;

        private void OnEnable()
        {
            SubscribeToEvents();
        }

        private void OnDisable()
        {
            UnsubscribeFromEvents();
            _interactPressedThisFrame = false;
        }

        private void LateUpdate()
        {
            // Сбрасываем "pulse" после того, как другие компоненты прочитали ввод в Update().
            _interactPressedThisFrame = false;
        }

        private void SubscribeToEvents()
        {
            if (_isSubscribed)
                return;

            if (!EventController.HasInstance)
            {
                EventController.WaitInitialized(SubscribeToEvents);
                return;
            }

            _moveToken = EventController.Instance.Subscribe<MoveInputChanged>(OnMoveInputChanged);
            _lookToken = EventController.Instance.Subscribe<LookInputChanged>(OnLookInputChanged);
            _interactToken = EventController.Instance.Subscribe<InteractInputChanged>(OnInteractInputChanged);
            _crouchToken = EventController.Instance.Subscribe<CrouchInputChanged>(OnCrouchInputChanged);
            _runToken = EventController.Instance.Subscribe<RunInputChanged>(OnRunInputChanged);

            _isSubscribed = true;
            GameLogger.Log(this.name, "PlayerInputBridge subscribed to input events", enableLogging);
        }

        private void UnsubscribeFromEvents()
        {
            if (!_isSubscribed)
                return;

            if (!EventController.HasInstance)
            {
                _moveToken = null;
                _lookToken = null;
                _interactToken = null;
                _crouchToken = null;
                _runToken = null;
                _isSubscribed = false;
                return;
            }

            if (_moveToken.HasValue)
            {
                EventController.Instance.Unsubscribe(_moveToken.Value);
                _moveToken = null;
            }

            if (_lookToken.HasValue)
            {
                EventController.Instance.Unsubscribe(_lookToken.Value);
                _lookToken = null;
            }

            if (_interactToken.HasValue)
            {
                EventController.Instance.Unsubscribe(_interactToken.Value);
                _interactToken = null;
            }

            if (_crouchToken.HasValue)
            {
                EventController.Instance.Unsubscribe(_crouchToken.Value);
                _crouchToken = null;
            }

            if (_runToken.HasValue)
            {
                EventController.Instance.Unsubscribe(_runToken.Value);
                _runToken = null;
            }

            _isSubscribed = false;
            GameLogger.Log(this.name, "PlayerInputBridge unsubscribed from input events", enableLogging);
        }

        private void OnMoveInputChanged(MoveInputChanged evt)
        {
            _moveInput = evt.Value;
        }

        private void OnLookInputChanged(LookInputChanged evt)
        {
            _lookInput = evt.Value;
        }

        private void OnInteractInputChanged(InteractInputChanged evt)
        {
            // InputEventPublisher присылает InteractInputChanged(context.performed) (обычно только true на нажатии).
            // Поэтому делаем "pressed this frame" pulse без зависимости от события отпускания.
            if (evt.IsPressed)
                _interactPressedThisFrame = true;
        }

        private void OnCrouchInputChanged(CrouchInputChanged evt)
        {
            _isCrouching = evt.IsPressed;
        }

        private void OnRunInputChanged(RunInputChanged evt)
        {
            _isRunning = evt.IsPressed;
        }
    }
}
