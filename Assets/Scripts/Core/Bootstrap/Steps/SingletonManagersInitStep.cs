using System;
using System.Collections;
using System.Collections.Generic;
using Ninja.Core.EventDriven;
using Ninja.Core.Input;
using Ninja.Core.Loader;
using Ninja.Core.Settings;
using Ninja.Core.UI;
using UnityEngine;
using Ninja.Core.Audio;
using Ninja.Core.Scenes;

namespace Ninja.Core.Bootstrap
{
    /// <summary>
    /// Шаг инициализации всех Singleton-менеджеров.
    /// </summary>
    public sealed class SingletonManagersInitStep : ILoaderStep
    {
        public string StepName => "Initializing managers";
        public float Weight => 0.3f;

        private readonly List<ManagerInfo> _managers;

        public SingletonManagersInitStep()
        {
            _managers = new List<ManagerInfo>
            {
                new ManagerInfo("EventController", () => EventController.HasInstance, () => EventController.IsInitialized, callback => EventController.WaitInitialized(callback)),
                new ManagerInfo("InputManager", () => InputManager.HasInstance, () => InputManager.IsInitialized, callback => InputManager.WaitInitialized(callback)),
                new ManagerInfo("SettingsManager", () => SettingsManager.HasInstance, () => SettingsManager.IsInitialized, callback => SettingsManager.WaitInitialized(callback)),
                new ManagerInfo("UIController", () => UIController.HasInstance, () => UIController.IsInitialized, callback => UIController.WaitInitialized(callback)),
                new ManagerInfo("GameManager", () => Ninja.Core.GameManager.GameManager.HasInstance, () => Ninja.Core.GameManager.GameManager.IsInitialized, callback => Ninja.Core.GameManager.GameManager.WaitInitialized(callback)),
                new ManagerInfo("AudioManager", () => AudioManager.HasInstance, () => AudioManager.IsInitialized, callback => AudioManager.WaitInitialized(callback)),
                new ManagerInfo("SceneLoader", () => SceneLoader.HasInstance, () => SceneLoader.IsInitialized, callback => SceneLoader.WaitInitialized(callback))
            };
        }

        public IEnumerator Execute(LoaderContext context)
        {
            Action<float> onProgress = GetProgressCallback(context);
            
            onProgress?.Invoke(0f);
            yield return null;

            int totalManagers = _managers.Count;
            int initializedCount = 0;

            foreach (var manager in _managers)
            {
                if (manager.HasInstance() && manager.IsInitialized())
                {
                    initializedCount++;
                    onProgress?.Invoke((float)initializedCount / totalManagers);
                    yield return null;
                    continue;
                }

                bool initialized = false;
                manager.WaitInitialized(() => initialized = true);

                float startProgress = (float)initializedCount / totalManagers;
                float endProgress = (float)(initializedCount + 1) / totalManagers;

                while (!initialized)
                {
                    float currentProgress = Mathf.Lerp(startProgress, endProgress, 0.5f);
                    onProgress?.Invoke(currentProgress);
                    yield return null;
                }

                initializedCount++;
                onProgress?.Invoke((float)initializedCount / totalManagers);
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

        private struct ManagerInfo
        {
            public readonly string Name;
            public readonly Func<bool> HasInstance;
            public readonly Func<bool> IsInitialized;
            public readonly Action<Action> WaitInitialized;

            public ManagerInfo(string name, Func<bool> hasInstance, Func<bool> isInitialized, Action<Action> waitInitialized)
            {
                Name = name;
                HasInstance = hasInstance;
                IsInitialized = isInitialized;
                WaitInitialized = waitInitialized;
            }
        }
    }
}
