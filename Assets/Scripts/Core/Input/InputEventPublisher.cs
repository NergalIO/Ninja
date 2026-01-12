using UnityEngine;
using UnityEngine.InputSystem;
using Ninja.Core.EventDriven;
using Ninja.Core.GameManager;
using Ninja.Core.Input.Events;
using Ninja.Utils;
using InputSystemActions = Core.Input.@InputSystem;

namespace Ninja.Core.Input
{
    /// <summary>
    /// Компонент для публикации событий ввода через EventController.
    /// Подписывается на InputActions и публикует события при их срабатывании.
    /// </summary>
    public class InputEventPublisher : MonoBehaviour
    {
        [Header("Logging Settings")]
        [SerializeField] private bool enableLogging = true;

        private InputSystemActions _inputActions;
        private InputManager _inputManager;
        private Vector2 _lastMoveValue;
        private Vector2 _lastLookValue;
        private SubscriptionToken _gameStateChangeToken;

        private void Start()
        {
            if (!InputManager.HasInstance)
            {
                InputManager.WaitInitialized(Initialize);
                return;
            }

            Initialize();
        }

        private void Initialize()
        {
            _inputManager = InputManager.Instance;
            if (_inputManager == null)
            {
                GameLogger.Warning(this.name, "InputManager instance not found", enableLogging);
                return;
            }

            _inputActions = _inputManager.InputActions;
            if (_inputActions == null)
            {
                GameLogger.Warning(this.name, "InputActions is null in InputManager", enableLogging);
                return;
            }

            SubscribeToAllActions();
            SubscribeToGameStateChanges();
            InitializeLastValues();
            
            // Устанавливаем начальное состояние action maps на основе текущего GameState
            InitializeActionMapsFromGameState();

            GameLogger.Log(this.name, "InputEventPublisher initialized", enableLogging);
        }

        private void InitializeLastValues()
        {
            if (_inputActions != null)
            {
                _lastMoveValue = _inputActions.Gameplay.Move.ReadValue<Vector2>();
                _lastLookValue = _inputActions.Gameplay.Look.ReadValue<Vector2>();
            }
        }

        private void Update()
        {
            if (_inputActions == null || !EventController.HasInstance)
                return;

            // Обрабатываем Move и Look только если Gameplay map активен
            if (_inputActions.Gameplay.enabled)
            {
                var gameplay = _inputActions.Gameplay;
                UpdateMoveInput(gameplay);
                UpdateLookInput(gameplay);
            }
        }

        private void UpdateMoveInput(InputSystemActions.GameplayActions gameplay)
        {
            Vector2 currentMove = gameplay.Move.ReadValue<Vector2>();
            if (currentMove != _lastMoveValue)
            {
                _lastMoveValue = currentMove;
                EventController.Instance.Publish(new MoveInputChanged(currentMove));
            }
        }

        private void UpdateLookInput(InputSystemActions.GameplayActions gameplay)
        {
            Vector2 currentLook = gameplay.Look.ReadValue<Vector2>();
            if (currentLook != _lastLookValue)
            {
                _lastLookValue = currentLook;
                EventController.Instance.Publish(new LookInputChanged(currentLook));
            }
        }

        private void OnDestroy()
        {
            UnsubscribeFromAllActions();
            UnsubscribeFromGameStateChanges();
        }

        #region Actions Subscription

        private void SubscribeToAllActions()
        {
            if (_inputActions == null)
                return;

            var gameplay = _inputActions.Gameplay;
            var ui = _inputActions.UI;

            // Button actions - подписываемся только на performed для упрощения
            SubscribeToButtonAction(gameplay.Interact, OnInteractPerformed);
            SubscribeToButtonAction(gameplay.Crouch, OnCrouchPerformed);
            SubscribeToButtonAction(gameplay.Run, OnRunPerformed);
            SubscribeToButtonAction(gameplay.Pause, OnPausePerformed);

            // UI Back action
            ui.Back.performed += OnBackPerformed;
        }

        private void SubscribeToButtonAction(InputAction action, System.Action<InputAction.CallbackContext> handler)
        {
            action.performed += handler;
            action.canceled += handler;
        }

        private void UnsubscribeFromAllActions()
        {
            if (_inputActions == null)
                return;

            var gameplay = _inputActions.Gameplay;
            var ui = _inputActions.UI;

            UnsubscribeFromButtonAction(gameplay.Interact, OnInteractPerformed);
            UnsubscribeFromButtonAction(gameplay.Crouch, OnCrouchPerformed);
            UnsubscribeFromButtonAction(gameplay.Run, OnRunPerformed);
            UnsubscribeFromButtonAction(gameplay.Pause, OnPausePerformed);

            ui.Back.performed -= OnBackPerformed;
        }

        private void UnsubscribeFromButtonAction(InputAction action, System.Action<InputAction.CallbackContext> handler)
        {
            action.performed -= handler;
            action.canceled -= handler;
        }

        #endregion

        #region GameState Management

        private void InitializeActionMapsFromGameState()
        {
            if (!GameManager.GameManager.HasInstance)
            {
                GameManager.GameManager.WaitInitialized(() =>
                {
                    if (GameManager.GameManager.HasInstance)
                    {
                        SwitchActionMapsByGameState(GameManager.GameManager.Instance.CurrentState);
                    }
                });
                return;
            }

            SwitchActionMapsByGameState(GameManager.GameManager.Instance.CurrentState);
        }

        private void SubscribeToGameStateChanges()
        {
            if (!EventController.HasInstance)
                return;

            _gameStateChangeToken = EventController.Instance.Subscribe<GameStateChangeEvent>(OnGameStateChanged);
            GameLogger.Log(this.name, "Subscribed to GameStateChangeEvent", enableLogging);
        }

        private void UnsubscribeFromGameStateChanges()
        {
            if (!EventController.HasInstance)
                return;

            EventController.Instance.Unsubscribe(_gameStateChangeToken);
            GameLogger.Log(this.name, "Unsubscribed from GameStateChangeEvent", enableLogging);
        }

        private void OnGameStateChanged(GameStateChangeEvent evt)
        {
            GameState gameState = evt.GameState;
            SwitchActionMapsByGameState(gameState);
        }

        private void SwitchActionMapsByGameState(GameState gameState)
        {
            if (_inputActions == null)
                return;

            switch (gameState)
            {
                case GameState.Gameplay:
                    _inputActions.Gameplay.Enable();
                    _inputActions.UI.Disable();
                    GameLogger.Log(this.name, "Switched to Gameplay action map", enableLogging);
                    break;

                case GameState.Menu:
                case GameState.Loading:
                    _inputActions.Gameplay.Disable();
                    _inputActions.UI.Enable();
                    GameLogger.Log(this.name, $"Switched to UI action map (GameState: {gameState})", enableLogging);
                    break;
            }
        }

        #endregion

        #region Action Handlers

        private void OnInteractPerformed(InputAction.CallbackContext context)
        {
            PublishButtonEvent(new InteractInputChanged(context.performed));
        }

        private void OnCrouchPerformed(InputAction.CallbackContext context)
        {
            PublishButtonEvent(new CrouchInputChanged(context.performed));
        }

        private void OnRunPerformed(InputAction.CallbackContext context)
        {
            PublishButtonEvent(new RunInputChanged(context.performed));
        }

        private void OnPausePerformed(InputAction.CallbackContext context)
        {
            if (context.performed)
            {
                PublishButtonEvent(new PauseInputChanged(true));
            }
        }

        private void OnBackPerformed(InputAction.CallbackContext context)
        {
            if (!context.performed || !EventController.HasInstance)
                return;

            GameLogger.Log(this.name, "Back button pressed, publishing UIMenuBackRequest", enableLogging);
            EventController.Instance.Publish(new BackPressed());
        }

        #endregion

        #region Helper Methods

        private void PublishButtonEvent<T>(T eventData) where T : struct, IEvent
        {
            if (EventController.HasInstance)
            {
                EventController.Instance.Publish(eventData);
            }
        }

        #endregion
    }
}
