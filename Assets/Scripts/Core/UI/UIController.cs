using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using Ninja.Utils;
using Ninja.Core.EventDriven;
using Ninja.Core.UI.Models;
using Ninja.Core.Audio;
using Ninja.Core.Audio.Models;
using Ninja.Core.Input.Events;


namespace Ninja.Core.UI
{
    public class UIController : PersistentSingletone<UIController>
    {
        [Header("References")]
        [SerializeField] private Transform menusContainer;

        [Header("Settings")]
        [SerializeField] private string menusContainerTag = "MenusContainer";

        [Header("Logger Settings")]
        [SerializeField] private bool enableLogging = false;

        // References
        private readonly InputUIBridge _input = new();
        private readonly UIMenuRegistry _registry = new();
        private readonly UIFocusManager _focusManager = new();
        private string _currentFocus = null;

        // State
        private bool _isActive = false;

        // Event tokens
        private SubscriptionToken _openToken;
        private SubscriptionToken _closeToken;
        private SubscriptionToken _closeAllToken;
        private SubscriptionToken _toggleToken;
        private SubscriptionToken _uiBackToken;
        private SubscriptionToken _backPressedToken;

        /// <summary>
        /// Проверяет, активен ли UIController (имеет ли контейнер меню).
        /// </summary>
        public bool IsActive => _isActive;

        protected override void OnSingletonInitialize()
        {
            base.OnSingletonInitialize();

            _input.Initialize();
            
            FindMenusContainer();

            SceneManager.sceneLoaded += OnSceneLoaded;

            if (!EventController.HasInstance)
            {
                GameLogger.Error(this.name, "EventController has not instance, waiting initialization!", enableLogging);
                EventController.WaitInitialized(OnSingletonInitialize);
            }
            else
            {
                SubscribeToEvents();
            }
        }

        private void FindMenusContainer()
        {
            if (menusContainer != null && menusContainer.gameObject != null)
            {
                InitializeRegistry();
                return;
            }

            menusContainer = null;
            GameObject containerObject = GameObject.FindGameObjectWithTag(menusContainerTag);
            if (containerObject != null)
            {
                menusContainer = containerObject.transform;
                InitializeRegistry();
                GameLogger.Log(this.name, $"Found MenusContainer by tag '{menusContainerTag}'", enableLogging);
            }
            else
            {
                _isActive = false;
                GameLogger.Warning(this.name, $"MenusContainer with tag '{menusContainerTag}' not found. UIController initialized but inactive.", enableLogging);
            }
        }

        private void InitializeRegistry()
        {
            if (menusContainer == null)
            {
                _isActive = false;
                return;
            }

            _registry.BuildFromRoot(menusContainer);
            _isActive = true;
            GameLogger.Log(this.name, "UIController initialized and active", enableLogging);
        }

        private void SubscribeToEvents()
        {
            _openToken = EventController.Instance.Subscribe<UIMenuOpenRequest>(OnUIMenuOpenRequest);
            _closeToken = EventController.Instance.Subscribe<UIMenuCloseRequest>(OnUIMenuCloseRequest);
            _closeAllToken = EventController.Instance.Subscribe<UIMenuCloseAllRequest>(OnUIMenuCloseAllRequest);
            _toggleToken = EventController.Instance.Subscribe<UIMenuToggleRequest>(OnUIMenuToggleRequest);
            _uiBackToken = EventController.Instance.Subscribe<UIMenuBackRequest>(OnUIMenuBackRequest);
            GameLogger.Log(this.name, "Subscribed to events!", enableLogging);
        }

        protected override void OnSingletonDestroyed()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            
            _input.Dispose();
            if (EventController.HasInstance)
            {
                EventController.Instance.Unsubscribe(_openToken);
                EventController.Instance.Unsubscribe(_closeToken);
                EventController.Instance.Unsubscribe(_closeAllToken);
                EventController.Instance.Unsubscribe(_toggleToken);
                EventController.Instance.Unsubscribe(_uiBackToken);
            }
            base.OnSingletonDestroyed();
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            GameLogger.Log(this.name, $"Scene loaded: {scene.name}, searching for MenusContainer...", enableLogging);
            
            menusContainer = null;
            _currentFocus = null;
            FindMenusContainer();
        }

        /// <summary>
        /// Устанавливает новый контейнер меню и переинициализирует registry.
        /// </summary>
        public void SetMenusContainer(Transform container)
        {
            menusContainer = container;
            InitializeRegistry();
        }

        /// <summary>
        /// Пытается найти контейнер меню по тегу и активировать UIController.
        /// </summary>
        public void TryActivate()
        {
            if (_isActive)
                return;

            FindMenusContainer();
        }

        private void UpdateFocus()
        {
            if (!_isActive)
                return;

            var newFocus = _focusManager.DetermineFocus(_registry.All);

            if (newFocus != _currentFocus)
            {
                var previous = _currentFocus;
                _currentFocus = newFocus;
                _focusManager.ApplyFocus(_currentFocus, _registry.All);
                EventController.Instance.Publish(new UIFocusChanged(previous, _currentFocus));
            }
        }

        private void OnUIMenuOpenRequest(UIMenuOpenRequest ctx)
        {
            if (!_isActive)
            {
                GameLogger.Warning(this.name, $"UIController is not active. Cannot open menu: {ctx.MenuId}", enableLogging);
                return;
            }

            GameLogger.Log(this.name, $"OnUIMenuOpenRequest: {ctx.MenuId}", enableLogging);
            if (!_registry.TryGet(ctx.MenuId, out var menu))
            {
                GameLogger.Log(this.name, $"Menu {ctx.MenuId} not found", enableLogging);
                return;
            }

            if (menu.State == MenuState.Closed)
            {
                menu.Open();
                EventController.Instance.Publish(new UIMenuOpened(ctx.MenuId));
            }

            UpdateFocus();
        }

        public void OnUIMenuCloseRequest(UIMenuCloseRequest ctx)
        {
            if (!_isActive)
            {
                GameLogger.Warning(this.name, $"UIController is not active. Cannot close menu: {ctx.MenuId}", enableLogging);
                return;
            }

            GameLogger.Log(this.name, $"OnUIMenuCloseRequest: {ctx.MenuId}", enableLogging);
            if (!_registry.TryGet(ctx.MenuId, out var menu))
            {
                GameLogger.Log(this.name, "Menu not found", enableLogging);
                return;
            }

            if (menu.State == MenuState.Closed)
            {
                GameLogger.Log(this.name, "Menu is already closed", enableLogging);
                return;
            }

            menu.Close();
            EventController.Instance.Publish(new UIMenuClosed(ctx.MenuId));

            UpdateFocus();
        }

        public void OnUIMenuCloseAllRequest(UIMenuCloseAllRequest ctx)
        {
            if (!_isActive)
            {
                GameLogger.Warning(this.name, "UIController is not active. Cannot close all menus.", enableLogging);
                return;
            }

            GameLogger.Log(this.name, "OnUIMenuCloseAllRequest", enableLogging);
            foreach (var menu in _registry.All)
            {
                if (menu.State == MenuState.Opened)
                {
                    menu.Close();
                    EventController.Instance.Publish(new UIMenuClosed(menu.Id));
                }
            }

            UpdateFocus();
        }

        public void OnUIMenuToggleRequest(UIMenuToggleRequest ctx)
        {
            if (!_isActive)
            {
                GameLogger.Warning(this.name, $"UIController is not active. Cannot toggle menu: {ctx.MenuId}", enableLogging);
                return;
            }

            GameLogger.Log(this.name, $"OnUIMenuToggleRequest: {ctx.MenuId}", enableLogging);
            if (!_registry.TryGet(ctx.MenuId, out var menu))
            {
                return;
            }

            if (menu.State == MenuState.Opened)
            {
                OnUIMenuOpenRequest(new UIMenuOpenRequest(ctx.MenuId));
            }
            else
            {
                OnUIMenuCloseRequest(new UIMenuCloseRequest(ctx.MenuId));
            }
        }

        public void OnUIMenuBackRequest(UIMenuBackRequest ctx)
        {
            if (!_isActive)
            {
                GameLogger.Warning(this.name, "UIController is not active. Cannot handle back request.", enableLogging);
                return;
            }

            GameLogger.Log(this.name, $"OnUIMenuBackRequest", enableLogging);
            if (_currentFocus == null)
            {
                GameLogger.Log(this.name, "No current focus", enableLogging);
                return;
            }

            if (!_registry.TryGet(_currentFocus, out var focusedMenu))
            {
                GameLogger.Log(this.name, "Focused menu not found", enableLogging);
                return;
            }

            if (!focusedMenu.HandlesBack)
            {
                GameLogger.Log(this.name, "Focused menu does not handle back", enableLogging);
                return;
            }
            GameLogger.Log(this.name, "Focused menu handles back", enableLogging);
            OnUIMenuCloseRequest(new UIMenuCloseRequest(_currentFocus));
        }
    }
}