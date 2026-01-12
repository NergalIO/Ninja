using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Ninja.Gameplay.Player;
using Ninja.Lighting;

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
        [SerializeField] private float indicatorUpdateSpeed = 1f;

        [Header("Light Indicator")]
        [SerializeField] private Image lightIndicator;
        [SerializeField] private Color lightColor = Color.red;
        [SerializeField] private Color shadowColor = Color.gray;

        [Header("References")]
        [SerializeField] private GameObject player;
        [SerializeField] private PlayerNoiseController noiseController;

        private Canvas _canvas;
        private float _noiseAlpha;

        private void Awake()
        {
            ResolveReferences();

            _canvas = GetComponentInChildren<Canvas>(true);
            if (_canvas != null)
            {
                _canvas.renderMode = RenderMode.ScreenSpaceCamera;
                _canvas.worldCamera = Camera.main;
            }

            if (player == null)
            {
                player = GameObject.FindGameObjectWithTag("Player");
            }
            
            if (noiseController == null && player != null)
            {
                noiseController = player.GetComponent<PlayerNoiseController>();
            }

            // Устанавливаем начальные значения
            if (noiseIndicator != null)
            {
                _noiseAlpha = minNoiseAlpha;
                var c = noiseIndicatorColor;
                c.a = _noiseAlpha;
                noiseIndicator.color = c;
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
            _noiseAlpha = Mathf.Lerp(_noiseAlpha, targetAlpha, Time.deltaTime * indicatorUpdateSpeed);
            var c = noiseIndicatorColor;
            c.a = _noiseAlpha;
            noiseIndicator.color = c;
        }

        private void UpdateLightIndicator()
        {
            if (lightIndicator == null) return;

            bool inShadow = ShadowRuntimeAPI.IsInShadow(player.transform.position);

            lightIndicator.color = inShadow ? shadowColor : lightColor;
        }

        private void ResolveReferences()
        {
            if (noiseController != null) return;

            // HUD обычно живёт не на игроке (Canvas), поэтому берём игрока по тегу, если ссылки не проставлены.
            player = GameObject.FindGameObjectWithTag("Player");
            if (player == null) return;

            if (noiseController == null) noiseController = player.GetComponent<PlayerNoiseController>();
        }
    }
}
