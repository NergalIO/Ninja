using System.IO;
using UnityEngine.SceneManagement;

namespace Ninja.Utils
{
    /// <summary>
    /// Утилиты для работы со сценами.
    /// </summary>
    public static class SceneUtils
    {
        /// <summary>
        /// Проверяет, существует ли сцена в Build Settings (Scene List).
        /// </summary>
        /// <param name="sceneName">Имя сцены для проверки.</param>
        /// <returns>True, если сцена найдена в Build Settings.</returns>
        public static bool SceneExists(string sceneName)
        {
            if (string.IsNullOrEmpty(sceneName))
            {
                return false;
            }

            // Сначала пробуем найти через SceneUtility.GetBuildIndexByScenePath
            int sceneIndex = SceneUtility.GetBuildIndexByScenePath(sceneName);
            if (sceneIndex >= 0)
            {
                return true;
            }

            // Если не найдено по пути, перебираем все сцены в Build Settings и сравниваем имена
            for (int i = 0; i < SceneManager.sceneCountInBuildSettings; i++)
            {
                string scenePath = SceneUtility.GetScenePathByBuildIndex(i);
                string sceneNameFromPath = Path.GetFileNameWithoutExtension(scenePath);
                if (sceneNameFromPath == sceneName)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
