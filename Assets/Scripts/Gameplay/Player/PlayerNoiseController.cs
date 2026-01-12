using UnityEngine;
using Ninja.Utils;
using Ninja.Gameplay.Player.Models;

namespace Ninja.Gameplay.Player
{
    /// <summary>
    /// Контроллер шума игрока.
    /// Отслеживает и управляет уровнем шума, создаваемым действиями игрока.
    /// </summary>
    public class PlayerNoiseController : MonoBehaviour
    {
        [Header("Settings (Model)")]
        [SerializeField] private PlayerNoiseSettings settings = PlayerNoiseSettings.Default;

        [Header("References")]
        [SerializeField] private PlayerNoiseMeter meter;

        [Header("Logging Settings")]
        [SerializeField] private bool enableLogging = false;

        private void Awake()
        {
            if (meter == null) meter = GetComponent<PlayerNoiseMeter>();
            if (meter == null) meter = gameObject.AddComponent<PlayerNoiseMeter>();
            meter.Configure(settings);
        }

        // Backward-compatible API used by HUD/etc.
        public float CurrentNoiseLevel => meter != null ? meter.CurrentNoiseLevel : 0f;
        public float NormalizedNoiseLevel => meter != null ? meter.NormalizedNoiseLevel : 0f;

        /// <summary>
        /// Добавляет дополнительный шум к текущему уровню.
        /// </summary>
        /// <param name="amount">Величина добавляемого шума</param>
        public void AddNoise(float amount)
        {
            if (meter == null) return;
            meter.AddNoise(amount);
        }

        /// <summary>
        /// Устанавливает уровень шума напрямую.
        /// </summary>
        /// <param name="noiseLevel">Уровень шума</param>
        public void SetNoiseLevel(float noiseLevel)
        {
            if (meter == null) return;
            meter.SetNoiseLevel(noiseLevel);
        }

        /// <summary>
        /// Сбрасывает уровень шума до базового значения.
        /// </summary>
        public void ResetNoise()
        {
            if (meter == null) return;
            meter.ResetNoise();
        }
    }
}
