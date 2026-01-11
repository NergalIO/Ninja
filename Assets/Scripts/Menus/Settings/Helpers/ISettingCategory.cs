namespace Ninja.Menus.Settings.Settings
{
    /// <summary>
    /// Интерфейс категории настроек.
    /// </summary>
    public interface ISettingCategory
    {
        /// <summary>
        /// ID категории настроек.
        /// <!summary>
        public string CategoryId { get; }
        
        /// <summary>
        /// Включить отображение категории настроек.
        /// </summary>
        public void EnableCategory();

        /// <summary>
        /// Отключить отображение категории настроек.
        /// </summary>
        public void DisableCategory();
    }
}