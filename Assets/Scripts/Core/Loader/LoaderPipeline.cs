using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Ninja.Core.EventDriven;
using Ninja.Utils;
using UnityEngine;

namespace Ninja.Core.Loader
{
    /// <summary>
    /// Универсальный пайплайн выполнения шагов загрузки.
    /// </summary>
    public sealed class LoaderPipeline
    {
        private readonly IReadOnlyList<ILoaderStep> _steps;
        private readonly LoaderContext _context;
        private readonly bool _enableLogging;
        private readonly System.Guid? _requestId;

        private float _totalProgress;
        private string _currentStepName;
        private float _currentStepProgress;
        private float _normalizedWeightSum;

        public LoaderPipeline(
            IReadOnlyList<ILoaderStep> steps,
            LoaderContext context = null,
            bool enableLogging = true,
            Guid? requestId = null)
        {
            _steps = steps ?? throw new ArgumentNullException(nameof(steps));
            _context = context ?? new LoaderContext();
            _enableLogging = enableLogging;
            _requestId = requestId;

            ValidateSteps();
            NormalizeWeights();
        }

        /// <summary>
        /// Выполняет все шаги загрузки последовательно.
        /// </summary>
        public IEnumerator Execute()
        {
            GameLogger.Log("LoaderPipeline", "Starting loading pipeline", _enableLogging);

            _totalProgress = 0f;
            float accumulatedWeight = 0f;

            foreach (var step in _steps)
            {
                _currentStepName = step.StepName;
                _currentStepProgress = 0f;

                GameLogger.Log("LoaderPipeline", $"Starting step: {step.StepName}", _enableLogging);

                PublishStepStarted(step);

                IEnumerator stepEnumerator = ExecuteStepSafely(step, accumulatedWeight, progress =>
                {
                    _currentStepProgress = progress;
                    float normalizedWeight = step.Weight / _normalizedWeightSum;
                    float stepContribution = accumulatedWeight + (progress * normalizedWeight);
                    _totalProgress = Mathf.Clamp01(stepContribution);
                    PublishProgressUpdated();
                });

                while (stepEnumerator.MoveNext())
                {
                    yield return stepEnumerator.Current;
                }

                float normalizedWeight = step.Weight / _normalizedWeightSum;
                accumulatedWeight += normalizedWeight;
                _totalProgress = Mathf.Clamp01(accumulatedWeight);
                _currentStepProgress = 1f;

                PublishProgressUpdated();
                PublishStepCompleted(step);

                GameLogger.Log("LoaderPipeline", $"Completed step: {step.StepName}", _enableLogging);

                yield return null;
            }

            _totalProgress = 1f;
            _currentStepProgress = 1f;
            PublishProgressUpdated();

            GameLogger.Log("LoaderPipeline", "Loading pipeline completed", _enableLogging);

            if (EventController.HasInstance)
            {
                EventController.Instance.Publish(new LoaderCompleted(_requestId));
            }
        }

        private void ValidateSteps()
        {
            if (_steps.Count == 0)
            {
                throw new InvalidOperationException("LoaderPipeline requires at least one step");
            }

            foreach (var step in _steps)
            {
                if (step == null)
                {
                    throw new ArgumentException("LoaderPipeline contains null step");
                }

                if (step.Weight < 0f)
                {
                    throw new ArgumentException($"Step '{step.StepName}' has negative weight: {step.Weight}");
                }
            }
        }

        private void NormalizeWeights()
        {
            float totalWeight = _steps.Sum(s => s.Weight);
            _normalizedWeightSum = totalWeight > 0f ? totalWeight : 1f;

            if (totalWeight <= 0f)
            {
                GameLogger.Warning("LoaderPipeline", "Total weight of steps is 0 or negative, using default weights", _enableLogging);
            }
        }

        private void PublishStepStarted(ILoaderStep step)
        {
            if (EventController.HasInstance)
            {
                EventController.Instance.Publish(new LoaderStepStarted(step.StepName, step.Weight, _requestId));
            }
        }

        private void PublishStepCompleted(ILoaderStep step)
        {
            if (EventController.HasInstance)
            {
                EventController.Instance.Publish(new LoaderStepCompleted(step.StepName, _requestId));
            }
        }

        private void PublishProgressUpdated()
        {
            if (EventController.HasInstance)
            {
                EventController.Instance.Publish(new LoaderProgressUpdated(
                    _totalProgress,
                    _currentStepName,
                    _currentStepProgress,
                    _requestId
                ));
            }
        }

        private IEnumerator ExecuteStepSafely(ILoaderStep step, float accumulatedWeight, Action<float> onProgress)
        {
            IEnumerator stepEnumerator = null;
            Exception caughtException = null;
            
            // Устанавливаем callback прогресса в контекст для шагов, которые его используют
            _context.Set("ProgressCallback", onProgress);
            
            try
            {
                stepEnumerator = step.Execute(_context);
            }
            catch (Exception ex)
            {
                caughtException = ex;
            }
            
            if (caughtException != null)
            {
                HandleStepException(step, caughtException);
                _context.Set<Action<float>>("ProgressCallback", null);
                yield break;
            }
            
            // Выполняем enumerator с обработкой исключений во время итерации
            while (stepEnumerator != null)
            {
                bool hasNext = false;
                object current = null;
                caughtException = null;
                
                // Проверяем MoveNext вне try-catch, но ловим исключения при доступе к Current
                try
                {
                    hasNext = stepEnumerator.MoveNext();
                    if (hasNext)
                    {
                        current = stepEnumerator.Current;
                    }
                }
                catch (Exception ex)
                {
                    caughtException = ex;
                }
                
                if (caughtException != null)
                {
                    HandleStepException(step, caughtException);
                    _context.Set<Action<float>>("ProgressCallback", null);
                    yield break;
                }
                
                if (!hasNext)
                {
                    break;
                }
                
                yield return current;
            }
            
            // Очищаем callback после выполнения шага
            _context.Set<Action<float>>("ProgressCallback", null);
        }
        
        private void HandleStepException(ILoaderStep step, Exception ex)
        {
            GameLogger.Error("LoaderPipeline", $"Step '{step.StepName}' failed: {ex.Message}", _enableLogging);
            GameLogger.Error("LoaderPipeline", ex.StackTrace, _enableLogging);

            if (EventController.HasInstance)
            {
                EventController.Instance.Publish(new LoaderFailed(
                    step.StepName,
                    ex.Message,
                    _requestId,
                    ex
                ));
            }

            throw ex;
        }
    }
}
