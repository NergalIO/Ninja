using System;
using System.Collections;
using Ninja.Core.Loader;
using UnityEngine;
#if UNITY_ADDRESSABLES
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
#endif

namespace Ninja.Core.Bootstrap
{
    /// <summary>
    /// Шаг инициализации Addressables.
    /// </summary>
    public sealed class AddressablesInitStep : ILoaderStep
    {
        public string StepName => "Initializing Addressables";
        public float Weight => 0.2f;

        public IEnumerator Execute(LoaderContext context)
        {
            Action<float> onProgress = GetProgressCallback(context);
            
            onProgress?.Invoke(0f);
            yield return null;

#if UNITY_ADDRESSABLES
            var handle = Addressables.InitializeAsync();
            
            while (!handle.IsDone)
            {
                onProgress?.Invoke(handle.PercentComplete);
                yield return null;
            }

            if (handle.Status == AsyncOperationStatus.Failed)
            {
                throw new Exception($"Addressables initialization failed: {handle.OperationException?.Message}");
            }

            onProgress?.Invoke(1f);
#else
            onProgress?.Invoke(1f);
            yield return null;
#endif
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
