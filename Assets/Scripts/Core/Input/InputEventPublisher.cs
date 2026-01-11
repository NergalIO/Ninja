using Core.Input;
using Core.Input.Models;
using Ninja.Core.EventDriven;
using Ninja.Core.Input.Events;
using Ninja.Core.UI;
using Ninja.Utils;
using UnityEngine;
using UnityEngine.InputSystem;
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
        [SerializeField] private bool enableLogging = false;

        private InputSystemActions _inputActions;
        private InputManager _inputManager;

        private void Start()
        {
            // Ждем инициализации InputManager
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

            // Получаем InputSystemActions из InputManager
            _inputActions = _inputManager.InputActions;
            if (_inputActions == null)
            {
                GameLogger.Warning(this.name, "InputActions is null in InputManager", enableLogging);
                return;
            }

            // Убеждаемся, что UI action map включен
            var uiMap = _inputManager.GetActionMap("UI");
            if (uiMap != null)
            {
                if (!uiMap.enabled)
                {
                    uiMap.Enable();
                    GameLogger.Log(this.name, "UI action map enabled", enableLogging);
                }
            }
            else
            {
                GameLogger.Warning(this.name, "UI action map not found", enableLogging);
            }

            // Также включаем UI map через InputSystemActions
            _inputActions.UI.Enable();
            GameLogger.Log(this.name, "InputSystemActions.UI enabled", enableLogging);

            // Подписываемся на все действия
            SubscribeToAllActions();

            GameLogger.Log(this.name, "InputEventPublisher initialized", enableLogging);
        }

        private void OnDestroy()
        {
            UnsubscribeFromAllActions();
        }

        #region Actions Subscription

        private void SubscribeToAllActions()
        {
            if (_inputActions == null)
                return;

            var gameplay = _inputActions.Gameplay;
            var ui = _inputActions.UI;

            // Gameplay Actions
            gameplay.Move.started += OnMoveStarted;
            gameplay.Move.performed += OnMovePerformed;
            gameplay.Move.canceled += OnMoveCanceled;

            gameplay.Look.started += OnLookStarted;
            gameplay.Look.performed += OnLookPerformed;
            gameplay.Look.canceled += OnLookCanceled;

            gameplay.Interact.started += OnInteractStarted;
            gameplay.Interact.performed += OnInteractPerformed;
            gameplay.Interact.canceled += OnInteractCanceled;

            gameplay.Crouch.started += OnCrouchStarted;
            gameplay.Crouch.performed += OnCrouchPerformed;
            gameplay.Crouch.canceled += OnCrouchCanceled;

            gameplay.Run.started += OnRunStarted;
            gameplay.Run.performed += OnRunPerformed;
            gameplay.Run.canceled += OnRunCanceled;

            gameplay.Pause.started += OnPauseStarted;
            gameplay.Pause.performed += OnPausePerformed;
            gameplay.Pause.canceled += OnPauseCanceled;

            // UI Actions - Back публикует BackPressed
            ui.Back.started += OnBackStarted;
            ui.Back.performed += OnBackPerformed;
            ui.Back.canceled += OnBackCanceled;
        }

        private void UnsubscribeFromAllActions()
        {
            if (_inputActions == null)
                return;

            var gameplay = _inputActions.Gameplay;
            var ui = _inputActions.UI;

            // Gameplay Actions
            gameplay.Move.started -= OnMoveStarted;
            gameplay.Move.performed -= OnMovePerformed;
            gameplay.Move.canceled -= OnMoveCanceled;

            gameplay.Look.started -= OnLookStarted;
            gameplay.Look.performed -= OnLookPerformed;
            gameplay.Look.canceled -= OnLookCanceled;

            gameplay.Interact.started -= OnInteractStarted;
            gameplay.Interact.performed -= OnInteractPerformed;
            gameplay.Interact.canceled -= OnInteractCanceled;

            gameplay.Crouch.started -= OnCrouchStarted;
            gameplay.Crouch.performed -= OnCrouchPerformed;
            gameplay.Crouch.canceled -= OnCrouchCanceled;

            gameplay.Run.started -= OnRunStarted;
            gameplay.Run.performed -= OnRunPerformed;
            gameplay.Run.canceled -= OnRunCanceled;

            gameplay.Pause.started -= OnPauseStarted;
            gameplay.Pause.performed -= OnPausePerformed;
            gameplay.Pause.canceled -= OnPauseCanceled;

            // UI Actions
            ui.Back.started -= OnBackStarted;
            ui.Back.performed -= OnBackPerformed;
            ui.Back.canceled -= OnBackCanceled;
        }

        #endregion

        #region Action Handlers

        private void OnMoveStarted(InputAction.CallbackContext context)
        {
            PublishInputEvent(InputActionIds.Move, context);
        }

        private void OnMovePerformed(InputAction.CallbackContext context)
        {
            PublishInputEvent(InputActionIds.Move, context);
        }

        private void OnMoveCanceled(InputAction.CallbackContext context)
        {
            PublishInputEvent(InputActionIds.Move, context);
        }

        private void OnLookStarted(InputAction.CallbackContext context)
        {
            PublishInputEvent(InputActionIds.Look, context);
        }

        private void OnLookPerformed(InputAction.CallbackContext context)
        {
            PublishInputEvent(InputActionIds.Look, context);
        }

        private void OnLookCanceled(InputAction.CallbackContext context)
        {
            PublishInputEvent(InputActionIds.Look, context);
        }

        private void OnInteractStarted(InputAction.CallbackContext context)
        {
            PublishInputEvent(InputActionIds.Interact, context);
        }

        private void OnInteractPerformed(InputAction.CallbackContext context)
        {
            PublishInputEvent(InputActionIds.Interact, context);
        }

        private void OnInteractCanceled(InputAction.CallbackContext context)
        {
            PublishInputEvent(InputActionIds.Interact, context);
        }

        private void OnCrouchStarted(InputAction.CallbackContext context)
        {
            PublishInputEvent(InputActionIds.Crouch, context);
        }

        private void OnCrouchPerformed(InputAction.CallbackContext context)
        {
            PublishInputEvent(InputActionIds.Crouch, context);
        }

        private void OnCrouchCanceled(InputAction.CallbackContext context)
        {
            PublishInputEvent(InputActionIds.Crouch, context);
        }

        private void OnRunStarted(InputAction.CallbackContext context)
        {
            PublishInputEvent(InputActionIds.Run, context);
        }

        private void OnRunPerformed(InputAction.CallbackContext context)
        {
            PublishInputEvent(InputActionIds.Run, context);
        }

        private void OnRunCanceled(InputAction.CallbackContext context)
        {
            PublishInputEvent(InputActionIds.Run, context);
        }

        private void OnPauseStarted(InputAction.CallbackContext context)
        {
            PublishInputEvent(InputActionIds.Pause, context);
        }

        private void OnPausePerformed(InputAction.CallbackContext context)
        {
            PublishInputEvent(InputActionIds.Pause, context);
        }

        private void OnPauseCanceled(InputAction.CallbackContext context)
        {
            PublishInputEvent(InputActionIds.Pause, context);
        }

        private void OnBackStarted(InputAction.CallbackContext context)
        {
            // В started не проверяем performed, так как это всегда false
            // Используем только для логирования или других действий при старте
        }

        private void OnBackPerformed(InputAction.CallbackContext context)
        {
            if (!context.performed || !EventController.HasInstance)
                return;

            GameLogger.Log(this.name, "Back button pressed, publishing UIMenuBackRequest", enableLogging);
            EventController.Instance.Publish(new UIMenuBackRequest());
        }

        private void OnBackCanceled(InputAction.CallbackContext context)
        {
            // Не публикуем событие при отмене
        }

        #endregion

        #region Helper Methods

        /// <summary>
        /// Публикует общее событие ввода (можно расширить для конкретных событий).
        /// </summary>
        private void PublishInputEvent(string actionName, InputAction.CallbackContext context)
        {
            // Здесь можно добавить публикацию конкретных событий для каждого действия
            // Пока оставляем как есть, так как основная логика может быть в других компонентах
            // которые подписываются напрямую на InputActions
        }

        #endregion
    }
}
