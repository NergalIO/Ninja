using Ninja.Core.EventDriven;
using Ninja.Core.Settings;
using Ninja.Core.Settings.Events;
using Ninja.Menus.Settings.Helpers;
using Ninja.Menus.Settings.Settings;
using Ninja.Utils;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using AudioSettingsModel = Ninja.Core.Settings.Models.AudioSettings;

namespace Ninja.Menus.Settings
{
    /// <summary>
    /// UI-компонент для управления настройками аудио.
    /// </summary>
    public class AudioSettingsUI : MonoBehaviour, IUiUpdateGuardTarget, ISettingCategory
    {
        #region Types
        private enum AudioChannel
        {
            Master,
            Music,
            Sfx,
            Ui
        }
        #endregion

        #region Serialized Fields
        [Header("UI Controls")]
        [SerializeField] private Slider masterVolumeSlider;
        [SerializeField] private TMP_Text masterVolumeText;
        [SerializeField] private Slider musicVolumeSlider;
        [SerializeField] private TMP_Text musicVolumeText;
        [SerializeField] private Slider sfxVolumeSlider;
        [SerializeField] private TMP_Text sfxVolumeText;
        [SerializeField] private Slider uiVolumeSlider;
        [SerializeField] private TMP_Text uiVolumeText;
        #endregion

        #region Private Fields
        private SubscriptionToken? _settingsChangedToken;
        private SubscriptionToken? _settingsLoadedToken;
        private bool _isSubscribed;
        private bool _isUpdatingUI;
        private AudioSettingsModel _currentAudio;
        #endregion

        #region Unity Methods
        private void OnEnable()
        {
            ValidateSliders();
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
            _settingsLoadedToken = EventController.Instance.Subscribe<SettingsLoaded>(OnSettingsLoaded);
            _isSubscribed = true;

            LoadCurrentSettings();
        }

        private void UnsubscribeFromEvents()
        {
            if (!_isSubscribed)
                return;

            if (!EventController.HasInstance)
            {
                _settingsChangedToken = null;
                _settingsLoadedToken = null;
                _isSubscribed = false;
                return;
            }

            if (_settingsChangedToken.HasValue)
            {
                EventController.Instance.Unsubscribe(_settingsChangedToken.Value);
                _settingsChangedToken = null;
            }

            if (_settingsLoadedToken.HasValue)
            {
                EventController.Instance.Unsubscribe(_settingsLoadedToken.Value);
                _settingsLoadedToken = null;
            }

            _isSubscribed = false;
        }

        private void LoadCurrentSettings()
        {
            if (!SettingsManager.HasInstance || !SettingsManager.IsInitialized)
            {
                SettingsManager.WaitInitialized(LoadCurrentSettings);
                return;
            }

            var settingsData = SettingsManager.Instance.GetCurrent();
            if (settingsData?.Audio != null)
            {
                _currentAudio = settingsData.Audio.Clone();
                UpdateUI(_currentAudio);
            }
            else
            {
                _currentAudio = new AudioSettingsModel();
                UpdateUI(_currentAudio);
            }
        }
        #endregion

        #region Event Handlers
        private void OnSettingsChanged(SettingsChanged evt)
        {
            if (evt.Data?.Audio == null)
                return;

            var newAudio = evt.Data.Audio.Clone();

            if (_currentAudio != null && AreAudioSettingsEqual(_currentAudio, newAudio))
                return;

            _currentAudio = newAudio;
            UpdateUI(_currentAudio);
        }

        private void OnSettingsLoaded(SettingsLoaded evt)
        {
            if (evt.Data?.Audio == null)
                return;

            _currentAudio = evt.Data.Audio.Clone();
            UpdateUI(_currentAudio);
        }

        private bool AreAudioSettingsEqual(AudioSettingsModel a, AudioSettingsModel b)
        {
            if (a == null || b == null)
                return false;

            foreach (AudioChannel channel in System.Enum.GetValues(typeof(AudioChannel)))
            {
                if (!Mathf.Approximately(GetModelValue(a, channel), GetModelValue(b, channel)))
                    return false;
            }

            return true;
        }
        #endregion

        #region UI Update Methods
        private void UpdateUI(AudioSettingsModel audio)
        {
            if (audio == null)
                return;

            using var _ = new UiUpdateGuard(this);

            foreach (AudioChannel channel in System.Enum.GetValues(typeof(AudioChannel)))
            {
                ApplyChannelToUI(channel, GetModelValue(audio, channel));
            }
        }

        private void ApplyChannelToUI(AudioChannel channel, float value)
        {
            var slider = GetSlider(channel);
            if (slider != null && !Mathf.Approximately(slider.value, value))
            {
                slider.value = value;
            }

            var text = GetText(channel);
            if (text != null)
            {
                text.text = ToPercentText(value);
            }
        }
        #endregion

        #region UI Event Handlers
        public void OnMasterVolumeChanged(float _) => OnSliderChanged(AudioChannel.Master);
        public void OnMusicVolumeChanged(float _) => OnSliderChanged(AudioChannel.Music);
        public void OnSfxVolumeChanged(float _) => OnSliderChanged(AudioChannel.Sfx);
        public void OnUiVolumeChanged(float _) => OnSliderChanged(AudioChannel.Ui);

        private void OnSliderChanged(AudioChannel channel)
        {
            if (IsUpdatingUi)
                return;

            EnsureCurrentAudio();

            var slider = GetSlider(channel);
            if (slider == null)
                return;

            var clampedValue = Mathf.Clamp01(slider.value);
            var currentValue = GetModelValue(_currentAudio, channel);

            if (Mathf.Approximately(currentValue, clampedValue))
                return;

            var newAudio = _currentAudio.Clone();
            SetModelValue(newAudio, channel, clampedValue);

            var text = GetText(channel);
            if (text != null)
            {
                text.text = ToPercentText(clampedValue);
            }

            _currentAudio = newAudio;
            PublishAudioSettingsChanged(newAudio);
        }

        private void EnsureCurrentAudio()
        {
            if (_currentAudio != null)
                return;

            if (SettingsManager.HasInstance && SettingsManager.IsInitialized)
            {
                var settingsData = SettingsManager.Instance.GetCurrent();
                _currentAudio = settingsData?.Audio?.Clone() ?? new AudioSettingsModel();
            }
            else
            {
                _currentAudio = new AudioSettingsModel();
            }
        }
        #endregion

        #region Helper Methods
        private Slider GetSlider(AudioChannel channel)
        {
            return channel switch
            {
                AudioChannel.Master => masterVolumeSlider,
                AudioChannel.Music => musicVolumeSlider,
                AudioChannel.Sfx => sfxVolumeSlider,
                AudioChannel.Ui => uiVolumeSlider,
                _ => null
            };
        }

        private TMP_Text GetText(AudioChannel channel)
        {
            return channel switch
            {
                AudioChannel.Master => masterVolumeText,
                AudioChannel.Music => musicVolumeText,
                AudioChannel.Sfx => sfxVolumeText,
                AudioChannel.Ui => uiVolumeText,
                _ => null
            };
        }

        private float GetModelValue(AudioSettingsModel model, AudioChannel channel)
        {
            if (model == null)
                return 0f;

            return channel switch
            {
                AudioChannel.Master => model.Master01,
                AudioChannel.Music => model.Music01,
                AudioChannel.Sfx => model.Sfx01,
                AudioChannel.Ui => model.Ui01,
                _ => 0f
            };
        }

        private void SetModelValue(AudioSettingsModel model, AudioChannel channel, float value)
        {
            if (model == null)
                return;

            switch (channel)
            {
                case AudioChannel.Master:
                    model.Master01 = value;
                    break;
                case AudioChannel.Music:
                    model.Music01 = value;
                    break;
                case AudioChannel.Sfx:
                    model.Sfx01 = value;
                    break;
                case AudioChannel.Ui:
                    model.Ui01 = value;
                    break;
            }
        }

        private static string ToPercentText(float value)
        {
            return $"{Mathf.RoundToInt(value * 100)}%";
        }

        private void ValidateSliders()
        {
            var sliders = new[] { masterVolumeSlider, musicVolumeSlider, sfxVolumeSlider, uiVolumeSlider };
            bool hasInvalidSlider = false;

            foreach (var slider in sliders)
            {
                if (slider != null && (!Mathf.Approximately(slider.minValue, 0f) || !Mathf.Approximately(slider.maxValue, 1f)))
                {
                    slider.minValue = 0f;
                    slider.maxValue = 1f;
                    hasInvalidSlider = true;
                }
            }

            if (hasInvalidSlider)
            {
                GameLogger.Warning(this.name, "Some sliders had invalid min/max values. They have been set to 0/1.");
            }
        }
        #endregion

        #region Publishing Methods
        private void PublishAudioSettingsChanged(AudioSettingsModel audio)
        {
            EventController.Instance.Publish(new AudioSettingsChanged(audio));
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
        public string CategoryId => "Audio";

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
