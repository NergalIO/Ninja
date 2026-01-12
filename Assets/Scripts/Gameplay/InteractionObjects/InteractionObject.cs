using UnityEngine;
using Ninja.Gameplay.Player;
using TMPro;
using UnityEngine.UI;

namespace Ninja.Gameplay.InteractionObjects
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

        [Header("Logging Settings")]
        [SerializeField] protected bool enableLogging = false;

        private bool _isFocused;

        [Header("Optional Components")]
        [SerializeField] protected InteractionOutline2D outline;
        [SerializeField] protected InteractionPromptProvider promptProvider;
        [SerializeField] protected TMP_Text prompt;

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
            if (promptProvider == null)
                promptProvider = GetComponent<InteractionPromptProvider>();
            return promptProvider != null ? promptProvider.GetPrompt() : "Взаимодействовать";
        }

        public virtual void UpdateTextPrompt()
        {
            if (promptProvider == null || prompt == null)
                return;
            prompt.text = GetInteractionPrompt();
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

            if (outline != null)
                outline.SetHighlighted(true);
            
            if (prompt != null)
                prompt.enabled = true;
        }

        /// <summary>
        /// Вызывается, когда объект перестает быть доступным для взаимодействия (выходит из фокуса).
        /// </summary>
        public virtual void OnInteractionFocusExit()
        {
            if (!_isFocused) return;
            _isFocused = false;

            if (outline != null)
                outline.SetHighlighted(false);
            
            if (prompt != null)
                prompt.enabled = false;
        }

        protected virtual void Awake()
        {
            // Compose optional visuals/providers without forcing every interaction object to have them.
            if (promptProvider == null)
                promptProvider = GetComponent<InteractionPromptProvider>();

            if (outline == null)
                outline = GetComponent<InteractionOutline2D>();
            
            if (prompt != null && promptProvider != null)
            {
                promptProvider.onPromptUpdate += UpdateTextPrompt;
                UpdateTextPrompt();
                prompt.enabled = false;
            }
        }

        protected virtual void OnDestroy()
        {
            if (promptProvider != null)
                promptProvider.onPromptUpdate -= UpdateTextPrompt;
        }
    }
}
