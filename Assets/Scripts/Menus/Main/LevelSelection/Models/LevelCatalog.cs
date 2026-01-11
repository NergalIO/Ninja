using System.Collections.Generic;
using UnityEngine;

namespace Ninja.Menus.Main.Models
{
    /// <summary>
    /// Каталог доступных уровней.
    /// </summary>
    [CreateAssetMenu(fileName = "LevelCatalog", menuName = "Game/Level Catalog")]
    public sealed class LevelCatalog : ScriptableObject
    {
        [Header("Levels")]
        [SerializeField] private List<LevelDefinition> levels = new();

        public IReadOnlyList<LevelDefinition> Levels => levels;

        public LevelDefinition GetLevelById(string levelId)
        {
            foreach (var level in levels)
            {
                if (level != null && level.LevelId == levelId)
                {
                    return level;
                }
            }
            return null;
        }

        public LevelDefinition GetLevelBySceneName(string sceneName)
        {
            foreach (var level in levels)
            {
                if (level != null && level.SceneName == sceneName)
                {
                    return level;
                }
            }
            return null;
        }
    }
}
