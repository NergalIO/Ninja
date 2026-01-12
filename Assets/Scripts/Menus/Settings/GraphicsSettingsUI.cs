using Ninja.Core.EventDriven;
using Ninja.Core.Settings.Events;
using Ninja.Core.Settings.Models;
using Ninja.Core.UI.Extra.HorizontalSelector;
using Ninja.Menus.Settings.Helpers;
using Ninja.Menus.Settings.Settings;
using Ninja.Utils;
using UnityEngine;
using Universal = UnityEngine.Rendering.Universal;

namespace Ninja.Menus.Settings
{
    /// <summary>
    /// UI-компонент для управления настройками графики (качество 2D теней и разрешение текстур света).
    /// </summary>
    public class GraphicsSettingsUI : MonoBehaviour, IUiUpdateGuardTarget, ISettingCategory
    {
        #region Constants
        private const string CATEGORY_ID = "Graphics";
        
        // Индексы для Shadow Quality: Low (1 текстура), Medium (2 текстуры), High (4 текстуры)
        private const int SHADOW_QUALITY_LOW_INDEX = 0;
        private const int SHADOW_QUALITY_MEDIUM_INDEX = 1;
        private const int SHADOW_QUALITY_HIGH_INDEX = 2;
        
        // Индексы для Soft Shadow Quality: Low (25%), Medium (50%), High (100%)
        private const int SOFT_SHADOW_QUALITY_LOW_INDEX = 0;
        private const int SOFT_SHADOW_QUALITY_MEDIUM_INDEX = 1;
        private const int SOFT_SHADOW_QUALITY_HIGH_INDEX = 2;
        #endregion

        #region Serialized Fields
        [Header("UI Controls")]
        [SerializeField] private HorizontalSelector shadowQualitySelector;
        [SerializeField] private HorizontalSelector softShadowQualitySelector;
        #endregion

        #region Private Fields
        private SubscriptionToken? _settingsChangedToken;
        private bool _isSubscribed;
        private bool _isUpdatingUI;
        private GraphicsSettings _currentGraphics;
        #endregion

        #region Unity Methods
        private void OnEnable()
        {
            SubscribeToEvents();
        }

        private void OnDisable()
        {
            UnsubscribeFromEvents();
        }
        #endregion

        #region Event Subscription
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

        #region Event Handlers
        private void OnSettingsChanged(SettingsChanged evt)
        {
            if (evt.Data?.Graphics == null)
                return;

            _currentGraphics = evt.Data.Graphics.Clone();
            UpdateUI(_currentGraphics);
        }
        #endregion

        #region UI Update Methods
        private void UpdateUI(GraphicsSettings graphics)
        {
            using var _ = new UiUpdateGuard(this);

            UpdateShadowQualitySelector(graphics);
            UpdateSoftShadowQualitySelector(graphics);
        }

        private void UpdateShadowQualitySelector(GraphicsSettings graphics)
        {
            if (shadowQualitySelector == null)
                return;

            var items = new[]
            {
                ("Low (1 Texture)", SHADOW_QUALITY_LOW_INDEX.ToString()),
                ("Medium (2 Textures)", SHADOW_QUALITY_MEDIUM_INDEX.ToString()),
                ("High (4 Textures)", SHADOW_QUALITY_HIGH_INDEX.ToString())
            };

            int currentIndex = ShadowQualityToIndex(graphics.ShadowQuality);

            HorizontalSelectorBinder.Bind(
                shadowQualitySelector,
                items,
                currentIndex,
                OnShadowQualityChangedInternal);
        }

        private void UpdateSoftShadowQualitySelector(GraphicsSettings graphics)
        {
            if (softShadowQualitySelector == null)
                return;

            var items = new[]
            {
                ("Low (25%)", SOFT_SHADOW_QUALITY_LOW_INDEX.ToString()),
                ("Medium (50%)", SOFT_SHADOW_QUALITY_MEDIUM_INDEX.ToString()),
                ("High (100%)", SOFT_SHADOW_QUALITY_HIGH_INDEX.ToString())
            };

            int currentIndex = SoftShadowQualityToIndex(graphics.SoftShadowQuality);

            HorizontalSelectorBinder.Bind(
                softShadowQualitySelector,
                items,
                currentIndex,
                OnSoftShadowQualityChangedInternal);
        }
        #endregion

        #region Conversion Methods
        /// <summary>
        /// Конвертирует ShadowQuality в индекс для UI.
        /// </summary>
        private static int ShadowQualityToIndex(Universal.ShadowQuality quality)
        {
            return quality switch
            {
                Universal.ShadowQuality.Disabled => SHADOW_QUALITY_LOW_INDEX,      // Low - 1 текстура
                Universal.ShadowQuality.HardShadows => SHADOW_QUALITY_MEDIUM_INDEX, // Medium - 2 текстуры
                Universal.ShadowQuality.SoftShadows => SHADOW_QUALITY_HIGH_INDEX,   // High - 4 текстуры
                _ => SHADOW_QUALITY_HIGH_INDEX // По умолчанию High
            };
        }

        /// <summary>
        /// Конвертирует индекс UI в ShadowQuality.
        /// </summary>
        private static Universal.ShadowQuality IndexToShadowQuality(int index)
        {
            return index switch
            {
                SHADOW_QUALITY_LOW_INDEX => Universal.ShadowQuality.Disabled,      // Low - 1 текстура
                SHADOW_QUALITY_MEDIUM_INDEX => Universal.ShadowQuality.HardShadows, // Medium - 2 текстуры
                SHADOW_QUALITY_HIGH_INDEX => Universal.ShadowQuality.SoftShadows,   // High - 4 текстуры
                _ => Universal.ShadowQuality.SoftShadows // По умолчанию High
            };
        }

        /// <summary>
        /// Конвертирует SoftShadowQuality в индекс для UI.
        /// </summary>
        private static int SoftShadowQualityToIndex(Universal.SoftShadowQuality quality)
        {
            return quality switch
            {
                Universal.SoftShadowQuality.Low => SOFT_SHADOW_QUALITY_LOW_INDEX,      // Low - 25%
                Universal.SoftShadowQuality.Medium => SOFT_SHADOW_QUALITY_MEDIUM_INDEX, // Medium - 50%
                Universal.SoftShadowQuality.High => SOFT_SHADOW_QUALITY_HIGH_INDEX,     // High - 100%
                _ => SOFT_SHADOW_QUALITY_HIGH_INDEX // По умолчанию High
            };
        }

        /// <summary>
        /// Конвертирует индекс UI в SoftShadowQuality.
        /// </summary>
        private static Universal.SoftShadowQuality IndexToSoftShadowQuality(int index)
        {
            return index switch
            {
                SOFT_SHADOW_QUALITY_LOW_INDEX => Universal.SoftShadowQuality.Low,      // Low - 25%
                SOFT_SHADOW_QUALITY_MEDIUM_INDEX => Universal.SoftShadowQuality.Medium, // Medium - 50%
                SOFT_SHADOW_QUALITY_HIGH_INDEX => Universal.SoftShadowQuality.High,     // High - 100%
                _ => Universal.SoftShadowQuality.High // По умолчанию High
            };
        }
        #endregion

        #region UI Event Handlers
        private void OnShadowQualityChangedInternal(int index, string payload)
        {
            if (IsUpdatingUi || _currentGraphics == null)
                return;

            if (!int.TryParse(payload, out int payloadIndex))
            {
                GameLogger.Warning(this.name, $"ShadowQualityChanged: invalid payload '{payload}'");
                return;
            }

            var newGraphics = _currentGraphics.Clone();
            newGraphics.ShadowQuality = IndexToShadowQuality(payloadIndex);
            PublishGraphicsSettingsChanged(newGraphics);
        }

        private void OnSoftShadowQualityChangedInternal(int index, string payload)
        {
            if (IsUpdatingUi || _currentGraphics == null)
                return;

            if (!int.TryParse(payload, out int payloadIndex))
            {
                GameLogger.Warning(this.name, $"SoftShadowQualityChanged: invalid payload '{payload}'");
                return;
            }

            var newGraphics = _currentGraphics.Clone();
            newGraphics.SoftShadowQuality = IndexToSoftShadowQuality(payloadIndex);
            PublishGraphicsSettingsChanged(newGraphics);
        }
        #endregion

        #region Publishing Methods
        private void PublishGraphicsSettingsChanged(GraphicsSettings graphics)
        {
            GameLogger.Log(this.name, $"Publishing GraphicsSettingsChanged: ShadowQuality={graphics.ShadowQuality}, SoftShadowQuality={graphics.SoftShadowQuality}");
            EventController.Instance.Publish(new GraphicsSettingsChanged(graphics));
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
