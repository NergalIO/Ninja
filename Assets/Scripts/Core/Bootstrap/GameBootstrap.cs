using System.Collections;
using System.Collections.Generic;
using Ninja.Core.Loader;
using Ninja.Utils;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Ninja.Core.Bootstrap
{
    /// <summary>
    /// Точка входа игры. Отвечает за запуск системы загрузки.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class GameBootstrap : MonoBehaviour
    {
        [Header("Loading Settings")]
        [SerializeField] private string loadingSceneName = "BootstrapScene";
        [SerializeField] private string targetSceneName = "MainMenu";

        [Header("Loading Steps")]
        [SerializeField] private bool enableShaderWarmup = true;
        [SerializeField] private bool enableAddressablesInit = true;
        [SerializeField] private bool enableManagersInit = true;
        [SerializeField] private bool enableScenePreload = true;

        [Header("Editor Settings")]
        [SerializeField] private bool skipLoadingInEditor = false;

        [Header("Logging Settings")]
        [SerializeField] private bool enableLogging = true;

        private LoaderPipeline _pipeline;
        private LoaderContext _context;
        private Coroutine _loadingCoroutine;
        private bool _started = false;

        private void Awake()
        {
            DontDestroyOnLoad(gameObject);

#if UNITY_EDITOR
            if (skipLoadingInEditor && !IsLoadingScene())
            {
                GameLogger.Log(this.name, "Skipping loading in editor mode", enableLogging);
                return;
            }
#endif

            if (IsLoadingScene())
            {
                StartCoroutine(StartPipelineNextFrame());
            }
            else
            {
                LoadLoadingScene();
            }
        }

        private void OnDestroy()
        {
            StopLoading();
        }

        private IEnumerator StartPipelineNextFrame()
        {
            yield return null;
            StartPipeline();
        }

        /// <summary>
        /// Запускает процесс загрузки (вызывается явно из LoadingController или других компонентов).
        /// </summary>
        public void StartLoading()
        {
            if (_started)
            {
                GameLogger.Warning(this.name, "Loading pipeline already started", enableLogging);
                return;
            }

            StartCoroutine(StartLoadingNextFrame());
        }

        private IEnumerator StartLoadingNextFrame()
        {
            yield return null;
            StartPipeline();
        }

        /// <summary>
        /// Останавливает процесс загрузки.
        /// </summary>
        public void StopLoading()
        {
            if (_loadingCoroutine != null)
            {
                StopCoroutine(_loadingCoroutine);
                _loadingCoroutine = null;
            }
        }

        private bool IsLoadingScene()
        {
            return SceneManager.GetActiveScene().name == loadingSceneName;
        }

        private void LoadLoadingScene()
        {
            if (string.IsNullOrEmpty(loadingSceneName))
            {
                GameLogger.Error(this.name, "Loading scene name is not set", enableLogging);
                return;
            }

            GameLogger.Log(this.name, $"Loading loading scene: {loadingSceneName}", enableLogging);
            SceneManager.LoadScene(loadingSceneName);
        }

        private void StartPipeline()
        {
            if (_started)
            {
                GameLogger.Warning(this.name, "Pipeline already started, ignoring duplicate call", enableLogging);
                return;
            }

            _started = true;
            _context = new LoaderContext();
            var steps = BuildLoadingSteps();

            if (steps.Count == 0)
            {
                GameLogger.Warning(this.name, "No loading steps configured", enableLogging);
                _started = false;
                return;
            }

            _pipeline = new LoaderPipeline(steps, _context, enableLogging, requestId: null);
            _loadingCoroutine = StartCoroutine(ExecutePipelineAndActivateScene());
        }

        private IEnumerator ExecutePipelineAndActivateScene()
        {
            yield return StartCoroutine(_pipeline.Execute());

            // Активируем предзагруженную сцену
            const string SceneAsyncOperationKey = "SceneAsyncOperation";
            if (_context.TryGetValue<UnityEngine.AsyncOperation>(SceneAsyncOperationKey, out var asyncOperation))
            {
                if (asyncOperation != null)
                {
                    asyncOperation.allowSceneActivation = true;
                }
            }

            while (SceneManager.GetActiveScene().name != targetSceneName)
            {
                yield return null;
            }

            GameLogger.Log(this.name, $"Scene '{targetSceneName}' activated", enableLogging);
        }

        private List<ILoaderStep> BuildLoadingSteps()
        {
            var steps = new List<ILoaderStep>();

            steps.Add(new FirstFramePresentedStep());

            if (enableShaderWarmup)
            {
                steps.Add(new ShaderWarmupStep());
            }

            if (enableAddressablesInit)
            {
                steps.Add(new AddressablesInitStep());
            }

            if (enableManagersInit)
            {
                steps.Add(new SingletonManagersInitStep());
            }

            if (enableScenePreload && !string.IsNullOrEmpty(targetSceneName))
            {
                steps.Add(new PreloadSceneStep(targetSceneName));
            }

            return steps;
        }
    }
}
