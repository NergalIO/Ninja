using UnityEngine;
using UnityEngine.UI;
using Ninja.Gameplay.Player;
using Ninja.Utils;

namespace Ninja.Gameplay.HUD
{
    /// <summary>
    /// HUD игрока, отображающий индикаторы громкости и света.
    /// </summary>
    public class PlayerHUD : MonoBehaviour
    {
        [Header("Noise Indicator")]
        [SerializeField] private Image noiseIndicator;
        [SerializeField] private Color noiseIndicatorColor = Color.white;
        [SerializeField] private float minNoiseAlpha = 0f;
        [SerializeField] private float maxNoiseAlpha = 1f;

        [Header("Light Indicator")]
        [SerializeField] private Image lightIndicator;
        [SerializeField] private Color lightColor = Color.yellow;
        [SerializeField] private Color shadowColor = Color.blue;
        [SerializeField] private float lightThreshold = 0.4f;
        [SerializeField] private float indicatorUpdateSpeed = 5f;

        [Header("References")]
        [SerializeField] private PlayerNoiseController noiseController;
        [SerializeField] private PlayerLightInstansityController lightController;

        [Header("Logging Settings")]
        [SerializeField] private bool enableLogging = false;

        private Color _currentNoiseColor;
        private Color _currentLightColor;
        private bool _isInLight;

        public bool IsInLight => _isInLight;

        private void Awake()
        {
            // Ищем компоненты на игроке, если не назначены
            if (noiseController == null)
            {
                GameObject player = GameObject.FindGameObjectWithTag("Player");
                if (player != null)
                {
                    noiseController = player.GetComponent<PlayerNoiseController>();
                }
            }

            if (lightController == null)
            {
                GameObject player = GameObject.FindGameObjectWithTag("Player");
                if (player != null)
                {
                    lightController = player.GetComponent<PlayerLightInstansityController>();
                }
            }

            // Инициализация цветов
            _currentNoiseColor = noiseIndicatorColor;
            _currentNoiseColor.a = minNoiseAlpha;
            _currentLightColor = shadowColor;

            // Устанавливаем начальные значения
            if (noiseIndicator != null)
            {
                noiseIndicator.color = _currentNoiseColor;
            }

            if (lightIndicator != null)
            {
                lightIndicator.color = _currentLightColor;
            }
        }

        private void Update()
        {
            UpdateNoiseIndicator();
            UpdateLightIndicator();
        }

        private void UpdateNoiseIndicator()
        {
            if (noiseIndicator == null || noiseController == null) return;

            // Получаем нормализованный уровень шума (0-1)
            float normalizedNoise = noiseController.NormalizedNoiseLevel;

            // Вычисляем прозрачность на основе уровня шума
            float targetAlpha = Mathf.Lerp(minNoiseAlpha, maxNoiseAlpha, normalizedNoise);

            // Плавно изменяем прозрачность
            _currentNoiseColor.a = Mathf.Lerp(_currentNoiseColor.a, targetAlpha, Time.deltaTime * indicatorUpdateSpeed);
            _currentNoiseColor.r = noiseIndicatorColor.r;
            _currentNoiseColor.g = noiseIndicatorColor.g;
            _currentNoiseColor.b = noiseIndicatorColor.b;

            noiseIndicator.color = _currentNoiseColor;
        }

        private void UpdateLightIndicator()
        {
            if (lightIndicator == null || lightController == null) return;

            // Получаем текущую интенсивность света
            float currentIntensity = lightController.CurrentIntensity;

            // Определяем, находится ли игрок на свету
            bool wasInLight = _isInLight;
            _isInLight = currentIntensity > lightThreshold;

            // Выбираем цвет в зависимости от состояния
            Color targetColor = _isInLight ? lightColor : shadowColor;

            // Плавно изменяем цвет
            _currentLightColor = Color.Lerp(_currentLightColor, targetColor, Time.deltaTime * indicatorUpdateSpeed);
            lightIndicator.color = _currentLightColor;
        }

        /// <summary>
        /// Устанавливает контроллер шума вручную.
        /// </summary>
        /// <param name="controller">Контроллер шума игрока</param>
        public void SetNoiseController(PlayerNoiseController controller)
        {
            noiseController = controller;
        }

        /// <summary>
        /// Устанавливает контроллер света вручную.
        /// </summary>
        /// <param name="controller">Контроллер света игрока</param>
        public void SetLightController(PlayerLightInstansityController controller)
        {
            lightController = controller;
        }

        /// <summary>
        /// Устанавливает индикатор шума.
        /// </summary>
        /// <param name="image">UI Image компонент для индикатора шума</param>
        public void SetNoiseIndicator(Image image)
        {
            noiseIndicator = image;
            if (noiseIndicator != null)
            {
                _currentNoiseColor = noiseIndicatorColor;
                _currentNoiseColor.a = minNoiseAlpha;
                noiseIndicator.color = _currentNoiseColor;
            }
        }

        /// <summary>
        /// Устанавливает индикатор света.
        /// </summary>
        /// <param name="image">UI Image компонент для индикатора света</param>
        public void SetLightIndicator(Image image)
        {
            lightIndicator = image;
            if (lightIndicator != null)
            {
                _currentLightColor = shadowColor;
                lightIndicator.color = _currentLightColor;
            }
        }
    }
}
