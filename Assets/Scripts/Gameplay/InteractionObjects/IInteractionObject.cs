using Ninja.Gameplay.Player;

namespace Ninja.Gameplay.InteractionObjects
{
    /// <summary>
    /// Интерфейс для объектов, с которыми может взаимодействовать игрок.
    /// </summary>
    public interface IInteractionObject
    {
        /// <summary>
        /// Вызывается, когда игрок взаимодействует с объектом.
        /// </summary>
        /// <param name="interactor">Игрок, который взаимодействует с объектом</param>
        void OnInteract(PlayerInteractionController interactor);

        /// <summary>
        /// Проверяет, может ли игрок взаимодействовать с объектом в данный момент.
        /// </summary>
        /// <param name="interactor">Игрок, который пытается взаимодействовать</param>
        /// <returns>true, если взаимодействие возможно</returns>
        bool CanInteract(PlayerInteractionController interactor);

        /// <summary>
        /// Получает текст подсказки для взаимодействия.
        /// </summary>
        /// <returns>Текст подсказки</returns>
        string GetInteractionPrompt();

        /// <summary>
        /// Вызывается, когда объект становится доступным для взаимодействия (в фокусе).
        /// </summary>
        void OnInteractionFocusEnter();

        /// <summary>
        /// Вызывается, когда объект перестает быть доступным для взаимодействия (выходит из фокуса).
        /// </summary>
        void OnInteractionFocusExit();
    }
}
