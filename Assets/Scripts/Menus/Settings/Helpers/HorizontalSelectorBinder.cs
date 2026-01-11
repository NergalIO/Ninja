using System;
using System.Collections.Generic;
using System.Reflection;
using Ninja.Core.UI.Extra.HorizontalSelector;
using Ninja.Utils;
using UnityEngine;
using UnityEngine.Events;

namespace Ninja.Menus.Settings.Helpers
{
    /// <summary>
    /// Вспомогательный класс для привязки данных к HorizontalSelector.
    /// </summary>
    public static class HorizontalSelectorBinder
    {
        private static readonly FieldInfo OnSelectionChangedField = typeof(HorizontalSelector)
            .GetField("onSelectionChanged", BindingFlags.NonPublic | BindingFlags.Instance);

        // Словарь для отслеживания последнего добавленного слушателя для каждого селектора
        private static readonly Dictionary<HorizontalSelector, UnityAction<int, string>> _lastListeners = new();

        /// <summary>
        /// Привязывает список элементов к селектору и устанавливает обработчик изменения.
        /// </summary>
        /// <param name="selector">Селектор для привязки.</param>
        /// <param name="items">Массив элементов (displayName, payload).</param>
        /// <param name="currentIndex">Текущий индекс для установки.</param>
        /// <param name="onChanged">Обработчик изменения (index, payload).</param>
        public static void Bind(
            HorizontalSelector selector,
            (string displayName, string payload)[] items,
            int currentIndex,
            Action<int, string> onChanged = null)
        {
            if (selector == null)
            {
                GameLogger.Warning("HorizontalSelectorBinder", "Selector is null");
                return;
            }

            if (items == null || items.Length == 0)
            {
                GameLogger.Warning("HorizontalSelectorBinder", "Items array is null or empty");
                return;
            }

            // Очищаем старые элементы
            selector.ClearItems();

            // Добавляем новые элементы
            for (int i = 0; i < items.Length; i++)
            {
                selector.AddItem(items[i].displayName, items[i].payload);
            }

            // Устанавливаем текущий индекс без вызова события
            int safeIndex = Math.Clamp(currentIndex, 0, items.Length - 1);
            selector.SetValueSilent(safeIndex);

            // Подписываемся на изменения через UnityEvent (используя рефлексию для доступа к приватному полю)
            if (onChanged != null && OnSelectionChangedField != null)
            {
                if (OnSelectionChangedField.GetValue(selector) is UnityEvent<int, string> unityEvent)
                {
                    // Удаляем предыдущий слушатель, если он был добавлен через Bind
                    if (_lastListeners.TryGetValue(selector, out var lastListener))
                    {
                        unityEvent.RemoveListener(lastListener);
                        _lastListeners.Remove(selector);
                    }

                    // Добавляем новый слушатель
                    UnityAction<int, string> unityAction = new(onChanged);
                    unityEvent.AddListener(unityAction);
                    _lastListeners[selector] = unityAction;
                }
            }
            else if (onChanged == null && OnSelectionChangedField != null)
            {
                // Если обработчик не передан, удаляем предыдущий слушатель, если он был
                if (_lastListeners.TryGetValue(selector, out var lastListener))
                {
                    if (OnSelectionChangedField.GetValue(selector) is UnityEvent<int, string> unityEvent)
                    {
                        unityEvent.RemoveListener(lastListener);
                    }
                    _lastListeners.Remove(selector);
                }
            }
        }

        /// <summary>
        /// Очищает отслеживание слушателей для указанного селектора.
        /// Вызывайте этот метод при уничтожении селектора для предотвращения утечек памяти.
        /// </summary>
        public static void Unbind(HorizontalSelector selector)
        {
            if (selector == null)
                return;

            if (_lastListeners.TryGetValue(selector, out var lastListener))
            {
                if (OnSelectionChangedField != null)
                {
                    if (OnSelectionChangedField.GetValue(selector) is UnityEvent<int, string> unityEvent)
                    {
                        unityEvent.RemoveListener(lastListener);
                    }
                }
                _lastListeners.Remove(selector);
            }
        }

        /// <summary>
        /// Очищает все отслеживаемые слушатели для уничтоженных селекторов.
        /// </summary>
        public static void CleanupDestroyedSelectors()
        {
            var keysToRemove = new List<HorizontalSelector>();
            foreach (var kvp in _lastListeners)
            {
                // Проверяем, уничтожен ли MonoBehaviour
                if (kvp.Key == null || (kvp.Key as MonoBehaviour) == null)
                {
                    keysToRemove.Add(kvp.Key);
                }
            }

            foreach (var key in keysToRemove)
            {
                _lastListeners.Remove(key);
            }
        }
    }
}
