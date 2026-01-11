using System;

namespace Ninja.Core.Scenes
{
    /// <summary>
    /// Событие запроса загрузки сцены.
    /// </summary>
    public sealed class SceneLoadRequest
    {
        public readonly Guid RequestId;
        public readonly string TargetSceneName;
        public readonly string TargetDisplayName;
        public readonly string LoadingSceneName;
        public readonly float MinLoadingTime;
        public readonly bool WaitFirstFrame;

        public SceneLoadRequest(string targetSceneName, string targetDisplayName, float minLoadingTime = 0.35f, bool waitFirstFrame = true, string loadingSceneName = "LoadingScene")
        {
            RequestId = Guid.NewGuid();
            TargetSceneName = targetSceneName;
            TargetDisplayName = targetDisplayName;
            LoadingSceneName = loadingSceneName;
            MinLoadingTime = minLoadingTime;
            WaitFirstFrame = waitFirstFrame;
        }
    }
}