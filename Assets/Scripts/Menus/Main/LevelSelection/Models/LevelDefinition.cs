using System;
using Ninja.Utils;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;

namespace Ninja.Menus.Main.Models
{
    /// <summary>
    /// Определение уровня для загрузки.
    /// </summary>
    [CreateAssetMenu(fileName = "LevelDefinition", menuName = "Game/Level Definition")]
    public sealed class LevelDefinition : ScriptableObject
    {
        [Header("Level Info")]
        [SerializeField] private string levelId;
        [SerializeField] private string displayNameFallback; // Fallback, если локализация недоступна
        [SerializeField] private string sceneName;

        [Header("Visual")]
        [SerializeField] private Sprite preview;

        [Header("State")]
        [SerializeField] private bool locked = false;

        public string LevelId => levelId;
        
        /// <summary>
        /// Получает локализованное имя уровня по ключу {levelId}_Name.
        /// Если локализация недоступна, возвращает displayNameFallback.
        /// </summary>
        public string DisplayName
        {
            get
            {
                if (string.IsNullOrEmpty(levelId))
                    return displayNameFallback ?? string.Empty;

                if (!LocalizationSettings.HasSettings)
                    return displayNameFallback ?? levelId;

                // Проверяем, что локализация инициализирована
                if (!LocalizationSettings.InitializationOperation.IsDone)
                    return displayNameFallback ?? levelId;

                try
                {
                    string localizationKey = $"{levelId}_Name";
                    string localizedName = LocalizationSettings.StringDatabase.GetLocalizedString(localizationKey);
                    
                    // Если строка не найдена или равна ключу (fallback), возвращаем displayNameFallback
                    if (string.IsNullOrEmpty(localizedName) || localizedName == localizationKey)
                        return displayNameFallback ?? levelId;
                    
                    return localizedName;
                }
                catch
                {
                    return displayNameFallback ?? levelId;
                }
            }
        }
        
        public string SceneName => sceneName;
        public Sprite Preview => preview;
        public bool Locked => locked;
    }
}
