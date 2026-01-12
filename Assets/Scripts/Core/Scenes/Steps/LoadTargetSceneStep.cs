using System;
using System.Collections;
using Ninja.Core.Loader;
using Ninja.Core.Scenes;
using Ninja.Utils;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Ninja.Core.Scenes.Steps
{
    /// <summary>
    /// Шаг загрузки целевой сцены (без активации).
    /// </summary>
    public sealed class LoadTargetSceneStep : ILoaderStep
    {
        private readonly SceneLoadRequest _request;

        public string StepName => $"Loading {_request.TargetDisplayName ?? _request.TargetSceneName}...";
        public float Weight => 0.7f;

        private const string SceneAsyncOperationKey = "SceneAsyncOperation";

        public LoadTargetSceneStep(SceneLoadRequest request)
        {
            _request = request ?? throw new ArgumentNullException(nameof(request));
        }

        public IEnumerator Execute(LoaderContext context)
        {
            Action<float> onProgress = GetProgressCallback(context);
            
            onProgress?.Invoke(0f);

            if (string.IsNullOrEmpty(_request.TargetSceneName))
            {
                onProgress?.Invoke(1f);
                yield break;
            }

            // Проверяем, существует ли сцена
            if (!SceneUtils.SceneExists(_request.TargetSceneName))
            {
                onProgress?.Invoke(1f);
                yield break;
            }

            var operation = SceneManager.LoadSceneAsync(_request.TargetSceneName, LoadSceneMode.Single);
            if (operation == null)
            {
                onProgress?.Invoke(1f);
                yield break;
            }

            operation.allowSceneActivation = false;

            // Сохраняем AsyncOperation в контекст для следующего шага
            context.Set(SceneAsyncOperationKey, operation);

            while (operation.progress < 0.9f)
            {
                // Прогресс загрузки: 0-0.9, нормализуем до 0-1
                float normalizedProgress = operation.progress / 0.9f;
                onProgress?.Invoke(normalizedProgress);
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
