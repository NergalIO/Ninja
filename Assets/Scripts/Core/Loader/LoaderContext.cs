using System;
using System.Collections.Generic;

namespace Ninja.Core.Loader
{
    /// <summary>
    /// Контекст загрузки для передачи данных между шагами.
    /// </summary>
    public sealed class LoaderContext
    {
        private readonly Dictionary<string, object> _data = new();

        /// <summary>
        /// Сохраняет значение в контексте.
        /// </summary>
        public void Set<T>(string key, T value)
        {
            _data[key] = value;
        }

        /// <summary>
        /// Получает значение из контекста.
        /// </summary>
        public T Get<T>(string key) where T : class
        {
            if (_data.TryGetValue(key, out var value) && value is T typedValue)
            {
                return typedValue;
            }
            return null;
        }

        /// <summary>
        /// Получает значение из контекста без ограничения на class.
        /// </summary>
        public T GetValue<T>(string key)
        {
            if (_data.TryGetValue(key, out var value) && value is T typedValue)
            {
                return typedValue;
            }
            return default(T);
        }

        /// <summary>
        /// Пытается получить значение из контекста.
        /// </summary>
        public bool TryGet<T>(string key, out T value) where T : class
        {
            if (_data.TryGetValue(key, out var obj) && obj is T typedValue)
            {
                value = typedValue;
                return true;
            }
            value = null;
            return false;
        }

        /// <summary>
        /// Пытается получить значение из контекста без ограничения на class.
        /// </summary>
        public bool TryGetValue<T>(string key, out T value)
        {
            if (_data.TryGetValue(key, out var obj) && obj is T typedValue)
            {
                value = typedValue;
                return true;
            }
            value = default(T);
            return false;
        }

        /// <summary>
        /// Проверяет наличие значения в контексте.
        /// </summary>
        public bool Has(string key)
        {
            return _data.ContainsKey(key);
        }

        /// <summary>
        /// Очищает контекст.
        /// </summary>
        public void Clear()
        {
            _data.Clear();
        }
    }
}
