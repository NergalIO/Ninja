using System;
using Core.Input.Models;
using Ninja.Core.EventDriven;
using Ninja.Core.Input.Events;
using Ninja.Utils;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using InputSystemActions = Core.Input.@InputSystem;

namespace Ninja.Core.Input
{
    /// <summary>
    /// Менеджер системы ввода, управляющий InputActionAsset.
    /// </summary>
    public sealed class InputManager : PersistentSingletone<InputManager>
    {
        [Header("Input Settings")]
        [SerializeField] private InputActionAsset inputActionAsset;

        [Header("Logging Settings")]
        [SerializeField] private bool enableLogging = true;

        private InputActionAsset _asset;
        private InputSystemActions _inputActions;

        public InputActionAsset Asset => _asset;
        public InputSystemActions InputActions => _inputActions;

        protected override void OnSingletonInitialize()
        {
            base.OnSingletonInitialize();

            if (inputActionAsset == null)
            {
                GameLogger.Error(this.name, "InputActionAsset is not assigned! Please assign it in the inspector.", enableLogging);
                return;
            }

            _asset = inputActionAsset;
            
            // Создаем экземпляр InputSystem для type-safe доступа к действиям
            // Сгенерированный класс создает свой asset из встроенного JSON,
            // но мы будем использовать назначенный asset напрямую
            // _inputActions создается для совместимости, но основной asset - это _asset
            _inputActions = new InputSystemActions();
            
            // Включаем asset по умолчанию
            _asset.Enable();

            // Подписываемся на события загрузки сцены
            SceneManager.sceneLoaded += OnSceneLoaded;

            // Создаем InputEventPublisher для текущей сцены
            EnsureEventPublisherExists();

            GameLogger.Log(this.name, "InputManager initialized", enableLogging);
        }

        protected override void OnSingletonDestroyed()
        {
            // Отписываемся от событий загрузки сцены
            SceneManager.sceneLoaded -= OnSceneLoaded;

            // Отключаем asset
            if (_asset != null)
            {
                _asset.Disable();
            }

            base.OnSingletonDestroyed();
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            GameLogger.Log(this.name, $"Scene loaded: {scene.name}, ensuring InputEventPublisher exists", enableLogging);
            EnsureEventPublisherExists();
        }

        private void EnsureEventPublisherExists()
        {
            // Ищем существующий InputEventPublisher на сцене
            var existingPublisher = FindFirstObjectByType<InputEventPublisher>();
            if (existingPublisher != null)
            {
                GameLogger.Log(this.name, "InputEventPublisher already exists on scene", enableLogging);
                return;
            }

            // Создаем новый GameObject с InputEventPublisher
            var publisherGo = new GameObject("InputEventPublisher");
            publisherGo.transform.SetParent(transform);
            publisherGo.AddComponent<InputEventPublisher>();
            GameLogger.Log(this.name, "InputEventPublisher created automatically", enableLogging);
        }

        #region Public Methods

        /// <summary>
        /// Получить InputActionAsset.
        /// </summary>
        public InputActionAsset GetInputActionAsset()
        {
            return _asset;
        }

        /// <summary>
        /// Получить InputActionMap по имени.
        /// </summary>
        public InputActionMap GetActionMap(string mapName)
        {
            if (_asset == null)
            {
                GameLogger.Warning(this.name, $"Cannot get action map '{mapName}': InputActionAsset is null", enableLogging);
                return null;
            }

            var map = _asset.FindActionMap(mapName);
            if (map == null)
            {
                // Выводим список доступных action maps для диагностики
                var availableMaps = new System.Text.StringBuilder();
                foreach (var actionMap in _asset.actionMaps)
                {
                    if (availableMaps.Length > 0)
                        availableMaps.Append(", ");
                    availableMaps.Append($"'{actionMap.name}'");
                }
                GameLogger.Warning(this.name, $"Action map '{mapName}' not found. Available maps: {availableMaps}", enableLogging);
            }

            return map;
        }

        /// <summary>
        /// Получить InputAction по имени карты и действия.
        /// </summary>
        public InputAction GetAction(string mapName, string actionName)
        {
            var map = GetActionMap(mapName);
            return map?.FindAction(actionName);
        }

        /// <summary>
        /// Загрузить переопределения биндов из JSON.
        /// </summary>
        public void LoadBindingOverridesFromJson(string json)
        {
            if (_asset == null || string.IsNullOrEmpty(json))
                return;

            try
            {
                _asset.LoadBindingOverridesFromJson(json);
                GameLogger.Log(this.name, "Binding overrides loaded from JSON", enableLogging);
            }
            catch (Exception ex)
            {
                GameLogger.Error(this.name, $"Failed to load binding overrides: {ex.Message}", enableLogging);
            }
        }

        /// <summary>
        /// Сохранить переопределения биндов в JSON.
        /// </summary>
        public string SaveBindingOverridesToJson()
        {
            if (_asset == null)
                return string.Empty;

            try
            {
                return _asset.SaveBindingOverridesAsJson();
            }
            catch (Exception ex)
            {
                GameLogger.Error(this.name, $"Failed to save binding overrides: {ex.Message}", enableLogging);
                return string.Empty;
            }
        }

        /// <summary>
        /// Сбросить все переопределения биндов.
        /// </summary>
        public void ResetAllBindingOverrides()
        {
            if (_asset == null)
                return;

            _asset.RemoveAllBindingOverrides();
            GameLogger.Log(this.name, "All binding overrides reset", enableLogging);
        }

        /// <summary>
        /// Сбросить переопределение конкретного бинда.
        /// </summary>
        public void ResetBindingOverride(RebindTarget target)
        {
            var action = GetAction(target.ActionMap, target.ActionName);
            if (action == null)
            {
                GameLogger.Warning(this.name, $"Action {target.ActionMap}/{target.ActionName} not found", enableLogging);
                return;
            }

            if (target.BindingIndex < 0 || target.BindingIndex >= action.bindings.Count)
            {
                GameLogger.Warning(this.name, $"Binding index {target.BindingIndex} is out of range", enableLogging);
                return;
            }

            action.RemoveBindingOverride(target.BindingIndex);
            GameLogger.Log(this.name, $"Binding override removed for {target}", enableLogging);
        }

        #endregion
    }
}
