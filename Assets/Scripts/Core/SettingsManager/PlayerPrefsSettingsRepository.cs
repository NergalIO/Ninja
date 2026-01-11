using UnityEngine;
using Ninja.Core.Settings.Models;
using Ninja.Utils;

namespace Ninja.Core.Settings
{
    /// <summary>
    /// Реализация сохранения настроек через PlayerPrefs (JSON).
    /// </summary>
    public sealed class PlayerPrefsSettingsRepository : ISettingsRepository
    {
        private const string Key = "settings_v1";

        public SettingsData Load()
        {
            if (!PlayerPrefs.HasKey(Key))
            {
                return SettingsData.CreateDefault();
            }

            var json = PlayerPrefs.GetString(Key);
            if (string.IsNullOrEmpty(json))
            {
                return SettingsData.CreateDefault();
            }

            try
            {
                var data = JsonUtility.FromJson<SettingsData>(json);
                return data ?? SettingsData.CreateDefault();
            }
            catch
            {
                return SettingsData.CreateDefault();
            }
        }

        public void Save(SettingsData data)
        {
            var json = JsonUtility.ToJson(data);
            PlayerPrefs.SetString(Key, json);
            PlayerPrefs.Save();
        }
    }
}

