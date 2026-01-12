using System;
using System.Collections;
using System.Collections.Generic;
using Ninja.Core.EventDriven;
using Ninja.Core.Loader;
using Ninja.Core.Scenes.Events;
using Ninja.Core.Scenes.Steps;
using Ninja.Utils;
using UnityEngine;


namespace Ninja.Core.Scenes
{
    /// <summary>
    /// Singleton для управления загрузкой сцен через pipeline шагов.
    /// </summary>
    public sealed class SceneLoader : PersistentSingletone<SceneLoader>
    {
        [Header("Logging Settings")]
        [SerializeField] private bool enableLogging = true;

        private bool _isLoading;
        private Guid? _currentRequestId;
        private Coroutine _loadingCoroutine;
        private SubscriptionToken? _loadRequestedToken;
        private LoaderPipeline _pipeline;
        private LoaderContext _context;

        protected override void OnSingletonInitialize()
        {
            base.OnSingletonInitialize();
            SubscribeToEvents();
            GameLogger.Log(this.name, "SceneLoader initialized", enableLogging);
        }

        protected override void OnSingletonDestroyed()
        {
            UnsubscribeFromEvents();
            StopLoading();
            base.OnSingletonDestroyed();
        }

        private void SubscribeToEvents()
        {
            if (!EventController.HasInstance)
            {
                EventController.WaitInitialized(SubscribeToEvents);
                return;
            }

            _loadRequestedToken = EventController.Instance.Subscribe<SceneLoadRequested>(OnLoadRequested);
        }

        private void UnsubscribeFromEvents()
        {
            if (!EventController.HasInstance)
                return;

            if (_loadRequestedToken.HasValue)
            {
                EventController.Instance.Unsubscribe(_loadRequestedToken.Value);
                _loadRequestedToken = null;
            }
        }

        private void OnLoadRequested(SceneLoadRequested evt)
        {
            GameLogger.Log(this.name, $"Load request received: TargetScene={evt.Request?.TargetSceneName}, IsLoading={_isLoading}", enableLogging);

            if (_isLoading)
            {
                GameLogger.Warning(this.name, $"Load request ignored: loading already in progress. Stopping current loading and starting new one. (RequestId: {evt.Request.RequestId})", enableLogging);
                // Останавливаем текущую загрузку и начинаем новую
                StopLoading();
            }

            if (evt.Request == null)
            {
                GameLogger.Error(this.name, "Load request is null", enableLogging);
                return;
            }

            if (string.IsNullOrEmpty(evt.Request.TargetSceneName))
            {
                GameLogger.Error(this.name, "Target scene name is empty", enableLogging);
                return;
            }

            StartLoading(evt.Request);
        }

        private void StartLoading(SceneLoadRequest request)
        {
            GameLogger.Log(this.name, $"Starting loading: TargetScene={request.TargetSceneName}, RequestId={request.RequestId}", enableLogging);
            
            _isLoading = true;
            _currentRequestId = request.RequestId;

            if (_loadingCoroutine != null)
            {
                StopCoroutine(_loadingCoroutine);
                _loadingCoroutine = null;
            }

            _context = new LoaderContext();
            _context.Set("SceneLoadRequest", request);
            _context.Set("StartTime", Time.time);

            var steps = BuildLoadingSteps(request);
            _pipeline = new LoaderPipeline(steps, _context, enableLogging, request.RequestId);
            _loadingCoroutine = StartCoroutine(ExecutePipeline(request));
            
            GameLogger.Log(this.name, $"Loading coroutine started for scene: {request.TargetSceneName}", enableLogging);
        }

        private void StopLoading()
        {
            if (_loadingCoroutine != null)
            {
                StopCoroutine(_loadingCoroutine);
                _loadingCoroutine = null;
            }

            _isLoading = false;
            _currentRequestId = null;
        }

        private IEnumerator ExecutePipeline(SceneLoadRequest request)
        {
            IEnumerator pipelineEnumerator = _pipeline.Execute();
            bool hasError = false;
            string errorMessage = null;

            while (true)
            {
                bool moveNext = false;
                try
                {
                    moveNext = pipelineEnumerator.MoveNext();
                }
                catch (Exception ex)
                {
                    hasError = true;
                    errorMessage = ex.Message;
                    GameLogger.Error(this.name, $"Pipeline execution failed: {ex.Message}", enableLogging);
                    break;
                }

                if (!moveNext)
                    break;

                yield return pipelineEnumerator.Current;
            }

            if (hasError)
            {
                // События ошибки уже опубликованы через LoaderPipeline
                GameLogger.Error(this.name, $"Scene loading failed: {errorMessage ?? "Unknown error"}", enableLogging);
            }
            else
            {
                // Успешное завершение - события уже опубликованы через LoaderPipeline
                GameLogger.Log(this.name, $"Scene '{request.TargetSceneName}' loaded successfully", enableLogging);
            }

            StopLoading();
        }

        private List<ILoaderStep> BuildLoadingSteps(SceneLoadRequest request)
        {
            var steps = new List<ILoaderStep>();

            steps.Add(new ShowLoadingSceneStep(request));
            steps.Add(new WaitFirstFrameStep(request));
            steps.Add(new LoadTargetSceneStep(request));
            steps.Add(new ActivateSceneStep(request));

            return steps;
        }
    }
}
