using UnityEngine;
using Ninja.Core.Audio;
using Ninja.Core.Audio.Models;
using Ninja.Utils;
using Ninja.Gameplay.VFX;

namespace Ninja.Gameplay.Player
{
    /// <summary>
    /// Контроллер аудио игрока для воспроизведения звуков шагов.
    /// Частота и громкость звуков зависят от скорости движения игрока.
    /// </summary>
    public class PlayerAudioController : MonoBehaviour
    {
        [Header("Footstep Settings")]
        [SerializeField] private float minSpeedToPlay = 0.1f;
        [SerializeField] private float minStepInterval = 0.2f; // Минимальный интервал между шагами (при максимальной скорости)
        [SerializeField] private float maxStepInterval = 0.6f; // Максимальный интервал между шагами (при минимальной скорости)
        [SerializeField] private float minVolume = 0.3f; // Минимальная громкость
        [SerializeField] private float maxVolume = 1f; // Максимальная громкость
        [SerializeField] private float soundWaveMultiplier = 0.1f;

        [Header("Speed Ranges")]
        [SerializeField] private float minSpeed = 0f; // Минимальная скорость для расчета (обычно 0)
        [SerializeField] private bool autoDetectMaxSpeed = true; // Автоматически определять максимальную скорость из PlayerController
        [SerializeField] private float manualMaxSpeed = 8f; // Используется только если autoDetectMaxSpeed = false

        [Header("References")]
        [SerializeField] private PlayerController playerController;
        [SerializeField] private PlayerNoiseController noiseController;

        [Header("Logging Settings")]
        [SerializeField] private bool enableLogging = false;

        private float _timeSinceLastFootstep;
        private float _currentStepInterval;
        private bool _wasMoving;
        private float _effectiveMaxSpeed;
        private SoundWave2DEmitter _soundWaveEmitter;

        private void Awake()
        {
            if (playerController == null)
            {
                playerController = GetComponent<PlayerController>();
            }

            if (playerController == null)
            {
                GameLogger.Error(this.name, "PlayerController not found!", enableLogging);
                return;
            }

            // Определяем максимальную скорость
            if (autoDetectMaxSpeed)
            {
                // PlayerController exposes MaxSpeed (run speed) after refactor.
                _effectiveMaxSpeed = playerController != null ? playerController.MaxSpeed : manualMaxSpeed;
            }
            else
            {
                _effectiveMaxSpeed = manualMaxSpeed;
            }

            _soundWaveEmitter = GetComponent<SoundWave2DEmitter>();
        }

        private void Update()
        {
            if (playerController == null)
                return;

            UpdateFootsteps();
        }

        private void UpdateFootsteps()
        {
            Vector2 velocity = playerController.Velocity;
            float currentSpeed = velocity.magnitude;
            bool isMoving = currentSpeed >= minSpeedToPlay;

            if (isMoving)
            {
                _wasMoving = true;

                // Нормализуем скорость от minSpeed до _effectiveMaxSpeed
                float normalizedSpeed = Mathf.Clamp01((currentSpeed - minSpeed) / (_effectiveMaxSpeed - minSpeed));

                // Вычисляем интервал между шагами (обратно пропорционально скорости)
                // Чем быстрее движение, тем меньше интервал
                _currentStepInterval = Mathf.Lerp(maxStepInterval, minStepInterval, normalizedSpeed);

                // Обновляем таймер
                _timeSinceLastFootstep += Time.deltaTime;

                // Если прошло достаточно времени, воспроизводим звук шага
                if (_timeSinceLastFootstep >= _currentStepInterval)
                {
                    PlayFootstep(normalizedSpeed);
                    _timeSinceLastFootstep = 0f;
                }
            }
            else
            {
                // Если игрок остановился, сбрасываем таймер
                if (_wasMoving)
                {
                    _timeSinceLastFootstep = 0f;
                    _wasMoving = false;
                }
            }
        }

        private void PlayFootstep(float normalizedSpeed)
        {
            // Вычисляем громкость на основе нормализованной скорости
            float volume = Mathf.Lerp(minVolume, maxVolume, normalizedSpeed);

            // Воспроизводим звук шага
            // AudioFacade автоматически выберет случайный клип из доступных для Sfx_Footstep
            AudioFacade.Play(AudioId.Sfx_Footstep, AudioPlayMode.OneShot, volume);
            _soundWaveEmitter?.Ping(noiseController.NormalizedNoiseLevel * soundWaveMultiplier);

            if (enableLogging)
            {
                GameLogger.Log(this.name, $"Footstep played: speed={normalizedSpeed:F2}, volume={volume:F2}, interval={_currentStepInterval:F2}");
            }
        }
    }
}
