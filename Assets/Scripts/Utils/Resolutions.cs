using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Ninja.Utils
{
    /// <summary>
    /// Утилитный класс для работы с разрешениями экрана.
    /// </summary>
    public static class Resolutions
    {
        /// <summary>
        /// Структура для хранения информации о разрешении.
        /// </summary>
        public readonly struct ResolutionInfo
        {
            public readonly int Width;
            public readonly int Height;
            public readonly float RefreshRate;
            public readonly string DisplayName;

            public ResolutionInfo(int width, int height, float refreshRate = 0f)
            {
                Width = width;
                Height = height;
                RefreshRate = refreshRate;
                DisplayName = refreshRate > 0 
                    ? $"{width}x{height} @{refreshRate:F0}Hz" 
                    : $"{width}x{height}";
            }
        }

        /// <summary>
        /// Получает список доступных разрешений монитора, отфильтрованных по соотношению сторон 16:9.
        /// </summary>
        /// <param name="prefer16x9">Если true, фильтрует только разрешения 16:9. Если false, возвращает все доступные.</param>
        /// <returns>Массив информации о разрешениях, отсортированный по размеру.</returns>
        public static ResolutionInfo[] GetAvailableResolutions(bool prefer16x9 = true)
        {
            Resolution[] availableResolutions = Screen.resolutions;

            if (availableResolutions == null || availableResolutions.Length == 0)
            {
                GameLogger.Warning("Resolutions", "No available resolutions found, using fallback list");
                return GetFallbackResolutions();
            }

            // Фильтруем уникальные разрешения (убираем дубликаты с разными refresh rate)
            var uniqueResolutions = new Dictionary<(int width, int height), Resolution>();

            foreach (var resolution in availableResolutions)
            {
                bool shouldInclude = true;

                // Проверяем соотношение сторон 16:9 (с небольшой погрешностью)
                if (prefer16x9)
                {
                    float aspectRatio = (float)resolution.width / resolution.height;
                    const float targetAspect = 16f / 9f;
                    const float tolerance = 0.01f;
                    shouldInclude = Mathf.Abs(aspectRatio - targetAspect) <= tolerance;
                }

                if (shouldInclude)
                {
                    var key = (resolution.width, resolution.height);
                    // Берем разрешение с максимальной частотой обновления для каждой пары width/height
                    if (!uniqueResolutions.ContainsKey(key) || 
                        uniqueResolutions[key].refreshRateRatio.value < resolution.refreshRateRatio.value)
                    {
                        uniqueResolutions[key] = resolution;
                    }
                }
            }

            // Если нет разрешений 16:9 и prefer16x9=true, используем все доступные
            if (prefer16x9 && uniqueResolutions.Count == 0)
            {
                GameLogger.Log("Resolutions", "No 16:9 resolutions found, using all available resolutions");
                uniqueResolutions.Clear();
                foreach (var resolution in availableResolutions)
                {
                    var key = (resolution.width, resolution.height);
                    if (!uniqueResolutions.ContainsKey(key) || 
                        uniqueResolutions[key].refreshRateRatio.value < resolution.refreshRateRatio.value)
                    {
                        uniqueResolutions[key] = resolution;
                    }
                }
            }

            // Сортируем разрешения по размеру (от меньшего к большему)
            var sortedResolutions = uniqueResolutions.Values
                .OrderBy(r => r.width)
                .ThenBy(r => r.height)
                .ToArray();

            // Преобразуем в ResolutionInfo
            var result = new ResolutionInfo[sortedResolutions.Length];
            for (int i = 0; i < sortedResolutions.Length; i++)
            {
                var res = sortedResolutions[i];
                float refreshRate = (float)res.refreshRateRatio.value;
                result[i] = new ResolutionInfo(res.width, res.height, refreshRate);
            }

            GameLogger.Log("Resolutions", $"Found {result.Length} available resolutions");
            return result;
        }

        /// <summary>
        /// Возвращает fallback список популярных разрешений с соотношением сторон 16:9.
        /// </summary>
        public static ResolutionInfo[] GetFallbackResolutions()
        {
            return new ResolutionInfo[]
            {
                new ResolutionInfo(1280, 720),   // 720p HD
                new ResolutionInfo(1366, 768),   // WXGA
                new ResolutionInfo(1600, 900),   // HD+
                new ResolutionInfo(1920, 1080), // 1080p Full HD
                new ResolutionInfo(2560, 1440), // 1440p QHD
                new ResolutionInfo(3840, 2160), // 4K UHD
                new ResolutionInfo(5120, 2880), // 5K
                new ResolutionInfo(7680, 4320)  // 8K UHD
            };
        }

        /// <summary>
        /// Находит индекс разрешения в массиве по ширине и высоте.
        /// </summary>
        /// <param name="resolutions">Массив разрешений для поиска.</param>
        /// <param name="width">Ширина разрешения.</param>
        /// <param name="height">Высота разрешения.</param>
        /// <returns>Индекс разрешения или -1, если не найдено.</returns>
        public static int FindResolutionIndex(ResolutionInfo[] resolutions, int width, int height)
        {
            if (resolutions == null || resolutions.Length == 0)
                return -1;

            for (int i = 0; i < resolutions.Length; i++)
            {
                if (resolutions[i].Width == width && resolutions[i].Height == height)
                {
                    return i;
                }
            }

            return -1;
        }

        /// <summary>
        /// Получает разрешение по индексу из массива.
        /// </summary>
        /// <param name="resolutions">Массив разрешений.</param>
        /// <param name="index">Индекс разрешения.</param>
        /// <returns>Информация о разрешении или null, если индекс невалидный.</returns>
        public static ResolutionInfo? GetResolution(ResolutionInfo[] resolutions, int index)
        {
            if (resolutions == null || index < 0 || index >= resolutions.Length)
                return null;

            return resolutions[index];
        }

        public static ResolutionInfo GetCurrentResolution()
        {
            int width = Screen.currentResolution.width;
            int height = Screen.currentResolution.height;
            float refreshRate = (float)Screen.currentResolution.refreshRateRatio.value;
            return new ResolutionInfo(width, height, refreshRate);
        }
    }
}
