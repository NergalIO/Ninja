using System;
using System.Collections;
using Ninja.Core.Loader;
using Ninja.Core.Scenes;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Ninja.Core.Scenes.Steps
{
    /// <summary>
    /// Шаг загрузки сцены загрузки (LoadingScene).
    /// </summary>
    public sealed class ShowLoadingSceneStep : ILoaderStep
    {
        private readonly SceneLoadRequest _request;

        public string StepName => "Preparing loading screen...";
        public float Weight => 0.1f;

        public ShowLoadingSceneStep(SceneLoadRequest request)
        {
            _request = request ?? throw new ArgumentNullException(nameof(request));
        }

        public IEnumerator Execute(LoaderContext context)
        {
            Action<float> onProgress = GetProgressCallback(context);
            
            onProgress?.Invoke(0f);

            if (string.IsNullOrEmpty(_request.LoadingSceneName))
            {
                onProgress?.Invoke(1f);
                yield break;
            }

            // Проверяем, не загружена ли уже LoadingScene
            Scene currentScene = SceneManager.GetActiveScene();
            if (currentScene.name == _request.LoadingSceneName)
            {
                onProgress?.Invoke(1f);
                yield break;
            }

            AsyncOperation op = SceneManager.LoadSceneAsync(_request.LoadingSceneName, LoadSceneMode.Single);
            if (op == null)
            {
                onProgress?.Invoke(1f);
                yield break;
            }

            op.allowSceneActivation = true;

            while (!op.isDone)
            {
                onProgress?.Invoke(op.progress);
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
