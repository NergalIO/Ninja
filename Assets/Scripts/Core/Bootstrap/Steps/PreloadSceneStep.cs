using System;
using System.Collections;
using Ninja.Core.Loader;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Ninja.Core.Bootstrap
{
    /// <summary>
    /// Шаг предзагрузки целевой сцены.
    /// </summary>
    public sealed class PreloadSceneStep : ILoaderStep
    {
        private readonly string _sceneName;

        public string StepName => $"Loading scene: {_sceneName}";
        public float Weight => 0.4f;

        private const string SceneAsyncOperationKey = "SceneAsyncOperation";

        public PreloadSceneStep(string sceneName)
        {
            _sceneName = sceneName ?? throw new ArgumentNullException(nameof(sceneName));
        }

        public IEnumerator Execute(LoaderContext context)
        {
            Action<float> onProgress = GetProgressCallback(context);
            
            onProgress?.Invoke(0f);
            yield return null;

            if (string.IsNullOrEmpty(_sceneName))
            {
                throw new InvalidOperationException("Scene name is not specified");
            }

            var asyncOperation = SceneManager.LoadSceneAsync(_sceneName, LoadSceneMode.Single);
            if (asyncOperation == null)
            {
                throw new Exception($"Failed to start loading scene: {_sceneName}");
            }

            asyncOperation.allowSceneActivation = false;

            // Сохраняем AsyncOperation в контекст
            context.Set(SceneAsyncOperationKey, asyncOperation);

            while (asyncOperation.progress < 0.9f)
            {
                float progress = Mathf.Clamp01(asyncOperation.progress / 0.9f);
                onProgress?.Invoke(progress);
                yield return null;
            }

            onProgress?.Invoke(1f);
        }

        private static Action<float> GetProgressCallback(LoaderContext context)
        {
            if (context.TryGet<Action<float>>("ProgressCallback", out var callback))
            {
                return callback;
            }
            return null;
        }
    }
}
