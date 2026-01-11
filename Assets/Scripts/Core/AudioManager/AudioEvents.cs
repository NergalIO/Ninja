using Ninja.Core.Audio.Catalog;
using Ninja.Core.Audio.Models;
using Ninja.Core.EventDriven;

namespace Ninja.Core.Audio.Events
{
    /// <summary>
    /// Запрос на воспроизведение аудио (внутренний).
    /// </summary>
    public readonly struct AudioRequest
    {
        public readonly AudioEntry Audio;
        public readonly AudioPlayMode Mode;
        public readonly float Volume;
        public readonly AudioSpatialSettings Spatial;
        public readonly AudioFade Fade;

        public AudioRequest(
            AudioEntry audio,
            AudioPlayMode mode,
            float volume,
            AudioSpatialSettings spatial,
            AudioFade fade
        )
        {
            Audio = audio;
            Mode = mode;
            Volume = volume;
            Spatial = spatial;
            Fade = fade;
        }
    }

    /// <summary>
    /// Событие запроса воспроизведения аудио по AudioId.
    /// </summary>
    public readonly struct AudioPlayRequested : IEvent
    {
        public readonly AudioId Id;
        public readonly AudioPlayMode Mode;
        public readonly float Volume;
        public readonly AudioSpatialSettings Spatial;
        public readonly AudioFade Fade;

        public AudioPlayRequested(
            AudioId id,
            AudioPlayMode mode = AudioPlayMode.OneShot,
            float volume = 1f,
            AudioSpatialSettings spatial = default,
            AudioFade fade = default)
        {
            Id = id;
            Mode = mode;
            Volume = volume;
            Spatial = spatial;
            Fade = fade;
        }
    }

    /// <summary>
    /// Событие запроса остановки аудио по AudioId.
    /// </summary>
    public readonly struct AudioStopRequested : IEvent
    {
        public readonly AudioId Id;
        public readonly float FadeOutSeconds;

        public AudioStopRequested(AudioId id, float fadeOutSeconds = 0f)
        {
            Id = id;
            FadeOutSeconds = fadeOutSeconds;
        }
    }

    /// <summary>
    /// Событие запроса остановки всех звуков на шине.
    /// </summary>
    public readonly struct AudioStopBusRequested : IEvent
    {
        public readonly AudioBus Bus;
        public readonly float FadeOutSeconds;

        public AudioStopBusRequested(AudioBus bus, float fadeOutSeconds = 0f)
        {
            Bus = bus;
            FadeOutSeconds = fadeOutSeconds;
        }
    }

    /// <summary>
    /// Событие запроса остановки всех звуков.
    /// </summary>
    public readonly struct AudioStopAllRequested : IEvent
    {
        public readonly float FadeOutSeconds;

        public AudioStopAllRequested(float fadeOutSeconds = 0f)
        {
            FadeOutSeconds = fadeOutSeconds;
        }
    }

    /// <summary>
    /// Событие изменения громкости шины (для живого обновления).
    /// </summary>
    public readonly struct AudioBusVolumeChanged : IEvent
    {
        public readonly AudioBus Bus;
        public readonly float Volume01; // 0..1

        public AudioBusVolumeChanged(AudioBus bus, float volume01)
        {
            Bus = bus;
            Volume01 = volume01;
        }
    }
}