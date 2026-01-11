using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;
using Ninja.Core.Audio.Models;

namespace Ninja.Core.Audio.Utils
{
    /// <summary>
    /// Утилиты для работы с AudioMixer.
    /// </summary>
    public static class AudioMixerUtils
    {
        private const float MinDb = -80f;
        private const float MaxDb = 0f;
        private const float Epsilon = 0.0001f;
        
        // Кеш существующих параметров для каждого микшера
        private static readonly Dictionary<AudioMixer, HashSet<string>> _knownParameters = new();

        /// <summary>
        /// Конвертирует линейное значение (0..1) в dB для параметра микшера.
        /// </summary>
        public static float LinearToDb01(float linear01)
        {
            if (linear01 <= 0f)
                return MinDb;
            
            if (linear01 >= 1f)
                return MaxDb;

            // Конвертация: linear -> dB (логарифмическая шкала)
            // dB = 20 * log10(linear)
            float db = 20f * Mathf.Log10(linear01);
            
            // Clamp к диапазону
            return Mathf.Clamp(db, MinDb, MaxDb);
        }

        /// <summary>
        /// Конвертирует множитель (0..1) в dB для ducking.
        /// Множитель 1.0 = 0 dB (без изменений).
        /// </summary>
        public static float MultiplierToDb(float multiplier)
        {
            if (multiplier <= 0f)
                return MinDb;
            
            if (multiplier >= 1f)
                return 0f; // 1.0 = 0 dB (без ducking)

            return LinearToDb01(multiplier);
        }

        /// <summary>
        /// Проверяет, существует ли параметр в микшере (с кешированием).
        /// </summary>
        private static bool ParameterExists(AudioMixer mixer, string parameterName)
        {
            if (mixer == null || string.IsNullOrEmpty(parameterName))
                return false;

            // Проверяем кеш
            if (!_knownParameters.TryGetValue(mixer, out var knownParams))
            {
                knownParams = new HashSet<string>();
                _knownParameters[mixer] = knownParams;
            }

            // Если параметр уже в кеше как несуществующий, возвращаем false
            string negativeKey = $"!{parameterName}";
            if (knownParams.Contains(negativeKey))
                return false;

            // Если параметр в кеше как существующий, возвращаем true
            if (knownParams.Contains(parameterName))
                return true;

            // Проверяем существование параметра через SetFloat с нулевым значением
            // Это безопаснее, чем GetFloat, так как не логирует ошибку в консоль
            try
            {
                // Пытаемся установить значение 0 - если параметр существует, это сработает
                if (mixer.SetFloat(parameterName, 0f))
                {
                    knownParams.Add(parameterName);
                    return true;
                }
            }
            catch
            {
                // Параметр не существует - добавляем в кеш с отрицательным маркером
                knownParams.Add(negativeKey);
                return false;
            }

            // Если SetFloat вернул false, параметр не существует
            knownParams.Add(negativeKey);
            return false;
        }

        /// <summary>
        /// Устанавливает параметр микшера по имени.
        /// </summary>
        public static bool SetMixerParameter(AudioMixer mixer, string parameterName, float valueDb)
        {
            if (mixer == null || string.IsNullOrEmpty(parameterName))
                return false;

            // Проверяем существование параметра через кеш
            if (!ParameterExists(mixer, parameterName))
                return false;

            try
            {
                return mixer.SetFloat(parameterName, valueDb);
            }
            catch
            {
                // Если все же произошла ошибка, помечаем параметр как несуществующий
                if (_knownParameters.TryGetValue(mixer, out var knownParams))
                {
                    knownParams.Remove(parameterName);
                    knownParams.Add($"!{parameterName}");
                }
                return false;
            }
        }

        /// <summary>
        /// Получает параметр микшера по имени.
        /// </summary>
        public static bool GetMixerParameter(AudioMixer mixer, string parameterName, out float valueDb)
        {
            valueDb = 0f;
            if (mixer == null || string.IsNullOrEmpty(parameterName))
                return false;

            return mixer.GetFloat(parameterName, out valueDb);
        }

        /// <summary>
        /// Получает имя параметра для пользовательской громкости шины.
        /// </summary>
        public static string GetUserVolumeParameterName(AudioBus bus)
        {
            return bus switch
            {
                AudioBus.Master => "MasterVol",
                AudioBus.Music => "MusicVol",
                AudioBus.Sfx => "SfxVol",
                AudioBus.Ui => "UiVol",
                AudioBus.Ambience => "AmbienceVol",
                _ => "MasterVol"
            };
        }

        /// <summary>
        /// Получает имя параметра для ducking шины.
        /// </summary>
        public static string GetDuckParameterName(AudioBus bus)
        {
            return bus switch
            {
                AudioBus.Master => "MasterDuck",
                AudioBus.Music => "MusicDuck",
                AudioBus.Sfx => "SfxDuck",
                AudioBus.Ui => "UiDuck",
                AudioBus.Ambience => "AmbienceDuck",
                _ => "MasterDuck"
            };
        }
    }
}
