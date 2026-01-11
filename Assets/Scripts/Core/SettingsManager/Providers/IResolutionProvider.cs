namespace Ninja.Core.Settings.Providers
{
    /// <summary>
    /// Провайдер для работы с разрешениями экрана.
    /// </summary>
    public interface IResolutionProvider
    {
        /// <summary>
        /// Получает список доступных разрешений в формате для HorizontalSelector.
        /// </summary>
        /// <returns>Массив кортежей (displayName, payload), где payload = "WIDTHxHEIGHT@HZ" или "WIDTHxHEIGHT".</returns>
        (string displayName, string payload)[] GetResolutionItems();

        /// <summary>
        /// Находит индекс разрешения по ширине и высоте.
        /// </summary>
        /// <param name="width">Ширина разрешения.</param>
        /// <param name="height">Высота разрешения.</param>
        /// <returns>Индекс разрешения или -1, если не найдено.</returns>
        int FindResolutionIndex(int width, int height);

        /// <summary>
        /// Получает разрешение по индексу.
        /// </summary>
        /// <param name="index">Индекс разрешения.</param>
        /// <returns>Кортеж (width, height) или null, если индекс невалидный.</returns>
        (int width, int height)? GetResolution(int index);
    }
}
