using System;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Ninja.Core.UI.Extra.HorizontalSelector
{
    #region Serializable Structs
    [Serializable]
    public struct HorizontalSelectorItem
    {
        public int Index;
        public string Name;
        public string Payload;

        public HorizontalSelectorItem(int index, string name, string payload)
        {
            Index = index;
            Name = name;
            Payload = payload;
        }
    }
    #endregion

    public class HorizontalSelector : MonoBehaviour
    {
        #region Serialized Fields
        [Header("Horizontal Selector Settings")]
        [SerializeField] private TMP_Text currentItemText;
        [SerializeField] private Button leftButton;
        [SerializeField] private Button rightButton;
        [SerializeField] private int initialValue = 0;

        [Header("Items")]
        [SerializeField] private HorizontalSelectorItem[] items;

        [Header("On Selection Changed")]
        [SerializeField] private UnityEvent<int, string> onSelectionChanged;
        #endregion

        #region Private Fields
        private int _currentIndex = 0;
        private bool _isInitialized = false;
        #endregion

        #region Public Properties
        public int Value
        {
            get => _currentIndex;
            set
            {
                if (items == null || items.Length == 0)
                    return;

                var newIndex = Mathf.Clamp(value, 0, items.Length - 1);
                if (newIndex == _currentIndex) return;
                _currentIndex = newIndex;
                UpdateUI();
                InvokeSelectionChanged();
            }
        }

        public HorizontalSelectorItem? CurrentItem
        {
            get
            {
                if (items == null || items.Length == 0 || _currentIndex < 0 || _currentIndex >= items.Length)
                    return null;
                return items[_currentIndex];
            }
        }

        public int ItemCount => items != null ? items.Length : 0;
        #endregion

        #region Unity Methods
        private void Awake()
        {
            // Инициализация индекса из начального значения
            if (items != null && items.Length > 0)
            {
                _currentIndex = Mathf.Clamp(initialValue, 0, items.Length - 1);
            }
        }

        private void Start()
        {
            InitializeButtons();
            UpdateUI();
            _isInitialized = true;
        }

        private void OnEnable()
        {
            // Обновляем UI при включении компонента
            if (_isInitialized)
            {
                UpdateUI();
            }
        }
        #endregion

        
        #region Public Methods
        public void AddItem(string item, string payload)
        {
            items ??= new HorizontalSelectorItem[0];

            Array.Resize(ref items, items.Length + 1);
            items[items.Length - 1] = new HorizontalSelectorItem(items.Length - 1, item, payload);
            UpdateUI();
        }

        public void DeleteItemAt(int index)
        {
            if (items == null || index < 0 || index >= items.Length)
                return;

            for (int i = index; i < items.Length - 1; i++)
            {
                items[i] = items[i + 1];
                items[i].Index = i; // Обновляем индекс
            }
            Array.Resize(ref items, items.Length - 1);

            // Корректируем текущий индекс
            if (_currentIndex >= items.Length)
            {
                _currentIndex = items.Length > 0 ? items.Length - 1 : 0;
            }

            UpdateUI();
        }

        public void ClearItems()
        {
            items = new HorizontalSelectorItem[0];
            _currentIndex = 0;
            UpdateUI();
        }

        public void SetTextComponent(TMP_Text textComponent)
        {
            currentItemText = textComponent;
            UpdateUI();
        }

        public void SetLeftButton(Button button)
        {
            // Удаляем старый listener, если кнопка была изменена
            if (leftButton != null && leftButton != button)
            {
                leftButton.onClick.RemoveListener(OnPrevious);
            }

            leftButton = button;
            if (leftButton != null)
            {
                leftButton.onClick.RemoveListener(OnPrevious);
                leftButton.onClick.AddListener(OnPrevious);
            }
        }

        public void SetRightButton(Button button)
        {
            // Удаляем старый listener, если кнопка была изменена
            if (rightButton != null && rightButton != button)
            {
                rightButton.onClick.RemoveListener(OnNext);
            }

            rightButton = button;
            if (rightButton != null)
            {
                rightButton.onClick.RemoveListener(OnNext);
                rightButton.onClick.AddListener(OnNext);
            }
        }

        public void OnNext()
        {
            if (items == null || items.Length == 0)
                return;

            int nextIndex = (_currentIndex + 1) % items.Length;
            Value = nextIndex;
        }

        public void OnPrevious()
        {
            if (items == null || items.Length == 0)
                return;

            int prevIndex = (_currentIndex - 1 + items.Length) % items.Length;
            Value = prevIndex;
        }
        
        public void SetValueSilent(int value)
        {
            if (items == null || items.Length == 0)
                return;

            _currentIndex = Mathf.Clamp(value, 0, items.Length - 1);
            UpdateUI();
        }
        #endregion

        #region Private Methods
        private void InitializeButtons()
        {
            // Автоматическая инициализация кнопок, если они назначены в инспекторе
            if (leftButton != null)
            {
                leftButton.onClick.RemoveListener(OnPrevious);
                leftButton.onClick.AddListener(OnPrevious);
            }

            if (rightButton != null)
            {
                rightButton.onClick.RemoveListener(OnNext);
                rightButton.onClick.AddListener(OnNext);
            }
        }

        private void UpdateUI()
        {
            if (currentItemText == null)
                return;

            var currentItem = CurrentItem;
            if (currentItem.HasValue)
            {
                currentItemText.text = currentItem.Value.Name;
            }
            else
            {
                currentItemText.text = string.Empty;
            }
        }

        private void InvokeSelectionChanged()
        {
            var currentItem = CurrentItem;
            string payload = currentItem.HasValue ? currentItem.Value.Payload : string.Empty;
            onSelectionChanged?.Invoke(_currentIndex, payload);
        }
        #endregion
    }
}