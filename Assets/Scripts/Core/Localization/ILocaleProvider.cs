namespace Ninja.Core.Localization
{
    /// <summary>
    /// Провайдер для работы с локалями/языками.
    /// </summary>
    public interface ILocaleProvider
    {
        /// <summary>
        /// Получает список доступных локалей.
        /// </summary>
        /// <returns>Массив кортежей (displayName, code), где code используется как payload.</returns>
        (string displayName, string code)[] GetAvailableLocales();

        /// <summary>
        /// Находит индекс локали по коду.
        /// </summary>
        /// <param name="code">Код локали (например, "en", "ru").</param>
        /// <returns>Индекс локали или -1, если не найдено.</returns>
        int FindLocaleIndex(string code);

        /// <summary>
        /// Получает код текущей активной локали.
        /// </summary>
        /// <returns>Код текущей локали или null, если не определена.</returns>
        string GetCurrentLocaleCode();
    }
}
