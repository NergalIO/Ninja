using System;
using System.Collections;
using Ninja.Core.Loader;
using Ninja.Core.Scenes;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Ninja.Core.Scenes.Steps
{
    /// <summary>
    /// Шаг активации загруженной сцены.
    /// </summary>
    public sealed class ActivateSceneStep : ILoaderStep
    {
        private readonly SceneLoadRequest _request;

        public string StepName => "Activating scene...";
        public float Weight => 0.15f;

        private const string SceneAsyncOperationKey = "SceneAsyncOperation";
        private const string StartTimeKey = "StartTime";

        public ActivateSceneStep(SceneLoadRequest request)
        {
            _request = request ?? throw new ArgumentNullException(nameof(request));
        }

        public IEnumerator Execute(LoaderContext context)
        {
            Action<float> onProgress = GetProgressCallback(context);
            
            // Получаем AsyncOperation из контекста
            if (!context.TryGetValue<AsyncOperation>(SceneAsyncOperationKey, out var loadOperation))
            {
                onProgress?.Invoke(1f);
                yield break;
            }

            // Получаем время начала загрузки из контекста
            if (!context.TryGetValue<float>(StartTimeKey, out var startTime))
            {
                startTime = Time.time;
            }

            onProgress?.Invoke(0f);

            if (loadOperation == null)
            {
                onProgress?.Invoke(1f);
                yield break;
            }

            // Активируем сцену
            loadOperation.allowSceneActivation = true;

            // Ждем активации
            while (!loadOperation.isDone)
            {
                onProgress?.Invoke(0.5f);
                yield return null;
            }

            // Ждем, пока сцена станет активной
            float waitStartTime = Time.time;
            while (SceneManager.GetActiveScene().name != _request.TargetSceneName)
            {
                onProgress?.Invoke(0.7f);
                yield return null;

                // Защита от бесконечного цикла
                if (Time.time - waitStartTime > 5f)
                {
                    break;
                }
            }

            onProgress?.Invoke(0.9f);

            // Учитываем минимальное время загрузки
            float elapsedTime = Time.time - startTime;
            if (elapsedTime < _request.MinLoadingTime)
            {
                float remainingTime = _request.MinLoadingTime - elapsedTime;
                float waitEndTime = Time.time;
                while (Time.time - waitEndTime < remainingTime)
                {
                    onProgress?.Invoke(0.9f + (0.1f * ((Time.time - waitEndTime) / remainingTime)));
                    yield return null;
                }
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
