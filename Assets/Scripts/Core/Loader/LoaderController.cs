using System.Collections;
using System.Collections.Generic;
using Ninja.Core.EventDriven;
using Ninja.Utils;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Ninja.Core.Loader
{
    /// <summary>
    /// Универсальный UI контроллер загрузки.
    /// Отвечает за отображение прогресса загрузки для Bootstrap (без requestId).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class LoaderController : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField] private Slider progressBar;
        [SerializeField] private TMP_Text statusText;
        [SerializeField] private TMP_Text percentText;

        [Header("Settings")]
        [SerializeField] private bool enableLogging = false;

        private SubscriptionToken? _stepStartedToken;
        private SubscriptionToken? _stepCompletedToken;
        private SubscriptionToken? _progressUpdatedToken;
        private SubscriptionToken? _failedToken;
        private SubscriptionToken? _completedToken;

        private string _currentStepName = string.Empty;

        private void OnEnable()
        {
            SubscribeToEvents();
        }

        private void OnDisable()
        {
            UnsubscribeFromEvents();
        }

        private void Start()
        {
            if (progressBar != null)
            {
                progressBar.value = 0f;
            }

            UpdateStatusText("Preparing UI...");
            UpdatePercentText(0f);
        }

        private void SubscribeToEvents()
        {
            if (!EventController.HasInstance)
            {
                EventController.WaitInitialized(SubscribeToEvents);
                return;
            }

            _stepStartedToken = EventController.Instance.Subscribe<LoaderStepStarted>(OnStepStarted);
            _stepCompletedToken = EventController.Instance.Subscribe<LoaderStepCompleted>(OnStepCompleted);
            _progressUpdatedToken = EventController.Instance.Subscribe<LoaderProgressUpdated>(OnProgressUpdated);
            _failedToken = EventController.Instance.Subscribe<LoaderFailed>(OnFailed);
            _completedToken = EventController.Instance.Subscribe<LoaderCompleted>(OnCompleted);
        }

        private void UnsubscribeFromEvents()
        {
            if (!EventController.HasInstance)
                return;

            if (_stepStartedToken.HasValue)
            {
                EventController.Instance.Unsubscribe(_stepStartedToken.Value);
                _stepStartedToken = null;
            }

            if (_stepCompletedToken.HasValue)
            {
                EventController.Instance.Unsubscribe(_stepCompletedToken.Value);
                _stepCompletedToken = null;
            }

            if (_progressUpdatedToken.HasValue)
            {
                EventController.Instance.Unsubscribe(_progressUpdatedToken.Value);
                _progressUpdatedToken = null;
            }

            if (_failedToken.HasValue)
            {
                EventController.Instance.Unsubscribe(_failedToken.Value);
                _failedToken = null;
            }

            if (_completedToken.HasValue)
            {
                EventController.Instance.Unsubscribe(_completedToken.Value);
                _completedToken = null;
            }
        }

        private void OnStepStarted(LoaderStepStarted evt)
        {
            // Игнорируем события с requestId (это события SceneLoader)
            if (evt.RequestId.HasValue)
                return;

            _currentStepName = evt.StepName;
            UpdateStatusText(evt.StepName);
            GameLogger.Log(this.name, $"Step started: {evt.StepName}", enableLogging);
        }

        private void OnStepCompleted(LoaderStepCompleted evt)
        {
            // Игнорируем события с requestId (это события SceneLoader)
            if (evt.RequestId.HasValue)
                return;

            GameLogger.Log(this.name, $"Step completed: {evt.StepName}", enableLogging);
        }

        private void OnProgressUpdated(LoaderProgressUpdated evt)
        {
            // Игнорируем события с requestId (это события SceneLoader)
            if (evt.RequestId.HasValue)
                return;

            if (progressBar != null)
            {
                progressBar.value = evt.TotalProgress;
            }

            UpdatePercentText(evt.TotalProgress);

            if (!string.IsNullOrEmpty(evt.CurrentStepName) && evt.CurrentStepName != _currentStepName)
            {
                _currentStepName = evt.CurrentStepName;
                UpdateStatusText(evt.CurrentStepName);
            }
        }

        private void OnFailed(LoaderFailed evt)
        {
            // Игнорируем события с requestId (это события SceneLoader)
            if (evt.RequestId.HasValue)
                return;

            string errorMessage = $"Error in {evt.StepName}: {evt.ErrorMessage}";
            UpdateStatusText(errorMessage);
            GameLogger.Error(this.name, errorMessage, enableLogging);
        }

        private void OnCompleted(LoaderCompleted evt)
        {
            // Игнорируем события с requestId (это события SceneLoader)
            if (evt.RequestId.HasValue)
                return;

            UpdateStatusText("Loading completed!");
            GameLogger.Log(this.name, "Loading completed", enableLogging);
        }

        private void UpdateStatusText(string text)
        {
            if (statusText != null)
            {
                statusText.text = text ?? string.Empty;
            }
        }

        private void UpdatePercentText(float progress)
        {
            if (percentText != null)
            {
                percentText.text = $"{Mathf.RoundToInt(progress * 100)}%";
            }
        }
    }
}
