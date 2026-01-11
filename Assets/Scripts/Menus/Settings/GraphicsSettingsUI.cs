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
    /// UI-компонент для управления настройками графики (качество теней и сглаживание).
    /// </summary>
    public class GraphicsSettingsUI : MonoBehaviour, IUiUpdateGuardTarget, ISettingCategory
    {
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
                ("Disabled", "0"),
                ("Hard Shadows", "1"),
                ("Soft Shadows", "2")
            };

            int currentIndex = graphics.ShadowQuality switch
            {
                Universal.ShadowQuality.Disabled => 0,
                Universal.ShadowQuality.HardShadows => 1,
                Universal.ShadowQuality.SoftShadows => 2,
                _ => 2
            };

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
                ("Pipeline Settings", "0"),
                ("Low", "1"),
                ("Medium", "2"),
                ("High", "3")
            };

            int currentIndex = graphics.SoftShadowQuality switch
            {
                Universal.SoftShadowQuality.UsePipelineSettings => 0,
                Universal.SoftShadowQuality.Low => 1,
                Universal.SoftShadowQuality.Medium => 2,
                Universal.SoftShadowQuality.High => 3,
                _ => 2
            };

            HorizontalSelectorBinder.Bind(
                softShadowQualitySelector,
                items,
                currentIndex,
                OnSoftShadowQualityChangedInternal);
        }
        #endregion

        #region UI Event Handlers
        private void OnShadowQualityChangedInternal(int index, string payload)
        {
            if (IsUpdatingUi || _currentGraphics == null)
                return;

            if (!int.TryParse(payload, out int value))
            {
                GameLogger.Warning(this.name, $"ShadowQualityChanged: invalid payload {payload}");
                return;
            }

            Universal.ShadowQuality shadowQuality = value switch
            {
                0 => Universal.ShadowQuality.Disabled,
                1 => Universal.ShadowQuality.HardShadows,
                2 => Universal.ShadowQuality.SoftShadows,
                _ => Universal.ShadowQuality.SoftShadows
            };

            var newGraphics = _currentGraphics.Clone();
            newGraphics.ShadowQuality = shadowQuality;

            PublishGraphicsSettingsChanged(newGraphics);
        }

        private void OnSoftShadowQualityChangedInternal(int index, string payload)
        {
            if (IsUpdatingUi || _currentGraphics == null)
                return;

            if (!int.TryParse(payload, out int value))
            {
                GameLogger.Warning(this.name, $"SoftShadowQualityChanged: invalid payload {payload}");
                return;
            }

            Universal.SoftShadowQuality softShadowQuality = value switch
            {
                0 => Universal.SoftShadowQuality.UsePipelineSettings,
                1 => Universal.SoftShadowQuality.Low,
                2 => Universal.SoftShadowQuality.Medium,
                3 => Universal.SoftShadowQuality.High,
                _ => Universal.SoftShadowQuality.Medium
            };

            var newGraphics = _currentGraphics.Clone();
            newGraphics.SoftShadowQuality = softShadowQuality;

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
        public string CategoryId => "Graphics";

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
