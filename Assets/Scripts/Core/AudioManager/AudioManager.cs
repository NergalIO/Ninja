using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Ninja.Core.Audio.Catalog;
using Ninja.Core.Audio.Events;
using Ninja.Core.Audio.Models;
using Ninja.Core.Audio.Runtime;
using Ninja.Core.Audio.Utils;
using Ninja.Core.EventDriven;
using Ninja.Core.Settings;
using Ninja.Core.Settings.Events;
using Ninja.Core.Settings.Models;
using Ninja.Utils;
using UnityEngine;
using UnityEngine.Audio;

namespace Ninja.Core.Audio
{
    /// <summary>
    /// Менеджер аудио системы. Singleton, управляет воспроизведением, пулом источников, ducking и интеграцией с настройками.
    /// </summary>
    public sealed class AudioManager : PersistentSingletone<AudioManager>
    {
        [Header("Audio Catalog")]
        [SerializeField] private AudioCatalog audioCatalog;
        public AudioCatalog AudioCatalog
        {
            get => audioCatalog;
            set => audioCatalog = value;
        }

        [Header("Audio Mixer")]
        [SerializeField] private AudioMixer audioMixer;
        public AudioMixer AudioMixer
        {
            get => audioMixer;
            set => audioMixer = value;
        }

        [Header("Pool Settings")]
        [SerializeField] private int poolPrewarmCount = 16;
        [SerializeField] private int poolMaxSize = 32;

        [Header("Ducking Settings")]
        [SerializeField] private bool enableDucking = true;
        [SerializeField] private bool ambienceUsesMusicVolume = true;
        [SerializeField] private DuckingProfile[] duckingProfiles = new DuckingProfile[]
        {
            new DuckingProfile
            {
                TriggerBus = AudioBus.Ui,
                AffectedBuses = new[] { AudioBus.Music, AudioBus.Ambience },
                DuckToLinear = 0.35f,
                AttackSeconds = 0.03f,
                ReleaseSeconds = 0.35f,
                HoldWhileAnyActive = true,
                MinHoldSeconds = 0.05f
            },
            new DuckingProfile
            {
                TriggerBus = AudioBus.Sfx,
                AffectedBuses = new[] { AudioBus.Music },
                DuckToLinear = 0.55f,
                AttackSeconds = 0.03f,
                ReleaseSeconds = 0.25f,
                HoldWhileAnyActive = true,
                MinHoldSeconds = 0.05f
            }
        };

        [Header("Logging Settings")]
        [SerializeField] private bool enableLogging = false;

        // Runtime components
        private AudioSourcePool _pool;
        private DuckingController _duckingController;
        private Transform _poolParent;
        private Transform _followDriversParent;

        // Active voices tracking
        private readonly Dictionary<AudioId, List<ActiveVoice>> _activeVoicesById = new();
        private readonly List<ActiveVoice> _allActiveVoices = new();

        // Bus volumes from settings (0..1)
        private readonly Dictionary<AudioBus, float> _busVolumes = new();

        // Event subscriptions
        private SubscriptionToken _playToken;
        private SubscriptionToken _stopToken;
        private SubscriptionToken _stopBusToken;
        private SubscriptionToken _stopAllToken;
        private SubscriptionToken _busVolumeToken;
        private SubscriptionToken _settingsChangedToken;
        private SubscriptionToken _settingsLoadedToken;
        private SubscriptionToken _audioSettingsChangedToken;

        // Sanity check coroutine
        private Coroutine _sanityCheckCoroutine;

        protected override void OnSingletonInitialize()
        {
            base.OnSingletonInitialize();

            if (audioCatalog == null)
            {
                GameLogger.Error(this.name, "AudioCatalog is not assigned!", enableLogging);
                return;
            }

            InitializePool();
            InitializeDucking();
            InitializeBusVolumes();
            SubscribeToEvents();
            StartSanityCheck();

            GameLogger.Log(this.name, "AudioManager initialized", enableLogging);
        }

        protected override void OnSingletonDestroyed()
        {
            StopSanityCheck();
            UnsubscribeFromEvents();
            StopAllVoices();
            _pool?.Clear();
            base.OnSingletonDestroyed();
        }

        private void InitializePool()
        {
            _poolParent = new GameObject("AudioSourcePool").transform;
            _poolParent.SetParent(transform);
            _pool = new AudioSourcePool(_poolParent, poolPrewarmCount, poolMaxSize, enableLogging);

            _followDriversParent = new GameObject("FollowDrivers").transform;
            _followDriversParent.SetParent(transform);
        }

        private void InitializeDucking()
        {
            if (enableDucking && audioMixer != null)
            {
                // Проверяем, есть ли хотя бы один параметр ducking в микшере
                // Если параметров нет, отключаем ducking, чтобы не спамить в консоль
                bool hasDuckParameters = CheckDuckParametersExist();
                
                if (hasDuckParameters)
                {
                    _duckingController = new DuckingController(
                        audioMixer,
                        duckingProfiles,
                        this,
                        enableLogging
                    );
                }
                else
                {
                    GameLogger.Log(this.name, "Ducking parameters not found in AudioMixer, ducking disabled", enableLogging);
                    enableDucking = false; // Отключаем ducking, чтобы не проверять параметры каждый раз
                }
            }
        }

        private bool CheckDuckParametersExist()
        {
            if (audioMixer == null)
                return false;

            // Проверяем наличие хотя бы одного параметра ducking
            string[] duckParams = { "MusicDuck", "AmbienceDuck" };
            
            foreach (var paramName in duckParams)
            {
                try
                {
                    // Пытаемся получить значение - если параметр существует, это сработает
                    if (audioMixer.GetFloat(paramName, out _))
                    {
                        return true; // Найден хотя бы один параметр
                    }
                }
                catch
                {
                    // Параметр не существует, продолжаем проверку
                }
            }

            return false; // Параметры не найдены
        }

        private void InitializeBusVolumes()
        {
            foreach (AudioBus bus in Enum.GetValues(typeof(AudioBus)))
            {
                _busVolumes[bus] = 1f; // Default full volume
            }
        }

        private void SubscribeToEvents()
        {
            if (!EventController.HasInstance)
            {
                EventController.WaitInitialized(SubscribeToEvents);
                return;
            }

            _playToken = EventController.Instance.Subscribe<AudioPlayRequested>(OnPlayRequested);
            _stopToken = EventController.Instance.Subscribe<AudioStopRequested>(OnStopRequested);
            _stopBusToken = EventController.Instance.Subscribe<AudioStopBusRequested>(OnStopBusRequested);
            _stopAllToken = EventController.Instance.Subscribe<AudioStopAllRequested>(OnStopAllRequested);
            _busVolumeToken = EventController.Instance.Subscribe<AudioBusVolumeChanged>(OnBusVolumeChanged);

            // Settings integration
            if (SettingsManager.HasInstance)
            {
                _settingsChangedToken = EventController.Instance.Subscribe<SettingsChanged>(OnSettingsChanged);
                _settingsLoadedToken = EventController.Instance.Subscribe<SettingsLoaded>(OnSettingsLoaded);
                _audioSettingsChangedToken = EventController.Instance.Subscribe<AudioSettingsChanged>(OnAudioSettingsChanged);
            }
            else
            {
                SettingsManager.WaitInitialized(() =>
                {
                    _settingsChangedToken = EventController.Instance.Subscribe<SettingsChanged>(OnSettingsChanged);
                    _settingsLoadedToken = EventController.Instance.Subscribe<SettingsLoaded>(OnSettingsLoaded);
                    _audioSettingsChangedToken = EventController.Instance.Subscribe<AudioSettingsChanged>(OnAudioSettingsChanged);
                });
            }

            GameLogger.Log(this.name, "Subscribed to events", enableLogging);
        }

        private void UnsubscribeFromEvents()
        {
            if (!EventController.HasInstance)
                return;

            EventController.Instance.Unsubscribe(_playToken);
            EventController.Instance.Unsubscribe(_stopToken);
            EventController.Instance.Unsubscribe(_stopBusToken);
            EventController.Instance.Unsubscribe(_stopAllToken);
            EventController.Instance.Unsubscribe(_busVolumeToken);
            EventController.Instance.Unsubscribe(_settingsChangedToken);
            EventController.Instance.Unsubscribe(_settingsLoadedToken);
            EventController.Instance.Unsubscribe(_audioSettingsChangedToken);
        }

        #region Event Handlers

        private void OnPlayRequested(AudioPlayRequested evt)
        {
            if (evt.Id == AudioId.None)
            {
                GameLogger.Warning(this.name, "Cannot play AudioId.None", enableLogging);
                return;
            }

            GameLogger.Log(this.name, $"Play requested: {evt.Id}, Mode: {evt.Mode}", enableLogging);

            if (!audioCatalog.TryGetRandom(evt.Id, out var entry))
            {
                GameLogger.Warning(this.name, $"Audio entry not found for ID: {evt.Id}", enableLogging);
                return;
            }

            if (entry.Clip == null)
            {
                GameLogger.Warning(this.name, $"Audio clip is null for ID: {evt.Id}", enableLogging);
                return;
            }

            GameLogger.Log(this.name, $"Playing audio: {evt.Id}, Clip: {entry.Clip.name}, Bus: {entry.Bus}", enableLogging);

            var request = new AudioRequest(entry, evt.Mode, evt.Volume, evt.Spatial, evt.Fade);
            Play(request);
        }

        private void OnStopRequested(AudioStopRequested evt)
        {
            Stop(evt.Id, evt.FadeOutSeconds);
        }

        private void OnStopBusRequested(AudioStopBusRequested evt)
        {
            StopBus(evt.Bus, evt.FadeOutSeconds);
        }

        private void OnStopAllRequested(AudioStopAllRequested evt)
        {
            StopAll(evt.FadeOutSeconds);
        }

        private void OnBusVolumeChanged(AudioBusVolumeChanged evt)
        {
            SetBusVolume(evt.Bus, evt.Volume01);
        }

        private void OnSettingsChanged(SettingsChanged evt)
        {
            if (evt.Data?.Audio != null)
            {
                ApplyAudioSettings(evt.Data.Audio);
            }
        }

        private void OnSettingsLoaded(SettingsLoaded evt)
        {
            if (evt.Data?.Audio != null)
            {
                ApplyAudioSettings(evt.Data.Audio);
            }
        }

        private void OnAudioSettingsChanged(AudioSettingsChanged evt)
        {
            if (evt.Audio != null)
            {
                ApplyAudioSettings(evt.Audio);
            }
        }

        #endregion

        #region Play Logic

        private void Play(AudioRequest request)
        {
            if (request.Audio == null || request.Audio.Clip == null)
                return;

            switch (request.Mode)
            {
                case AudioPlayMode.OneShot:
                    PlayOneShot(request);
                    break;
                case AudioPlayMode.Loop:
                    PlayLoop(request);
                    break;
                case AudioPlayMode.Replace:
                    PlayReplace(request);
                    break;
            }
        }

        private void PlayOneShot(AudioRequest request)
        {
            var voice = CreateVoice(request);
            if (voice == null)
                return;

            StartVoice(voice);
        }

        private void PlayLoop(AudioRequest request)
        {
            // Проверяем, не играет ли уже такой loop
            if (_activeVoicesById.TryGetValue(request.Audio.Id, out var existingVoices))
            {
                var existingLoop = existingVoices.FirstOrDefault(v => v.IsLoop && v.IsActive);
                if (existingLoop != null)
                {
                    GameLogger.Log(this.name, $"Loop for {request.Audio.Id} already playing, returning existing", enableLogging);
                    return;
                }
            }

            var voice = CreateVoice(request);
            if (voice == null)
                return;

            voice.IsLoop = true;
            StartVoice(voice);
        }

        private void PlayReplace(AudioRequest request)
        {
            // Останавливаем существующие голоса с таким же ID
            if (_activeVoicesById.TryGetValue(request.Audio.Id, out var existingVoices))
            {
                foreach (var existing in existingVoices.ToList())
                {
                    if (existing.IsActive)
                    {
                        StopVoice(existing, request.Fade.FadeOutSeconds);
                    }
                }
            }

            var voice = CreateVoice(request);
            if (voice == null)
                return;

            StartVoice(voice);
        }

        private ActiveVoice CreateVoice(AudioRequest request)
        {
            var source = _pool.Get();
            if (source == null)
            {
                GameLogger.Warning(this.name, "Failed to get AudioSource from pool", enableLogging);
                return null;
            }

            var voice = new ActiveVoice
            {
                Id = request.Audio.Id,
                Bus = request.Audio.Bus,
                Source = source,
                Fade = request.Fade,
                Spatial = request.Spatial
            };

            // Настройка AudioSource
            source.clip = request.Audio.Clip;
            source.loop = request.Audio.Loop || request.Mode == AudioPlayMode.Loop;
            
            // Применяем громкость запроса (будет перезаписана в StartVoice с учетом громкости шины)
            source.volume = request.Volume;
            source.outputAudioMixerGroup = request.Audio.MixerGroup ?? GetDefaultMixerGroup(request.Audio.Bus);
            
            // Сохраняем исходную громкость запроса в voice для правильного применения
            voice.OriginalVolume = request.Volume;

            // Пространственные настройки
            if (request.Spatial.Is3D)
            {
                source.spatialBlend = request.Spatial.SpatialBlend;
                source.minDistance = request.Spatial.MinDistance;
                source.maxDistance = request.Spatial.MaxDistance;

                if (request.Spatial.HasPosition)
                {
                    if (request.Spatial.FollowTarget != null)
                    {
                        // Создаем FollowTargetDriver
                        var driverGo = new GameObject($"FollowDriver_{request.Audio.Id}");
                        driverGo.transform.SetParent(_followDriversParent);
                        var driver = driverGo.AddComponent<FollowTargetDriver>();
                        driver.Initialize(request.Spatial.FollowTarget, source);
                        voice.FollowDriver = driver;
                    }
                    else
                    {
                        source.transform.position = request.Spatial.Position;
                    }
                }
            }
            else
            {
                source.spatialBlend = 0f;
            }

            return voice;
        }

        private void StartVoice(ActiveVoice voice)
        {
            if (voice.Source == null)
                return;

            // Регистрируем голос
            RegisterVoice(voice);

            // Применяем громкость шины
            ApplyBusVolumeToSource(voice);

            // Проверяем, что громкость не равна 0
            if (voice.Source.volume <= 0f)
            {
                GameLogger.Warning(this.name, $"Voice volume is 0 for {voice.Id}, sound may not be audible", enableLogging);
            }

            // Fade in или прямое воспроизведение
            if (voice.Fade.FadeInSeconds > 0f)
            {
                var fader = voice.Source.gameObject.AddComponent<AudioFader>();
                fader.StartFadeIn(voice.Source, voice.Source.volume, voice.Fade.FadeInSeconds);
                voice.FadeCoroutine = null; // Fader управляет своей корутиной
                
                // Для fade тоже нужно отследить окончание
                if (!voice.Source.loop)
                {
                    StartCoroutine(WaitForClipEnd(voice));
                }
            }
            else
            {
                voice.Source.Play();
                
                // Проверяем, что звук действительно начал играть
                if (!voice.Source.isPlaying)
                {
                    GameLogger.Warning(this.name, $"AudioSource failed to start playing for {voice.Id}", enableLogging);
                }

                // Если не loop, нужно отследить окончание клипа
                if (!voice.Source.loop)
                {
                    StartCoroutine(WaitForClipEnd(voice));
                }
            }
        }

        private IEnumerator WaitForClipEnd(ActiveVoice voice)
        {
            if (voice.Source == null || voice.Source.clip == null)
                yield break;

            // Ждем окончания клипа
            yield return new WaitForSeconds(voice.Source.clip.length);
            
            // Дополнительная проверка - ждем еще немного, чтобы убедиться, что звук закончился
            yield return null;
            
            // Проверяем, что источник все еще существует и звук закончился
            if (voice.Source != null)
            {
                // Если звук еще играет (не должен, но на всякий случай), ждем еще
                while (voice.Source.isPlaying)
                {
                    yield return null;
                }
                
                ReleaseVoice(voice);
            }
        }

        #endregion

        #region Stop Logic

        private void Stop(AudioId id, float fadeOutSeconds)
        {
            if (!_activeVoicesById.TryGetValue(id, out var voices))
                return;

            foreach (var voice in voices.ToList())
            {
                if (voice.IsActive)
                {
                    StopVoice(voice, fadeOutSeconds);
                }
            }
        }

        private void StopBus(AudioBus bus, float fadeOutSeconds)
        {
            foreach (var voice in _allActiveVoices.ToList())
            {
                if (voice.IsActive && voice.Bus == bus)
                {
                    StopVoice(voice, fadeOutSeconds);
                }
            }
        }

        private void StopAll(float fadeOutSeconds)
        {
            foreach (var voice in _allActiveVoices.ToList())
            {
                if (voice.IsActive)
                {
                    StopVoice(voice, fadeOutSeconds);
                }
            }
        }

        private void StopVoice(ActiveVoice voice, float fadeOutSeconds)
        {
            if (voice.Source == null)
                return;

            if (fadeOutSeconds > 0f)
            {
                var fader = voice.Source.gameObject.GetComponent<AudioFader>();
                if (fader == null)
                {
                    fader = voice.Source.gameObject.AddComponent<AudioFader>();
                }

                fader.StartFadeOut(voice.Source, fadeOutSeconds, () => ReleaseVoice(voice));
            }
            else
            {
                voice.Source.Stop();
                ReleaseVoice(voice);
            }
        }

        private void StopAllVoices()
        {
            foreach (var voice in _allActiveVoices.ToList())
            {
                if (voice.Source != null)
                {
                    voice.Source.Stop();
                }
                ReleaseVoice(voice);
            }
        }

        #endregion

        #region Voice Management

        private void RegisterVoice(ActiveVoice voice)
        {
            if (!_activeVoicesById.TryGetValue(voice.Id, out var list))
            {
                list = new List<ActiveVoice>();
                _activeVoicesById[voice.Id] = list;
            }

            list.Add(voice);
            _allActiveVoices.Add(voice);

            // Обновляем ducking
            if (enableDucking && _duckingController != null)
            {
                _duckingController.RecomputeTargets(_allActiveVoices);
            }
        }

        private void UnregisterVoice(ActiveVoice voice)
        {
            if (_activeVoicesById.TryGetValue(voice.Id, out var list))
            {
                list.Remove(voice);
                if (list.Count == 0)
                {
                    _activeVoicesById.Remove(voice.Id);
                }
            }

            _allActiveVoices.Remove(voice);

            // Обновляем ducking
            if (enableDucking && _duckingController != null)
            {
                _duckingController.RecomputeTargets(_allActiveVoices);
            }
        }

        private void ReleaseVoice(ActiveVoice voice)
        {
            UnregisterVoice(voice);

            if (voice.Source != null)
            {
                // Останавливаем fade корутины
                var fader = voice.Source.gameObject.GetComponent<AudioFader>();
                if (fader != null)
                {
                    fader.StopFade();
                    Destroy(fader);
                }

                _pool.Return(voice.Source);
            }

            voice.Release();
        }

        #endregion

        #region Bus Volume Management

        private void SetBusVolume(AudioBus bus, float volume01)
        {
            volume01 = AudioMath.ClampVolume(volume01);
            _busVolumes[bus] = volume01;

            ApplyBusVolumeToMixer(bus, volume01);

            // Обновляем громкость всех активных источников на этой шине
            foreach (var voice in _allActiveVoices)
            {
                if (voice.IsActive && voice.Bus == bus)
                {
                    ApplyBusVolumeToSource(voice);
                }
            }
        }

        private void ApplyBusVolumeToSource(ActiveVoice voice)
        {
            if (voice.Source == null)
                return;

            float busVolume = _busVolumes.TryGetValue(voice.Bus, out var vol) ? vol : 1f;
            // Применяем громкость шины к исходной громкости запроса
            voice.Source.volume = voice.OriginalVolume * busVolume;
            
            GameLogger.Log(this.name, $"Applied bus volume: Bus={voice.Bus}, OriginalVol={voice.OriginalVolume}, BusVol={busVolume}, FinalVol={voice.Source.volume}", enableLogging);
        }

        private void ApplyBusVolumeToMixer(AudioBus bus, float volume01)
        {
            if (audioMixer == null)
                return;

            string paramName = AudioMixerUtils.GetUserVolumeParameterName(bus);
            float db = AudioMixerUtils.LinearToDb01(volume01);
            
            if (!AudioMixerUtils.SetMixerParameter(audioMixer, paramName, db))
            {
                // Параметр не существует в микшере - это нормально, если микшер не настроен
                // Громкость будет применяться напрямую к AudioSource
                GameLogger.Log(this.name, $"AudioMixer parameter '{paramName}' not found. Volume will be applied directly to AudioSource.", enableLogging);
            }
        }

        private void ApplyAudioSettings(Settings.Models.AudioSettings audioSettings)
        {
            if (audioSettings == null)
                return;

            SetBusVolume(AudioBus.Master, audioSettings.Master01);
            SetBusVolume(AudioBus.Music, audioSettings.Music01);
            SetBusVolume(AudioBus.Sfx, audioSettings.Sfx01);
            SetBusVolume(AudioBus.Ui, audioSettings.Ui01);

            // Ambience использует Music или отдельное значение
            if (ambienceUsesMusicVolume)
            {
                SetBusVolume(AudioBus.Ambience, audioSettings.Music01);
            }
            else
            {
                // Если в будущем добавится Ambience01 в AudioSettings
                SetBusVolume(AudioBus.Ambience, 1f);
            }
        }

        #endregion

        #region Helper Methods

        private AudioMixerGroup GetDefaultMixerGroup(AudioBus bus)
        {
            // Можно расширить для назначения групп по умолчанию
            return null;
        }

        private void StartSanityCheck()
        {
            _sanityCheckCoroutine = StartCoroutine(SanityCheckCoroutine());
        }

        private void StopSanityCheck()
        {
            if (_sanityCheckCoroutine != null)
            {
                StopCoroutine(_sanityCheckCoroutine);
                _sanityCheckCoroutine = null;
            }
        }

        private IEnumerator SanityCheckCoroutine()
        {
            while (true)
            {
                yield return new WaitForSeconds(0.1f);

                // Удаляем неактивные голоса
                foreach (var voice in _allActiveVoices.ToList())
                {
                    if (!voice.IsActive && voice.Source != null && !voice.Source.isPlaying)
                    {
                        ReleaseVoice(voice);
                    }
                }
            }
        }

        #endregion
    }
}
