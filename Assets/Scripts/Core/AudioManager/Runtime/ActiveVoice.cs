using System;
using Ninja.Core.Audio.Models;
using UnityEngine;

namespace Ninja.Core.Audio.Runtime
{
    /// <summary>
    /// Представляет активный голос (источник звука).
    /// </summary>
    public sealed class ActiveVoice
    {
        public AudioId Id { get; set; }
        public AudioBus Bus { get; set; }
        public bool IsLoop { get; set; }
        public float StartedAt { get; set; }
        public AudioSource Source { get; set; }
        public AudioFade Fade { get; set; }
        public AudioSpatialSettings Spatial { get; set; }
        public FollowTargetDriver FollowDriver { get; set; }
        public Coroutine FadeCoroutine { get; set; }
        public float OriginalVolume { get; set; } = 1f; // Исходная громкость из запроса

        public bool IsActive => Source != null && (Source.isPlaying || FadeCoroutine != null);

        public ActiveVoice()
        {
            StartedAt = Time.time;
        }

        public void Release()
        {
            if (FollowDriver != null)
            {
                FollowDriver.Stop();
                FollowDriver = null;
            }

            if (FadeCoroutine != null)
            {
                // Корректная остановка корутины должна быть в AudioManager
                FadeCoroutine = null;
            }

            Source = null;
        }
    }
}
