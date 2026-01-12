using System;
using System.Collections;
using Ninja.Core.Loader;
using Ninja.Core.Scenes;
using UnityEngine;

namespace Ninja.Core.Scenes.Steps
{
    /// <summary>
    /// Шаг ожидания первого кадра для отрисовки UI.
    /// </summary>
    public sealed class WaitFirstFrameStep : ILoaderStep
    {
        private readonly SceneLoadRequest _request;

        public string StepName => "Preparing UI...";
        public float Weight => 0.05f;

        public WaitFirstFrameStep(SceneLoadRequest request)
        {
            _request = request ?? throw new ArgumentNullException(nameof(request));
        }

        public IEnumerator Execute(LoaderContext context)
        {
            Action<float> onProgress = GetProgressCallback(context);
            
            if (!_request.WaitFirstFrame)
            {
                onProgress?.Invoke(1f);
                yield break;
            }

            onProgress?.Invoke(0f);
            yield return null;

            onProgress?.Invoke(0.5f);
            yield return null;

            // Используем несколько yield return null вместо WaitForEndOfFrame
            // для избежания зависания при переходе между сценами
            onProgress?.Invoke(0.7f);
            yield return null;

            onProgress?.Invoke(0.9f);
            yield return null;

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
