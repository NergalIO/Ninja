using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Ninja.Core.Audio.Models;
using Ninja.Core.Audio.Utils;
using UnityEngine;
using UnityEngine.Audio;

namespace Ninja.Core.Audio.Runtime
{
    /// <summary>
    /// Профиль ducking для настройки поведения приглушения.
    /// </summary>
    [Serializable]
    public sealed class DuckingProfile
    {
        public AudioBus TriggerBus;
        public AudioBus[] AffectedBuses;
        [Range(0f, 1f)] public float DuckToLinear = 0.35f;
        public float AttackSeconds = 0.03f;
        public float ReleaseSeconds = 0.35f;
        public bool HoldWhileAnyActive = true;
        public float MinHoldSeconds = 0.05f;
    }

    /// <summary>
    /// Контроллер для управления ducking (автоматическое приглушение одних шин при воспроизведении других).
    /// </summary>
    public sealed class DuckingController
    {
        private readonly AudioMixer _mixer;
        private readonly DuckingProfile[] _profiles;
        private readonly Dictionary<AudioBus, float> _currentMultipliers;
        private readonly Dictionary<AudioBus, float> _targetMultipliers;
        private readonly Dictionary<AudioBus, Coroutine> _fadeCoroutines;
        private readonly MonoBehaviour _coroutineRunner;
        private readonly bool _enableLogging;

        public DuckingController(
            AudioMixer mixer,
            DuckingProfile[] profiles,
            MonoBehaviour coroutineRunner,
            bool enableLogging = false)
        {
            _mixer = mixer;
            _profiles = profiles ?? Array.Empty<DuckingProfile>();
            _coroutineRunner = coroutineRunner;
            _enableLogging = enableLogging;

            _currentMultipliers = new Dictionary<AudioBus, float>();
            _targetMultipliers = new Dictionary<AudioBus, float>();
            _fadeCoroutines = new Dictionary<AudioBus, Coroutine>();

            // Инициализация множителей для всех шин
            foreach (AudioBus bus in Enum.GetValues(typeof(AudioBus)))
            {
                _currentMultipliers[bus] = 1f;
                _targetMultipliers[bus] = 1f;
            }
        }

        /// <summary>
        /// Пересчитывает целевые множители на основе активных голосов.
        /// </summary>
        public void RecomputeTargets(List<ActiveVoice> activeVoices)
        {
            // Сбрасываем целевые множители
            foreach (AudioBus bus in Enum.GetValues(typeof(AudioBus)))
            {
                _targetMultipliers[bus] = 1f;
            }

            // Для каждого профиля проверяем активные триггеры
            foreach (var profile in _profiles)
            {
                if (profile == null || profile.AffectedBuses == null || profile.AffectedBuses.Length == 0)
                    continue;

                // Проверяем, есть ли активные голоса на триггерной шине
                bool hasActiveTrigger = activeVoices.Any(v => 
                    v.IsActive && 
                    v.Bus == profile.TriggerBus);

                if (hasActiveTrigger)
                {
                    // Применяем ducking к затронутым шинам
                    foreach (var affectedBus in profile.AffectedBuses)
                    {
                        // Берем минимальный множитель (самый "сильный" ducking)
                        if (_targetMultipliers[affectedBus] > profile.DuckToLinear)
                        {
                            _targetMultipliers[affectedBus] = profile.DuckToLinear;
                        }
                    }
                }
            }

            // Применяем изменения с плавными переходами
            ApplyTargets();
        }

        private void ApplyTargets()
        {
            foreach (AudioBus bus in Enum.GetValues(typeof(AudioBus)))
            {
                float current = _currentMultipliers[bus];
                float target = _targetMultipliers[bus];

                if (Mathf.Approximately(current, target))
                    continue;

                // Определяем, нужен ли attack или release
                bool isDucking = target < current;
                float duration = isDucking ? GetAttackDuration(bus) : GetReleaseDuration(bus);

                // Останавливаем предыдущую корутину для этой шины
                if (_fadeCoroutines.TryGetValue(bus, out var existingCoroutine))
                {
                    if (existingCoroutine != null && _coroutineRunner != null)
                    {
                        _coroutineRunner.StopCoroutine(existingCoroutine);
                    }
                }

                // Запускаем новую корутину
                if (_coroutineRunner != null)
                {
                    var coroutine = _coroutineRunner.StartCoroutine(FadeMultiplier(bus, current, target, duration));
                    _fadeCoroutines[bus] = coroutine;
                }
            }
        }

        private float GetAttackDuration(AudioBus bus)
        {
            foreach (var profile in _profiles)
            {
                if (profile != null && profile.AffectedBuses != null && 
                    Array.IndexOf(profile.AffectedBuses, bus) >= 0)
                {
                    return profile.AttackSeconds;
                }
            }
            return 0.03f; // Default attack
        }

        private float GetReleaseDuration(AudioBus bus)
        {
            foreach (var profile in _profiles)
            {
                if (profile != null && profile.AffectedBuses != null && 
                    Array.IndexOf(profile.AffectedBuses, bus) >= 0)
                {
                    return profile.ReleaseSeconds;
                }
            }
            return 0.35f; // Default release
        }

        private IEnumerator FadeMultiplier(AudioBus bus, float start, float end, float duration)
        {
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float current = Mathf.Lerp(start, end, t);
                _currentMultipliers[bus] = current;

                // Применяем к микшеру
                ApplyDuckToMixer(bus, current);

                yield return null;
            }

            _currentMultipliers[bus] = end;
            ApplyDuckToMixer(bus, end);
            _fadeCoroutines.Remove(bus);
        }

        private void ApplyDuckToMixer(AudioBus bus, float multiplier)
        {
            if (_mixer == null)
                return;

            string paramName = AudioMixerUtils.GetDuckParameterName(bus);
            float db = AudioMixerUtils.MultiplierToDb(multiplier);
            
            // Если параметр не существует, просто игнорируем (ducking не будет работать через микшер)
            // Проверка существования параметра выполняется внутри SetMixerParameter
            AudioMixerUtils.SetMixerParameter(_mixer, paramName, db);
        }

        /// <summary>
        /// Останавливает все корутины ducking.
        /// </summary>
        public void StopAll()
        {
            foreach (var coroutine in _fadeCoroutines.Values)
            {
                if (coroutine != null && _coroutineRunner != null)
                {
                    _coroutineRunner.StopCoroutine(coroutine);
                }
            }
            _fadeCoroutines.Clear();
        }
    }
}
