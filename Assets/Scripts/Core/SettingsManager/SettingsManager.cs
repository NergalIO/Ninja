using Ninja.Core.EventDriven;
using Ninja.Core.Settings.Events;
using Ninja.Core.Settings.Models;
using Ninja.Utils;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Ninja.Core.Settings
{
    public sealed class SettingsManager : PersistentSingletone<SettingsManager>
    {
        [Header("URP Pipeline Asset")]
        [SerializeField] private UniversalRenderPipelineAsset pipelineAsset;
        [Header("Logging Settings")]
        [SerializeField] private bool enableLogging = true;
        
        // Private fields
        private ISettingsRepository _repository;
        private ISettingsApplier _applier;
        private SettingsData _currentSettings;
        private bool _isInitialized;
        
        // Subscriber tokens
        private SubscriptionToken _saveToken;
        private SubscriptionToken _applyToken;
        private SubscriptionToken _screenToken;
        private SubscriptionToken _graphicsToken;
        private SubscriptionToken _audioToken;
        private SubscriptionToken _inputBindsToken;

        protected override void OnSingletonInitialize()
        {
            Initialize();
            SubscribeToEvents();
            _isInitialized = true;
            base.OnSingletonInitialize();
        }

        protected override void OnSingletonDestroyed()
        {
            if (_isInitialized)
                UnsubscribeFromEvents();
            base.OnSingletonDestroyed();
        }

        private void Initialize()
        {
            GameLogger.Log(this.name, "Initializing SettingsManager...", enableLogging);
            _repository = new PlayerPrefsSettingsRepository();
            _applier = new UnitySettingsApplier
            {
                PipelineAsset = pipelineAsset
            };

            _currentSettings = _repository.Load();
            EventController.Instance.Publish(new SettingsLoaded(_currentSettings));

            _applier.Apply(_currentSettings);
            GameLogger.Log(this.name, "SettingsManager initialized.", enableLogging);
        }
        
        private void SubscribeToEvents()
        {
            if (!EventController.HasInstance)
            {
                EventController.WaitInitialized(SubscribeToEvents);
                return;
            }
            _saveToken = EventController.Instance.Subscribe<SaveSettingsRequested>(OnSaveSettingsRequest);
            _applyToken = EventController.Instance.Subscribe<ApplySettingsRequested>(OnApplySettingsRequest);
            _screenToken = EventController.Instance.Subscribe<MainSettingsChanged>(OnMainSettingsChanged);
            _graphicsToken = EventController.Instance.Subscribe<GraphicsSettingsChanged>(OnGraphicsSettingsChanged);
            _audioToken = EventController.Instance.Subscribe<AudioSettingsChanged>(OnAudioSettingsChanged);
            _inputBindsToken = EventController.Instance.Subscribe<InputBindsSettingsChanged>(OnInputBindsSettingsChanged);
            GameLogger.Log(this.name, "Subscribed to events.");
        }

        private void UnsubscribeFromEvents()
        {
            if (!EventController.HasInstance)
                return;
            EventController.Instance.Unsubscribe(_saveToken);
            EventController.Instance.Unsubscribe(_applyToken);
            EventController.Instance.Unsubscribe(_screenToken);
            EventController.Instance.Unsubscribe(_graphicsToken);
            EventController.Instance.Unsubscribe(_audioToken);
            EventController.Instance.Unsubscribe(_inputBindsToken);
            GameLogger.Log(this.name, "Unsubscribed from events.");
        }

        public SettingsData GetCurrent()
        {
            return _currentSettings.Clone();
        }

        public void OnSaveSettingsRequest(SaveSettingsRequested evt)
        {
            GameLogger.Log(this.name, "Saving current settings...", enableLogging);
            _repository.Save(_currentSettings);
            EventController.Instance.Publish(new SettingsSaved());
        }

        private void OnMainSettingsChanged(MainSettingsChanged evt)
        {
            GameLogger.Log(this.name, "Main settings changed.", enableLogging);
            _currentSettings.Main = evt.Main.Clone();
        }

        private void OnGraphicsSettingsChanged(GraphicsSettingsChanged evt)
        {
            GameLogger.Log(this.name, "Graphics settings changed.", enableLogging);
            _currentSettings.Graphics = evt.Graphics.Clone();
        }

        private void OnAudioSettingsChanged(AudioSettingsChanged evt)
        {
            GameLogger.Log(this.name, "Audio settings changed.", enableLogging);
            _currentSettings.Audio = evt.Audio.Clone();
        }

        private void OnInputBindsSettingsChanged(InputBindsSettingsChanged evt)
        {
            GameLogger.Log(this.name, "Input binds settings changed.", enableLogging);
            _currentSettings.InputBinds = evt.InputBinds.Clone();
        }

        private void OnApplySettingsRequest(ApplySettingsRequested evt)
        {
            GameLogger.Log(this.name, "Applying current settings...", enableLogging);
            EventController.Instance.Publish(new SettingsChanged(_currentSettings.Clone()));
            _applier.Apply(_currentSettings);
        }
    }
}