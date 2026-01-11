using UnityEngine;
using UnityEngine.Rendering.Universal;
using System.Collections.Generic;
using System.Linq;
using Ninja.Utils;

namespace Ninja.Gameplay.Player
{
    /// <summary>
    /// Контроллер интенсивности света игрока.
    /// Рассчитывает интенсивность света, падающего на игрока от источников света в сцене через URP.
    /// </summary>
    public class PlayerLightInstansityController : MonoBehaviour
    {
        [Header("Light Detection Settings")]
        [SerializeField] private float detectionRadius = 20f;
        [SerializeField] private LayerMask lightLayerMask = -1;
        [SerializeField] private bool checkShadows = true;
        [SerializeField] private LayerMask shadowLayerMask = -1;

        [Header("Intensity Settings")]
        [SerializeField] private float minIntensity = 0f;
        [SerializeField] private float maxIntensity = 2f;
        [SerializeField] private float intensityChangeSpeed = 5f;

        [Header("Update Settings")]
        [SerializeField] private float updateInterval = 0.1f;
        [SerializeField] private int maxLightsToCheck = 50;

        [Header("Logging Settings")]
        [SerializeField] private bool enableLogging = false;

        private float _currentIntensity;
        private float _targetIntensity;
        private float _updateTimer;
        private List<Light2D> _cachedLights = new List<Light2D>();

        public float CurrentIntensity => _currentIntensity;
        public float TargetIntensity => _targetIntensity;

        private void Awake()
        {
            _currentIntensity = 0f;
            _targetIntensity = 0f;
            CacheLights();
        }

        private void Update()
        {
            _updateTimer += Time.deltaTime;

            if (_updateTimer >= updateInterval)
            {
                _updateTimer = 0f;
                CalculateLightIntensity();
            }

            UpdateIntensity();
        }

        private void CacheLights()
        {
            _cachedLights.Clear();
            Light2D[] allLights = FindObjectsByType<Light2D>(FindObjectsSortMode.None);
            
            foreach (Light2D light in allLights)
            {
                if (light != null && light.enabled && light.gameObject.activeInHierarchy)
                {
                    // Проверяем маску слоев, если задана
                    if (lightLayerMask == -1 || (lightLayerMask.value & (1 << light.gameObject.layer)) != 0)
                    {
                        _cachedLights.Add(light);
                    }
                }
            }

            if (enableLogging)
            {
                GameLogger.Log(this.name, $"Cached {_cachedLights.Count} lights", enableLogging);
            }
        }

        private void CalculateLightIntensity()
        {
            Vector2 playerPosition = transform.position;
            float totalIntensity = 0f;
            int lightsChecked = 0;

            // Обновляем кэш источников света периодически
            if (Time.frameCount % 60 == 0)
            {
                CacheLights();
            }

            foreach (Light2D light in _cachedLights)
            {
                if (light == null || !light.enabled || !light.gameObject.activeInHierarchy)
                    continue;

                if (lightsChecked >= maxLightsToCheck)
                    break;

                float lightIntensity = CalculateLightContribution(light, playerPosition);
                if (lightIntensity > 0f)
                {
                    totalIntensity += lightIntensity;
                }

                lightsChecked++;
            }

            // Ограничиваем итоговую интенсивность
            _targetIntensity = Mathf.Clamp(totalIntensity, minIntensity, maxIntensity);
        }

        private float CalculateLightContribution(Light2D light, Vector2 playerPosition)
        {
            Vector2 lightPosition = light.transform.position;
            float distance = Vector2.Distance(playerPosition, lightPosition);

            // Проверяем тени, если включено
            if (checkShadows && light.shadowIntensity > 0f)
            {
                if (IsInShadow(playerPosition, lightPosition))
                {
                    return 0f;
                }
            }

            switch (light.lightType)
            {
                case Light2D.LightType.Point:
                    return CalculatePointLightIntensity(light, playerPosition, lightPosition, distance);

                case Light2D.LightType.Global:
                    return light.intensity;

                case Light2D.LightType.Freeform:
                    return CalculateFreeformLightIntensity(light, playerPosition, lightPosition, distance);

                case Light2D.LightType.Sprite:
                    return CalculateSpriteLightIntensity(light, playerPosition, lightPosition, distance);

                default:
                    return 0f;
            }
        }

        private float CalculatePointLightIntensity(Light2D light, Vector2 playerPosition, Vector2 lightPosition, float distance)
        {
            float outerRadius = light.pointLightOuterRadius;
            
            if (distance > outerRadius)
                return 0f;

            float innerRadius = light.pointLightInnerRadius;
            float falloffIntensity = light.falloffIntensity;

            // Проверяем угол для Point света (может быть настроен как "pizza slice")
            Vector2 directionToPlayer = (playerPosition - lightPosition).normalized;
            Vector2 lightDirection = light.transform.up;
            float angle = Vector2.Angle(lightDirection, directionToPlayer);

            float outerAngle = light.pointLightOuterAngle;
            float innerAngle = light.pointLightInnerAngle;

            // Если угол меньше 360, это "pizza slice" свет
            if (outerAngle < 360f)
            {
                if (angle > outerAngle * 0.5f)
                    return 0f;
            }

            // Рассчитываем интенсивность с учетом falloff по расстоянию
            float normalizedDistance = distance / outerRadius;
            float intensity = light.intensity;

            // Применяем falloff по расстоянию
            if (normalizedDistance > innerRadius / outerRadius)
            {
                float falloffRange = 1f - (innerRadius / outerRadius);
                if (falloffRange > 0f)
                {
                    float falloffFactor = 1f - ((normalizedDistance - innerRadius / outerRadius) / falloffRange);
                    intensity *= Mathf.Pow(Mathf.Max(0f, falloffFactor), falloffIntensity);
                }
            }

            // Применяем falloff по углу, если это "pizza slice"
            if (outerAngle < 360f && angle > innerAngle * 0.5f)
            {
                float angleFalloffRange = (outerAngle - innerAngle) * 0.5f;
                if (angleFalloffRange > 0f)
                {
                    float angleFalloffFactor = 1f - ((angle - innerAngle * 0.5f) / angleFalloffRange);
                    intensity *= Mathf.Pow(Mathf.Max(0f, angleFalloffFactor), falloffIntensity);
                }
            }

            return intensity;
        }

        private float CalculateSpriteLightIntensity(Light2D light, Vector2 playerPosition, Vector2 lightPosition, float distance)
        {
            // Для Sprite света используем упрощенный расчет на основе расстояния
            // Более точный расчет потребовал бы проверки формы спрайта
            float outerRadius = light.pointLightOuterRadius;
            
            if (distance > outerRadius)
                return 0f;

            float innerRadius = light.pointLightInnerRadius;
            float falloffIntensity = light.falloffIntensity;
            float normalizedDistance = distance / outerRadius;
            float intensity = light.intensity;

            if (normalizedDistance > innerRadius / outerRadius)
            {
                float falloffRange = 1f - (innerRadius / outerRadius);
                if (falloffRange > 0f)
                {
                    float falloffFactor = 1f - ((normalizedDistance - innerRadius / outerRadius) / falloffRange);
                    intensity *= Mathf.Pow(Mathf.Max(0f, falloffFactor), falloffIntensity);
                }
            }

            return intensity;
        }

        private float CalculateFreeformLightIntensity(Light2D light, Vector2 playerPosition, Vector2 lightPosition, float distance)
        {
            // Для Freeform света используем упрощенный расчет на основе расстояния
            // Более точный расчет потребовал бы проверки формы полигона
            float outerRadius = light.pointLightOuterRadius;
            
            if (distance > outerRadius)
                return 0f;

            float innerRadius = light.pointLightInnerRadius;
            float falloffIntensity = light.falloffIntensity;
            float normalizedDistance = distance / outerRadius;
            float intensity = light.intensity;

            if (normalizedDistance > innerRadius / outerRadius)
            {
                float falloffRange = 1f - (innerRadius / outerRadius);
                float falloffFactor = 1f - ((normalizedDistance - innerRadius / outerRadius) / falloffRange);
                intensity *= Mathf.Pow(falloffFactor, falloffIntensity);
            }

            return intensity;
        }

        private bool IsInShadow(Vector2 playerPosition, Vector2 lightPosition)
        {
            Vector2 direction = (playerPosition - lightPosition).normalized;
            float distance = Vector2.Distance(playerPosition, lightPosition);

            // Проверяем наличие препятствий между игроком и источником света
            RaycastHit2D hit = Physics2D.Raycast(lightPosition, direction, distance, shadowLayerMask);
            
            return hit.collider != null && hit.collider.gameObject != gameObject;
        }

        private void UpdateIntensity()
        {
            if (Mathf.Approximately(_currentIntensity, _targetIntensity))
            {
                _currentIntensity = _targetIntensity;
            }
            else
            {
                _currentIntensity = Mathf.MoveTowards(
                    _currentIntensity,
                    _targetIntensity,
                    intensityChangeSpeed * Time.deltaTime
                );
            }
        }

        /// <summary>
        /// Принудительно обновляет кэш источников света.
        /// </summary>
        public void RefreshLightCache()
        {
            CacheLights();
        }
    }
}
