using System;
using Ninja.Core.Audio.Events;
using Ninja.Core.Audio.Models;
using Ninja.Core.EventDriven;

namespace Ninja.Core.Audio
{
    /// <summary>
    /// Публичный фасад для воспроизведения аудио через события (DIP).
    /// </summary>
    public static class AudioFacade
    {
        /// <summary>
        /// Воспроизвести звук по AudioId.
        /// </summary>
        public static void Play(
            AudioId id,
            AudioPlayMode mode = AudioPlayMode.OneShot,
            float volume = 1f,
            AudioSpatialSettings spatial = default,
            AudioFade fade = default)
        {
            if (!EventController.HasInstance)
            {
                EventController.WaitInitialized(() => Play(id, mode, volume, spatial, fade));
                return;
            }

            EventController.Instance.Publish(new AudioPlayRequested(id, mode, volume, spatial, fade));
        }

        /// <summary>
        /// Остановить звук по AudioId.
        /// </summary>
        public static void Stop(AudioId id, float fadeOutSeconds = 0f)
        {
            if (!EventController.HasInstance)
                return;

            EventController.Instance.Publish(new AudioStopRequested(id, fadeOutSeconds));
        }

        /// <summary>
        /// Остановить все звуки на шине.
        /// </summary>
        public static void StopBus(AudioBus bus, float fadeOutSeconds = 0f)
        {
            if (!EventController.HasInstance)
                return;

            EventController.Instance.Publish(new AudioStopBusRequested(bus, fadeOutSeconds));
        }

        /// <summary>
        /// Остановить все звуки.
        /// </summary>
        public static void StopAll(float fadeOutSeconds = 0f)
        {
            if (!EventController.HasInstance)
                return;

            EventController.Instance.Publish(new AudioStopAllRequested(fadeOutSeconds));
        }
    }
}
