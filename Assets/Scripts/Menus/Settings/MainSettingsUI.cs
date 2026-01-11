using Ninja.Core.EventDriven;
using Ninja.Core.Localization;
using Ninja.Core.Settings.Events;
using Ninja.Core.Settings.Models;
using Ninja.Core.Settings.Providers;
using Ninja.Core.UI.Extra.HorizontalSelector;
using Ninja.Menus.Settings.Helpers;
using Ninja.Menus.Settings.Settings;
using Ninja.Utils;
using UnityEngine;

namespace Ninja.Menus.Settings
{
    /// <summary>
    /// UI-компонент для управления настройками экрана.
    /// </summary>
    public class MainSettingsUI : MonoBehaviour, IUiUpdateGuardTarget, ISettingCategory
    {
        #region Serialized Fields
        [Header("UI Controls")]
        [SerializeField] private HorizontalSelector languageSelector;
        [SerializeField] private HorizontalSelector resolutionSelector;
        [SerializeField] private HorizontalSelector fullscreenSelector;
        [SerializeField] private HorizontalSelector vsyncSelector;
        [SerializeField] private HorizontalSelector fpsSelector;

        [Header("Providers")]
        [SerializeField] private bool useProviders = true;
        #endregion

        #region Private Fields
        private SubscriptionToken? _settingsChangedToken;
        private bool _isSubscribed;
        private bool _isUpdatingUI;
        private MainSettings _currentScreen;

        private ILocaleProvider _localeProvider;
        private IResolutionProvider _resolutionProvider;
        #endregion

        #region Unity Methods
        private void Awake()
        {
            InitializeProviders();
        }

        private void OnEnable()
        {
            SubscribeToEvents();
        }

        private void OnDisable()
        {
            UnsubscribeFromEvents();
        }
        #endregion

        #region Private Methods
        private void InitializeProviders()
        {
            if (useProviders)
            {
                _localeProvider = new UnityLocaleProvider();
                _resolutionProvider = new UnityResolutionProvider();
            }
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

            _settingsChangedToken = EventController.Instance.Subscribe<SettingsChanged>(OnSettingsChanged);
            _isSubscribed = true;
        }

        private void UnsubscribeFromEvents()
        {
            if (!_isSubscribed || !_settingsChangedToken.HasValue)
                return;

            if (!EventController.HasInstance)
            {
                _settingsChangedToken = null;
                _isSubscribed = false;
                return;
            }

            EventController.Instance.Unsubscribe(_settingsChangedToken.Value);
            _settingsChangedToken = null;
            _isSubscribed = false;
        }
        #endregion

        #region UI Update Methods
        private void UpdateUI(MainSettings screen)
        {
            using var _ = new UiUpdateGuard(this);

            UpdateLanguageSelector(screen);
            UpdateResolutionSelector(screen);
            UpdateFullscreenSelector(screen);
            UpdateVSyncSelector(screen);
            UpdateFpsSelector(screen);
        }

        private void UpdateLanguageSelector(MainSettings screen)
        {
            if (languageSelector == null || _localeProvider == null)
                return;

            var locales = _localeProvider.GetAvailableLocales();
            if (locales.Length == 0)
                return;

            int currentIndex = 0;
            // Используем LanguageCode из настроек, если он есть
            string currentCode = screen?.LanguageCode;
            
            // Если LanguageCode пустой или не найден, используем текущий язык из Unity Localization Settings
            if (string.IsNullOrEmpty(currentCode))
            {
                currentCode = _localeProvider.GetCurrentLocaleCode();
            }
            
            if (!string.IsNullOrEmpty(currentCode))
            {
                currentIndex = _localeProvider.FindLocaleIndex(currentCode);
            }

            // Если всё ещё не найдено, используем первый элемент
            if (currentIndex < 0)
            {
                currentIndex = 0;
            }

            // Преобразуем в формат для binder
            var items = new (string displayName, string payload)[locales.Length];
            for (int i = 0; i < locales.Length; i++)
            {
                items[i] = (locales[i].displayName, locales[i].code);
            }

            HorizontalSelectorBinder.Bind(
                languageSelector,
                items,
                currentIndex,
                OnLanguageChangedInternal);
        }

        private void UpdateResolutionSelector(MainSettings screen)
        {
            if (resolutionSelector == null || _resolutionProvider == null)
                return;

            var items = _resolutionProvider.GetResolutionItems();
            if (items.Length == 0)
                return;

            // Находим индекс по screen.Width и screen.Height
            int currentIndex = _resolutionProvider.FindResolutionIndex(screen.Width, screen.Height);
            
            // Если разрешение не найдено в списке, используем текущее разрешение экрана
            if (currentIndex < 0)
            {
                var currentResolution = Screen.currentResolution;
                currentIndex = _resolutionProvider.FindResolutionIndex(currentResolution.width, currentResolution.height);
            }
            
            // Если всё ещё не найдено, используем первый элемент
            if (currentIndex < 0)
            {
                currentIndex = 0;
            }

            HorizontalSelectorBinder.Bind(
                resolutionSelector,
                items,
                currentIndex,
                OnResolutionChangedInternal);
        }

        private void UpdateFullscreenSelector(MainSettings screen)
        {
            if (fullscreenSelector == null)
                return;

            // Создаём элементы для режимов полноэкранности
            var items = new[]
            {
                ("Windowed", "0"),
                ("Fullscreen", "1"),
                ("Fullscreen Window", "2"),
                ("Maximized Window", "3")
            };

            int currentIndex = (int)screen.FullscreenMode;
            
            // Проверяем, что индекс в допустимых пределах
            if (currentIndex < 0 || currentIndex >= items.Length)
            {
                // Если индекс невалидный, используем текущий режим экрана
                currentIndex = Screen.fullScreenMode switch
                {
                    FullScreenMode.Windowed => 0,
                    FullScreenMode.ExclusiveFullScreen => 1,
                    FullScreenMode.FullScreenWindow => 2,
                    FullScreenMode.MaximizedWindow => 3,
                    _ => 0
                };
            }

            HorizontalSelectorBinder.Bind(
                fullscreenSelector,
                items,
                currentIndex,
                OnFullscreenModeChangedInternal);
        }

        private void UpdateVSyncSelector(MainSettings screen)
        {
            if (vsyncSelector == null)
                return;

            var items = new[]
            {
                ("Off", "0"),
                ("On", "1")
            };

            int currentIndex = screen.VSyncEnabled ? 1 : 0;
            HorizontalSelectorBinder.Bind(
                vsyncSelector,
                items,
                currentIndex,
                OnVSyncChangedInternal);
        }

        private void UpdateFpsSelector(MainSettings screen)
        {
            if (fpsSelector == null)
                return;

            var items = new (string displayName, string payload)[]
            {
                ("15", "15"),
                ("30", "30"),
                ("60", "60"),
                ("75", "75"),
                ("120", "120"),
                ("144", "144"),
                ("Unlimited", "0")
            };

            int targetFps = screen.TargetFramerate;
            int currentIndex = 0;

            // Находим индекс по значению TargetFramerate
            for (int i = 0; i < items.Length; i++)
            {
                if (int.TryParse(items[i].payload, out int fpsValue) && fpsValue == targetFps)
                {
                    currentIndex = i;
                    break;
                }
            }

            // Если значение не найдено (например, нестандартное), используем Unlimited (0)
            if (targetFps != 0 && currentIndex == 0)
            {
                // Проверяем, что это действительно не 15
                if (int.TryParse(items[0].payload, out int firstFps) && firstFps != targetFps)
                {
                    currentIndex = items.Length - 1; // Unlimited
                }
            }

            HorizontalSelectorBinder.Bind(
                fpsSelector,
                items,
                currentIndex,
                OnFpsChangedInternal);
        }
        #endregion

        #region Event Handlers
        private void OnSettingsChanged(SettingsChanged evt)
        {
            if (evt.Data?.Main == null)
                return;

            _currentScreen = evt.Data.Main.Clone();
            UpdateUI(_currentScreen);
        }
        
        private void OnLanguageChangedInternal(int index, string payload)
        {
            if (IsUpdatingUi || _currentScreen == null)
                return;
            
            string localeCode = payload;
            if (string.IsNullOrEmpty(localeCode))
            {
                GameLogger.Warning(this.name, "LanguageChanged: payload is empty");
                return;
            }

            PublishLanguageChanged(localeCode);
        }

        private void OnResolutionChangedInternal(int index, string payload)
        {
            if (IsUpdatingUi || _currentScreen == null || _resolutionProvider == null)
                return;

            var resolution = _resolutionProvider.GetResolution(index);
            if (!resolution.HasValue)
            {
                GameLogger.Warning(this.name, $"ResolutionChanged: invalid index {index}");
                return;
            }

            var newScreen = _currentScreen.Clone();
            newScreen.Width = resolution.Value.width;
            newScreen.Height = resolution.Value.height;

            PublishScreenSettingsChanged(newScreen);
        }

        private void OnFullscreenModeChangedInternal(int index, string payload)
        {
            if (IsUpdatingUi || _currentScreen == null)
                return;

            if (!int.TryParse(payload, out int modeValue) || modeValue < 0 || modeValue > 3)
            {
                GameLogger.Warning(this.name, $"FullscreenModeChanged: invalid payload {payload}");
                return;
            }

            var newScreen = _currentScreen.Clone();
            newScreen.FullscreenMode = (FullScreenMode)modeValue;

            PublishScreenSettingsChanged(newScreen);
        }

        private void OnVSyncChangedInternal(int index, string payload)
        {
            if (IsUpdatingUi || _currentScreen == null)
                return;

            if (!int.TryParse(payload, out int value))
            {
                GameLogger.Warning(this.name, $"VSyncChanged: invalid payload {payload}");
                return;
            }

            var newScreen = _currentScreen.Clone();
            newScreen.VSyncEnabled = value > 0;

            PublishScreenSettingsChanged(newScreen);
        }

        private void OnFpsChangedInternal(int index, string payload)
        {
            if (IsUpdatingUi || _currentScreen == null)
                return;

            if (!int.TryParse(payload, out int targetFps))
            {
                GameLogger.Warning(this.name, $"FpsChanged: invalid payload {payload}");
                return;
            }

            // Clamp значение (0 = unlimited, или положительное число)
            if (targetFps < 0)
            {
                targetFps = 0;
            }

            var newScreen = _currentScreen.Clone();
            newScreen.TargetFramerate = targetFps;

            PublishScreenSettingsChanged(newScreen);
        }
        #endregion

        #region Publishing Methods
        private void PublishScreenSettingsChanged(MainSettings screen)
        {
            EventController.Instance.Publish(new MainSettingsChanged(screen));
        }

        private void PublishLanguageChanged(string localeCode)
        {
            var newScreen = _currentScreen.Clone();
            newScreen.LanguageCode = localeCode;
            PublishScreenSettingsChanged(newScreen);
        }
        #endregion

        #region IUiUpdateGuardTarget implementation
        public bool IsUpdatingUi => _isUpdatingUI;

        public void BeginUiUpdate()
        {
            _isUpdatingUI = true;
        }

        public void EndUiUpdate()
        {
            _isUpdatingUI = false;
        }
        #endregion

        #region ISettingCategory implementation
        public string CategoryId => "Main";

        public void EnableCategory()
        {
            gameObject.SetActive(true);
        }

        public void DisableCategory()
        {
            gameObject.SetActive(false);
        }
        #endregion
    }
}
