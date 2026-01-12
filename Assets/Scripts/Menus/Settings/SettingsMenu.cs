using Ninja.Core.Audio;
using Ninja.Core.Audio.Models;
using Ninja.Core.EventDriven;
using Ninja.Core.Settings;
using Ninja.Core.Settings.Events;
using Ninja.Core.Settings.Models;
using Ninja.Menus;
using Ninja.Menus.Settings.Settings;
using Ninja.Utils;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Ninja.Menus.Settings
{
    public class SettingsMenu : BaseMenu
    {
        #region Serialized Fields
        [Serializable]
        private class CategoryBinding
        {
            [Tooltip("Корневой объект категории (панель/контейнер). На нём или в детях должен быть компонент, реализующий ISettingCategory.")]
            public GameObject categoryRoot;
        }

        [Header("Categories")]
        [SerializeField] private List<CategoryBinding> _categories = new();
        [SerializeField] private string _defaultCategoryId = "Main";

        #endregion
        #region Private Fields

        private readonly Dictionary<string, ISettingCategory> _categoryMap = new();
        private readonly List<string> _categoryIdsOrdered = new();
        private ISettingCategory _activeCategory;

        private SettingsData _draft;
        private SettingsData _snapshot;
        private SubscriptionToken _screenToken;
        private SubscriptionToken _graphicsToken;
        private SubscriptionToken _audioToken;
        private SubscriptionToken _inputBindsToken;
        private bool _isMenuOpen;

        #endregion
        #region Unity Methods

        public override void Start()
        {
            id = "SettingsMenu";

            BuildCategoryMap();

            base.Start();
        }

        private void OnEnable()
        {
            SubscribeToPartialEvents();
        }

        private void OnDisable()
        {
            UnsubscribeFromPartialEvents();
        }

        #endregion
        #region Event Subscription

        private void SubscribeToPartialEvents()
        {
            if (!EventController.HasInstance)
            {
                EventController.WaitInitialized(SubscribeToPartialEvents);
                return;
            }
            _screenToken = EventController.Instance.Subscribe<MainSettingsChanged>(OnScreenSettingsChanged);
            _graphicsToken = EventController.Instance.Subscribe<GraphicsSettingsChanged>(OnGraphicsSettingsChanged);
            _audioToken = EventController.Instance.Subscribe<AudioSettingsChanged>(OnAudioSettingsChanged);
            _inputBindsToken = EventController.Instance.Subscribe<InputBindsSettingsChanged>(OnInputBindsSettingsChanged);
        }

        private void UnsubscribeFromPartialEvents()
        {
            if (!EventController.HasInstance)
                return;

            if (_screenToken.Id != Guid.Empty)
                EventController.Instance.Unsubscribe(_screenToken);
            if (_graphicsToken.Id != Guid.Empty)
                EventController.Instance.Unsubscribe(_graphicsToken);
            if (_audioToken.Id != Guid.Empty)
                EventController.Instance.Unsubscribe(_audioToken);
            if (_inputBindsToken.Id != Guid.Empty)
                EventController.Instance.Unsubscribe(_inputBindsToken);
        }

        #endregion
        #region Overrides

        public override void Open()
        {
            GameLogger.Log(this.name, "SettingsMenu.Open()");
            
            _isMenuOpen = true;
            
            // Получить текущие настройки через SettingsManager
            _snapshot = SettingsManager.Instance.GetCurrent();
            
            // Создать draft как копию snapshot
            _draft = _snapshot.Clone();
            
            // Открыть категорию по умолчанию (она опубликует SettingsChanged после активации)
            OpenCategory(_defaultCategoryId);
            
            base.Open();
        }

        public override void Close()
        {
            _isMenuOpen = false;
            base.Close();
        }

        public override void OnBack()
        {
            GameLogger.Log(this.name, "SettingsMenu.OnBack() - Cancel");
            Cancel();
        }

        #endregion
        #region Public Methods

        public void Apply()
        {
            GameLogger.Log(this.name, "SettingsMenu.Apply()");
            
            // SettingsManager уже обновил _currentSettings через частичные события
            // Опубликовать событие запроса применения настроек
            EventController.Instance.Publish(new ApplySettingsRequested());
            
            // Вызвать сохранение через SettingsManager
            EventController.Instance.Publish(new SaveSettingsRequested());
            
            // Закрыть меню
            Close();
        }

        public void Restore()
        {
            GameLogger.Log(this.name, "SettingsMenu.Restore()");
            
            // Восстановить draft из snapshot
            _draft = _snapshot.Clone();
            
            // Отправить SettingsChanged для обновления UI
            EventController.Instance.Publish(new SettingsChanged(_draft.Clone()));
        }

        public void Reset()
        {
            GameLogger.Log(this.name, "SettingsMenu.Reset() - Reset to defaults");
            
            // Создать дефолтные настройки
            var defaultSettings = SettingsData.CreateDefault();
            
            // Обновить draft на дефолтные значения
            _draft = defaultSettings.Clone();
            
            // Обновить SettingsManager через частичные события
            EventController.Instance.Publish(new MainSettingsChanged(_draft.Main.Clone()));
            EventController.Instance.Publish(new GraphicsSettingsChanged(_draft.Graphics.Clone()));
            EventController.Instance.Publish(new AudioSettingsChanged(_draft.Audio.Clone()));
            EventController.Instance.Publish(new InputBindsSettingsChanged(_draft.InputBinds.Clone()));
            
            // Отправить SettingsChanged для обновления UI
            EventController.Instance.Publish(new SettingsChanged(_draft.Clone()));
        }

        public void Cancel()
        {
            GameLogger.Log(this.name, "SettingsMenu.Cancel()");
            
            // Восстановить настройки в SettingsManager из snapshot
            // Отправить частичные события для восстановления каждой категории
            EventController.Instance.Publish(new MainSettingsChanged(_snapshot.Main.Clone()));
            EventController.Instance.Publish(new GraphicsSettingsChanged(_snapshot.Graphics.Clone()));
            EventController.Instance.Publish(new AudioSettingsChanged(_snapshot.Audio.Clone()));
            EventController.Instance.Publish(new InputBindsSettingsChanged(_snapshot.InputBinds.Clone()));
            
            // Отправить snapshot для восстановления UI
            EventController.Instance.Publish(new SettingsChanged(_snapshot.Clone()));
            
            // Закрыть меню без применения
            Close();
        }

        #endregion
        #region Event Handlers

        private void OnScreenSettingsChanged(MainSettingsChanged evt)
        {
            if (!_isMenuOpen || _draft == null)
                return;

            _draft.Main = evt.Main.Clone();
            PublishDraftChanged();
        }

        private void OnGraphicsSettingsChanged(GraphicsSettingsChanged evt)
        {
            if (!_isMenuOpen || _draft == null)
                return;

            _draft.Graphics = evt.Graphics.Clone();
            PublishDraftChanged();
        }

        private void OnAudioSettingsChanged(AudioSettingsChanged evt)
        {
            if (!_isMenuOpen || _draft == null)
                return;

            _draft.Audio = evt.Audio.Clone();
            PublishDraftChanged();
        }

        private void OnInputBindsSettingsChanged(InputBindsSettingsChanged evt)
        {
            if (!_isMenuOpen || _draft == null)
                return;

            _draft.InputBinds = evt.InputBinds.Clone();
            PublishDraftChanged();
        }

        private void PublishDraftChanged()
        {
            if (_draft == null)
                return;

            EventController.Instance.Publish(new SettingsChanged(_draft.Clone()));
        }

        #endregion

        #region Category Management

        private void BuildCategoryMap()
        {
            _categoryMap.Clear();
            _categoryIdsOrdered.Clear();

            foreach (var entry in _categories)
            {
                if (entry == null || entry.categoryRoot == null)
                    continue;

                var cat = entry.categoryRoot.GetComponent<ISettingCategory>()
                        ?? entry.categoryRoot.GetComponentInChildren<ISettingCategory>(true);

                if (cat == null)
                {
                    Debug.LogWarning($"[{nameof(SettingsMenu)}] No ISettingCategory found on '{entry.categoryRoot.name}' or its children. Ensure the category root has a component implementing ISettingCategory.");
                    continue;
                }

                string categoryId = cat.CategoryId;
                if (string.IsNullOrWhiteSpace(categoryId))
                {
                    Debug.LogWarning($"[{nameof(SettingsMenu)}] Category on '{entry.categoryRoot.name}' has empty CategoryId. Skipping.");
                    continue;
                }

                if (_categoryMap.ContainsKey(categoryId))
                {
                    Debug.LogWarning($"[{nameof(SettingsMenu)}] Duplicate CategoryId '{categoryId}' found. Category on '{entry.categoryRoot.name}' will be ignored.");
                    continue;
                }

                _categoryMap[categoryId] = cat;
                _categoryIdsOrdered.Add(categoryId);
            }
        }


        public void OpenCategory(string categoryId)
        {
            if (string.IsNullOrWhiteSpace(categoryId))
                return;
            
            AudioFacade.Play(AudioId.Ui_Click);

            // Выключить текущую
            _activeCategory?.DisableCategory();

            // Включить выбранную
            if (_categoryMap.TryGetValue(categoryId, out var next))
            {
                _activeCategory = next;
                _activeCategory.EnableCategory();
                
                // IMPORTANT: Immediately publish SettingsChanged after enabling category
                // so newly activated category receives state even if it was inactive
                if (_draft != null)
                {
                    EventController.Instance.Publish(new SettingsChanged(_draft.Clone()));
                }
            }
            else
            {
                Debug.LogWarning($"[{nameof(SettingsMenu)}] Unknown category id: '{categoryId}'");
                _activeCategory = null;
            }
        }

        public void OpenCategoryByIndex(int index)
        {
            if (index < 0 || index >= _categoryIdsOrdered.Count)
                return;

            OpenCategory(_categoryIdsOrdered[index]);
        }

        #endregion
    }
}