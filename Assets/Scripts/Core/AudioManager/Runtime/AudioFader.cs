using System.Collections;
using UnityEngine;
using Ninja.Core.Audio.Models;

namespace Ninja.Core.Audio.Runtime
{
    /// <summary>
    /// Компонент для плавного изменения громкости AudioSource (fade in/out).
    /// </summary>
    public sealed class AudioFader : MonoBehaviour
    {
        private AudioSource _source;
        private float _targetVolume;
        private float _fadeDuration;
        private bool _isFading;

        public bool IsFading => _isFading;

        public void StartFadeIn(AudioSource source, float targetVolume, float duration)
        {
            if (source == null)
                return;

            _source = source;
            _targetVolume = targetVolume;
            _fadeDuration = duration > 0f ? duration : 0.01f;
            _source.volume = 0f;
            _source.Play();

            if (_fadeDuration > 0f)
            {
                StartCoroutine(FadeCoroutine(0f, _targetVolume, _fadeDuration));
            }
            else
            {
                _source.volume = _targetVolume;
            }
        }

        public void StartFadeOut(AudioSource source, float duration, System.Action onComplete = null)
        {
            if (source == null)
            {
                onComplete?.Invoke();
                return;
            }

            _source = source;
            _fadeDuration = duration > 0f ? duration : 0.01f;
            float startVolume = _source.volume;

            if (_fadeDuration > 0f)
            {
                StartCoroutine(FadeCoroutine(startVolume, 0f, _fadeDuration, onComplete));
            }
            else
            {
                _source.volume = 0f;
                _source.Stop();
                onComplete?.Invoke();
            }
        }

        private IEnumerator FadeCoroutine(float startVolume, float endVolume, float duration, System.Action onComplete = null)
        {
            _isFading = true;
            float elapsed = 0f;

            while (elapsed < duration && _source != null)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                _source.volume = Mathf.Lerp(startVolume, endVolume, t);
                yield return null;
            }

            if (_source != null)
            {
                _source.volume = endVolume;
            }

            _isFading = false;
            onComplete?.Invoke();
        }

        public void StopFade()
        {
            StopAllCoroutines();
            _isFading = false;
        }
    }
}
