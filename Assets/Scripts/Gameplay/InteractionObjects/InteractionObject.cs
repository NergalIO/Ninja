using UnityEngine;
using UnityEngine.Localization;
using Ninja.Gameplay.Player;
using Ninja.Utils;

namespace Ninja.Gameplay.InteractionObject
{
    /// <summary>
    /// Базовый класс для объектов взаимодействия.
    /// Наследуйте этот класс для создания собственных объектов взаимодействия.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public abstract class InteractionObject : MonoBehaviour, IInteractionObject
    {
        [Header("Interaction Settings")]
        [SerializeField] protected bool isInteractable = true;
        [SerializeField] protected LocalizedString interactionPrompt = new() { TableReference = "UI", TableEntryReference = "interaction" };

        [Header("Outline Settings")]
        [SerializeField] protected bool showOutline = true;
        [SerializeField] protected Color outlineColor = Color.yellow;
        [SerializeField] protected float outlineWidth = 0.1f;
        [SerializeField] protected int outlineSortingOrder = -1;

        [Header("Logging Settings")]
        [SerializeField] protected bool enableLogging = false;

        private SpriteRenderer _spriteRenderer;
        private SpriteRenderer _outlineRenderer;
        private bool _isFocused;

        /// <summary>
        /// Вызывается, когда игрок взаимодействует с объектом.
        /// </summary>
        /// <param name="interactor">Игрок, который взаимодействует с объектом</param>
        public abstract void OnInteract(PlayerInteractionController interactor);

        /// <summary>
        /// Проверяет, может ли игрок взаимодействовать с объектом в данный момент.
        /// </summary>
        /// <param name="interactor">Игрок, который пытается взаимодействовать</param>
        /// <returns>true, если взаимодействие возможно</returns>
        public virtual bool CanInteract(PlayerInteractionController interactor)
        {
            return isInteractable && interactor != null;
        }

        /// <summary>
        /// Получает текст подсказки для взаимодействия.
        /// </summary>
        /// <returns>Текст подсказки</returns>
        public virtual string GetInteractionPrompt()
        {
            if (interactionPrompt.IsEmpty)
            {
                return "Взаимодействовать";
            }

            return interactionPrompt.GetLocalizedString();
        }

        /// <summary>
        /// Устанавливает возможность взаимодействия с объектом.
        /// </summary>
        /// <param name="interactable">Можно ли взаимодействовать</param>
        public virtual void SetInteractable(bool interactable)
        {
            isInteractable = interactable;
        }

        /// <summary>
        /// Вызывается, когда объект становится доступным для взаимодействия (в фокусе).
        /// </summary>
        public virtual void OnInteractionFocusEnter()
        {
            if (_isFocused) return;
            _isFocused = true;

            if (showOutline)
            {
                ShowOutline();
            }
        }

        /// <summary>
        /// Вызывается, когда объект перестает быть доступным для взаимодействия (выходит из фокуса).
        /// </summary>
        public virtual void OnInteractionFocusExit()
        {
            if (!_isFocused) return;
            _isFocused = false;

            if (showOutline)
            {
                HideOutline();
            }
        }

        protected virtual void Awake()
        {
            _spriteRenderer = GetComponent<SpriteRenderer>();
            
            if (_spriteRenderer != null && showOutline)
            {
                CreateOutlineRenderer();
            }
        }

        protected virtual void OnDestroy()
        {
            if (_outlineRenderer != null && _outlineRenderer.gameObject != null)
            {
                Destroy(_outlineRenderer.gameObject);
            }
        }

        private void CreateOutlineRenderer()
        {
            if (_spriteRenderer == null || _spriteRenderer.sprite == null) return;

            // Создаем дочерний объект для обводки
            GameObject outlineObject = new GameObject("Outline");
            outlineObject.transform.SetParent(transform);
            outlineObject.transform.localPosition = Vector3.zero;
            outlineObject.transform.localRotation = Quaternion.identity;
            outlineObject.transform.localScale = Vector3.one * (1f + outlineWidth);

            _outlineRenderer = outlineObject.AddComponent<SpriteRenderer>();
            _outlineRenderer.sprite = _spriteRenderer.sprite;
            _outlineRenderer.color = outlineColor;
            _outlineRenderer.sortingLayerName = _spriteRenderer.sortingLayerName;
            _outlineRenderer.sortingOrder = _spriteRenderer.sortingOrder + outlineSortingOrder;
            _outlineRenderer.enabled = false;
        }

        private void ShowOutline()
        {
            if (_outlineRenderer != null)
            {
                _outlineRenderer.enabled = true;
            }
        }

        private void HideOutline()
        {
            if (_outlineRenderer != null)
            {
                _outlineRenderer.enabled = false;
            }
        }
    }
}
