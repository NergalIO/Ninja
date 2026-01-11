using System;
using System.Collections;
using Ninja.Core.Loader;
using UnityEngine;

namespace Ninja.Core.Bootstrap
{
    /// <summary>
    /// Шаг прогрева шейдеров. Выполняется не блокируя кадр.
    /// </summary>
    public sealed class ShaderWarmupStep : ILoaderStep
    {
        public string StepName => "Warming up shaders";
        public float Weight => 0.1f;

        public IEnumerator Execute(LoaderContext context)
        {
            Action<float> onProgress = GetProgressCallback(context);
            
            onProgress?.Invoke(0f);
            yield return null;

            onProgress?.Invoke(0.4f);
            Shader.WarmupAllShaders();
            yield return null;

            onProgress?.Invoke(0.8f);
            yield return new WaitForEndOfFrame();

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

