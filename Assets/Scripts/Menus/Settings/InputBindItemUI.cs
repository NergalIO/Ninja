using Core.Input.Models;
using Ninja.Core.EventDriven;
using Ninja.Core.Input.Events;
using Ninja.Utils;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Ninja.Menus.Settings
{
    /// <summary>
    /// UI-компонент для отображения одного бинда (действие + кнопка для перепривязки).
    /// </summary>
    [DisallowMultipleComponent]
    public class InputBindItemUI : MonoBehaviour
    {
        #region Serialized Fields
        [Header("UI Controls")]
        [SerializeField] private TMP_Text actionNameText;
        [SerializeField] private Button bindButton;
        [SerializeField] private TMP_Text bindButtonText;
        #endregion

        #region Private Fields
        private RebindTarget _rebindTarget;
        private InputAction _action;
        private int _bindingIndex;
        private bool _isListening;
        private SubscriptionToken? _rebindCompletedToken;
        private SubscriptionToken? _rebindCancelledToken;
        private bool _isInitialized;
        #endregion

        #region Public Methods
        /// <summary>
        /// Инициализирует элемент с данными действия и бинда.
        /// Не подписывается на события - это делается в OnEnable.
        /// </summary>
        public void Initialize(InputAction action, int bindingIndex, string displayName = null)
        {
            if (action == null)
            {
                GameLogger.Warning(this.name, "Cannot initialize: action is null");
                return;
            }

            _action = action;
            _bindingIndex = bindingIndex;
            
            var actionMap = action.actionMap;
            if (actionMap == null)
            {
                GameLogger.Warning(this.name, "Cannot initialize: actionMap is null");
                return;
            }

            _rebindTarget = new RebindTarget(
                actionMap.name,
                action.name,
                bindingIndex
            );

            // Устанавливаем имя действия
            if (actionNameText != null)
            {
                actionNameText.text = displayName ?? action.name;
            }

            // Обновляем текст кнопки с текущим биндом
            UpdateBindButtonText();

            _isInitialized = true;
        }

        /// <summary>
        /// Обновляет текст кнопки с актуальным отображением бинда (с учетом overrides).
        /// </summary>
        public void UpdateBindButtonText()
        {
            if (_action == null || bindButtonText == null)
                return;

            if (_bindingIndex < 0 || _bindingIndex >= _action.bindings.Count)
                return;

            var displayString = _action.GetBindingDisplayString(
                _bindingIndex,
                InputBinding.DisplayStringOptions.DontIncludeInteractions | 
                InputBinding.DisplayStringOptions.DontOmitDevice
            );
            
            bindButtonText.text = string.IsNullOrEmpty(displayString) ? "None" : displayString;
        }
        #endregion

        #region Unity Lifecycle
        private void OnEnable()
        {
            if (!_isInitialized)
                return;

            SubscribeToRebindEvents();
        }

        private void OnDisable()
        {
            UnsubscribeFromRebindEvents();
            SetListening(false);
        }

        private void OnDestroy()
        {
            UnsubscribeFromRebindEvents();
        }
        #endregion

        #region Event Subscription
        private void SubscribeToRebindEvents()
        {
            if (!EventController.HasInstance)
            {
                EventController.WaitInitialized(SubscribeToRebindEvents);
                return;
            }

            if (_rebindCompletedToken.HasValue || _rebindCancelledToken.HasValue)
                return;

            _rebindCompletedToken = EventController.Instance.Subscribe<RebindCompleted>(OnRebindCompleted);
            _rebindCancelledToken = EventController.Instance.Subscribe<RebindCancelled>(OnRebindCancelled);
        }

        private void UnsubscribeFromRebindEvents()
        {
            if (!EventController.HasInstance)
            {
                _rebindCompletedToken = null;
                _rebindCancelledToken = null;
                return;
            }

            if (_rebindCompletedToken.HasValue)
            {
                EventController.Instance.Unsubscribe(_rebindCompletedToken.Value);
                _rebindCompletedToken = null;
            }

            if (_rebindCancelledToken.HasValue)
            {
                EventController.Instance.Unsubscribe(_rebindCancelledToken.Value);
                _rebindCancelledToken = null;
            }
        }
        #endregion

        #region Event Handlers
        private void OnRebindCompleted(RebindCompleted evt)
        {
            if (!IsSameTarget(evt.Target, _rebindTarget))
                return;

            SetListening(false);
            UpdateBindButtonText();
        }

        private void OnRebindCancelled(RebindCancelled evt)
        {
            if (!IsSameTarget(evt.Target, _rebindTarget))
                return;

            SetListening(false);
        }

        private bool IsSameTarget(RebindTarget a, RebindTarget b)
        {
            return a.ActionMap == b.ActionMap &&
                   a.ActionName == b.ActionName &&
                   a.BindingIndex == b.BindingIndex;
        }
        #endregion

        #region UI Event Handlers
        public void OnBindButtonClicked()
        {
            if (_isListening || !_isInitialized)
                return;

            if (!EventController.HasInstance)
            {
                GameLogger.Warning(this.name, "EventController not available");
                return;
            }

            SetListening(true);
            EventController.Instance.Publish(new RebindRequested(_rebindTarget));
        }
        #endregion

        #region Private Methods
        /// <summary>
        /// Атомарно устанавливает состояние "слушания" и обновляет UI.
        /// </summary>
        private void SetListening(bool listening)
        {
            if (_isListening == listening)
                return;

            _isListening = listening;

            if (bindButton != null)
            {
                bindButton.interactable = !listening;
            }

            if (bindButtonText != null)
            {
                bindButtonText.text = listening ? "Press any key..." : null;
                if (!listening)
                {
                    UpdateBindButtonText();
                }
            }
        }
        #endregion
    }
}
