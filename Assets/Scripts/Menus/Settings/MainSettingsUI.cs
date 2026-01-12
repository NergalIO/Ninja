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
        #region Constants
        private const string CATEGORY_ID = "Main";
        
        // Индексы для FullScreenMode
        private const int FULLSCREEN_MODE_WINDOWED_INDEX = 0;
        private const int FULLSCREEN_MODE_EXCLUSIVE_FULLSCREEN_INDEX = 1;
        private const int FULLSCREEN_MODE_FULLSCREEN_WINDOW_INDEX = 2;
        private const int FULLSCREEN_MODE_MAXIMIZED_WINDOW_INDEX = 3;
        private const int FULLSCREEN_MODE_COUNT = 4;
        
        // Индексы для VSync
        private const int VSYNC_OFF_INDEX = 0;
        private const int VSYNC_ON_INDEX = 1;
        
        // Значения FPS
        private const int FPS_UNLIMITED = 0;
        private const int FPS_15 = 15;
        private const int FPS_30 = 30;
        private const int FPS_60 = 60;
        private const int FPS_75 = 75;
        private const int FPS_120 = 120;
        private const int FPS_144 = 144;
        #endregion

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

            var items = new[]
            {
                ("Windowed", FULLSCREEN_MODE_WINDOWED_INDEX.ToString()),
                ("Exclusive FullScreen", FULLSCREEN_MODE_EXCLUSIVE_FULLSCREEN_INDEX.ToString()),
                ("FullScreen Window", FULLSCREEN_MODE_FULLSCREEN_WINDOW_INDEX.ToString()),
                ("Maximized Window", FULLSCREEN_MODE_MAXIMIZED_WINDOW_INDEX.ToString())
            };

            int currentIndex = FullScreenModeToIndex(screen.FullscreenMode);
            
            // Если индекс невалидный, используем текущий режим экрана
            if (currentIndex < 0 || currentIndex >= items.Length)
            {
                currentIndex = FullScreenModeToIndex(Screen.fullScreenMode);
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
                ("Off", VSYNC_OFF_INDEX.ToString()),
                ("On", VSYNC_ON_INDEX.ToString())
            };

            int currentIndex = screen.VSyncEnabled ? VSYNC_ON_INDEX : VSYNC_OFF_INDEX;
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
                ("15", FPS_15.ToString()),
                ("30", FPS_30.ToString()),
                ("60", FPS_60.ToString()),
                ("75", FPS_75.ToString()),
                ("120", FPS_120.ToString()),
                ("144", FPS_144.ToString()),
                ("Unlimited", FPS_UNLIMITED.ToString())
            };

            int currentIndex = FindFpsIndex(screen.TargetFramerate, items);

            HorizontalSelectorBinder.Bind(
                fpsSelector,
                items,
                currentIndex,
                OnFpsChangedInternal);
        }
        #endregion

        #region Conversion Methods
        /// <summary>
        /// Конвертирует FullScreenMode в индекс для UI.
        /// </summary>
        private static int FullScreenModeToIndex(FullScreenMode mode)
        {
            return mode switch
            {
                FullScreenMode.Windowed => FULLSCREEN_MODE_WINDOWED_INDEX,
                FullScreenMode.ExclusiveFullScreen => FULLSCREEN_MODE_EXCLUSIVE_FULLSCREEN_INDEX,
                FullScreenMode.FullScreenWindow => FULLSCREEN_MODE_FULLSCREEN_WINDOW_INDEX,
                FullScreenMode.MaximizedWindow => FULLSCREEN_MODE_MAXIMIZED_WINDOW_INDEX,
                _ => FULLSCREEN_MODE_WINDOWED_INDEX // По умолчанию Windowed
            };
        }

        /// <summary>
        /// Конвертирует индекс UI в FullScreenMode.
        /// </summary>
        private static FullScreenMode IndexToFullScreenMode(int index)
        {
            return index switch
            {
                FULLSCREEN_MODE_WINDOWED_INDEX => FullScreenMode.Windowed,
                FULLSCREEN_MODE_EXCLUSIVE_FULLSCREEN_INDEX => FullScreenMode.ExclusiveFullScreen,
                FULLSCREEN_MODE_FULLSCREEN_WINDOW_INDEX => FullScreenMode.FullScreenWindow,
                FULLSCREEN_MODE_MAXIMIZED_WINDOW_INDEX => FullScreenMode.MaximizedWindow,
                _ => FullScreenMode.Windowed // По умолчанию Windowed
            };
        }

        /// <summary>
        /// Находит индекс FPS в массиве items по значению targetFps.
        /// Если значение не найдено, возвращает индекс Unlimited.
        /// </summary>
        private static int FindFpsIndex(int targetFps, (string displayName, string payload)[] items)
        {
            // Если 0 или отрицательное значение, это Unlimited
            if (targetFps <= 0)
            {
                return items.Length - 1; // Последний элемент - Unlimited
            }

            // Ищем точное совпадение
            for (int i = 0; i < items.Length; i++)
            {
                if (int.TryParse(items[i].payload, out int fpsValue) && fpsValue == targetFps)
                {
                    return i;
                }
            }

            // Если не найдено, возвращаем Unlimited
            return items.Length - 1;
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
            
            if (string.IsNullOrEmpty(payload))
            {
                GameLogger.Warning(this.name, "LanguageChanged: payload is empty");
                return;
            }

            PublishLanguageChanged(payload);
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

            if (!int.TryParse(payload, out int modeIndex) || 
                modeIndex < 0 || modeIndex >= FULLSCREEN_MODE_COUNT)
            {
                GameLogger.Warning(this.name, $"FullscreenModeChanged: invalid payload '{payload}'");
                return;
            }

            var newScreen = _currentScreen.Clone();
            newScreen.FullscreenMode = IndexToFullScreenMode(modeIndex);
            PublishScreenSettingsChanged(newScreen);
        }

        private void OnVSyncChangedInternal(int index, string payload)
        {
            if (IsUpdatingUi || _currentScreen == null)
                return;

            if (!int.TryParse(payload, out int value))
            {
                GameLogger.Warning(this.name, $"VSyncChanged: invalid payload '{payload}'");
                return;
            }

            var newScreen = _currentScreen.Clone();
            newScreen.VSyncEnabled = value == VSYNC_ON_INDEX;
            PublishScreenSettingsChanged(newScreen);
        }

        private void OnFpsChangedInternal(int index, string payload)
        {
            if (IsUpdatingUi || _currentScreen == null)
                return;

            if (!int.TryParse(payload, out int targetFps))
            {
                GameLogger.Warning(this.name, $"FpsChanged: invalid payload '{payload}'");
                return;
            }

            // Clamp значение (0 = unlimited, или положительное число)
            if (targetFps < 0)
            {
                targetFps = FPS_UNLIMITED;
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
        public string CategoryId => CATEGORY_ID;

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
