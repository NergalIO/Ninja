using UnityEngine;

namespace Ninja.Core.Audio.Utils
{
    /// <summary>
    /// Математические утилиты для аудио.
    /// </summary>
    public static class AudioMath
    {
        /// <summary>
        /// Clamp значения громкости к диапазону 0..1.
        /// </summary>
        public static float ClampVolume(float volume)
        {
            return Mathf.Clamp01(volume);
        }

        /// <summary>
        /// Проверяет, равны ли два значения громкости (с учетом погрешности).
        /// </summary>
        public static bool VolumesEqual(float a, float b, float epsilon = 0.001f)
        {
            return Mathf.Abs(a - b) < epsilon;
        }

        /// <summary>
        /// Вычисляет эффективную громкость с учетом ducking множителя.
        /// </summary>
        public static float ComputeEffectiveVolume(float userVolume, float duckMultiplier)
        {
            return ClampVolume(userVolume * duckMultiplier);
        }

        /// <summary>
        /// Находит минимальный множитель из массива (самый "сильный" ducking).
        /// </summary>
        public static float MinMultiplier(float[] multipliers)
        {
            if (multipliers == null || multipliers.Length == 0)
                return 1f;

            float min = multipliers[0];
            for (int i = 1; i < multipliers.Length; i++)
            {
                if (multipliers[i] < min)
                    min = multipliers[i];
            }
            return min;
        }
    }
}
