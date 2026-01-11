using Ninja.Core.Audio;
using Ninja.Core.Audio.Models;
using UnityEngine;

namespace Ninja.Core.Audio.Runtime
{
    /// <summary>
    /// Компонент для эмиттера звука (опциональный, для удобства в инспекторе).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class AudioEmitter : MonoBehaviour
    {
        [Header("Audio Settings")]
        [SerializeField] private AudioId audioId;
        [SerializeField] private AudioPlayMode playMode = AudioPlayMode.OneShot;
        [SerializeField] [Range(0f, 1f)] private float volume = 1f;
        [SerializeField] private bool is3D = false;
        [SerializeField] private float minDistance = 1f;
        [SerializeField] private float maxDistance = 500f;
        [SerializeField] private Transform followTarget;

        [Header("Fade Settings")]
        [SerializeField] private float fadeInSeconds = 0f;
        [SerializeField] private float fadeOutSeconds = 0f;

        public void Play()
        {
            var spatial = new AudioSpatialSettings(
                is3D,
                minDistance,
                maxDistance,
                followTarget != null ? followTarget.position : transform.position,
                followTarget
            );

            var fade = new AudioFade(fadeInSeconds, fadeOutSeconds);

            AudioFacade.Play(audioId, playMode, volume, spatial, fade);
        }

        public void Stop()
        {
            AudioFacade.Stop(audioId, fadeOutSeconds);
        }
    }
}
