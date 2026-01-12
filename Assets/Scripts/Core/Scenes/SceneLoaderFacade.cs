using Ninja.Core.EventDriven;
using Ninja.Core.Scenes.Events;
using Ninja.Utils;

namespace Ninja.Core.Scenes
{
    /// <summary>
    /// Статический фасад для удобного вызова загрузки уровней из UI/Gameplay.
    /// </summary>
    public static class SceneLoaderFacade
    {
        /// <summary>
        /// Загружает уровень по имени сцены.
        /// </summary>
        /// <param name="sceneName">Имя сцены из Build Settings.</param>
        /// <param name="displayName">Отображаемое имя для UI (опционально).</param>
        /// <param name="loadingSceneName">Имя сцены загрузки (по умолчанию "LoadingScene").</param>
        /// <param name="minLoadingTime">Минимальное время загрузки в секундах.</param>
        public static void LoadLevel(string sceneName, string displayName = null, string loadingSceneName = "LoadingScene", float minLoadingTime = 0.35f)
        {
            if (string.IsNullOrEmpty(sceneName))
            {
                return;
            }

            if (!SceneUtils.SceneExists(sceneName))
            {
                GameLogger.Error("SceneLoader", $"Scene {sceneName} not found!");
                return;
            }

            if (!EventController.HasInstance)
            {
                EventController.WaitInitialized(() => LoadLevel(sceneName, displayName, loadingSceneName, minLoadingTime));
                return;
            }

            EventController.Instance.Publish(
                new SceneLoadRequested(
                    new SceneLoadRequest(
                        targetSceneName: sceneName,
                        targetDisplayName: displayName,
                        loadingSceneName: loadingSceneName,
                        minLoadingTime: minLoadingTime
                    )
                )
            );
        }


        /// <summary>
        /// Загружает уровень из LevelDefinition.
        /// </summary>
        public static void LoadLevel(Menus.Main.Models.LevelDefinition levelDefinition, string loadingSceneName = "LoadingScene", float minLoadingTime = 0.35f)
        {
            if (levelDefinition == null || string.IsNullOrEmpty(levelDefinition.SceneName))
            {
                return;
            }

            LoadLevel(levelDefinition.SceneName, levelDefinition.DisplayName, loadingSceneName, minLoadingTime);
        }
    }
}
