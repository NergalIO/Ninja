using System;
using System.Collections;
using Ninja.Core.Loader;
using UnityEngine;

namespace Ninja.Core.Bootstrap
{
    /// <summary>
    /// Шаг отрисовки первого кадра UI перед началом тяжёлых операций.
    /// </summary>
    public sealed class FirstFramePresentedStep : ILoaderStep
    {
        public string StepName => "Preparing UI...";
        public float Weight => 0.02f;

        public IEnumerator Execute(LoaderContext context)
        {
            Action<float> onProgress = GetProgressCallback(context);
            
            onProgress?.Invoke(0f);
            yield return null;

            onProgress?.Invoke(0.33f);
            yield return null;

            onProgress?.Invoke(0.66f);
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
