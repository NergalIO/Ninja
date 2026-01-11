using Ninja.Core.Settings.Models;

namespace Ninja.Core.Settings
{
    /// <summary>
    /// Интерфейс для сохранения и загрузки настроек.
    /// </summary>
    public interface ISettingsRepository
    {
        SettingsData Load();
        void Save(SettingsData data);
    }
}

